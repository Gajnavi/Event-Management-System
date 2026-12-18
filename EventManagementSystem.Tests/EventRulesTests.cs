using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Rules;
    using EventManagementSystem.Services;

    // EventRules tests for v0.6 (15). No database needed.
    // Status flow: Enquiry -> Confirmed -> Completed, and Enquiry/Confirmed -> Cancelled.
    [TestClass]
    public class EventRulesTests
    {
        private static readonly DateTime Today = new DateTime(2027, 1, 10);

        // An event at venue 1 with the given status, date and guests
        private static EventModel Event(string status, DateTime date, int guests)
        {
            return new EventModel(1, 1, 1, 1, "Gala", "Wedding", null, null, date, guests, status, null, null, null);
        }

        // Venue 1, capacity 200
        private static VenueModel Venue(bool active)
        {
            return new VenueModel(1, "Lagoon Pavilion", "Grand Baie", 200, active);
        }

        // RE01: allowed status changes
        [TestMethod]
        public void RE01_CanTransition_AllowedChanges()
        {
            Assert.IsTrue(EventRules.CanTransition("Enquiry", "Confirmed"));
            Assert.IsTrue(EventRules.CanTransition("Enquiry", "Cancelled"));
            Assert.IsTrue(EventRules.CanTransition("Confirmed", "Completed"));
            Assert.IsTrue(EventRules.CanTransition("Confirmed", "Cancelled"));
        }

        // RE02: status changes that are not allowed
        [TestMethod]
        public void RE02_CanTransition_BlockedChanges()
        {
            Assert.IsFalse(EventRules.CanTransition("Enquiry", "Completed"));
            Assert.IsFalse(EventRules.CanTransition("Completed", "Enquiry"));
            Assert.IsFalse(EventRules.CanTransition("Cancelled", "Confirmed"));
        }

        // RE03: "Banana" is not a status; Completed is a final status
        [TestMethod]
        public void RE03_IsValidStatus_AndIsTerminal()
        {
            Assert.IsFalse(EventRules.IsValidStatus("Banana"));
            Assert.IsTrue(EventRules.IsTerminal("Completed"));
            Assert.IsFalse(EventRules.IsTerminal("Enquiry"));
        }

        // RE04: a date in the past -> invalid; today -> valid
        [TestMethod]
        public void RE04_ValidateNewOrRescheduledDate_PastInvalid_TodayValid()
        {
            Assert.IsFalse(EventRules.ValidateNewOrRescheduledDate(Today.AddDays(-1), Today).GetIsSuccess());
            Assert.IsTrue(EventRules.ValidateNewOrRescheduledDate(Today, Today).GetIsSuccess());
        }

        // RE05: 0 guests -> invalid for Confirmed, fine for Enquiry (checks fix for D14)
        [TestMethod]
        public void RE05_ValidateGuestCountForStatus_ZeroGuests()
        {
            Assert.IsFalse(EventRules.ValidateGuestCountForStatus("Confirmed", 0, Venue(true)).GetIsSuccess());
            Assert.IsTrue(EventRules.ValidateGuestCountForStatus("Enquiry", 0, Venue(true)).GetIsSuccess());
        }

        // RE06: 250 guests at a 200-person venue -> CapacityExceeded
        [TestMethod]
        public void RE06_ValidateGuestCountForStatus_OverCapacity()
        {
            ServiceResult<bool> result = EventRules.ValidateGuestCountForStatus("Confirmed", 250, Venue(true));

            Assert.AreEqual(ServiceErrorCodes.CapacityExceeded, result.GetErrorCode());
        }

        // RE07: confirm a future enquiry with 150 guests -> allowed
        [TestMethod]
        public void RE07_ValidateConfirm_ValidEnquiry_Allowed()
        {
            EventModel ev = Event("Enquiry", Today.AddDays(30), 150);

            Assert.IsTrue(EventRules.ValidateConfirm(ev, Venue(true), Today).GetIsSuccess());
        }

        // RE08: venue given is not the event's venue -> ConcurrencyConflict
        [TestMethod]
        public void RE08_ValidateConfirm_DifferentVenue_Conflict()
        {
            EventModel ev = Event("Enquiry", Today.AddDays(30), 150);
            VenueModel otherVenue = new VenueModel(2, "Garden Hall", "Moka", 60, true);

            Assert.AreEqual(ServiceErrorCodes.ConcurrencyConflict,
                EventRules.ValidateConfirm(ev, otherVenue, Today).GetErrorCode());
        }

        // RE09: venue is inactive -> InactiveReference
        [TestMethod]
        public void RE09_ValidateConfirm_InactiveVenue_Refused()
        {
            EventModel ev = Event("Enquiry", Today.AddDays(30), 150);

            Assert.AreEqual(ServiceErrorCodes.InactiveReference,
                EventRules.ValidateConfirm(ev, Venue(false), Today).GetErrorCode());
        }

        // RE10: confirm an enquiry whose date has passed -> invalid
        [TestMethod]
        public void RE10_ValidateConfirm_PastDate_Invalid()
        {
            EventModel ev = Event("Enquiry", Today.AddDays(-1), 150);

            Assert.IsFalse(EventRules.ValidateConfirm(ev, Venue(true), Today).GetIsSuccess());
        }

        // RE11: complete an event before its date -> invalid
        [TestMethod]
        public void RE11_ValidateComplete_BeforeEventDate_Invalid()
        {
            EventModel ev = Event("Confirmed", Today.AddDays(5), 150);

            Assert.IsFalse(EventRules.ValidateComplete(ev, Venue(true), Today).GetIsSuccess());
        }

        // RE12: cancel needs a reason (checks fix for D13)
        [TestMethod]
        public void RE12_ValidateCancel_ReasonRequired()
        {
            EventModel ev = Event("Enquiry", Today.AddDays(30), 150);

            Assert.IsFalse(EventRules.ValidateCancel(ev, "   ").GetIsSuccess());
            Assert.IsTrue(EventRules.ValidateCancel(ev, "Client changed plans").GetIsSuccess());
        }

        // RE13: cancel a Completed event -> InvalidStatusTransition
        [TestMethod]
        public void RE13_ValidateCancel_CompletedEvent_Refused()
        {
            EventModel ev = Event("Completed", Today.AddDays(-5), 150);

            Assert.AreEqual(ServiceErrorCodes.InvalidStatusTransition,
                EventRules.ValidateCancel(ev, "Too late").GetErrorCode());
        }

        // RE14: edit a Cancelled event -> InvalidStatusTransition
        [TestMethod]
        public void RE14_ValidateEditable_CancelledEvent_Refused()
        {
            EventModel ev = Event("Cancelled", Today.AddDays(30), 0);

            Assert.AreEqual(ServiceErrorCodes.InvalidStatusTransition,
                EventRules.ValidateEditable(ev).GetErrorCode());
        }

        // RE15: confirm with no event (null) -> error
        [TestMethod]
        public void RE15_ValidateConfirm_NullEvent_Throws()
        {
            TestHelpers.AssertThrows<ArgumentNullException>(() => EventRules.ValidateConfirm(null, Venue(true), Today));
        }
    }
}
