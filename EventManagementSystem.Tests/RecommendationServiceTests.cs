using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Agent;
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Security;
    using EventManagementSystem.Services;
    using static EventManagementSystem.Tests.V08TestHelpers;

    // Staff allocation and venue recommendation tests (16). All use the database.

    [TestClass]
    public class RecommendationServiceTests
    {
        private UserSession session;
        private RecommendationService service;
        private EventService events;

        [TestInitialize]
        public async Task Setup()
        {
            AuthorisationService authorisation;
            AuthenticationService auth = V06TestHelpers.NewAuthService(out authorisation);
            string username = await V06TestHelpers.CreateStaffAsync("Coordinator", "Passw0rd!", false);
            session = (await auth.LoginAsync(username, "Passw0rd!")).GetValue();

            Clock clock = new Clock();
            AsyncBookingRepository booking = new AsyncBookingRepository();
            events = new EventService(new AsyncEventRepository(), new AsyncEventVendorRepository(),
                new AsyncVenueRepository(), booking, authorisation, clock);
            StaffService staff = new StaffService(new AsyncStaffRepository(), new AsyncStaffSecurityRepository(),
                authorisation, V06TestHelpers.FastHasher);
            VenueService venues = new VenueService(new AsyncVenueRepository(), booking, authorisation);
            service = new RecommendationService(staff, events, venues, clock);
        }

        private static VenueAvailability Find(VenueAvailability[] list, int venueId)
        {
            foreach (VenueAvailability v in list) { if (v.GetVenue().GetVenueId() == venueId) { return v; } }
            return null;
        }

        private static StaffWorkload Find(StaffWorkload[] list, int staffId)
        {
            foreach (StaffWorkload w in list) { if (w.GetStaffId() == staffId) { return w; } }
            return null;
        }

        // REC01: not logged in -> NotAuthenticated
        [TestMethod, TestCategory("Database")]
        public async Task REC01_NotLoggedIn_Refused()
        {
            ServiceResult<StaffWorkload[]> result = await service.GetStaffWorkloadsAsync(null);

            Assert.AreEqual(ServiceErrorCodes.NotAuthenticated, result.GetErrorCode());
        }

        // REC02: a date in the past -> ValidationFailed
        [TestMethod, TestCategory("Database")]
        public async Task REC02_PastDate_Refused()
        {
            ServiceResult<VenueAvailability[]> result =
                await service.FindSuitableVenuesAsync(session, DateTime.Today.AddDays(-1), 10);

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // REC03: negative guests -> ValidationFailed
        [TestMethod, TestCategory("Database")]
        public async Task REC03_NegativeGuests_Refused()
        {
            ServiceResult<VenueAvailability[]> result =
                await service.FindSuitableVenuesAsync(session, FutureDay(), -1);

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // REC04: today is allowed (boundary)
        [TestMethod, TestCategory("Database")]
        public async Task REC04_Today_Allowed()
        {
            ServiceResult<VenueAvailability[]> result =
                await service.GetVenueAvailabilityAsync(session, new Clock().GetMauritiusToday(), 10);

            Assert.IsTrue(result.GetIsSuccess(), result.GetMessage());
        }

        // REC05: a Confirmed event books its venue for that day
        [TestMethod, TestCategory("Database")]
        public async Task REC05_ConfirmedEvent_BooksVenue()
        {
            DateTime day = FutureDay();
            int venue = NewVenue(100);
            NewEvent(1, venue, day, "Confirmed");

            VenueAvailability v = (await service.CheckVenueAvailabilityAsync(session, venue, day, 10)).GetValue();

            Assert.IsTrue(v.GetIsBooked());
            Assert.IsFalse(v.GetIsSuitable());
        }

        // REC06: an Enquiry does NOT book the venue, but is noted
        [TestMethod, TestCategory("Database")]
        public async Task REC06_Enquiry_DoesNotBook()
        {
            DateTime day = FutureDay();
            int venue = NewVenue(100);
            NewEvent(1, venue, day, "Enquiry");

            VenueAvailability v = (await service.CheckVenueAvailabilityAsync(session, venue, day, 10)).GetValue();

            Assert.IsFalse(v.GetIsBooked());
            Assert.IsTrue(v.GetHasEnquiry());
            Assert.IsTrue(v.GetIsSuitable());
        }

        // REC07: the booking only blocks that one day; the next day the venue is free
        [TestMethod, TestCategory("Database")]
        public async Task REC07_Booking_OnlyBlocksThatDay()
        {
            DateTime day = FutureDay();
            int venue = NewVenue(100);
            NewEvent(1, venue, day, "Confirmed");

            VenueAvailability v = (await service.CheckVenueAvailabilityAsync(session, venue, day.AddDays(1), 10)).GetValue();

            Assert.IsFalse(v.GetIsBooked());
        }

        // REC08: a venue ID that doesn't exist -> NotFound
        [TestMethod, TestCategory("Database")]
        public async Task REC08_UnknownVenue_NotFound()
        {
            ServiceResult<VenueAvailability> result =
                await service.CheckVenueAvailabilityAsync(session, 999999, FutureDay(), 10);

            Assert.AreEqual(ServiceErrorCodes.NotFound, result.GetErrorCode());
        }

        // REC09: suitable venues -> free one included, booked one and too-small one left out, and the list goes smallest first (so the first one is the best fit)
        [TestMethod, TestCategory("Database")]
        public async Task REC09_FindSuitable_FiltersAndSorts()
        {
            DateTime day = FutureDay();
            int free = NewVenue(80);
            int booked = NewVenue(90);
            int small = NewVenue(20);
            NewEvent(1, booked, day, "Confirmed");

            VenueAvailability[] list = (await service.FindSuitableVenuesAsync(session, day, 50)).GetValue();

            Assert.IsNotNull(Find(list, free));
            Assert.IsNull(Find(list, booked));
            Assert.IsNull(Find(list, small));
            for (int i = 1; i < list.Length; i++)
            {
                Assert.IsTrue(list[i - 1].GetVenue().GetCapacity() <= list[i].GetVenue().GetCapacity(), "Not smallest first.");
                Assert.IsTrue(list[i].GetIsSuitable());
            }
        }

        // REC10: workload counts Enquiry and Confirmed events separately; Completed ones don't count
        [TestMethod, TestCategory("Database")]
        public async Task REC10_Workload_CountsOngoingOnly()
        {
            int staff = NewStaff();
            int venue = NewVenue(100);
            DateTime day = FutureDay();
            NewEvent(staff, venue, day, "Enquiry");
            NewEvent(staff, venue, day, "Enquiry");
            NewEvent(staff, venue, day.AddDays(1), "Confirmed");
            NewEvent(staff, venue, day.AddDays(2), "Completed");

            StaffWorkload w = Find((await service.GetStaffWorkloadsAsync(session)).GetValue(), staff);

            Assert.AreEqual(2, w.GetEnquiryEvents());
            Assert.AreEqual(1, w.GetConfirmedEvents());
            Assert.AreEqual(3, w.GetOngoingEvents());
        }

        // REC11: the list is ordered least busy first; on a tie, lowest staff ID first
        [TestMethod, TestCategory("Database")]
        public async Task REC11_Workloads_SortedLeastBusyFirst()
        {
            StaffWorkload[] list = (await service.GetStaffWorkloadsAsync(session)).GetValue();

            for (int i = 1; i < list.Length; i++)
            {
                bool ok = list[i - 1].GetOngoingEvents() < list[i].GetOngoingEvents()
                    || (list[i - 1].GetOngoingEvents() == list[i].GetOngoingEvents()
                        && list[i - 1].GetStaffId() < list[i].GetStaffId());
                Assert.IsTrue(ok, "Staff " + list[i].GetStaffId() + " is in the wrong place.");
            }
        }

        // REC12: inactive staff are left out of the list
        [TestMethod, TestCategory("Database")]
        public async Task REC12_InactiveStaff_LeftOut()
        {
            int staff = NewStaff();
            Repositories.StaffRepository repo = new Repositories.StaffRepository();
            StaffModel model = repo.GetStaffById(staff);
            model.SetIsActive(false);
            repo.UpdateStaff(model);

            StaffWorkload[] list = (await service.GetStaffWorkloadsAsync(session)).GetValue();

            Assert.IsNull(Find(list, staff));
        }

        // REC13: RecommendStaff and ChooseStaff(0) give the same person: the first in the list
        [TestMethod, TestCategory("Database")]
        public async Task REC13_Recommend_IsFirstInList()
        {
            StaffWorkload[] list = (await service.GetStaffWorkloadsAsync(session)).GetValue();
            StaffWorkload recommended = (await service.RecommendStaffAsync(session)).GetValue();
            StaffWorkload chosen = (await service.ChooseStaffAsync(session, 0)).GetValue();

            Assert.AreEqual(list[0].GetStaffId(), recommended.GetStaffId());
            Assert.AreEqual(list[0].GetStaffId(), chosen.GetStaffId());
        }

        // REC14: manual override -> the chosen person is used; a missing person -> InactiveReference
        [TestMethod, TestCategory("Database")]
        public async Task REC14_Override_ChosenOrRefused()
        {
            int staff = NewStaff();

            ServiceResult<StaffWorkload> chosen = await service.ChooseStaffAsync(session, staff);
            ServiceResult<StaffWorkload> missing = await service.ChooseStaffAsync(session, 999999);

            Assert.AreEqual(staff, chosen.GetValue().GetStaffId());
            Assert.AreEqual(ServiceErrorCodes.InactiveReference, missing.GetErrorCode());
        }

        // REC15: whole AI path with no AI -> prepare an enquiry with the tools, press Confirm,and it is saved in the database as an Enquiry
        [TestMethod, TestCategory("Database")]
        public async Task REC15_ConfirmPreparedEnquiry_Saved()
        {
            AgentTools tools = new AgentTools(events, service, session);
            int staff = NewStaff();
            int venue = NewVenue(100);
            DateTime day = FutureDay();
            await tools.ExecuteAsync(AgentTools.CreateEventEnquiry, new Dictionary<string, object>
            {
                { "client_id", 1 }, { "venue_id", venue }, { "staff_id", staff }, { "event_name", "AI party" },
                { "event_type", "Birthday" }, { "date", day.ToString("yyyy-MM-dd") }, { "guest_count", 30 }
            });

            ServiceResult<int> created = await tools.ConfirmPendingEnquiryAsync();

            Assert.IsTrue(created.GetIsSuccess(), created.GetMessage());
            EventModel saved = new Repositories.EventRepository().GetEventById(created.GetValue());
            Assert.AreEqual("Enquiry", saved.GetStatus());
            Assert.IsNull(tools.GetPendingEnquiry());
        }

        // REC16: the staff list given to the AI has no emails, usernames or password details
        [TestMethod, TestCategory("Database")]
        public async Task REC16_StaffForAi_NoPrivateDetails()
        {
            AgentTools tools = new AgentTools(events, service, session);

            Dictionary<string, object> output = await tools.ExecuteAsync(AgentTools.RecommendStaff, null);

            foreach (object item in (object[])output["staff_by_workload"])
            {
                Dictionary<string, object> person = (Dictionary<string, object>)item;
                Assert.IsFalse(person.ContainsKey("email"));
                Assert.IsFalse(person.ContainsKey("username"));
                Assert.IsFalse(person.ContainsKey("password_hash"));
            }
            Assert.IsTrue(((object[])output["staff_by_workload"]).Length > 0);
        }
    }
}

