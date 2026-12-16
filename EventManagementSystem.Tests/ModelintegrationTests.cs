using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // Integration tests for v0.3.1 (4): Models stored in the HashTable.
    // Checks the new Model classes work with the data structures from v0.2.
    [TestClass]
    public class ModelIntegrationTests
    {
        private static readonly DateTime Date = new DateTime(2027, 3, 20);

        // MI01: store 3 clients by ID - client 2 comes back with the right name
        [TestMethod]
        public void MI01_ClientsInHashTable_RetrievedById()
        {
            HashTable<int, ClientModel> clients = new HashTable<int, ClientModel>(8);
            clients.Insert(1, new ClientModel(1, "Ali", "570001", null, null, "Individual"));
            clients.Insert(2, new ClientModel(2, "Bea", "570002", null, null, "Corporate"));
            clients.Insert(3, new ClientModel(3, "Cal", "570003", null, null, "Individual"));

            ClientModel found;
            Assert.IsTrue(clients.TryGetValue(2, out found));
            Assert.AreEqual("Bea", found.GetFullName());
        }

        // MI02: change an event after reading it from the table - the table sees the change
        [TestMethod]
        public void MI02_EventChangedAfterRetrieval_TableSeesChange()
        {
            HashTable<int, EventModel> events = new HashTable<int, EventModel>(8);
            events.Insert(1, new EventModel(1, 2, 3, "Spring Gala", "Corporate Event", null, null, Date, 150));

            EventModel ev;
            events.TryGetValue(1, out ev);
            ev.SetGuestCount(200);

            EventModel again;
            events.TryGetValue(1, out again);
            Assert.AreEqual(200, again.GetGuestCount());
        }

        // MI03: 500 events in a small table (many resizes) - count 500, guest total correct
        [TestMethod]
        public void MI03_500Events_CountAndValuesCorrect()
        {
            HashTable<int, EventModel> events = new HashTable<int, EventModel>(4);
            for (int i = 1; i <= 500; i++)
            {
                events.Insert(i, new EventModel(1, 1, 1, "Event " + i, "Birthday", null, null, Date, i));
            }

            int totalGuests = 0;
            foreach (EventModel ev in events.GetAllValues())
            {
                totalGuests += ev.GetGuestCount();
            }

            Assert.AreEqual(500, events.GetCount());
            Assert.AreEqual(125250, totalGuests);   
        }

        // MI04: event-vendor links - every linked event and vendor exists in its table
        [TestMethod]
        public void MI04_EventVendorLinks_PointToStoredRecords()
        {
            HashTable<int, EventModel> events = new HashTable<int, EventModel>(8);
            HashTable<int, VendorModel> vendors = new HashTable<int, VendorModel>(8);
            events.Insert(1, new EventModel(1, 2, 3, "Spring Gala", "Corporate Event", null, null, Date, 150));
            vendors.Insert(10, new VendorModel(10, "Tasty Bites", "Catering", null, null, null, null, true));
            vendors.Insert(11, new VendorModel(11, "DJ Max", "Music", null, null, null, null, true));

            EventVendorModel[] links = { new EventVendorModel(1, 10), new EventVendorModel(1, 11) };

            foreach (EventVendorModel link in links)
            {
                Assert.IsTrue(events.Search(link.GetEventId()));
                Assert.IsTrue(vendors.Search(link.GetVendorId()));
            }
        }
    }
}
