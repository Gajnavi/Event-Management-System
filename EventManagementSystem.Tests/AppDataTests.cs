using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using Winform_CST2550;

    // AppData tests for v0.7. No database needed.

    [TestClass]
    [DoNotParallelize]
    public class AppDataTests
    {
        private static readonly DateTime Day = new DateTime(2027, 5, 1);

        [TestInitialize]
        public void Setup()
        {
            AppData.Events.Clear();
            AppData.Clients.Clear();
            AppData.Venues.Clear();
            AppData.Vendors.Clear();
            AppData.Staff.Clear();

            AppData.Venues.Add(new VenueItem { VenueId = 1, Name = "Lagoon Pavilion", Capacity = 200, IsActive = true });
            AppData.Venues.Add(new VenueItem { VenueId = 2, Name = "Garden Room", Capacity = 50, IsActive = true });
            AppData.Venues.Add(new VenueItem { VenueId = 3, Name = "Old Hall", Capacity = 300, IsActive = false });

            AppData.Staff.Add(new StaffItem { StaffId = 1, StaffName = "Priya", IsActive = true });
            AppData.Staff.Add(new StaffItem { StaffId = 2, StaffName = "Kevin", IsActive = true });
            AppData.Staff.Add(new StaffItem { StaffId = 3, StaffName = "Gone", IsActive = false });
        }

        private static EventItem AddEvent(int id, int venueId, int staffId, string status, DateTime date, params int[] vendorIds)
        {
            EventItem e = new EventItem
            {
                EventId = id,
                VenueId = venueId,
                StaffId = staffId,
                Status = status,
                EventDate = date,
                VendorIds = vendorIds,
                EventName = "Event " + id
            };
            AppData.Events.Add(e);
            return e;
        }

        private static VenueDayCell CellFor(List<VenueDayCell> cells, int venueId)
        {
            foreach (VenueDayCell cell in cells) { if (cell.VenueId == venueId) { return cell; } }
            return null;
        }

        // AD01: a Confirmed event holds its venue on that day -> clash found; a different venue -> no clash
        [TestMethod]
        public void AD01_FindVenueClash_ConfirmedEvent_Clash()
        {
            AddEvent(1, 1, 1, "Confirmed", Day);

            Assert.IsTrue(AppData.HasVenueClash(1, Day, 0));
            Assert.IsFalse(AppData.HasVenueClash(2, Day, 0));
        }

        // AD02: an Enquiry does not hold the venue -> no clash
        [TestMethod]
        public void AD02_FindVenueClash_EnquiryOnly_NoClash()
        {
            AddEvent(1, 1, 1, "Enquiry", Day);

            Assert.IsFalse(AppData.HasVenueClash(1, Day, 0));
        }

        // AD03: editing the event that holds the venue -> it does not clash with itself
        [TestMethod]
        public void AD03_FindVenueClash_IgnoresEventBeingEdited()
        {
            AddEvent(7, 1, 1, "Confirmed", Day);

            Assert.IsFalse(AppData.HasVenueClash(1, Day, 7));
        }

        // AD04: availability -> booked venue Reserved, too-small venue TooSmall, inactive venue not shown
        [TestMethod]
        public void AD04_GetVenueAvailability_ReservedTooSmallInactive()
        {
            AddEvent(1, 1, 1, "Confirmed", Day);

            List<VenueDayCell> cells = AppData.GetVenueAvailability(Day, 80);

            Assert.AreEqual(2, cells.Count);
            Assert.AreEqual(VenueDayStates.Reserved, CellFor(cells, 1).State);
            Assert.AreEqual(VenueDayStates.TooSmall, CellFor(cells, 2).State);
            Assert.IsNull(CellFor(cells, 3));
        }

        // AD05: availability -> venue with only an enquiry shows Enquiry; a free venue shows Available
        [TestMethod]
        public void AD05_GetVenueAvailability_EnquiryAndAvailable()
        {
            AddEvent(1, 2, 1, "Enquiry", Day);

            List<VenueDayCell> cells = AppData.GetVenueAvailability(Day, 30);

            Assert.AreEqual(VenueDayStates.Available, CellFor(cells, 1).State);
            Assert.AreEqual(VenueDayStates.Enquiry, CellFor(cells, 2).State);
        }

        // AD06 (changed in v0.8): staff workloads now come from the backend (see RecommendationServiceTests).
        // The screen only picks out the person marked as recommended.
        [TestMethod]
        public void AD06_FindRecommended_PicksFlaggedPerson()
        {
            List<StaffLoadItem> loads = new List<StaffLoadItem>
            {
                new StaffLoadItem { StaffId = 1, IsRecommended = false },
                new StaffLoadItem { StaffId = 2, IsRecommended = true }
            };

            Assert.AreEqual(2, Recommendations.FindRecommended(loads).StaffId);
            Assert.IsNull(Recommendations.FindRecommended(new List<StaffLoadItem>()));
        }

        // AD07 (changed in v0.8): find a staff member's workload by ID; a missing ID gives null
        [TestMethod]
        public void AD07_FindLoad_ById()
        {
            List<StaffLoadItem> loads = new List<StaffLoadItem>
            {
                new StaffLoadItem { StaffId = 1, Enquiries = 2 },
                new StaffLoadItem { StaffId = 2, Enquiries = 1 }
            };

            Assert.AreEqual(1, Recommendations.Find(loads, 2).Enquiries);
            Assert.IsNull(Recommendations.Find(loads, 99));
        }

        // AD08: a vendor's ongoing count includes Enquiry and Confirmed events only
        [TestMethod]
        public void AD08_CountOngoingForVendor_OnlyOngoing()
        {
            AddEvent(1, 1, 1, "Enquiry", Day, 5);
            AddEvent(2, 1, 1, "Confirmed", Day.AddDays(1), 5, 6);
            AddEvent(3, 1, 1, "Cancelled", Day.AddDays(2), 5);

            Assert.AreEqual(2, AppData.CountOngoingForVendor(5));
            Assert.AreEqual(3, AppData.CountEventsForVendor(5));
        }

        // AD09: count by status
        [TestMethod]
        public void AD09_CountByStatus()
        {
            AddEvent(1, 1, 1, "Enquiry", Day);
            AddEvent(2, 1, 1, "Enquiry", Day.AddDays(1));
            AddEvent(3, 1, 1, "Cancelled", Day.AddDays(2));

            Assert.AreEqual(2, AppData.CountByStatus("Enquiry"));
            Assert.AreEqual(0, AppData.CountByStatus("Completed"));
        }

        // AD10: EventsByDate -> a sorted copy, earliest first; the original list keeps its order
        [TestMethod]
        public void AD10_EventsByDate_SortedCopy()
        {
            AddEvent(1, 1, 1, "Enquiry", Day.AddDays(5));
            AddEvent(2, 1, 1, "Enquiry", Day);

            List<EventItem> sorted = AppData.EventsByDate();

            Assert.AreEqual(2, sorted[0].EventId);
            Assert.AreEqual(1, AppData.Events[0].EventId);
        }

        // AD11: temporary passwords meet the password policy (both copies) and are random
        [TestMethod]
        public void AD11_MakeTempPassword_MeetsPolicyAndIsRandom()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < 50; i++)
            {
                string password = AppData.MakeTempPassword();
                Assert.IsNull(FormRules.PasswordPolicy(password), password);
                Assert.IsTrue(EventManagementSystem.Rules.StaffRules.ValidatePasswordPolicy(password).GetIsSuccess(), password);
                seen.Add(password);
            }

            Assert.IsTrue(seen.Count > 45);
        }

        // AD12: a missing client -> FindClient returns null and ClientName shows "?"
        [TestMethod]
        public void AD12_FindClient_Missing_NullAndQuestionMark()
        {
            Assert.IsNull(AppData.FindClient(999));
            Assert.AreEqual("?", AppData.ClientName(999));
        }
    }
}