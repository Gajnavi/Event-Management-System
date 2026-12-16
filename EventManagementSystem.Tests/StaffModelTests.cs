using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // StaffModel tests for v0.3.1 (10).
    // New staff start active, 0 failed logins, not locked out, must change password.
    [TestClass]
    public class StaffModelTests
    {
        // Helper: a staff member with valid details
        private static StaffModel ValidStaff()
        {
            return new StaffModel("Priya Ram", "Manager", "priya@ems.com", "priya", "HASH123");
        }

        // ST01: valid details : all saved, with the correct defaults
        [TestMethod]
        public void ST01_Constructor_ValidDetails_DefaultsSet()
        {
            StaffModel staff = ValidStaff();

            Assert.AreEqual(0, staff.GetStaffId());
            Assert.AreEqual("Priya Ram", staff.GetStaffName());
            Assert.AreEqual("Manager", staff.GetRole());
            Assert.AreEqual("priya", staff.GetUsername());
            Assert.IsTrue(staff.GetIsActive());
            Assert.AreEqual(0, staff.GetFailedLoginAttempts());
            Assert.IsNull(staff.GetLockoutUntil());
            Assert.IsTrue(staff.GetMustChangePassword());
        }

        // ST02: full constructor : ID and login details saved
        [TestMethod]
        public void ST02_FullConstructor_AllDetailsSaved()
        {
            DateTime lockout = new DateTime(2027, 1, 1, 12, 0, 0);

            StaffModel staff = new StaffModel(4, "Priya Ram", "Manager", "priya@ems.com", "priya", "HASH123",
                false, 3, lockout, false);

            Assert.AreEqual(4, staff.GetStaffId());
            Assert.IsFalse(staff.GetIsActive());
            Assert.AreEqual(3, staff.GetFailedLoginAttempts());
            Assert.AreEqual(lockout, staff.GetLockoutUntil());
            Assert.IsFalse(staff.GetMustChangePassword());
        }

        // ST03: staff ID 0 : error
        [TestMethod]
        public void ST03_FullConstructor_ZeroId_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(
                () => new StaffModel(0, "Priya Ram", "Manager", "priya@ems.com", "priya", "HASH123",
                    true, 0, null, true));
        }

        // ST04: empty email : error (email is required for staff)
        [TestMethod]
        public void ST04_SetEmail_Empty_Throws()
        {
            StaffModel staff = ValidStaff();

            TestHelpers.AssertThrows<ArgumentException>(() => staff.SetEmail(""));
        }

        // ST05: username 30 characters : accepted
        [TestMethod]
        public void ST05_SetUsername_30Chars_Accepted()
        {
            StaffModel staff = ValidStaff();
            string username = new string('u', 30);

            staff.SetUsername(username);

            Assert.AreEqual(username, staff.GetUsername());
        }

        // ST06: username 51 characters : error (the Model's limit is 50)
        [TestMethod]
        public void ST06_SetUsername_51Chars_Throws()
        {
            StaffModel staff = ValidStaff();

            TestHelpers.AssertThrows<ArgumentException>(() => staff.SetUsername(new string('u', 51)));
        }

        // ST07: password hash only spaces : error
        [TestMethod]
        public void ST07_SetPasswordHash_OnlySpaces_Throws()
        {
            StaffModel staff = ValidStaff();

            TestHelpers.AssertThrows<ArgumentException>(() => staff.SetPasswordHash("   "));
        }

        // ST08: password hash 257 characters : error (boundary)
        [TestMethod]
        public void ST08_SetPasswordHash_257Chars_Throws()
        {
            StaffModel staff = ValidStaff();

            TestHelpers.AssertThrows<ArgumentException>(() => staff.SetPasswordHash(new string('h', 257)));
        }

        // ST09: failed login attempts -1 : error
        [TestMethod]
        public void ST09_SetFailedLoginAttempts_Negative_Throws()
        {
            StaffModel staff = ValidStaff();

            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => staff.SetFailedLoginAttempts(-1));
        }

        // ST10: role null : error
        [TestMethod]
        public void ST10_SetRole_Null_Throws()
        {
            StaffModel staff = ValidStaff();

            TestHelpers.AssertThrows<ArgumentNullException>(() => staff.SetRole(null));
        }
    }
}
