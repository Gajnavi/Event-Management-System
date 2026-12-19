using System;
using System.Threading.Tasks;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.Services
{
    
    internal class RecommendationService
    {
        private readonly StaffService staffService;
        private readonly EventService eventService;
        private readonly VenueService venueService;
        private readonly Clock clock;

        public RecommendationService(StaffService staffService, EventService eventService,
            VenueService venueService, Clock clock)
        {
            this.staffService = staffService;
            this.eventService = eventService;
            this.venueService = venueService;
            this.clock = clock;
        }

        //  Staff workload 
        
        public async Task<ServiceResult<StaffWorkload[]>> GetStaffWorkloadsAsync(UserSession session)
        {
            ServiceResult<LinkedList<StaffSummary>> staffResult =
                await staffService.GetStaffAsync(session, true).ConfigureAwait(false);
            if (!staffResult.GetIsSuccess()) { return Fail<StaffWorkload[]>(staffResult.GetErrorCode(), staffResult.GetMessage()); }

            ServiceResult<LinkedList<EventModel>> eventsResult =
                await eventService.GetEventsAsync(session, null, null, null).ConfigureAwait(false);
            if (!eventsResult.GetIsSuccess()) { return Fail<StaffWorkload[]>(eventsResult.GetErrorCode(), eventsResult.GetMessage()); }

            // 1. Count Enquiry and Confirmed events per staff member 
            HashTable<int, int> enquiryCounts = new HashTable<int, int>(16);
            HashTable<int, int> confirmedCounts = new HashTable<int, int>(16);
            EventModel[] events = ToArray(eventsResult.GetValue());
            for (int i = 0; i < events.Length; i++)
            {
                string status = events[i].GetStatus();
                if (status == EventRules.Enquiry)
                {
                    Increment(enquiryCounts, events[i].GetStaffId());
                }
                else if (status == EventRules.Confirmed)
                {
                    Increment(confirmedCounts, events[i].GetStaffId());
                }
            }

            // 2. Pair each active staff member with their counts 
            StaffSummary[] staff = ToArray(staffResult.GetValue());
            StaffWorkload[] workloads = new StaffWorkload[staff.Length];
            for (int i = 0; i < staff.Length; i++)
            {
                workloads[i] = new StaffWorkload(staff[i],
                    CountFor(enquiryCounts, staff[i].GetStaffId()),
                    CountFor(confirmedCounts, staff[i].GetStaffId()));
            }

            // 3. Insertion sort
            for (int i = 1; i < workloads.Length; i++)
            {
                StaffWorkload item = workloads[i];
                int j = i - 1;
                while (j >= 0 && ComesAfter(workloads[j], item))
                {
                    workloads[j + 1] = workloads[j];
                    j--;
                }
                workloads[j + 1] = item;
            }

            return ServiceResult<StaffWorkload[]>.Success(workloads);
        }

        // The active staff member with the lowest workload (lowest StaffID on a tie)
        public async Task<ServiceResult<StaffWorkload>> RecommendStaffAsync(UserSession session)
        {
            ServiceResult<StaffWorkload[]> result = await GetStaffWorkloadsAsync(session).ConfigureAwait(false);
            if (!result.GetIsSuccess()) { return Fail<StaffWorkload>(result.GetErrorCode(), result.GetMessage()); }

            if (result.GetValue().Length == 0)
            {
                return Fail<StaffWorkload>(ServiceErrorCodes.NotFound, "There are no active staff members.");
            }

            return ServiceResult<StaffWorkload>.Success(result.GetValue()[0]);
        }

        // Manual override
        // 0 means "use the recommendation"
        public async Task<ServiceResult<StaffWorkload>> ChooseStaffAsync(UserSession session, int overrideStaffId)
        {
            ServiceResult<StaffWorkload[]> result = await GetStaffWorkloadsAsync(session).ConfigureAwait(false);
            if (!result.GetIsSuccess()) { return Fail<StaffWorkload>(result.GetErrorCode(), result.GetMessage()); }

            StaffWorkload[] workloads = result.GetValue();
            if (workloads.Length == 0)
            {
                return Fail<StaffWorkload>(ServiceErrorCodes.NotFound, "There are no active staff members.");
            }

            if (overrideStaffId <= 0)
            {
                return ServiceResult<StaffWorkload>.Success(workloads[0]);
            }

            for (int i = 0; i < workloads.Length; i++)
            {
                if (workloads[i].GetStaffId() == overrideStaffId)
                {
                    return ServiceResult<StaffWorkload>.Success(workloads[i]);
                }
            }

            return Fail<StaffWorkload>(ServiceErrorCodes.InactiveReference,
                "The chosen staff member does not exist or is inactive.");
        }
 
        // Booked dates are collected in a HashTable (VenueID = true), so each venue check is O(1) average
        public async Task<ServiceResult<VenueAvailability[]>> GetVenueAvailabilityAsync(UserSession session,
            DateTime date, int guestCount)
        {
            ServiceResult<bool> check = ValidateRequest(date, guestCount);
            if (!check.GetIsSuccess()) { return Fail<VenueAvailability[]>(check.GetErrorCode(), check.GetMessage()); }

            ServiceResult<HashTable<int, VenueModel>> venuesResult =
                await venueService.GetAllVenuesAsync(session).ConfigureAwait(false);
            if (!venuesResult.GetIsSuccess()) { return Fail<VenueAvailability[]>(venuesResult.GetErrorCode(), venuesResult.GetMessage()); }

            // Only Confirmed and Completed events reserve a venue 
            ServiceResult<LinkedList<EventModel>> eventsResult =
                await eventService.GetEventsAsync(session, null, date.Date, date.Date).ConfigureAwait(false);
            if (!eventsResult.GetIsSuccess()) { return Fail<VenueAvailability[]>(eventsResult.GetErrorCode(), eventsResult.GetMessage()); }

            // Enquiries on the date are recorded separately (not reserving)
            HashTable<int, bool> booked = new HashTable<int, bool>(16);
            HashTable<int, bool> enquired = new HashTable<int, bool>(16);
            EventModel[] events = ToArray(eventsResult.GetValue());
            for (int i = 0; i < events.Length; i++)
            {
                string status = events[i].GetStatus();
                if ((status == EventRules.Confirmed || status == EventRules.Completed)
                    && !booked.Search(events[i].GetVenueId()))
                {
                    booked.Insert(events[i].GetVenueId(), true);
                }
                else if (status == EventRules.Enquiry && !enquired.Search(events[i].GetVenueId()))
                {
                    enquired.Insert(events[i].GetVenueId(), true);
                }
            }

            VenueModel[] venues = venuesResult.GetValue().GetAllValues();
            int activeCount = 0;
            for (int i = 0; i < venues.Length; i++)
            {
                if (venues[i].GetIsActive()) { activeCount++; }
            }

            VenueAvailability[] result = new VenueAvailability[activeCount];
            int next = 0;
            for (int i = 0; i < venues.Length; i++)
            {
                if (venues[i].GetIsActive())
                {
                    result[next] = new VenueAvailability(venues[i], date.Date, guestCount,
                        booked.Search(venues[i].GetVenueId()), enquired.Search(venues[i].GetVenueId()));
                    next++;
                }
            }

            // Insertion sort
            for (int i = 1; i < result.Length; i++)
            {
                VenueAvailability item = result[i];
                int j = i - 1;
                while (j >= 0 && ComesAfter(result[j], item))
                {
                    result[j + 1] = result[j];
                    j--;
                }
                result[j + 1] = item;
            }

            return ServiceResult<VenueAvailability[]>.Success(result);
        }

        // Availability of one venue on one date 
        public async Task<ServiceResult<VenueAvailability>> CheckVenueAvailabilityAsync(UserSession session,
            int venueId, DateTime date, int guestCount)
        {
            ServiceResult<bool> check = ValidateRequest(date, guestCount);
            if (!check.GetIsSuccess()) { return Fail<VenueAvailability>(check.GetErrorCode(), check.GetMessage()); }

            ServiceResult<HashTable<int, VenueModel>> venuesResult =
                await venueService.GetAllVenuesAsync(session).ConfigureAwait(false);
            if (!venuesResult.GetIsSuccess()) { return Fail<VenueAvailability>(venuesResult.GetErrorCode(), venuesResult.GetMessage()); }

            VenueModel venue;
            if (!venuesResult.GetValue().TryGetValue(venueId, out venue))
            {
                return Fail<VenueAvailability>(ServiceErrorCodes.NotFound, "The venue does not exist.");
            }

            ServiceResult<LinkedList<EventModel>> eventsResult =
                await eventService.GetEventsAsync(session, null, date.Date, date.Date).ConfigureAwait(false);
            if (!eventsResult.GetIsSuccess()) { return Fail<VenueAvailability>(eventsResult.GetErrorCode(), eventsResult.GetMessage()); }

            bool isBooked = false;
            bool hasEnquiry = false;
            EventModel[] events = ToArray(eventsResult.GetValue());
            for (int i = 0; i < events.Length; i++)
            {
                if (events[i].GetVenueId() != venueId)
                {
                    continue;
                }

                string status = events[i].GetStatus();
                if (status == EventRules.Confirmed || status == EventRules.Completed)
                {
                    isBooked = true;
                }
                else if (status == EventRules.Enquiry)
                {
                    hasEnquiry = true;
                }
            }

            return ServiceResult<VenueAvailability>.Success(
                new VenueAvailability(venue, date.Date, guestCount, isBooked, hasEnquiry));
        }

        
        // element 0 is the recommendation, the rest are alternatives; empty if none fit
        public async Task<ServiceResult<VenueAvailability[]>> FindSuitableVenuesAsync(UserSession session,
            DateTime date, int guestCount)
        {
            ServiceResult<VenueAvailability[]> all = await GetVenueAvailabilityAsync(session, date, guestCount)
                .ConfigureAwait(false);
            if (!all.GetIsSuccess()) { return all; }

            VenueAvailability[] venues = all.GetValue();
            int suitableCount = 0;
            for (int i = 0; i < venues.Length; i++)
            {
                if (venues[i].GetIsSuitable()) { suitableCount++; }
            }

            VenueAvailability[] suitable = new VenueAvailability[suitableCount];
            int next = 0;
            for (int i = 0; i < venues.Length; i++)
            {
                if (venues[i].GetIsSuitable())
                {
                    suitable[next] = venues[i];
                    next++;
                }
            }

            return ServiceResult<VenueAvailability[]>.Success(suitable);
        }

     

        // Dates must be today or later  and guests cannot be negative
        private ServiceResult<bool> ValidateRequest(DateTime date, int guestCount)
        {
            ServiceResult<bool> check = EventRules.ValidateNewOrRescheduledDate(date, clock.GetMauritiusToday());
            if (!check.GetIsSuccess()) { return check; }

            if (guestCount < 0)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "Guest count cannot be negative.");
            }

            return check;
        }

        // Add one to a staff member's count in a HashTable (insert 1 if absent)
        private static void Increment(HashTable<int, int> counts, int staffId)
        {
            int current;
            if (counts.TryGetValue(staffId, out current))
            {
                counts.Update(staffId, current + 1);
            }
            else
            {
                counts.Insert(staffId, 1);
            }
        }

        private static int CountFor(HashTable<int, int> counts, int staffId)
        {
            int count;
            if (!counts.TryGetValue(staffId, out count))
            {
                count = 0;
            }
            return count;
        }

        private static bool ComesAfter(StaffWorkload first, StaffWorkload second)
        {
            if (first.GetOngoingEvents() != second.GetOngoingEvents())
            {
                return first.GetOngoingEvents() > second.GetOngoingEvents();
            }
            return first.GetStaffId() > second.GetStaffId();
        }

        private static bool ComesAfter(VenueAvailability first, VenueAvailability second)
        {
            int firstCapacity = first.GetVenue().GetCapacity();
            int secondCapacity = second.GetVenue().GetCapacity();
            if (firstCapacity != secondCapacity)
            {
                return firstCapacity > secondCapacity;
            }
            return first.GetVenue().GetVenueId() > second.GetVenue().GetVenueId();
        }

        // Copy a LinkedList into an array with two ForEach passes (count, then fill)
        // A method group is passed to ForEach, so no lambda is needed
        private static T[] ToArray<T>(LinkedList<T> list)
        {
            ItemCopier<T> copier = new ItemCopier<T>();
            list.ForEach(copier.Count);
            copier.Prepare();
            list.ForEach(copier.Copy);
            return copier.GetItems();
        }

        // Visitor used by ToArray 
        private class ItemCopier<T>
        {
            private int count;
            private int next;
            private T[] items;

            public void Count(T item)
            {
                count++;
            }

            public void Prepare()
            {
                items = new T[count];
            }

            public void Copy(T item)
            {
                items[next] = item;
                next++;
            }

            public T[] GetItems()
            {
                return items;
            }
        }

        private static ServiceResult<T> Fail<T>(string errorCode, string message)
        {
            return ServiceResult<T>.Failure(errorCode, message);
        }
    }
}
