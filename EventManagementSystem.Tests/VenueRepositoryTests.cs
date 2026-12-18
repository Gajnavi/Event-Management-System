using System;
using System.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Repositories;

    // VenueRepository tests for v0.4 (7).
    // VR01-VR02 check bad input (no database needed). VR03-VR07 use the database.
    [TestClass]
    public class VenueRepositoryTests
    {
        private readonly VenueRepository repo = new VenueRepository();

        // VR01: insert null -> error
        [TestMethod]
        public void VR01_InsertVenue_Null_Throws()
        {
            TestHelpers.AssertThrows<ArgumentNullException>(() => repo.InsertVenue(null));
        }

        // VR02: get venue with ID 0 -> error
        [TestMethod]
        public void VR02_GetVenueById_Zero_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => repo.GetVenueById(0));
        }

        // VR03: insert a venue -> gets an ID, reads back active with the right capacity
        [TestMethod, TestCategory("Database")]
        public void VR03_InsertVenue_SavedAndReadBack()
        {
            VenueModel saved = repo.InsertVenue(new VenueModel(DbTestHelpers.Unique("Hall "), "Moka", 80));

            VenueModel read = repo.GetVenueById(saved.GetVenueId());
            Assert.AreEqual(80, read.GetCapacity());
            Assert.IsTrue(read.GetIsActive());
        }

        // VR04: same name and location twice -> database refuses the second
        [TestMethod, TestCategory("Database")]
        public void VR04_InsertVenue_DuplicateNameAndLocation_Rejected()
        {
            string name = DbTestHelpers.Unique("Hall ");
            repo.InsertVenue(new VenueModel(name, "Moka", 80));

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertVenue(new VenueModel(name, "Moka", 50)));
        }

        // VR05: delete venue 1, which has events -> refused
        [TestMethod, TestCategory("Database")]
        public void VR05_DeleteVenue_HasEvents_Refused()
        {
            Assert.IsFalse(repo.DeleteVenue(1));
            Assert.IsNotNull(repo.GetVenueById(1));
        }

        // VR06: shrink venue 1 to 100 while it has a confirmed event of 150 guests -> database refuses
        [TestMethod, TestCategory("Database")]
        public void VR06_UpdateVenue_CapacityBelowBooking_Rejected()
        {
            VenueModel venue = repo.GetVenueById(1);
            venue.SetCapacity(100);

            TestHelpers.AssertThrows<SqlException>(() => repo.UpdateVenue(venue));
        }

        // VR07: delete a new venue with no events -> deleted
        [TestMethod, TestCategory("Database")]
        public void VR07_DeleteVenue_NoEvents_Deleted()
        {
            VenueModel saved = repo.InsertVenue(new VenueModel(DbTestHelpers.Unique("Hall "), "Moka", 80));

            Assert.IsTrue(repo.DeleteVenue(saved.GetVenueId()));
            Assert.IsNull(repo.GetVenueById(saved.GetVenueId()));
        }
    }
}