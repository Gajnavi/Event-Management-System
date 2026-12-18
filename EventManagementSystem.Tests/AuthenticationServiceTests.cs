using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Repositories;
    using EventManagementSystem.Security;
    using EventManagementSystem.Services;

    // AuthenticationService tests for v0.6 (9). All use the database.
    // Each test makes its own staff member with a known password.
    [TestClass]
    public class AuthenticationServiceTests
    {
        private const string Password = "Passw0rd!";
        private AuthorisationService authorisation;
        private AuthenticationService auth;

        [TestInitialize]
        public void Setup()
        {
            auth = V06TestHelpers.NewAuthService(out authorisation);
        }

        // LG01: right username and password -> logged in, with the right role
        [TestMethod, TestCategory("Database")]
        public async Task LG01_Login_Correct_Success()
        {
            string username = await V06TestHelpers.CreateStaffAsync("Manager", Password, false);

            ServiceResult<UserSession> result = await auth.LoginAsync(username, Password);

            Assert.IsTrue(result.GetIsSuccess());
            Assert.AreEqual("Manager", result.GetValue().GetRole());
        }

        // LG02: wrong password -> AuthenticationFailed, "Invalid username or password."
        [TestMethod, TestCategory("Database")]
        public async Task LG02_Login_WrongPassword_Failed()
        {
            string username = await V06TestHelpers.CreateStaffAsync("Manager", Password, false);

            ServiceResult<UserSession> result = await auth.LoginAsync(username, "Wr0ngPass!");

            Assert.AreEqual(ServiceErrorCodes.AuthenticationFailed, result.GetErrorCode());
            Assert.AreEqual("Invalid username or password.", result.GetMessage());
        }

        // LG03: unknown username -> the SAME message as a wrong password (doesn't reveal which usernames exist)
        [TestMethod, TestCategory("Database")]
        public async Task LG03_Login_UnknownUser_SameMessage()
        {
            ServiceResult<UserSession> result = await auth.LoginAsync(DbTestHelpers.Unique("nobody"), Password);

            Assert.AreEqual(ServiceErrorCodes.AuthenticationFailed, result.GetErrorCode());
            Assert.AreEqual("Invalid username or password.", result.GetMessage());
        }

        // LG04: 3 wrong passwords -> account locked, so even the right password fails
        [TestMethod, TestCategory("Database")]
        public async Task LG04_Login_ThreeFailures_LocksAccount()
        {
            string username = await V06TestHelpers.CreateStaffAsync("Manager", Password, false);
            for (int i = 0; i < 3; i++)
            {
                await auth.LoginAsync(username, "Wr0ngPass!");
            }

            ServiceResult<UserSession> result = await auth.LoginAsync(username, Password);

            Assert.IsFalse(result.GetIsSuccess());
        }

        // LG05: a deactivated account -> can't log in
        [TestMethod, TestCategory("Database")]
        public async Task LG05_Login_InactiveAccount_Failed()
        {
            string username = await V06TestHelpers.CreateStaffAsync("Manager", Password, false);
            StaffRepository staffRepo = new StaffRepository();
            StaffModel staff = FindByUsername(staffRepo, username);
            staff.SetIsActive(false);
            staffRepo.UpdateStaff(staff);

            ServiceResult<UserSession> result = await auth.LoginAsync(username, Password);

            Assert.IsFalse(result.GetIsSuccess());
        }

        // LG06: seed account "admin" -> can't log in, its hash is a placeholder (evidence for D20)
        [TestMethod, TestCategory("Database")]
        public async Task LG06_Login_SeedAdmin_PlaceholderHash_Failed()
        {
            ServiceResult<UserSession> result = await auth.LoginAsync("admin", Password);

            Assert.IsFalse(result.GetIsSuccess());
        }

        // LG07: must-change-password user -> can log in, but can't do anything else until they change it
        [TestMethod, TestCategory("Database")]
        public async Task LG07_MustChangePassword_BlockedUntilChanged()
        {
            string username = await V06TestHelpers.CreateStaffAsync("Manager", Password, true);
            UserSession session = (await auth.LoginAsync(username, Password)).GetValue();

            ServiceResult<bool> result = await authorisation.ValidateAsync(session, AuthorisationService.ManageEvents);

            Assert.AreEqual(ServiceErrorCodes.PasswordChangeRequired, result.GetErrorCode());
        }

        // LG08: change own password -> allowed afterwards, and the old password stops working
        [TestMethod, TestCategory("Database")]
        public async Task LG08_ChangeOwnPassword_Works()
        {
            string username = await V06TestHelpers.CreateStaffAsync("Manager", Password, true);
            UserSession session = (await auth.LoginAsync(username, Password)).GetValue();

            ServiceResult<bool> change = await auth.ChangeOwnPasswordAsync(session, Password, "N3wPassw0rd!");

            Assert.IsTrue(change.GetIsSuccess());
            Assert.IsTrue((await authorisation.ValidateAsync(session, AuthorisationService.ManageEvents)).GetIsSuccess());
            Assert.IsFalse((await auth.LoginAsync(username, Password)).GetIsSuccess());
        }

        // LG09: a Coordinator tries an Administrator-only action -> PermissionDenied
        [TestMethod, TestCategory("Database")]
        public async Task LG09_Coordinator_AdministerStaff_Denied()
        {
            string username = await V06TestHelpers.CreateStaffAsync("Coordinator", Password, false);
            UserSession session = (await auth.LoginAsync(username, Password)).GetValue();

            ServiceResult<bool> result = await authorisation.ValidateAsync(session, AuthorisationService.AdministerStaff);

            Assert.AreEqual(ServiceErrorCodes.PermissionDenied, result.GetErrorCode());
        }

        // Finds a staff member by username using the v0.4 repository
        private static StaffModel FindByUsername(StaffRepository repo, string username)
        {
            StaffModel found = null;
            repo.GetAllStaff().ForEach(entry =>
            {
                if (entry.GetValue().GetUsername() == username) found = entry.GetValue();
            });
            return found;
        }
    }
}
