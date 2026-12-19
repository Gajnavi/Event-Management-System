using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using Winform_CST2550;

    // Screen model and booking document tests for v0.7. No database needed.
    [TestClass]
    [DoNotParallelize]
    public class UiModelAndDocumentTests
    {
        // An event with a client, venue and vendor loaded into AppData, so the document can look them up
        private static EventItem SetUpBooking(string status, string clientName)
        {
            AppData.Events.Clear();
            AppData.Clients.Clear();
            AppData.Venues.Clear();
            AppData.Vendors.Clear();
            AppData.Staff.Clear();

            AppData.Clients.Add(new ClientItem { ClientId = 1, FullName = clientName });
            AppData.Venues.Add(new VenueItem { VenueId = 1, Name = "Lagoon Pavilion", Location = "Grand Baie", Capacity = 200, IsActive = true });
            AppData.Vendors.Add(new VendorItem { VendorId = 1, CompanyName = "Tasty Bites", ServiceType = "Catering", IsActive = true });

            EventItem ev = new EventItem
            {
                EventId = 42,
                ClientId = 1,
                VenueId = 1,
                StaffId = 1,
                EventName = "Spring Gala",
                EventType = "Wedding",
                EventDate = new DateTime(2027, 3, 20),
                GuestCount = 150,
                Status = status,
                VendorIds = new[] { 1 }
            };
            AppData.Events.Add(ev);
            return ev;
        }

        // MD01: a new EventItem starts as Enquiry with no vendors
        [TestMethod]
        public void MD01_EventItem_Defaults()
        {
            EventItem ev = new EventItem();

            Assert.AreEqual("Enquiry", ev.Status);
            Assert.AreEqual(0, ev.VendorIds.Length);
        }

        // MD02: booking reference = "EMS-" + year + 4-digit event ID
        [TestMethod]
        public void MD02_EventItem_BookingRef()
        {
            EventItem ev = new EventItem { EventId = 42, EventDate = new DateTime(2027, 3, 20) };

            Assert.AreEqual("EMS-2027-0042", ev.BookingRef);
        }

        // MD03: type shown -> the custom text for "Other", otherwise the type itself
        [TestMethod]
        public void MD03_EventItem_TypeText()
        {
            Assert.AreEqual("Product launch", new EventItem { EventType = "Other", OtherEventType = "Product launch" }.TypeText);
            Assert.AreEqual("Wedding", new EventItem { EventType = "Wedding" }.TypeText);
            Assert.AreEqual("Other", new EventItem { EventType = "Other", OtherEventType = "" }.TypeText);
        }

        // MD04: a staff member is locked only while the lockout time is in the future
        [TestMethod]
        public void MD04_StaffItem_IsLocked()
        {
            Assert.IsTrue(new StaffItem { LockoutUntilUtc = DateTime.UtcNow.AddMinutes(10) }.IsLocked);
            Assert.IsFalse(new StaffItem { LockoutUntilUtc = DateTime.UtcNow.AddMinutes(-10) }.IsLocked);
            Assert.IsFalse(new StaffItem { LockoutUntilUtc = null }.IsLocked);
        }

        // MD05 (changed in v0.8, StaffWorkload was renamed StaffLoadItem): total = enquiries + confirmed
        [TestMethod]
        public void MD05_StaffLoadItem_Total()
        {
            Assert.AreEqual(5, new StaffLoadItem { Enquiries = 2, Confirmed = 3 }.Total);
        }

        // DC01: an Enquiry gives a PROPOSAL; a Confirmed event gives a BOOKING CONFIRMATION
        [TestMethod]
        public void DC01_BuildConfirmation_TitleMatchesStatus()
        {
            StringAssert.Contains(DocumentBuilder.BuildConfirmation(SetUpBooking("Enquiry", "Ali Khan")), "PROPOSAL");
            StringAssert.Contains(DocumentBuilder.BuildConfirmation(SetUpBooking("Confirmed", "Ali Khan")), "BOOKING CONFIRMATION");
        }

        // DC02: the document shows the booking reference, client, venue and vendor
        [TestMethod]
        public void DC02_BuildConfirmation_ContainsBookingDetails()
        {
            string html = DocumentBuilder.BuildConfirmation(SetUpBooking("Confirmed", "Ali Khan"));

            StringAssert.Contains(html, "EMS-2027-0042");
            StringAssert.Contains(html, "Ali Khan");
            StringAssert.Contains(html, "Lagoon Pavilion");
            StringAssert.Contains(html, "Tasty Bites");
        }

        // DC03: a client name containing HTML/script is escaped, so it cannot run in the browser (security)
        [TestMethod]
        public void DC03_BuildConfirmation_EscapesHtml()
        {
            string html = DocumentBuilder.BuildConfirmation(SetUpBooking("Confirmed", "<script>alert(1)</script>"));

            StringAssert.Contains(html, "&lt;script&gt;alert(1)&lt;/script&gt;");
            Assert.IsFalse(html.Contains("<script>alert(1)</script>"));
        }
    }
}
