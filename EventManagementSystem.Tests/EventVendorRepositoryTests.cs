using System;
using System.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Repositories;

    // EventVendorRepository tests for v0.4 (7).
    // EVR01-EVR02 check bad input (no database needed). EVR03-EVR07 use the database.
    // Seed data: event 1 has vendors 1, 2, 3 and 4. Event 3 is Completed.
    [TestClass]
    public class EventVendorRepositoryTests
    {
        private readonly EventVendorRepository repo = new EventVendorRepository();

        // EVR01: insert null -> error
        [TestMethod]
        public void EVR01_InsertEventVendor_Null_Throws()
        {
            TestHelpers.AssertThrows<ArgumentNullException>(() => repo.InsertEventVendor(null));
        }

        // EVR02: get links for event 0 -> error
        [TestMethod]
        public void EVR02_GetByEventId_Zero_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => repo.GetEventVendorsByEventId(0));
        }

        // EVR03: get links for event 1 -> 4 vendors, returned in our LinkedList
        [TestMethod, TestCategory("Database")]
        public void EVR03_GetByEventId_SeedEvent_FourVendors()
        {
            LinkedList<EventVendorModel> links = repo.GetEventVendorsByEventId(1);

            Assert.AreEqual(4, DbTestHelpers.Count(links));
        }

        // EVR04: event 1 + vendor 1 linked -> true; event 2 + vendor 1 not linked -> false
        [TestMethod, TestCategory("Database")]
        public void EVR04_EventVendorExists_CorrectForBothCases()
        {
            Assert.IsTrue(repo.EventVendorExists(1, 1));
            Assert.IsFalse(repo.EventVendorExists(2, 1));
        }

        // EVR05: link event 1 + vendor 1 again -> refused (already linked)
        [TestMethod, TestCategory("Database")]
        public void EVR05_InsertEventVendor_Duplicate_Refused()
        {
            Assert.IsFalse(repo.InsertEventVendor(new EventVendorModel(1, 1)));
        }

        // EVR06: link a vendor to event 3, which is Completed -> refused
        [TestMethod, TestCategory("Database")]
        public void EVR06_InsertEventVendor_CompletedEvent_Refused()
        {
            Assert.IsFalse(repo.InsertEventVendor(new EventVendorModel(3, 2)));
        }

        // EVR07: link event 99999, which doesn't exist -> database refuses
        [TestMethod, TestCategory("Database")]
        public void EVR07_InsertEventVendor_UnknownEvent_Rejected()
        {
            TestHelpers.AssertThrows<SqlException>(() => repo.InsertEventVendor(new EventVendorModel(99999, 1)));
        }
    }
}
