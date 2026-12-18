using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;

    // AsyncVenueRepository tests for v0.5 (4).
    // AV01 checks bad input (no database needed). AV02-AV04 use the database.
    [TestClass]
    public class AsyncVenueRepositoryTests
    {
        private readonly AsyncVenueRepository repo = new AsyncVenueRepository();

        // AV01: insert null -> error
        [TestMethod]
        public async Task AV01_InsertVenueAsync_Null_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentNullException>(() => repo.InsertVenueAsync(null));
        }

        // AV02: same name and location twice -> database refuses the second
        [TestMethod, TestCategory("Database")]
        public async Task AV02_InsertVenueAsync_Duplicate_Rejected()
        {
            string name = DbTestHelpers.Unique("Hall ");
            await repo.InsertVenueAsync(new VenueModel(name, "Moka", 80));

            await AsyncTestHelpers.AssertThrowsAsync<SqlException>(
                () => repo.InsertVenueAsync(new VenueModel(name, "Moka", 50)));
        }

        // AV03: shrink venue 1 below its confirmed booking of 150 -> database refuses
        [TestMethod, TestCategory("Database")]
        public async Task AV03_UpdateVenueAsync_CapacityBelowBooking_Rejected()
        {
            VenueModel venue = await repo.GetVenueByIdAsync(1);
            venue.SetCapacity(100);

            await AsyncTestHelpers.AssertThrowsAsync<SqlException>(() => repo.UpdateVenueAsync(venue));
        }

        // AV04: delete a new venue with no events -> deleted
        [TestMethod, TestCategory("Database")]
        public async Task AV04_DeleteVenueAsync_NoEvents_Deleted()
        {
            VenueModel saved = await repo.InsertVenueAsync(new VenueModel(DbTestHelpers.Unique("Hall "), "Moka", 80));

            Assert.IsTrue(await repo.DeleteVenueAsync(saved.GetVenueId()));
            Assert.IsNull(await repo.GetVenueByIdAsync(saved.GetVenueId()));
        }
    }
}
