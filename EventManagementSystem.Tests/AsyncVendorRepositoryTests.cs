using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;

    // AsyncVendorRepository tests for v0.5 (3).
    // AVD01 checks bad input (no database needed). AVD02-AVD03 use the database.
    [TestClass]
    public class AsyncVendorRepositoryTests
    {
        private readonly AsyncVendorRepository repo = new AsyncVendorRepository();

        // AVD01: insert null -> error
        [TestMethod]
        public async Task AVD01_InsertVendorAsync_Null_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentNullException>(() => repo.InsertVendorAsync(null));
        }

        // AVD02: get vendor 4 -> the "Other" vendor with its description
        [TestMethod, TestCategory("Database")]
        public async Task AVD02_GetVendorByIdAsync_OtherVendor_DescriptionRead()
        {
            VendorModel vendor = await repo.GetVendorByIdAsync(4);

            Assert.AreEqual("Other", vendor.GetServiceType());
            Assert.AreEqual("Fireworks displays", vendor.GetServiceDescription());
        }

        // AVD03: type "Other" with no description -> the database rejects it (evidence for D12)
        [TestMethod, TestCategory("Database")]
        public async Task AVD03_InsertVendorAsync_OtherWithoutDescription_Rejected()
        {
            VendorModel vendor = new VendorModel(DbTestHelpers.Unique("Vendor "), "Other", null, null, null, null);

            await AsyncTestHelpers.AssertThrowsAsync<SqlException>(() => repo.InsertVendorAsync(vendor));
        }
    }
}
