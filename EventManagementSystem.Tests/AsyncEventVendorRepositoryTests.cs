using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;

    // AsyncEventVendorRepository tests for v0.5 (6).
    // AEV01 checks bad input (no database needed). AEV02-AEV06 use the database.
    // Seed data: event 1 has vendors 1-4. Event 2 is Enquiry. Event 3 is Completed (has vendor 1).
    [TestClass]
    public class AsyncEventVendorRepositoryTests
    {
        private readonly AsyncEventVendorRepository repo = new AsyncEventVendorRepository();

        // AEV01: check a link with event ID 0 -> error
        [TestMethod]
        public async Task AEV01_EventVendorExistsAsync_ZeroEventId_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentOutOfRangeException>(() => repo.EventVendorExistsAsync(0, 1));
        }

        // AEV02: get links for event 1 -> 4 vendors
        [TestMethod, TestCategory("Database")]
        public async Task AEV02_GetByEventIdAsync_SeedEvent_FourVendors()
        {
            LinkedList<EventVendorModel> links = await repo.GetEventVendorsByEventIdAsync(1);

            Assert.AreEqual(4, DbTestHelpers.Count(links));
        }

        // AEV03: link event 1 + vendor 1 again -> refused (already linked)
        [TestMethod, TestCategory("Database")]
        public async Task AEV03_InsertEventVendorAsync_Duplicate_Refused()
        {
            Assert.IsFalse(await repo.InsertEventVendorAsync(new EventVendorModel(1, 1)));
        }

        // AEV04: link a vendor to event 3, which is Completed -> refused
        [TestMethod, TestCategory("Database")]
        public async Task AEV04_InsertEventVendorAsync_CompletedEvent_Refused()
        {
            Assert.IsFalse(await repo.InsertEventVendorAsync(new EventVendorModel(3, 2)));
        }

        // AEV05: link vendor 1 to event 2 (Enquiry), then remove it -> both work
        [TestMethod, TestCategory("Database")]
        public async Task AEV05_InsertThenDeleteEventVendorAsync_Works()
        {
            await repo.DeleteEventVendorAsync(2, 1);   // start clean in case an earlier run left it

            Assert.IsTrue(await repo.InsertEventVendorAsync(new EventVendorModel(2, 1)));
            Assert.IsTrue(await repo.DeleteEventVendorAsync(2, 1));
            Assert.IsFalse(await repo.EventVendorExistsAsync(2, 1));
        }

        // AEV06: remove a vendor from event 3, which is Completed -> refused, link stays
        [TestMethod, TestCategory("Database")]
        public async Task AEV06_DeleteEventVendorAsync_CompletedEvent_Refused()
        {
            Assert.IsFalse(await repo.DeleteEventVendorAsync(3, 1));
            Assert.IsTrue(await repo.EventVendorExistsAsync(3, 1));
        }
    }
}
