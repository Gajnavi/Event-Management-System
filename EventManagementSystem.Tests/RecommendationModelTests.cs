using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Agent;
    using EventManagementSystem.Services;
    [TestClass]
    public class RecommendationModelTests
    {
        private static StaffSummary Staff(int id)
        {
            return new StaffSummary(id, "Kevin", "Coordinator", "kevin@ems.mu", "kevinl", true, false, 0, null);
        }

        // RM01: 2 enquiries + 3 confirmed -> 5 ongoing, and each count is kept
        [TestMethod]
        public void RM01_StaffWorkload_AddsEnquiriesAndConfirmed()
        {
            StaffWorkload w = new StaffWorkload(Staff(4), 2, 3);

            Assert.AreEqual(2, w.GetEnquiryEvents());
            Assert.AreEqual(3, w.GetConfirmedEvents());
            Assert.AreEqual(5, w.GetOngoingEvents());
        }

        // RM02: the older "total only" constructor still works (separate counts are 0)
        [TestMethod]
        public void RM02_StaffWorkload_TotalOnlyConstructor()
        {
            StaffWorkload w = new StaffWorkload(Staff(4), 7);

            Assert.AreEqual(7, w.GetOngoingEvents());
            Assert.AreEqual(0, w.GetEnquiryEvents());
            Assert.AreEqual(4, w.GetStaffId());
            Assert.AreEqual("Kevin", w.GetStaffName());
        }

        // RM03: guests exactly equal to capacity -> fits (boundary)
        [TestMethod]
        public void RM03_Venue_GuestsEqualCapacity_Fits()
        {
            VenueAvailability v = new VenueAvailability(V08TestHelpers.Venue(1, "Hall", 100), DateTime.Today, 100, false);

            Assert.IsTrue(v.GetHasCapacity());
            Assert.IsTrue(v.GetIsSuitable());
        }

        // RM04: one guest more than capacity -> does not fit (boundary)
        [TestMethod]
        public void RM04_Venue_OneGuestOver_DoesNotFit()
        {
            VenueAvailability v = new VenueAvailability(V08TestHelpers.Venue(1, "Hall", 100), DateTime.Today, 101, false);

            Assert.IsFalse(v.GetHasCapacity());
            Assert.IsTrue(v.GetIsAvailable());
            Assert.IsFalse(v.GetIsSuitable());
        }

        // RM05: a booked venue is not available, even if it is big enough
        [TestMethod]
        public void RM05_Venue_Booked_NotSuitable()
        {
            VenueAvailability v = new VenueAvailability(V08TestHelpers.Venue(1, "Hall", 100), DateTime.Today, 10, true);

            Assert.IsFalse(v.GetIsAvailable());
            Assert.IsFalse(v.GetIsSuitable());
        }

        // RM06: an inactive venue is never available
        [TestMethod]
        public void RM06_Venue_Inactive_NotAvailable()
        {
            VenueAvailability v = new VenueAvailability(V08TestHelpers.Venue(1, "Hall", 100, false), DateTime.Today, 10, false);

            Assert.IsFalse(v.GetIsAvailable());
        }

        // RM07: another enquiry on the day does NOT block the venue
        [TestMethod]
        public void RM07_Venue_EnquiryOnly_StillSuitable()
        {
            VenueAvailability v = new VenueAvailability(V08TestHelpers.Venue(1, "Hall", 100), DateTime.Today, 10, false, true);

            Assert.IsTrue(v.GetHasEnquiry());
            Assert.IsTrue(v.GetIsSuitable());
        }

        // RM08: the older constructor means "no enquiry"
        [TestMethod]
        public void RM08_Venue_OldConstructor_NoEnquiry()
        {
            VenueAvailability v = new VenueAvailability(V08TestHelpers.Venue(1, "Hall", 100), DateTime.Today, 10, false);

            Assert.IsFalse(v.GetHasEnquiry());
        }

        // RM09: FromSuitable -> the first venue is the best fit, the rest are not, no AI rank yet
        [TestMethod]
        public void RM09_FromSuitable_FirstIsBestFit()
        {
            VenueRecommendation[] list = VenueRecommendation.FromSuitable(new VenueAvailability[]
            {
                V08TestHelpers.Free(1, "Small Hall", 120),
                V08TestHelpers.Free(2, "Big Hall", 300)
            });

            Assert.AreEqual(2, list.Length);
            Assert.IsTrue(list[0].GetIsBestFit());
            Assert.IsFalse(list[1].GetIsBestFit());
            Assert.AreEqual(0, list[0].GetAiRank());
            Assert.AreEqual(2, list[1].GetVenueId());
        }

        // RM10: FromSuitable with no venues -> empty list, no crash
        [TestMethod]
        public void RM10_FromSuitable_Empty()
        {
            Assert.AreEqual(0, VenueRecommendation.FromSuitable(new VenueAvailability[0]).Length);
        }

        // RM11: a missing (null) reason becomes empty text
        [TestMethod]
        public void RM11_Recommendation_NullReason_BecomesEmpty()
        {
            VenueRecommendation r = new VenueRecommendation(V08TestHelpers.Free(1, "Hall", 120), true, 1, null);

            Assert.AreEqual("", r.GetReason());
        }

        // RM12: a pending enquiry keeps only the date part (time is dropped)
        [TestMethod]
        public void RM12_PendingEnquiry_DropsTime()
        {
            PendingEnquiry p = new PendingEnquiry(1, 2, 3, "Party", "Birthday", null, null,
                new DateTime(2030, 3, 4, 18, 45, 0), 40);

            Assert.AreEqual(new DateTime(2030, 3, 4), p.GetEventDate());
        }

        // RM13: Describe -> the summary the user sees before pressing Confirm
        [TestMethod]
        public void RM13_PendingEnquiry_Describe()
        {
            PendingEnquiry p = new PendingEnquiry(1, 2, 3, "Party", "Birthday", null, null, new DateTime(2030, 3, 4), 40);

            Assert.AreEqual("Party (Birthday) on 2030-03-04, 40 guests, client 1, venue 2, staff 3", p.Describe());
        }

        // RM14: a pending enquiry keeps every detail it was given
        [TestMethod]
        public void RM14_PendingEnquiry_KeepsDetails()
        {
            PendingEnquiry p = new PendingEnquiry(1, 2, 3, "Launch", "Other", "Product launch", "Rooftop",
                new DateTime(2030, 3, 4), 40);

            Assert.AreEqual(1, p.GetClientId());
            Assert.AreEqual(2, p.GetVenueId());
            Assert.AreEqual(3, p.GetStaffId());
            Assert.AreEqual("Product launch", p.GetOtherEventType());
            Assert.AreEqual("Rooftop", p.GetDescription());
            Assert.AreEqual(40, p.GetGuestCount());
        }
    }
}
