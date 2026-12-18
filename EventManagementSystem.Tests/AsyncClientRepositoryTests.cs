using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Repositories;

    // AsyncClientRepository tests for v0.5 (8).
    // AC01-AC02 check bad input (no database needed). AC03-AC08 use the database.
    [TestClass]
    public class AsyncClientRepositoryTests
    {
        private readonly AsyncClientRepository repo = new AsyncClientRepository();

        private static ClientModel NewClient()
        {
            return new ClientModel(DbTestHelpers.Unique("Client "), "57000000", null, null, "Individual");
        }

        // AC01: insert null -> error
        [TestMethod]
        public async Task AC01_InsertClientAsync_Null_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentNullException>(() => repo.InsertClientAsync(null));
        }

        // AC02: get client with ID 0 -> error
        [TestMethod]
        public async Task AC02_GetClientByIdAsync_Zero_Throws()
        {
            await AsyncTestHelpers.AssertThrowsAsync<ArgumentOutOfRangeException>(() => repo.GetClientByIdAsync(0));
        }

        // AC03: async and v0.4 (non-async) versions return the same client 1
        [TestMethod, TestCategory("Database")]
        public async Task AC03_GetClientByIdAsync_SameAsSyncVersion()
        {
            ClientModel asyncClient = await repo.GetClientByIdAsync(1);
            ClientModel syncClient = new ClientRepository().GetClientById(1);

            Assert.AreEqual(syncClient.GetFullName(), asyncClient.GetFullName());
            Assert.AreEqual(syncClient.GetPhone(), asyncClient.GetPhone());
        }

        // AC04: insert a client -> gets an ID, and reads back the same
        [TestMethod, TestCategory("Database")]
        public async Task AC04_InsertClientAsync_SavedAndReadBack()
        {
            ClientModel saved = await repo.InsertClientAsync(NewClient());

            ClientModel read = await repo.GetClientByIdAsync(saved.GetClientId());
            Assert.IsTrue(saved.GetClientId() > 0);
            Assert.AreEqual(saved.GetFullName(), read.GetFullName());
        }

        // AC05: update a saved client's phone -> new phone stored
        [TestMethod, TestCategory("Database")]
        public async Task AC05_UpdateClientAsync_PhoneChanged()
        {
            ClientModel saved = await repo.InsertClientAsync(NewClient());
            saved.SetPhone("59998888");

            Assert.IsTrue(await repo.UpdateClientAsync(saved));
            Assert.AreEqual("59998888", (await repo.GetClientByIdAsync(saved.GetClientId())).GetPhone());
        }

        // AC06: delete client 1, who has events -> refused
        [TestMethod, TestCategory("Database")]
        public async Task AC06_DeleteClientAsync_HasEvents_Refused()
        {
            Assert.IsFalse(await repo.DeleteClientAsync(1));
        }

        // AC07: get all clients with a cancelled request -> cancelled
        [TestMethod, TestCategory("Database")]
        public async Task AC07_GetAllClientsAsync_Cancelled_Throws()
        {
            await AsyncTestHelpers.AssertCancelledAsync(
                () => repo.GetAllClientsAsync(AsyncTestHelpers.CancelledToken()));
        }

        // AC08: insert with a cancelled request -> cancelled, and nothing is saved
        [TestMethod, TestCategory("Database")]
        public async Task AC08_InsertClientAsync_Cancelled_NothingSaved()
        {
            ClientModel client = NewClient();

            await AsyncTestHelpers.AssertCancelledAsync(
                () => repo.InsertClientAsync(client, AsyncTestHelpers.CancelledToken()));

            bool found = false;
            (await repo.GetAllClientsAsync()).ForEach(entry =>
            {
                if (entry.GetValue().GetFullName() == client.GetFullName()) found = true;
            });
            Assert.IsFalse(found);
        }
    }
}