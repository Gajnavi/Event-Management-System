using System;
using System.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Repositories;

    // ClientRepository tests for v0.4 (13).
    // CR01-CR05 check bad input (no database needed). CR06-CR13 use the database.
    [TestClass]
    public class ClientRepositoryTests
    {
        private readonly ClientRepository repo = new ClientRepository();

        private static ClientModel NewClient()
        {
            return new ClientModel(DbTestHelpers.Unique("Client "), "57000000", null, null, "Individual");
        }

        // CR01: insert null -> error
        [TestMethod]
        public void CR01_InsertClient_Null_Throws()
        {
            TestHelpers.AssertThrows<ArgumentNullException>(() => repo.InsertClient(null));
        }

        // CR02: insert a client that already has an ID -> error
        [TestMethod]
        public void CR02_InsertClient_AlreadyHasId_Throws()
        {
            ClientModel client = new ClientModel(5, "Ali Khan", "57001234", null, null, "Individual");

            TestHelpers.AssertThrows<ArgumentException>(() => repo.InsertClient(client));
        }

        // CR03: update a client that was never saved (ID 0) -> error
        [TestMethod]
        public void CR03_UpdateClient_NotSaved_Throws()
        {
            TestHelpers.AssertThrows<ArgumentException>(() => repo.UpdateClient(NewClient()));
        }

        // CR04: get client with ID 0 -> error
        [TestMethod]
        public void CR04_GetClientById_Zero_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => repo.GetClientById(0));
        }

        // CR05: delete client with ID -1 -> error
        [TestMethod]
        public void CR05_DeleteClient_Negative_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => repo.DeleteClient(-1));
        }

        // CR06: get client 1 -> the seed client "Anjali Doorgakant"
        [TestMethod, TestCategory("Database")]
        public void CR06_GetClientById_SeedClient_Found()
        {
            ClientModel client = repo.GetClientById(1);

            Assert.IsNotNull(client);
            Assert.AreEqual("Anjali Doorgakant", client.GetFullName());
            Assert.AreEqual("Individual", client.GetClientType());
        }

        // CR07: get a client that doesn't exist -> null
        [TestMethod, TestCategory("Database")]
        public void CR07_GetClientById_Missing_ReturnsNull()
        {
            Assert.IsNull(repo.GetClientById(99999));
        }

        // CR08: insert a client -> gets an ID, and reads back the same
        [TestMethod, TestCategory("Database")]
        public void CR08_InsertClient_SavedAndReadBack()
        {
            ClientModel saved = repo.InsertClient(NewClient());

            ClientModel read = repo.GetClientById(saved.GetClientId());
            Assert.IsTrue(saved.GetClientId() > 0);
            Assert.AreEqual(saved.GetFullName(), read.GetFullName());
            Assert.IsNull(read.GetEmail());
        }

        // CR09: update a saved client's phone -> new phone is stored
        [TestMethod, TestCategory("Database")]
        public void CR09_UpdateClient_PhoneChanged()
        {
            ClientModel saved = repo.InsertClient(NewClient());
            saved.SetPhone("59998888");

            Assert.IsTrue(repo.UpdateClient(saved));
            Assert.AreEqual("59998888", repo.GetClientById(saved.GetClientId()).GetPhone());
        }

        // CR10: delete a client with no events -> deleted
        [TestMethod, TestCategory("Database")]
        public void CR10_DeleteClient_NoEvents_Deleted()
        {
            ClientModel saved = repo.InsertClient(NewClient());

            Assert.IsTrue(repo.DeleteClient(saved.GetClientId()));
            Assert.IsNull(repo.GetClientById(saved.GetClientId()));
        }

        // CR11: delete client 1, who has events -> refused, client still there
        [TestMethod, TestCategory("Database")]
        public void CR11_DeleteClient_HasEvents_Refused()
        {
            Assert.IsFalse(repo.DeleteClient(1));
            Assert.IsNotNull(repo.GetClientById(1));
        }

        // CR12: get all clients -> at least the 4 seed clients, stored in our HashTable
        [TestMethod, TestCategory("Database")]
        public void CR12_GetAllClients_ReturnsSeedClients()
        {
            HashTable<int, ClientModel> clients = repo.GetAllClients();

            Assert.IsTrue(clients.GetCount() >= 4);
            Assert.IsTrue(clients.Search(1));
        }

        // CR13: client type "Banana" -> the Model accepts it, but the database rejects it (evidence for D11)
        [TestMethod, TestCategory("Database")]
        public void CR13_InsertClient_InvalidType_RejectedByDatabase()
        {
            ClientModel client = new ClientModel("Test Client", "57000000", null, null, "Banana");

            TestHelpers.AssertThrows<SqlException>(() => repo.InsertClient(client));
        }
    }
}
