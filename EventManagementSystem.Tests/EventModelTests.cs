using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // EventModel tests for v0.3.1 (15).
    // New events start as "Enquiry" with no cancellation details. Only the date is kept, not the time.
    [TestClass]
    public class EventModelTests
    {
        private static readonly DateTime Date = new DateTime(2027, 3, 20);

        // Helper: an event with valid details
        private static EventModel ValidEvent()
        {
            return new EventModel(1, 2, 3, "Spring Gala", "Corporate Event", null, "Annual dinner", Date, 150);
        }

        // EV01: valid details - all saved, status "Enquiry", no cancellation details
        [TestMethod]
        public void EV01_Constructor_ValidDetails_DefaultsSet()
        {
            EventModel ev = ValidEvent();

            Assert.AreEqual(0, ev.GetEventId());
            Assert.AreEqual(1, ev.GetClientId());
            Assert.AreEqual(2, ev.GetStaffId());
            Assert.AreEqual(3, ev.GetVenueId());
            Assert.AreEqual("Spring Gala", ev.GetEventName());
            Assert.AreEqual("Corporate Event", ev.GetEventType());
            Assert.AreEqual(150, ev.GetGuestCount());
            Assert.AreEqual("Enquiry", ev.GetStatus());
            Assert.IsNull(ev.GetCancellationReason());
            Assert.IsNull(ev.GetCancelledAt());
            Assert.IsNull(ev.GetCancelledByStaffId());
        }

        // EV02: date with a time (18:30) - only the date is kept
        [TestMethod]
        public void EV02_SetEventDate_TimeRemoved()
        {
            EventModel ev = ValidEvent();

            ev.SetEventDate(new DateTime(2027, 3, 20, 18, 30, 0));

            Assert.AreEqual(new DateTime(2027, 3, 20), ev.GetEventDate());
        }

        // EV03: full constructor - ID, status and cancellation details saved
        [TestMethod]
        public void EV03_FullConstructor_AllDetailsSaved()
        {
            DateTime cancelledAt = new DateTime(2027, 3, 1, 10, 0, 0);

            EventModel ev = new EventModel(10, 1, 2, 3, "Spring Gala", "Corporate Event", null, null, Date, 150,
                "Cancelled", "Client request", cancelledAt, 2);

            Assert.AreEqual(10, ev.GetEventId());
            Assert.AreEqual("Cancelled", ev.GetStatus());
            Assert.AreEqual("Client request", ev.GetCancellationReason());
            Assert.AreEqual(cancelledAt, ev.GetCancelledAt());
            Assert.AreEqual(2, ev.GetCancelledByStaffId());
        }

        // EV04: event ID 0 - error
        [TestMethod]
        public void EV04_FullConstructor_ZeroEventId_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(
                () => new EventModel(0, 1, 2, 3, "Spring Gala", "Corporate Event", null, null, Date, 150,
                    "Enquiry", null, null, null));
        }

        // EV05: client ID 0 - error
        [TestMethod]
        public void EV05_SetClientId_Zero_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => ev.SetClientId(0));
        }

        // EV06: staff ID -1 - error
        [TestMethod]
        public void EV06_SetStaffId_Negative_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => ev.SetStaffId(-1));
        }

        // EV07: venue ID 0 - error
        [TestMethod]
        public void EV07_SetVenueId_Zero_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => ev.SetVenueId(0));
        }

        // EV08: event name null - error
        [TestMethod]
        public void EV08_SetEventName_Null_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentNullException>(() => ev.SetEventName(null));
        }

        // EV09: event name 101 characters - error (boundary)
        [TestMethod]
        public void EV09_SetEventName_101Chars_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentException>(() => ev.SetEventName(new string('E', 101)));
        }

        // EV10: description exactly 500 characters - accepted (boundary)
        [TestMethod]
        public void EV10_SetEventDescription_500Chars_Accepted()
        {
            EventModel ev = ValidEvent();
            string description = new string('D', 500);

            ev.SetEventDescription(description);

            Assert.AreEqual(description, ev.GetEventDescription());
        }

        // EV11: description 501 characters - error (boundary)
        [TestMethod]
        public void EV11_SetEventDescription_501Chars_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentException>(() => ev.SetEventDescription(new string('D', 501)));
        }

        // EV12: guest count -1 - error
        [TestMethod]
        public void EV12_SetGuestCount_Negative_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => ev.SetGuestCount(-1));
        }

        // EV13: guest count 0 - accepted (boundary)
        [TestMethod]
        public void EV13_SetGuestCount_Zero_Accepted()
        {
            EventModel ev = ValidEvent();

            ev.SetGuestCount(0);

            Assert.AreEqual(0, ev.GetGuestCount());
        }

        // EV14: status only spaces - error
        [TestMethod]
        public void EV14_SetStatus_OnlySpaces_Throws()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentException>(() => ev.SetStatus("   "));
        }

        // EV15: cancelled-by staff ID 0 - error, but null (nobody) is allowed
        [TestMethod]
        public void EV15_SetCancelledByStaffId_ZeroThrows_NullAllowed()
        {
            EventModel ev = ValidEvent();

            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => ev.SetCancelledByStaffId(0));

            ev.SetCancelledByStaffId(null);
            Assert.IsNull(ev.GetCancelledByStaffId());
        }
    }
}
