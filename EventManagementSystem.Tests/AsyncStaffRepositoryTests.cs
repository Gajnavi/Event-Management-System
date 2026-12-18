using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;

    // AsyncStaffRepository tests for v0.5 (4).
    // AS01 checks bad input (no database needed). AS02-AS04 use the database.
    [TestClass]
    public class AsyncStaffRepositoryTests
    {
        private readonly AsyncStaffRepository repo = new AsyncStaffRepository();

        // AS01: insert null -> error
        [TestMethod]
        public async Task AS01_InsertStaffAsync_Null_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentNullException>(() => repo.InsertStaffAsync(null));
        }

        // AS02: get staff 1 -> the seed "admin" account
        [TestMethod, TestCategory("Database")]
        public async Task AS02_GetStaffByIdAsync_SeedAdmin_Found()
        {
            StaffModel staff = await repo.GetStaffByIdAsync(1);

            Assert.AreEqual("admin", staff.GetUsername());
            Assert.AreEqual("Administrator", staff.GetRole());
        }

        // AS03: username "admin" already exists -> database refuses
        [TestMethod, TestCategory("Database")]
        public async Task AS03_InsertStaffAsync_DuplicateUsername_Rejected()
        {
            StaffModel staff = new StaffModel("Copy", "Coordinator", DbTestHelpers.Unique("c") + "@ems.mu", "admin", "HASH123");

            await AsyncTestHelpers.AssertThrowsAsync<SqlException>(() => repo.InsertStaffAsync(staff));
        }

        // AS04: update failed logins and lockout -> both stored
        [TestMethod, TestCategory("Database")]
        public async Task AS04_UpdateStaffAsync_LoginDetailsChanged()
        {
            string user = DbTestHelpers.Unique("t");
            StaffModel saved = await repo.InsertStaffAsync(
                new StaffModel("Test Staff", "Coordinator", user + "@ems.mu", user, "HASH123"));
            DateTime lockout = new DateTime(2027, 1, 1, 12, 0, 0);
            saved.SetFailedLoginAttempts(3);
            saved.SetLockoutUntil(lockout);

            Assert.IsTrue(await repo.UpdateStaffAsync(saved));
            StaffModel read = await repo.GetStaffByIdAsync(saved.GetStaffId());
            Assert.AreEqual(3, read.GetFailedLoginAttempts());
            Assert.AreEqual(lockout, read.GetLockoutUntil());
        }
    }
}