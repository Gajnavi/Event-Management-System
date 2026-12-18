using System;
using System.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Repositories;

    // EventRepository tests for v0.4 (11).
    // ER01-ER02 check bad input (no database needed). ER03-ER11 use the database.
    // Seed data: event 1 = Confirmed wedding, 150 guests, venue 1 (capacity 200), 2027-02-14.
    [TestClass]
    public class EventRepositoryTests
    {
        private readonly EventRepository repo = new EventRepository();

        // A new Enquiry event for client 1, staff 1, venue 3
        private static EventModel NewEvent(DateTime date)
        {
            return new EventModel(1, 1, 3, DbTestHelpers.Unique("Event "), "Birthday", null, null, date, 30);
        }

        // ER01: insert null -> error
        [TestMethod]
        public void ER01_InsertEvent_Null_Throws()
        {
            TestHelpers.AssertThrows<ArgumentNullException>(() => repo.InsertEvent(null));
        }

        // ER02: get event with ID -1 -> error
        [TestMethod]
        public void ER02_GetEventById_Negative_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => repo.GetEventById(-1));
        }

        // ER03: get event 1 -> the seed wedding, Confirmed, 150 guests
        [TestMethod, TestCategory("Database")]
        public void ER03_GetEventById_SeedEvent_Found()
        {
            EventModel ev = repo.GetEventById(1);

            Assert.AreEqual("Doorgakant Wedding", ev.GetEventName());
            Assert.AreEqual("Confirmed", ev.GetStatus());
            Assert.AreEqual(150, ev.GetGuestCount());
        }

        // ER04: get event 4 -> Cancelled, with its reason and the staff who cancelled it
        [TestMethod, TestCategory("Database")]
        public void ER04_GetEventById_CancelledEvent_DetailsRead()
        {
            EventModel ev = repo.GetEventById(4);

            Assert.AreEqual("Cancelled", ev.GetStatus());
            Assert.AreEqual("Client postponed to next year", ev.GetCancellationReason());
            Assert.AreEqual(2, ev.GetCancelledByStaffId());
        }

        // ER05: insert an event (time 15:30) -> gets an ID, reads back as Enquiry with the date only
        [TestMethod, TestCategory("Database")]
        public void ER05_InsertEvent_SavedAndReadBack()
        {
            EventModel saved = repo.InsertEvent(NewEvent(new DateTime(2027, 8, 1, 15, 30, 0)));

            EventModel read = repo.GetEventById(saved.GetEventId());
            Assert.IsTrue(saved.GetEventId() > 0);
            Assert.AreEqual("Enquiry", read.GetStatus());
            Assert.AreEqual(new DateTime(2027, 8, 1), read.GetEventDate());
        }

        // ER06: update a saved event's guest count -> new count stored
        [TestMethod, TestCategory("Database")]
        public void ER06_UpdateEvent_GuestCountChanged()
        {
            EventModel saved = repo.InsertEvent(NewEvent(new DateTime(2027, 8, 2)));
            saved.SetGuestCount(45);

            Assert.IsTrue(repo.UpdateEvent(saved));
            Assert.AreEqual(45, repo.GetEventById(saved.GetEventId()).GetGuestCount());
        }

        // ER07: confirm a 2nd event at venue 1 on 2027-02-14 (already booked) -> database refuses
        [TestMethod, TestCategory("Database")]
        public void ER07_InsertEvent_DoubleBooking_Rejected()
        {
            EventModel ev = new EventModel(1, 1, 1, "Clash", "Wedding", null, null, new DateTime(2027, 2, 14), 50);
            ev.SetStatus("Confirmed");

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertEvent(ev));
        }

        // ER08: confirm 300 guests at venue 1 (capacity 200) -> database refuses
        [TestMethod, TestCategory("Database")]
        public void ER08_InsertEvent_OverCapacity_Rejected()
        {
            EventModel ev = new EventModel(1, 1, 1, "Too big", "Wedding", null, null, new DateTime(2027, 6, 1), 300);
            ev.SetStatus("Confirmed");

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertEvent(ev));
        }

        // ER09: event type "Party" -> the Model accepts it, the database rejects it (evidence for D11)
        [TestMethod, TestCategory("Database")]
        public void ER09_InsertEvent_InvalidType_RejectedByDatabase()
        {
            EventModel ev = new EventModel(1, 1, 3, "Party night", "Party", null, null, new DateTime(2027, 8, 3), 20);

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertEvent(ev));
        }

        // ER10: client 99999 doesn't exist -> database refuses
        [TestMethod, TestCategory("Database")]
        public void ER10_InsertEvent_UnknownClient_Rejected()
        {
            EventModel ev = new EventModel(99999, 1, 3, "Ghost", "Birthday", null, null, new DateTime(2027, 8, 4), 20);

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertEvent(ev));
        }

        // ER11: get all events -> at least the 5 seed events, stored in our HashTable
        [TestMethod, TestCategory("Database")]
        public void ER11_GetAllEvents_ReturnsSeedEvents()
        {
            HashTable<int, EventModel> events = repo.GetAllEvents();

            Assert.IsTrue(events.GetCount() >= 5);
            Assert.IsTrue(events.Search(4));
        }
    }
}