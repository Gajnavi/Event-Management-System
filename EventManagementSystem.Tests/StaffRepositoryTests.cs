using System;
using System.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Repositories;

    // StaffRepository tests for v0.4 (7).
    // SR01-SR02 check bad input (no database needed). SR03-SR07 use the database.
    [TestClass]
    public class StaffRepositoryTests
    {
        private readonly StaffRepository repo = new StaffRepository();

        // A new staff member with a unique username and email
        private static StaffModel NewStaff()
        {
            string user = DbTestHelpers.Unique("t");
            return new StaffModel("Test Staff", "Coordinator", user + "@ems.mu", user, "HASH123");
        }

        // SR01: insert null -> error
        [TestMethod]
        public void SR01_InsertStaff_Null_Throws()
        {
            TestHelpers.AssertThrows<ArgumentNullException>(() => repo.InsertStaff(null));
        }

        // SR02: get staff with ID 0 -> error
        [TestMethod]
        public void SR02_GetStaffById_Zero_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => repo.GetStaffById(0));
        }

        // SR03: get staff 1 -> the seed "admin" account
        [TestMethod, TestCategory("Database")]
        public void SR03_GetStaffById_SeedAdmin_Found()
        {
            StaffModel staff = repo.GetStaffById(1);

            Assert.AreEqual("admin", staff.GetUsername());
            Assert.AreEqual("Administrator", staff.GetRole());
        }

        // SR04: insert a staff member -> reads back active, 0 failed logins, must change password
        [TestMethod, TestCategory("Database")]
        public void SR04_InsertStaff_SavedWithDefaults()
        {
            StaffModel saved = repo.InsertStaff(NewStaff());

            StaffModel read = repo.GetStaffById(saved.GetStaffId());
            Assert.IsTrue(read.GetIsActive());
            Assert.AreEqual(0, read.GetFailedLoginAttempts());
            Assert.IsTrue(read.GetMustChangePassword());
        }

        // SR05: username "admin" already exists -> database refuses
        [TestMethod, TestCategory("Database")]
        public void SR05_InsertStaff_DuplicateUsername_Rejected()
        {
            StaffModel staff = new StaffModel("Copy", "Coordinator", DbTestHelpers.Unique("c") + "@ems.mu", "admin", "HASH123");

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertStaff(staff));
        }

        // SR06: username "ab" -> the Model accepts it, the database needs 3-30 characters (evidence for D10)
        [TestMethod, TestCategory("Database")]
        public void SR06_InsertStaff_ShortUsername_RejectedByDatabase()
        {
            StaffModel staff = new StaffModel("Short", "Coordinator", DbTestHelpers.Unique("s") + "@ems.mu", "ab", "HASH123");

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertStaff(staff));
        }

        // SR07: update failed logins and lockout -> both stored
        [TestMethod, TestCategory("Database")]
        public void SR07_UpdateStaff_LoginDetailsChanged()
        {
            StaffModel saved = repo.InsertStaff(NewStaff());
            DateTime lockout = new DateTime(2027, 1, 1, 12, 0, 0);
            saved.SetFailedLoginAttempts(3);
            saved.SetLockoutUntil(lockout);

            Assert.IsTrue(repo.UpdateStaff(saved));
            StaffModel read = repo.GetStaffById(saved.GetStaffId());
            Assert.AreEqual(3, read.GetFailedLoginAttempts());
            Assert.AreEqual(lockout, read.GetLockoutUntil());
        }
    }
}