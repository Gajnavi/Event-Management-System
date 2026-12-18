using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Security;
    using EventManagementSystem.Services;

    // Service layer tests for v0.6 (6). All use the database.
    // The services check login, then the rules, then save. Each test logs in as a new Manager.
    [TestClass]
    public class ServiceLayerTests
    {
        private AuthorisationService authorisation;
        private UserSession session;

        [TestInitialize]
        public async Task Setup()
        {
            AuthenticationService auth = V06TestHelpers.NewAuthService(out authorisation);
            string username = await V06TestHelpers.CreateStaffAsync("Manager", "Passw0rd!", false);
            session = (await auth.LoginAsync(username, "Passw0rd!")).GetValue();
        }

        private ClientService Clients()
        {
            return new ClientService(new AsyncClientRepository(), authorisation);
        }

        private EventService Events()
        {
            return new EventService(new AsyncEventRepository(), new AsyncEventVendorRepository(),
                new AsyncVenueRepository(), new AsyncBookingRepository(), authorisation, new Clock());
        }

        // SL01: create a client while not logged in -> NotAuthenticated
        [TestMethod, TestCategory("Database")]
        public async Task SL01_CreateClient_NotLoggedIn_Refused()
        {
            ServiceResult<ClientModel> result = await Clients().CreateClientAsync(
                null, "Ali Khan", "57001234", null, null, "Individual");

            Assert.AreEqual(ServiceErrorCodes.NotAuthenticated, result.GetErrorCode());
        }

        // SL02: create a client with email "notanemail" -> ValidationFailed, nothing saved (checks fix for D15)
        [TestMethod, TestCategory("Database")]
        public async Task SL02_CreateClient_BadEmail_ValidationFailed()
        {
            ServiceResult<ClientModel> result = await Clients().CreateClientAsync(
                session, "Ali Khan", "57001234", "notanemail", null, "Individual");

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // SL03: create a valid client -> saved, with spaces removed from the phone number
        [TestMethod, TestCategory("Database")]
        public async Task SL03_CreateClient_Valid_SavedAndCleaned()
        {
            ServiceResult<ClientModel> result = await Clients().CreateClientAsync(
                session, DbTestHelpers.Unique("Client "), "+230 5712 3456", null, null, "Individual");

            Assert.IsTrue(result.GetIsSuccess());
            Assert.IsTrue(result.GetValue().GetClientId() > 0);
            Assert.AreEqual("+23057123456", result.GetValue().GetPhone());
        }

        // SL04: create an enquiry for a date in the past -> ValidationFailed
        [TestMethod, TestCategory("Database")]
        public async Task SL04_CreateEnquiry_PastDate_ValidationFailed()
        {
            ServiceResult<int> result = await Events().CreateEnquiryAsync(session, 1, 3, 1,
                "Old party", "Birthday", null, null, DateTime.Today.AddDays(-7), 20, new int[0]);

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // SL05: create an enquiry with event type "Party" -> ValidationFailed (checks fix for D11)
        [TestMethod, TestCategory("Database")]
        public async Task SL05_CreateEnquiry_InvalidType_ValidationFailed()
        {
            ServiceResult<int> result = await Events().CreateEnquiryAsync(session, 1, 3, 1,
                "Party night", "Party", null, null, DateTime.Today.AddDays(60), 20, new int[0]);

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // SL06: create a valid future enquiry -> saved with a new event ID
        [TestMethod, TestCategory("Database")]
        public async Task SL06_CreateEnquiry_Valid_Saved()
        {
            ServiceResult<int> result = await Events().CreateEnquiryAsync(session, 1, 3, 1,
                DbTestHelpers.Unique("Event "), "Birthday", null, null, DateTime.Today.AddDays(60), 20, new int[0]);

            Assert.IsTrue(result.GetIsSuccess(), result.GetMessage());
            Assert.IsTrue(result.GetValue() > 0);
        }
    }
}