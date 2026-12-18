using System;
using System.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Repositories;

    // VendorRepository tests for v0.4 (4).
    // VDR01 checks bad input (no database needed). VDR02-VDR04 use the database.
    [TestClass]
    public class VendorRepositoryTests
    {
        private readonly VendorRepository repo = new VendorRepository();

        // VDR01: insert null -> error
        [TestMethod]
        public void VDR01_InsertVendor_Null_Throws()
        {
            TestHelpers.AssertThrows<ArgumentNullException>(() => repo.InsertVendor(null));
        }

        // VDR02: get vendor 4 -> the "Other" vendor with its description
        [TestMethod, TestCategory("Database")]
        public void VDR02_GetVendorById_OtherVendor_DescriptionRead()
        {
            VendorModel vendor = repo.GetVendorById(4);

            Assert.AreEqual("Other", vendor.GetServiceType());
            Assert.AreEqual("Fireworks displays", vendor.GetServiceDescription());
        }

        // VDR03: insert a vendor with only the required fields -> optional fields read back as null
        [TestMethod, TestCategory("Database")]
        public void VDR03_InsertVendor_OptionalFieldsNull()
        {
            VendorModel saved = repo.InsertVendor(
                new VendorModel(DbTestHelpers.Unique("Vendor "), "Catering", null, null, null, null));

            VendorModel read = repo.GetVendorById(saved.GetVendorId());
            Assert.IsNull(read.GetContactName());
            Assert.IsNull(read.GetEmail());
            Assert.IsTrue(read.GetIsActive());
        }

        // VDR04: type "Other" with no description -> the Model accepts it, the database rejects it (evidence for D12)
        [TestMethod, TestCategory("Database")]
        public void VDR04_InsertVendor_OtherWithoutDescription_RejectedByDatabase()
        {
            VendorModel vendor = new VendorModel(DbTestHelpers.Unique("Vendor "), "Other", null, null, null, null);

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertVendor(vendor));
        }
    }
}
