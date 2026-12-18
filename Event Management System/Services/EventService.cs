using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.Services
{
    // Event lifecycle (D01-D03, D13, D26, D28-D30, A1, A10)
    // Enquiry -> Confirmed -> Completed, or Enquiry/Confirmed -> Cancelled; events are never deleted
    // Each operation: check the session, check the P2 rules for a clear message,
    // then a guarded statement or local transaction makes the change safely
    internal class EventService
    {
        private readonly AsyncEventRepository eventRepository;
        private readonly AsyncEventVendorRepository eventVendorRepository;
        private readonly AsyncVenueRepository venueRepository;
        private readonly AsyncBookingRepository bookingRepository;
        private readonly AuthorisationService authorisation;
        private readonly Clock clock;

        public EventService(AsyncEventRepository eventRepository, AsyncEventVendorRepository eventVendorRepository,
            AsyncVenueRepository venueRepository, AsyncBookingRepository bookingRepository,
            AuthorisationService authorisation, Clock clock)
        {
            this.eventRepository = eventRepository;
            this.eventVendorRepository = eventVendorRepository;
            this.venueRepository = venueRepository;
            this.bookingRepository = bookingRepository;
            this.authorisation = authorisation;
            this.clock = clock;
        }

        // Events filtered by status (null = all) and date range (inclusive; null = no limit)
        // Linear scan of the events loaded into the hash table: O(n)
        public async Task<ServiceResult<LinkedList<EventModel>>> GetEventsAsync(UserSession session,
            string status, DateTime? fromDate, DateTime? toDate)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return Fail<LinkedList<EventModel>>(allowed); }

            try
            {
                HashTable<int, EventModel> all = await eventRepository.GetAllEventsAsync().ConfigureAwait(false);
                EventModel[] events = all.GetAllValues();
                LinkedList<EventModel> matches = new LinkedList<EventModel>();

                for (int i = 0; i < events.Length; i++)
                {
                    DateTime date = events[i].GetEventDate().Date;
                    bool statusMatches = status == null || events[i].GetStatus() == status;
                    bool afterStart = !fromDate.HasValue || date >= fromDate.Value.Date;
                    bool beforeEnd = !toDate.HasValue || date <= toDate.Value.Date;

                    if (statusMatches && afterStart && beforeEnd)
                    {
                        matches.Insert(events[i]);
                    }
                }

                return ServiceResult<LinkedList<EventModel>>.Success(matches);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<LinkedList<EventModel>>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<LinkedList<EventModel>>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<EventModel>> GetEventAsync(UserSession session, int eventId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return Fail<EventModel>(allowed); }

            try
            {
                EventModel found = await eventRepository.GetEventByIdAsync(eventId).ConfigureAwait(false);
                if (found == null)
                {
                    return ServiceResult<EventModel>.Failure(ServiceErrorCodes.NotFound, "The event does not exist.");
                }

                return ServiceResult<EventModel>.Success(found);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<EventModel>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<EventModel>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // A1: every new event starts as an Enquiry; vendors are optional (one local transaction)
        public async Task<ServiceResult<int>> CreateEnquiryAsync(UserSession session, int clientId, int venueId,
            int staffId, string eventName, string eventType, string otherEventType, string description,
            DateTime eventDate, int guestCount, int[] vendorIds)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return Fail<int>(allowed); }

            eventName = CommonRules.NormaliseName(eventName);
            otherEventType = CommonRules.NormaliseOtherDescription(eventType, otherEventType);
            description = CommonRules.NormaliseOptionalText(description);

            ServiceResult<bool> check = EventRules.ValidateEventDetails(eventName, eventType, otherEventType,
                description, guestCount);
            if (!check.GetIsSuccess()) { return Fail<int>(check); }

            DateTime today = clock.GetMauritiusToday();
            check = EventRules.ValidateNewOrRescheduledDate(eventDate, today);
            if (!check.GetIsSuccess()) { return Fail<int>(check); }

            try
            {
                EventModel newEvent = new EventModel(clientId, staffId, venueId, eventName, eventType,
                    otherEventType, description, eventDate.Date, guestCount);
                return await bookingRepository.CreateEnquiryAsync(newEvent, vendorIds, today).ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<int>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<int>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Edit name, type, description and guests of an Enquiry or Confirmed event
        public async Task<ServiceResult<bool>> UpdateEventDetailsAsync(UserSession session, int eventId,
            string eventName, string eventType, string otherEventType, string description, int guestCount)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                EventModel current = await eventRepository.GetEventByIdAsync(eventId).ConfigureAwait(false);
                if (current == null) { return NotFound(); }

                string checkedStatus = current.GetStatus();
                EventModel edited = new EventModel(eventId, current.GetClientId(), current.GetStaffId(),
                    current.GetVenueId(), CommonRules.NormaliseName(eventName), eventType,
                    CommonRules.NormaliseOtherDescription(eventType, otherEventType),
                    CommonRules.NormaliseOptionalText(description), current.GetEventDate(), guestCount,
                    checkedStatus, null, null, null);

                VenueModel venue = await venueRepository.GetVenueByIdAsync(current.GetVenueId()).ConfigureAwait(false);
                ServiceResult<bool> check = EventRules.ValidateEdit(edited, venue);
                if (!check.GetIsSuccess()) { return check; }

                int updated = await bookingRepository.UpdateEventDetailsAsync(edited, checkedStatus).ConfigureAwait(false);
                return Changed(updated);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // New date and/or venue (one local transaction)
        public async Task<ServiceResult<bool>> RescheduleAsync(UserSession session, int eventId, int venueId,
            DateTime newDate)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                return await bookingRepository.ConfirmOrRescheduleAsync(eventId, false, venueId, newDate,
                    clock.GetMauritiusToday()).ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Enquiry -> Confirmed (one local transaction)
        public async Task<ServiceResult<bool>> ConfirmEventAsync(UserSession session, int eventId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                return await bookingRepository.ConfirmOrRescheduleAsync(eventId, true, 0, DateTime.MinValue,
                    clock.GetMauritiusToday()).ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Confirmed -> Completed, on or after the event date
        public async Task<ServiceResult<bool>> CompleteEventAsync(UserSession session, int eventId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                EventModel current = await eventRepository.GetEventByIdAsync(eventId).ConfigureAwait(false);
                if (current == null) { return NotFound(); }

                DateTime today = clock.GetMauritiusToday();
                VenueModel venue = await venueRepository.GetVenueByIdAsync(current.GetVenueId()).ConfigureAwait(false);
                ServiceResult<bool> check = EventRules.ValidateComplete(current, venue, today);
                if (!check.GetIsSuccess()) { return check; }

                return Changed(await bookingRepository.CompleteEventAsync(eventId, today).ConfigureAwait(false));
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Enquiry or Confirmed -> Cancelled; records who cancelled and when (UTC)
        public async Task<ServiceResult<bool>> CancelEventAsync(UserSession session, int eventId, string reason)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            reason = CommonRules.NormaliseOptionalText(reason);

            try
            {
                EventModel current = await eventRepository.GetEventByIdAsync(eventId).ConfigureAwait(false);
                if (current == null) { return NotFound(); }

                ServiceResult<bool> check = EventRules.ValidateCancel(current, reason);
                if (!check.GetIsSuccess()) { return check; }

                int updated = await bookingRepository.CancelEventAsync(eventId, reason, clock.GetUtcNow(),
                    session.GetStaffId()).ConfigureAwait(false);
                return Changed(updated);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<bool>> ReassignStaffAsync(UserSession session, int eventId, int staffId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                int updated = await bookingRepository.ReassignStaffAsync(eventId, staffId).ConfigureAwait(false);
                if (updated == 0)
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed,
                        "Only Enquiry or Confirmed events can be reassigned, and only to an active staff member.");
                }

                return ServiceResult<bool>.Success(true);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<bool>> AssignVendorAsync(UserSession session, int eventId, int vendorId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                int inserted = await bookingRepository.AssignVendorAsync(eventId, vendorId).ConfigureAwait(false);
                if (inserted == 0)
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed,
                        "Vendors can only be added to Enquiry or Confirmed events, and the vendor must be active.");
                }

                return ServiceResult<bool>.Success(true);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<bool>> RemoveVendorAsync(UserSession session, int eventId, int vendorId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                int deleted = await bookingRepository.RemoveVendorAsync(eventId, vendorId).ConfigureAwait(false);
                if (deleted == 0)
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed,
                        "The vendor is not linked to this event, or the event is Completed or Cancelled.");
                }

                return ServiceResult<bool>.Success(true);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, true);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<LinkedList<EventVendorModel>>> GetEventVendorsAsync(UserSession session,
            int eventId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return Fail<LinkedList<EventVendorModel>>(allowed); }

            try
            {
                LinkedList<EventVendorModel> links = await eventVendorRepository.GetEventVendorsByEventIdAsync(eventId)
                    .ConfigureAwait(false);
                return ServiceResult<LinkedList<EventVendorModel>>.Success(links);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<LinkedList<EventVendorModel>>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<LinkedList<EventVendorModel>>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        private Task<ServiceResult<bool>> Allowed(UserSession session)
        {
            return authorisation.ValidateAsync(session, AuthorisationService.ManageEvents);
        }

        // 0 rows: the event changed after it was checked (for example, cancelled by another user)
        private static ServiceResult<bool> Changed(int rowsAffected)
        {
            if (rowsAffected == 0)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ConcurrencyConflict,
                    "The event was changed by another user. Reload it and try again.");
            }

            return ServiceResult<bool>.Success(true);
        }

        private static ServiceResult<bool> NotFound()
        {
            return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, "The event does not exist.");
        }

        private static ServiceResult<T> Fail<T>(ServiceResult<bool> result)
        {
            return ServiceResult<T>.Failure(result.GetErrorCode(), result.GetMessage());
        }
    }
}
