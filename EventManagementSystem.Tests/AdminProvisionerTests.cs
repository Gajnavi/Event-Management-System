using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AdminSetup;
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Repositories;
    using EventManagementSystem.Security;
    using EventManagementSystem.Services;

    [TestClass]
    public class AdminProvisionerTests
    {
        private const string Placeholder = AdminProvisioner.PlaceholderHash;

        private static StaffModel Staff(string role, bool active, string hash)
        {
            return new StaffModel(99, "Test", role, "test@ems.mu", "tester", hash, active, 0, null, true);
        }

        // AP01: no account -> NotFound
        [TestMethod]
        public void AP01_CheckAccount_NoAccount_NotFound()
        {
            Assert.AreEqual(AdminProvisioner.NotFound, AdminProvisioner.CheckAccount(null));
        }

        // AP02: a Manager account -> NotAdministrator
        [TestMethod]
        public void AP02_CheckAccount_Manager_NotAdministrator()
        {
            Assert.AreEqual(AdminProvisioner.NotAdministrator, AdminProvisioner.CheckAccount(Staff("Manager", true, Placeholder)));
        }

        // AP03: a deactivated Administrator -> Inactive
        [TestMethod]
        public void AP03_CheckAccount_InactiveAdmin_Inactive()
        {
            Assert.AreEqual(AdminProvisioner.Inactive, AdminProvisioner.CheckAccount(Staff("Administrator", false, Placeholder)));
        }

        // AP04: an Administrator who already has a real password -> AlreadyProvisioned (never overwritten)
        [TestMethod]
        public void AP04_CheckAccount_RealPassword_AlreadyProvisioned()
        {
            Assert.AreEqual(AdminProvisioner.AlreadyProvisioned,
                AdminProvisioner.CheckAccount(Staff("Administrator", true, "PBKDF2-SHA256$1000$abc$def")));
        }

        // AP05: an active Administrator with the placeholder -> can be provisioned
        [TestMethod]
        public void AP05_CheckAccount_PlaceholderAdmin_Provisionable()
        {
            Assert.AreEqual(AdminProvisioner.Provisioned, AdminProvisioner.CheckAccount(Staff("Administrator", true, Placeholder)));
        }

        // AP06: provision a new placeholder Administrator -> can log in, but must change the password first
        [TestMethod, TestCategory("Database")]
        public async Task AP06_Provision_ThenLogin_MustChangePassword()
        {
            string username = await CreatePlaceholderAdminAsync();
            AdminProvisioner provisioner = new AdminProvisioner(new AsyncStaffSecurityRepository(), V06TestHelpers.FastHasher);
            int[] status = new int[1];

            StaffModel record = await provisioner.FindProvisionableAsync(username, status);
            int result = await provisioner.ProvisionAsync(record, "Temp#Pass1");

            Assert.AreEqual(AdminProvisioner.Provisioned, result);
            AuthorisationService authorisation;
            AuthenticationService auth = V06TestHelpers.NewAuthService(out authorisation);
            ServiceResult<UserSession> login = await auth.LoginAsync(username, "Temp#Pass1");
            Assert.IsTrue(login.GetIsSuccess());
            Assert.AreEqual(ServiceErrorCodes.PasswordChangeRequired,
                (await authorisation.ValidateAsync(login.GetValue(), AuthorisationService.ManageEvents)).GetErrorCode());
        }

        // AP07: run the tool a second time on the same account -> refused, password not overwritten
        [TestMethod, TestCategory("Database")]
        public async Task AP07_ProvisionTwice_SecondTimeRefused()
        {
            string username = await CreatePlaceholderAdminAsync();
            AdminProvisioner provisioner = new AdminProvisioner(new AsyncStaffSecurityRepository(), V06TestHelpers.FastHasher);
            int[] status = new int[1];
            await provisioner.ProvisionAsync(await provisioner.FindProvisionableAsync(username, status), "Temp#Pass1");

            StaffModel again = await provisioner.FindProvisionableAsync(username, status);

            Assert.IsNull(again);
            Assert.AreEqual(AdminProvisioner.AlreadyProvisioned, status[0]);
        }

        // AP08: the refusal message tells the user nothing was changed
        [TestMethod]
        public void AP08_Describe_AlreadyProvisioned_NothingChanged()
        {
            StringAssert.Contains(AdminProvisioner.Describe(AdminProvisioner.AlreadyProvisioned), "Nothing was changed");
        }

        // Saves a new active Administrator whose password is still the seed placeholder
        private static Task<string> CreatePlaceholderAdminAsync()
        {
            string username = DbTestHelpers.Unique("adm");
            new StaffRepository().InsertStaff(new StaffModel("Test Admin", "Administrator", username + "@ems.mu", username, Placeholder));
            return Task.FromResult(username);
        }
    }
}