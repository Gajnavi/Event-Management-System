using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Repositories;

    // AsyncEventRepository tests for v0.5 (6).
    // AE01 checks bad input (no database needed). AE02-AE06 use the database.
    [TestClass]
    public class AsyncEventRepositoryTests
    {
        private readonly AsyncEventRepository repo = new AsyncEventRepository();

        // AE01: insert null -> error
        [TestMethod]
        public async Task AE01_InsertEventAsync_Null_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentNullException>(() => repo.InsertEventAsync(null));
        }

        // AE02: get event 4 -> Cancelled, with its reason and the staff who cancelled it
        [TestMethod, TestCategory("Database")]
        public async Task AE02_GetEventByIdAsync_CancelledEvent_DetailsRead()
        {
            EventModel ev = await repo.GetEventByIdAsync(4);

            Assert.AreEqual("Cancelled", ev.GetStatus());
            Assert.AreEqual("Client postponed to next year", ev.GetCancellationReason());
            Assert.AreEqual(2, ev.GetCancelledByStaffId());
        }

        // AE03: insert an event (time 15:30) -> reads back as Enquiry with the date only
        [TestMethod, TestCategory("Database")]
        public async Task AE03_InsertEventAsync_SavedAndReadBack()
        {
            EventModel ev = new EventModel(1, 1, 3, DbTestHelpers.Unique("Event "), "Birthday", null, null,
                new DateTime(2027, 9, 1, 15, 30, 0), 30);

            EventModel saved = await repo.InsertEventAsync(ev);

            EventModel read = await repo.GetEventByIdAsync(saved.GetEventId());
            Assert.AreEqual("Enquiry", read.GetStatus());
            Assert.AreEqual(new DateTime(2027, 9, 1), read.GetEventDate());
        }

        // AE04: confirm a 2nd event at venue 1 on 2027-02-14 (already booked) -> database refuses
        [TestMethod, TestCategory("Database")]
        public async Task AE04_InsertEventAsync_DoubleBooking_Rejected()
        {
            EventModel ev = new EventModel(1, 1, 1, "Clash", "Wedding", null, null, new DateTime(2027, 2, 14), 50);
            ev.SetStatus("Confirmed");

            await AsyncTestHelpers.AssertThrowsAsync<SqlException>(() => repo.InsertEventAsync(ev));
        }

        // AE05: confirm 300 guests at venue 1 (capacity 200) -> database refuses
        [TestMethod, TestCategory("Database")]
        public async Task AE05_InsertEventAsync_OverCapacity_Rejected()
        {
            EventModel ev = new EventModel(1, 1, 1, "Too big", "Wedding", null, null, new DateTime(2027, 6, 2), 300);
            ev.SetStatus("Confirmed");

            await AsyncTestHelpers.AssertThrowsAsync<SqlException>(() => repo.InsertEventAsync(ev));
        }

        // AE06: async and v0.4 (non-async) versions return the same number of events
        [TestMethod, TestCategory("Database")]
        public async Task AE06_GetAllEventsAsync_SameCountAsSyncVersion()
        {
            HashTable<int, EventModel> asyncEvents = await repo.GetAllEventsAsync();
            HashTable<int, EventModel> syncEvents = new EventRepository().GetAllEvents();

            Assert.IsTrue(asyncEvents.GetCount() >= 5);
            Assert.AreEqual(syncEvents.GetCount(), asyncEvents.GetCount());
        }
    }
}
