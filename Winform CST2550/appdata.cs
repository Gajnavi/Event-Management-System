using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using EventManagementSystem;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // The records the screens show, loaded from the backend services (SQL Server).
    // Nothing here is sample data: ReloadAsync fills the lists from ClientService, VenueService,
    // VendorService, StaffService and EventService, and every save reloads them.
    // The lists are only a display cache for the screens; the backend (with the team's
    // HashTable and LinkedList) stays the source of truth and owns every business rule.
    internal static class AppData
    {
        // Fixed choices used by the drop-down boxes (same values as the database, see FormRules)
        public static readonly string[] EventStatuses = FormRules.Statuses;
        public static readonly string[] EventTypes = FormRules.EventTypes;
        public static readonly string[] ClientTypes = FormRules.ClientTypes;
        public static readonly string[] ServiceTypes = FormRules.ServiceTypes;
        public static readonly string[] Roles = FormRules.Roles;

        public static readonly List<EventItem> Events = new List<EventItem>();
        public static readonly List<ClientItem> Clients = new List<ClientItem>();
        public static readonly List<VenueItem> Venues = new List<VenueItem>();
        public static readonly List<VendorItem> Vendors = new List<VendorItem>();
        public static readonly List<StaffItem> Staff = new List<StaffItem>();

        // Set when the last load failed (shown instead of data)
        public static string LoadError { get; private set; }
        public static bool IsLoaded { get; private set; }

        // Change notification
        // Raised after a reload, so the window can update the bell, badges and the open page.
        public static event Action DataChanged;

        public static void NotifyChanged()
        {
            if (DataChanged != null) { DataChanged(); }
        }

        // Loading from the backend
        // Loads every list from the backend. Returns null when it worked, otherwise the message to show.
        // On failure the lists are emptied: the screens never show old or made-up records.
        public static async Task<string> ReloadAsync()
        {
            // The session this load belongs to; if the user signs out (or someone else signs in)
            // before it finishes, its results are thrown away instead of replacing the lists
            UserSession owner = Session.Current;

            // Everything is loaded into temporary lists first; the shared lists are replaced only
            // after the session check below, so a stale load can never overwrite another user's data
            LoadedLists loaded = new LoadedLists();
            string error;
            try
            {
                error = await LoadAllAsync(owner, loaded);
            }
            catch (Exception ex)
            {
                // e.g. the EMSConnection string is missing from App.config, or SQL Server can't be reached.
                // The user gets a plain message; the details go to Visual Studio's Output window.
                System.Diagnostics.Trace.WriteLine(ex.ToString());
                error = Backend.UnreachableMessage(ex);
            }

            if (owner == null || owner != Session.Current)
            {
                return "You have been signed out.";
            }

            if (error != null)
            {
                Events.Clear(); Clients.Clear(); Venues.Clear(); Vendors.Clear(); Staff.Clear();
                IsLoaded = false;
            }
            else
            {
                // Complete and still the current session: publish all five lists in one go
                Clients.Clear(); Clients.AddRange(loaded.Clients);
                Venues.Clear(); Venues.AddRange(loaded.Venues);
                Vendors.Clear(); Vendors.AddRange(loaded.Vendors);
                Staff.Clear(); Staff.AddRange(loaded.Staff);
                Events.Clear(); Events.AddRange(loaded.Events);
                IsLoaded = true;
            }
            LoadError = error;
            NotifyChanged();
            return error;
        }

        // The five lists of one load, kept apart from the shared lists until the load is complete
        private class LoadedLists
        {
            public readonly List<ClientItem> Clients = new List<ClientItem>();
            public readonly List<VenueItem> Venues = new List<VenueItem>();
            public readonly List<VendorItem> Vendors = new List<VendorItem>();
            public readonly List<StaffItem> Staff = new List<StaffItem>();
            public readonly List<EventItem> Events = new List<EventItem>();
        }

        // Every call uses the session the load started with (never a newer one)
        private static async Task<string> LoadAllAsync(UserSession owner, LoadedLists into)
        {
            ServiceResult<HashTable<int, ClientModel>> clients = await Backend.Clients.GetAllClientsAsync(owner);
            string problem = Backend.Problem(clients);
            if (problem != null) { return problem; }

            ServiceResult<HashTable<int, VenueModel>> venues = await Backend.Venues.GetAllVenuesAsync(owner);
            problem = Backend.Problem(venues);
            if (problem != null) { return problem; }

            ServiceResult<HashTable<int, VendorModel>> vendors = await Backend.Vendors.GetAllVendorsAsync(owner);
            problem = Backend.Problem(vendors);
            if (problem != null) { return problem; }

            ServiceResult<EventManagementSystem.LinkedList<StaffSummary>> staff = await Backend.Staff.GetStaffAsync(owner, false);
            problem = Backend.Problem(staff);
            if (problem != null) { return problem; }

            ServiceResult<EventManagementSystem.LinkedList<EventModel>> events = await Backend.Events.GetEventsAsync(owner, null, null, null);
            problem = Backend.Problem(events);
            if (problem != null) { return problem; }

            // Vendors linked to each event
            Collector collector = new Collector();
            events.GetValue().ForEach(collector.AddEvent);
            List<EventItem> newEvents = new List<EventItem>();
            for (int i = 0; i < collector.Events.Count; i++)
            {
                EventModel model = collector.Events[i];
                ServiceResult<EventManagementSystem.LinkedList<EventVendorModel>> links = await Backend.Events.GetEventVendorsAsync(owner, model.GetEventId());
                problem = Backend.Problem(links);
                if (problem != null) { return problem; }
                Collector linkCollector = new Collector();
                links.GetValue().ForEach(linkCollector.AddVendorLink);
                newEvents.Add(ToItem(model, linkCollector.VendorIds.ToArray()));
            }

            // Everything loaded: fill the temporary lists (ReloadAsync publishes them after its session check)
            ClientModel[] clientArray = clients.GetValue().GetAllValues();
            for (int i = 0; i < clientArray.Length; i++) { into.Clients.Add(ToItem(clientArray[i])); }
            into.Clients.Sort(CompareClients);

            VenueModel[] venueArray = venues.GetValue().GetAllValues();
            for (int i = 0; i < venueArray.Length; i++) { into.Venues.Add(ToItem(venueArray[i])); }
            into.Venues.Sort(CompareVenues);

            VendorModel[] vendorArray = vendors.GetValue().GetAllValues();
            for (int i = 0; i < vendorArray.Length; i++) { into.Vendors.Add(ToItem(vendorArray[i])); }
            into.Vendors.Sort(CompareVendors);

            Collector staffCollector = new Collector();
            staff.GetValue().ForEach(staffCollector.AddStaff);
            for (int i = 0; i < staffCollector.Staff.Count; i++) { into.Staff.Add(ToItem(staffCollector.Staff[i])); }

            into.Events.AddRange(newEvents);
            return null;
        }

        // Gathers items from the team's LinkedList (which offers ForEach rather than an enumerator)
        private class Collector
        {
            public readonly List<EventModel> Events = new List<EventModel>();
            public readonly List<StaffSummary> Staff = new List<StaffSummary>();
            public readonly List<int> VendorIds = new List<int>();

            public void AddEvent(EventModel model) { Events.Add(model); }
            public void AddStaff(StaffSummary summary) { Staff.Add(summary); }
            public void AddVendorLink(EventVendorModel link) { VendorIds.Add(link.GetVendorId()); }
        }

        // Backend model -> display item
        private static ClientItem ToItem(ClientModel m)
        {
            ClientItem c = new ClientItem();
            c.ClientId = m.GetClientId();
            c.FullName = m.GetFullName();
            c.Phone = m.GetPhone();
            c.Email = m.GetEmail();
            c.Address = m.GetAddress();
            c.ClientType = m.GetClientType();
            return c;
        }

        private static VenueItem ToItem(VenueModel m)
        {
            VenueItem v = new VenueItem();
            v.VenueId = m.GetVenueId();
            v.Name = m.GetName();
            v.Location = m.GetLocation();
            v.Capacity = m.GetCapacity();
            v.IsActive = m.GetIsActive();
            return v;
        }

        private static VendorItem ToItem(VendorModel m)
        {
            VendorItem v = new VendorItem();
            v.VendorId = m.GetVendorId();
            v.CompanyName = m.GetCompanyName();
            v.ServiceType = m.GetServiceType();
            v.ServiceDescription = m.GetServiceDescription();
            v.ContactName = m.GetContactName();
            v.Phone = m.GetPhone();
            v.Email = m.GetEmail();
            v.IsActive = m.GetIsActive();
            return v;
        }

        private static StaffItem ToItem(StaffSummary m)
        {
            StaffItem s = new StaffItem();
            s.StaffId = m.GetStaffId();
            s.StaffName = m.GetStaffName();
            s.Role = m.GetRole();
            s.Email = m.GetEmail();
            s.Username = m.GetUsername();
            s.IsActive = m.GetIsActive();
            s.MustChangePassword = m.GetMustChangePassword();
            s.FailedLoginAttempts = m.GetFailedLoginAttempts();
            s.LockoutUntilUtc = m.GetLockoutUntilUtc();   // only filled in for Administrators
            return s;
        }

        private static EventItem ToItem(EventModel m, int[] vendorIds)
        {
            EventItem e = new EventItem();
            e.EventId = m.GetEventId();
            e.ClientId = m.GetClientId();
            e.VenueId = m.GetVenueId();
            e.StaffId = m.GetStaffId();
            e.EventName = m.GetEventName();
            e.EventType = m.GetEventType();
            e.OtherEventType = m.GetOtherEventType();
            e.Description = m.GetEventDescription();
            e.EventDate = m.GetEventDate();
            e.GuestCount = m.GetGuestCount();
            e.Status = m.GetStatus();
            e.CancellationReason = m.GetCancellationReason();
            e.CancelledAtUtc = m.GetCancelledAt();
            e.CancelledByStaffId = m.GetCancelledByStaffId();
            e.VendorIds = vendorIds;
            return e;
        }

        private static int CompareByDate(EventItem a, EventItem b) { return a.EventDate.CompareTo(b.EventDate); }
        private static int CompareClients(ClientItem a, ClientItem b) { return string.Compare(a.FullName, b.FullName, StringComparison.OrdinalIgnoreCase); }
        private static int CompareVenues(VenueItem a, VenueItem b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); }
        private static int CompareVendors(VendorItem a, VendorItem b) { return string.Compare(a.CompanyName, b.CompanyName, StringComparison.OrdinalIgnoreCase); }

        // Lookups
        public static EventItem FindEvent(int id)
        {
            foreach (EventItem e in Events) { if (e.EventId == id) { return e; } }
            return null;
        }

        public static ClientItem FindClient(int id)
        {
            foreach (ClientItem c in Clients) { if (c.ClientId == id) { return c; } }
            return null;
        }

        public static VenueItem FindVenue(int id)
        {
            foreach (VenueItem v in Venues) { if (v.VenueId == id) { return v; } }
            return null;
        }

        public static VendorItem FindVendor(int id)
        {
            foreach (VendorItem v in Vendors) { if (v.VendorId == id) { return v; } }
            return null;
        }

        public static StaffItem FindStaff(int id)
        {
            foreach (StaffItem s in Staff) { if (s.StaffId == id) { return s; } }
            return null;
        }


        // Names for showing in tables ("?" if the record is missing)
        public static string ClientName(int id) { ClientItem c = FindClient(id); return c == null ? "?" : c.FullName; }
        public static string VenueName(int id) { VenueItem v = FindVenue(id); return v == null ? "?" : v.Name; }
        public static string StaffName(int id) { StaffItem s = FindStaff(id); return s == null ? "?" : s.StaffName; }

        // Business rules the screens use
        // Display hint only (the event form's live venue check): another CONFIRMED or COMPLETED event
        // already holds this venue on this date. The backend decides for real when confirming.
        public static EventItem FindVenueClash(int venueId, DateTime date, int ignoreEventId)
        {
            foreach (EventItem e in Events)
            {
                if (e.EventId == ignoreEventId) { continue; }
                if (!FormRules.HoldsVenue(e.Status)) { continue; }
                if (e.VenueId == venueId && e.EventDate.Date == date.Date) { return e; }
            }
            return null;
        }

        public static bool HasVenueClash(int venueId, DateTime date, int ignoreEventId)
        {
            return FindVenueClash(venueId, date, ignoreEventId) != null;
        }

        // Enquiry or Confirmed events: these block deactivating a venue, vendor or staff member
        public static bool IsOngoing(EventItem e)
        {
            return e.Status == "Enquiry" || e.Status == "Confirmed";
        }

        public static int CountOngoingForVenue(int venueId)
        {
            int count = 0;
            foreach (EventItem e in Events) { if (e.VenueId == venueId && IsOngoing(e)) { count++; } }
            return count;
        }

        public static int CountOngoingForVendor(int vendorId)
        {
            int count = 0;
            foreach (EventItem e in Events)
                if (IsOngoing(e))
                    foreach (int id in e.VendorIds)
                    {
                        if (id == vendorId) { count++; }
                    }
            return count;
        }

        public static int CountOngoingForStaff(int staffId)
        {
            int count = 0;
            foreach (EventItem e in Events) { if (e.StaffId == staffId && IsOngoing(e)) { count++; } }
            return count;
        }


        public static int CountEventsForClient(int clientId)
        {
            int count = 0;
            foreach (EventItem e in Events) { if (e.ClientId == clientId) { count++; } }
            return count;
        }

        public static int CountEventsForVenue(int venueId)
        {
            int count = 0;
            foreach (EventItem e in Events) { if (e.VenueId == venueId) { count++; } }
            return count;
        }

        public static int CountUpcomingForVenue(int venueId)
        {
            int count = 0;
            foreach (EventItem e in Events)
            {
                if (e.VenueId == venueId && e.EventDate.Date >= DateTime.Today && e.Status != "Cancelled") { count++; }
            }
            return count;
        }

        public static int CountEventsForVendor(int vendorId)
        {
            int count = 0;
            foreach (EventItem e in Events)
                foreach (int id in e.VendorIds)
                {
                    if (id == vendorId) { count++; }
                }
            return count;
        }

        public static int CountEventsForStaff(int staffId)
        {
            int count = 0;
            foreach (EventItem e in Events) { if (e.StaffId == staffId) { count++; } }
            return count;
        }

        public static int CountByStatus(string status)
        {
            int count = 0;
            foreach (EventItem e in Events) { if (e.Status == status) { count++; } }
            return count;
        }

        // Events sorted by date (earliest first)
        public static List<EventItem> EventsByDate()
        {
            List<EventItem> copy = new List<EventItem>(Events);
            copy.Sort(CompareByDate);
            return copy;
        }

        // Venue availability (until v0.8)
        // TODO: v0.8 - replace with RecommendationService.GetVenueAvailabilityAsync (real records are used meanwhile).
        // Active venues only. A cell that is several things at once shows the first of:
        // Reserved, TooSmall, Enquiry, Available.
        public static List<VenueDayCell> GetVenueAvailability(DateTime date, int guests)
        {
            List<VenueDayCell> cells = new List<VenueDayCell>();
            foreach (VenueItem venue in Venues)
            {
                if (!venue.IsActive) { continue; }
                VenueDayCell cell = new VenueDayCell { VenueId = venue.VenueId, Date = date.Date };
                bool enquiry = false;
                foreach (EventItem e in Events)
                {
                    if (e.VenueId != venue.VenueId || e.EventDate.Date != date.Date) { continue; }
                    if (FormRules.HoldsVenue(e.Status)) { cell.ReservedBy = e; }
                    else if (e.Status == "Enquiry") { enquiry = true; }
                }
                if (cell.ReservedBy != null) { cell.State = VenueDayStates.Reserved; }
                else if (guests > venue.Capacity) { cell.State = VenueDayStates.TooSmall; }
                else if (enquiry) { cell.State = VenueDayStates.Enquiry; }
                else { cell.State = VenueDayStates.Available; }
                cells.Add(cell);
            }
            return cells;
        }

        // Staff workload (until v0.8)
        // TODO: v0.8 - replace with RecommendationService.GetStaffWorkloadsAsync / RecommendStaffAsync.
        // Active staff only; Completed and Cancelled events don't count.
        // Stand-in recommendation: lowest total, then fewer Confirmed, then the first in the list.
        public static List<StaffWorkload> GetStaffWorkloads()
        {
            List<StaffWorkload> list = new List<StaffWorkload>();
            foreach (StaffItem s in Staff)
            {
                if (!s.IsActive) { continue; }
                StaffWorkload w = new StaffWorkload { StaffId = s.StaffId };
                foreach (EventItem e in Events)
                {
                    if (e.StaffId != s.StaffId) { continue; }
                    if (e.Status == "Enquiry") { w.Enquiries++; }
                    else if (e.Status == "Confirmed") { w.Confirmed++; }
                }
                list.Add(w);
            }
            StaffWorkload best = null;
            foreach (StaffWorkload w in list)
            {
                if (best == null || w.Total < best.Total || (w.Total == best.Total && w.Confirmed < best.Confirmed)) { best = w; }
            }
            if (best != null) { best.IsRecommended = true; }
            return list;
        }

        // Random temporary password that meets the password rules, e.g. "Tmp#4k9qz2"
        // The backend checks it against the password rules and stores only a PBKDF2 hash
        public static string MakeTempPassword()
        {
            const string lower = "abcdefghjkmnpqrstuvwxyz";
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string digits = "23456789";
            const string symbols = "#@!$%";
            StringBuilder result = new StringBuilder();
            // Cryptographic random numbers: System.Random is seeded from the clock and can be guessed
            using (RNGCryptoServiceProvider random = new RNGCryptoServiceProvider())
            {
                result.Append(PickRandom(random, upper));
                for (int i = 0; i < 5; i++) { result.Append(PickRandom(random, lower)); }
                result.Append(PickRandom(random, symbols));
                for (int i = 0; i < 3; i++) { result.Append(PickRandom(random, digits)); }
            }
            return result.ToString();
        }

        // One character chosen evenly (bytes above the last full multiple are thrown away, so no bias)
        private static char PickRandom(RNGCryptoServiceProvider random, string characters)
        {
            byte[] buffer = new byte[1];
            int limit = 256 - (256 % characters.Length);
            while (true)
            {
                random.GetBytes(buffer);
                if (buffer[0] < limit)
                {
                    return characters[buffer[0] % characters.Length];
                }
            }
        }

    }
}
