using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;

    // Concurrency tests for v0.5 (3): many async requests running at the same time.
    // These are integration tests: async repositories + SQL Server + our HashTable.
    [TestClass]
    public class AsyncConcurrencyTests
    {
        // CC01: 20 reads of client 1 at the same time -> all 20 return the right client
        [TestMethod, TestCategory("Database")]
        public async Task CC01_TwentyParallelReads_AllCorrect()
        {
            AsyncClientRepository repo = new AsyncClientRepository();
            Task<ClientModel>[] reads = new Task<ClientModel>[20];

            for (int i = 0; i < reads.Length; i++)
            {
                reads[i] = repo.GetClientByIdAsync(1);
            }
            ClientModel[] results = await Task.WhenAll(reads);

            foreach (ClientModel client in results)
            {
                Assert.AreEqual("Anjali Doorgakant", client.GetFullName());
            }
        }

        // CC02: 10 inserts at the same time -> 10 different IDs (checked with our HashTable)
        [TestMethod, TestCategory("Database")]
        public async Task CC02_TenParallelInserts_AllGetDifferentIds()
        {
            AsyncClientRepository repo = new AsyncClientRepository();
            Task<ClientModel>[] inserts = new Task<ClientModel>[10];

            for (int i = 0; i < inserts.Length; i++)
            {
                inserts[i] = repo.InsertClientAsync(
                    new ClientModel(DbTestHelpers.Unique("Parallel "), "57000000", null, null, "Individual"));
            }
            ClientModel[] saved = await Task.WhenAll(inserts);

            HashTable<int, ClientModel> ids = new HashTable<int, ClientModel>(16);
            foreach (ClientModel client in saved)
            {
                ids.Insert(client.GetClientId(), client);   // a repeated ID would be refused
            }
            Assert.AreEqual(10, ids.GetCount());
        }

        // CC03: load all six tables at the same time -> every one returns its seed data
        [TestMethod, TestCategory("Database")]
        public async Task CC03_AllRepositoriesInParallel_AllReturnData()
        {
            Task<HashTable<int, ClientModel>> clients = new AsyncClientRepository().GetAllClientsAsync();
            Task<HashTable<int, EventModel>> events = new AsyncEventRepository().GetAllEventsAsync();
            Task<HashTable<int, StaffModel>> staff = new AsyncStaffRepository().GetAllStaffAsync();
            Task<HashTable<int, VendorModel>> vendors = new AsyncVendorRepository().GetAllVendorsAsync();
            Task<HashTable<int, VenueModel>> venues = new AsyncVenueRepository().GetAllVenuesAsync();
            Task<LinkedList<EventVendorModel>> links = new AsyncEventVendorRepository().GetAllEventVendorsAsync();

            await Task.WhenAll(clients, events, staff, vendors, venues, links);

            Assert.IsTrue(clients.Result.GetCount() >= 4);
            Assert.IsTrue(events.Result.GetCount() >= 5);
            Assert.IsTrue(staff.Result.GetCount() >= 3);
            Assert.IsTrue(vendors.Result.GetCount() >= 4);
            Assert.IsTrue(venues.Result.GetCount() >= 3);
            Assert.IsTrue(DbTestHelpers.Count(links.Result) >= 6);
        }
    }
}
