using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // VendorModel tests for v0.3.1 (8).
    // Required: company name, service type. Optional: description, contact, phone, email (blank : null).
    [TestClass]
    public class VendorModelTests
    {
        // Helper: a vendor with valid details
        private static VendorModel ValidVendor()
        {
            return new VendorModel("Tasty Bites", "Catering", null, "Raj", "57112233", "raj@tasty.com");
        }

        // VD01: valid details , all saved, ID 0, active by default
        [TestMethod]
        public void VD01_Constructor_ValidDetails_AllSavedAndActive()
        {
            VendorModel vendor = ValidVendor();

            Assert.AreEqual(0, vendor.GetVendorId());
            Assert.AreEqual("Tasty Bites", vendor.GetCompanyName());
            Assert.AreEqual("Catering", vendor.GetServiceType());
            Assert.AreEqual("Raj", vendor.GetContactName());
            Assert.AreEqual("57112233", vendor.GetPhone());
            Assert.AreEqual("raj@tasty.com", vendor.GetEmail());
            Assert.IsTrue(vendor.GetIsActive());
        }

        // VD02: constructor with ID and inactive , both saved
        [TestMethod]
        public void VD02_ConstructorWithId_IdAndInactiveSaved()
        {
            VendorModel vendor = new VendorModel(7, "Tasty Bites", "Catering", null, null, null, null, false);

            Assert.AreEqual(7, vendor.GetVendorId());
            Assert.IsFalse(vendor.GetIsActive());
        }

        // VD03: vendor ID 0 , error
        [TestMethod]
        public void VD03_ConstructorWithId_ZeroId_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(
                () => new VendorModel(0, "Tasty Bites", "Catering", null, null, null, null, true));
        }

        // VD04: company name null , error
        [TestMethod]
        public void VD04_SetCompanyName_Null_Throws()
        {
            VendorModel vendor = ValidVendor();

            TestHelpers.AssertThrows<ArgumentNullException>(() => vendor.SetCompanyName(null));
        }

        // VD05: service type 31 characters , error (boundary)
        [TestMethod]
        public void VD05_SetServiceType_31Chars_Throws()
        {
            VendorModel vendor = ValidVendor();

            TestHelpers.AssertThrows<ArgumentException>(() => vendor.SetServiceType(new string('S', 31)));
        }

        // VD06: blank optional fields , all saved as null
        [TestMethod]
        public void VD06_BlankOptionalFields_SavedAsNull()
        {
            VendorModel vendor = new VendorModel("Tasty Bites", "Catering", " ", "", "   ", null);

            Assert.IsNull(vendor.GetServiceDescription());
            Assert.IsNull(vendor.GetContactName());
            Assert.IsNull(vendor.GetPhone());
            Assert.IsNull(vendor.GetEmail());
        }

        // VD07: service description 101 characters , error (boundary)
        [TestMethod]
        public void VD07_SetServiceDescription_101Chars_Throws()
        {
            VendorModel vendor = ValidVendor();

            TestHelpers.AssertThrows<ArgumentException>(() => vendor.SetServiceDescription(new string('S', 101)));
        }

        // VD08: phone 21 characters , error (boundary)
        [TestMethod]
        public void VD08_SetPhone_21Chars_Throws()
        {
            VendorModel vendor = ValidVendor();

            TestHelpers.AssertThrows<ArgumentException>(() => vendor.SetPhone(new string('1', 21)));
        }
    }
}
