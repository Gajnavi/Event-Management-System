using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Security;
    using EventManagementSystem.Services;

    // Performance tests for v0.9 (P01-P10).
    // The linked list sizes stop at 30,000 because building a bigger list with Insert takes too long
    [TestClass]
    [DoNotParallelize]
    public class PerformanceTests
    {
        public TestContext TestContext { get; set; }

        private static readonly int[] TableSizes = { 1000, 10000, 100000 };
        private static readonly int[] ListSizes = { 1000, 10000, 30000 };
        private const int Lookups = 1000;

        // Runs the action once to warm up then times a second run.
        private static double TimeMs(Action action)
        {
            action();
            Stopwatch watch = Stopwatch.StartNew();
            action();
            watch.Stop();
            return watch.Elapsed.TotalMilliseconds;
        }

        // Same idea for code that has to start from a fresh copy each time 
        private static double TimeMs(Action setup, Action action)
        {
            setup(); action();
            setup();
            Stopwatch watch = Stopwatch.StartNew();
            action();
            watch.Stop();
            return watch.Elapsed.TotalMilliseconds;
        }

        private void Report(string id, int n, string what, double ms)
        {
            TestContext.WriteLine("{0}  n = {1,7:N0}   {2}: {3,10:N3} ms", id, n, what, ms);
        }

        private static HashTable<int, int> FilledTable(int n)
        {
            HashTable<int, int> table = new HashTable<int, int>(16);
            for (int i = 0; i < n; i++) { table.Insert(i, i); }
            return table;
        }

        private static LinkedList<int> FilledList(int n)
        {
            LinkedList<int> list = new LinkedList<int>();
            for (int i = 0; i < n; i++) { list.Insert(i); }
            return list;
        }

        // P01: add n new keys to a table that starts at size 1, so it has to resize many times.
        [TestMethod, TestCategory("Performance")]
        public void P01_HashTable_Insert()
        {
            foreach (int n in TableSizes)
            {
                HashTable<int, int> table = null;
                double ms = TimeMs(
                    () => table = new HashTable<int, int>(1),
                    () => { for (int i = 0; i < n; i++) { table.Insert(i, i); } });

                Report("P01", n, "add n keys (total)", ms);
                Assert.AreEqual(n, table.GetCount());
            }
        }

        // P02: 1,000 searches for keys that exist.
        // Expected O(1) average -> time stays about the same as n grows.
        [TestMethod, TestCategory("Performance")]
        public void P02_HashTable_Search_Found()
        {
            foreach (int n in TableSizes)
            {
                HashTable<int, int> table = FilledTable(n);
                int found = 0;
                double ms = TimeMs(() =>
                {
                    found = 0;
                    for (int i = 0; i < Lookups; i++) { if (table.Search(i * (n / Lookups))) { found++; } }
                });

                Report("P02", n, "1,000 searches, key exists", ms);
                Assert.AreEqual(Lookups, found);
            }
        }

        // P03: 1,000 searches for keys that are not in the table.
        // Expected O(1) average -> about the same as P02.
        [TestMethod, TestCategory("Performance")]
        public void P03_HashTable_Search_Missing()
        {
            foreach (int n in TableSizes)
            {
                HashTable<int, int> table = FilledTable(n);
                int found = 0;
                double ms = TimeMs(() =>
                {
                    found = 0;
                    for (int i = 0; i < Lookups; i++) { if (table.Search(n + i)) { found++; } }
                });

                Report("P03", n, "1,000 searches, key missing", ms);
                Assert.AreEqual(0, found);
            }
        }

        // P04: delete 1,000 keys.
        // Expected O(1) average -> time stays about the same as n grows.
        [TestMethod, TestCategory("Performance")]
        public void P04_HashTable_Delete()
        {
            foreach (int n in TableSizes)
            {
                HashTable<int, int> table = null;
                double ms = TimeMs(
                    () => table = FilledTable(n),
                    () => { for (int i = 0; i < Lookups; i++) { table.Delete(i); } });

                Report("P04", n, "1,000 deletes", ms);
                Assert.AreEqual(n - Lookups, table.GetCount());
            }
        }

        // P05: search the linked list for its LAST item (the worst case), 100 times.
        // Expected O(n) -> time grows about 10x when n grows 10x.
        [TestMethod, TestCategory("Performance")]
        public void P05_LinkedList_Search_WorstCase()
        {
            foreach (int n in ListSizes)
            {
                LinkedList<int> list = FilledList(n);
                bool found = false;
                double ms = TimeMs(() => { for (int i = 0; i < 100; i++) { found = list.Search(n - 1); } });

                Report("P05", n, "100 searches for the last item", ms);
                Assert.IsTrue(found);
            }
        }

        // P06: build a linked list of n items with Insert (each Insert walks to the end - D08).
        // Expected O(n) per add, O(n^2) in total -> about 100x when n grows 10x.
        [TestMethod, TestCategory("Performance")]
        public void P06_LinkedList_Insert()
        {
            foreach (int n in ListSizes)
            {
                LinkedList<int> list = null;
                double ms = TimeMs(
                    () => list = new LinkedList<int>(),
                    () => { for (int i = 0; i < n; i++) { list.Insert(i); } });

                Report("P06", n, "add n items (total)", ms);
                Assert.IsTrue(list.Search(n - 1));
            }
        }

        // P07: the same 1,000 searches in the hash table and in the linked list, side by side.
        // Expected O(1) vs O(n) -> the gap gets wider as n grows. This is the evidence for the hash table.
        // The only check: at the biggest size the hash table must be faster.
        [TestMethod, TestCategory("Performance")]
        public void P07_HashTable_vs_LinkedList_Search()
        {
            double lastTable = 0, lastList = 0;
            foreach (int n in ListSizes)
            {
                HashTable<int, int> table = FilledTable(n);
                LinkedList<int> list = FilledList(n);

                double tableMs = TimeMs(() => { for (int i = 0; i < Lookups; i++) { table.Search(i * (n / Lookups)); } });
                double listMs = TimeMs(() => { for (int i = 0; i < Lookups; i++) { list.Search(i * (n / Lookups)); } });

                Report("P07", n, "1,000 searches, hash table", tableMs);
                Report("P07", n, "1,000 searches, linked list", listMs);
                lastTable = tableMs; lastList = listMs;
            }

            Assert.IsTrue(lastTable < lastList, "At 30,000 items the hash table should search faster than the linked list.");
        }

        // P08: GetAllValues copies every value out in one pass.
        // Expected O(n) -> time grows about 10x when n grows 10x.
        [TestMethod, TestCategory("Performance")]
        public void P08_HashTable_GetAllValues()
        {
            foreach (int n in TableSizes)
            {
                HashTable<int, int> table = FilledTable(n);
                int[] values = null;
                double ms = TimeMs(() => values = table.GetAllValues());

                Report("P08", n, "GetAllValues", ms);
                Assert.AreEqual(n, values.Length);
            }
        }

        // ---------- Database (reset the database first: schema.sql then seed_data.sql) ----------

        private async Task<UserSession> LogInAsync()
        {
            AuthorisationService authorisation;
            AuthenticationService auth = V06TestHelpers.NewAuthService(out authorisation);
            string username = await V06TestHelpers.CreateStaffAsync("Coordinator", "Passw0rd!", false);
            return (await auth.LoginAsync(username, "Passw0rd!")).GetValue();
        }

        private static EventService NewEventService()
        {
            Clock clock = new Clock();
            AuthorisationService authorisation = new AuthorisationService(new AsyncStaffSecurityRepository(), clock);
            return new EventService(new AsyncEventRepository(), new AsyncEventVendorRepository(),
                new AsyncVenueRepository(), new AsyncBookingRepository(), authorisation, clock);
        }

        private static async Task<double> TimeMsAsync(Func<Task> action)
        {
            await action();
            Stopwatch watch = Stopwatch.StartNew();
            await action();
            watch.Stop();
            return watch.Elapsed.TotalMilliseconds;
        }

        // P09: load every event through EventService, then add 1,000 events and load again.
        // Expected O(n) rows -> the second load is slower, but both should be well under a second.
        // Note: this adds 1,000 test events to the database, so reset the database afterwards.
        [TestMethod, TestCategory("Performance"), TestCategory("Database")]
        public async Task P09_Database_LoadAllEvents()
        {
            UserSession session = await LogInAsync();
            EventService events = NewEventService();
            int before = 0, after = 0;

            double firstMs = await TimeMsAsync(async () =>
                before = DbTestHelpers.Count((await events.GetEventsAsync(session, null, null, null)).GetValue()));
            Report("P09", before, "load all events", firstMs);

            int venue = V08TestHelpers.NewVenue(500);
            DateTime day = V08TestHelpers.FutureDay();
            for (int i = 0; i < 1000; i++) { V08TestHelpers.NewEvent(1, venue, day, "Enquiry"); }

            double secondMs = await TimeMsAsync(async () =>
                after = DbTestHelpers.Count((await events.GetEventsAsync(session, null, null, null)).GetValue()));
            Report("P09", after, "load all events (+1,000)", secondMs);

            Assert.AreEqual(before + 1000, after);
        }

        // P10: the v0.8 recommendation features: suitable venues for a date, and staff workloads.
        // Expected well under a second each.
        [TestMethod, TestCategory("Performance"), TestCategory("Database")]
        public async Task P10_Database_Recommendations()
        {
            UserSession session = await LogInAsync();
            Clock clock = new Clock();
            AuthorisationService authorisation = new AuthorisationService(new AsyncStaffSecurityRepository(), clock);
            AsyncBookingRepository booking = new AsyncBookingRepository();
            EventService events = new EventService(new AsyncEventRepository(), new AsyncEventVendorRepository(),
                new AsyncVenueRepository(), booking, authorisation, clock);
            RecommendationService service = new RecommendationService(
                new StaffService(new AsyncStaffRepository(), new AsyncStaffSecurityRepository(), authorisation, V06TestHelpers.FastHasher),
                events, new VenueService(new AsyncVenueRepository(), booking, authorisation), clock);
            DateTime day = V08TestHelpers.FutureDay();

            bool venuesOk = false, staffOk = false;
            double venuesMs = await TimeMsAsync(async () =>
                venuesOk = (await service.FindSuitableVenuesAsync(session, day, 50)).GetIsSuccess());
            double staffMs = await TimeMsAsync(async () =>
                staffOk = (await service.GetStaffWorkloadsAsync(session)).GetIsSuccess());

            Report("P10", 0, "find suitable venues", venuesMs);
            Report("P10", 0, "staff workloads", staffMs);
            Assert.IsTrue(venuesOk && staffOk);
        }
    }
}