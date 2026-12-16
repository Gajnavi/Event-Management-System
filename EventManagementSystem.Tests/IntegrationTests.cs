using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // INTEGRATION TESTS for v0.2 (7 tests)
    // HashTable + LinkedList + HashEntry working together.
    // A small starting capacity causes collisions (several keys in one bucket's linked list) AND forces the table to resize many times, so these tests check chaining and resizing together.
    [TestClass]
    public class IntegrationTests
    {
        // I01: 100 keys starting from capacity 1 - every one is still retrievable with the right value
        [TestMethod]
        public void I01_SmallTable_100Keys_AllRetrievable()
        {
            HashTable<int, string> table = new HashTable<int, string>(1);
            for (int i = 0; i < 100; i++)
            {
                Assert.IsTrue(table.Insert(i, "Event " + i));
            }

            for (int i = 0; i < 100; i++)
            {
                string value;
                Assert.IsTrue(table.TryGetValue(i, out value));
                Assert.AreEqual("Event " + i, value);
            }
        }

        // I02: delete a key from the middle - the others remain
        [TestMethod]
        public void I02_SmallTable_DeleteMiddle_OthersRemain()
        {
            HashTable<string, string> table = new HashTable<string, string>(1);
            table.Insert("A", "1");
            table.Insert("B", "2");
            table.Insert("C", "3");

            Assert.IsTrue(table.Delete("B"));
            Assert.IsFalse(table.Search("B"));
            Assert.IsTrue(table.Search("A"));
            Assert.IsTrue(table.Search("C"));
        }

        // I03: delete the first key added - the others remain
        [TestMethod]
        public void I03_SmallTable_DeleteFirst_OthersRemain()
        {
            HashTable<string, string> table = new HashTable<string, string>(1);
            table.Insert("A", "1");
            table.Insert("B", "2");
            table.Insert("C", "3");

            Assert.IsTrue(table.Delete("A"));
            Assert.IsFalse(table.Search("A"));
            Assert.IsTrue(table.Search("B"));
            Assert.IsTrue(table.Search("C"));
        }

        // I04: full lifecycle of one record - insert, read, update, read, delete, read
        [TestMethod]
        public void I04_FullLifecycle_InsertUpdateDelete()
        {
            HashTable<string, string> table = new HashTable<string, string>(7);
            string value;

            Assert.IsTrue(table.Insert("EVT001", "Concert"));
            Assert.IsTrue(table.TryGetValue("EVT001", out value));
            Assert.AreEqual("Concert", value);

            Assert.IsTrue(table.Update("EVT001", "Rock Concert"));
            Assert.IsTrue(table.TryGetValue("EVT001", out value));
            Assert.AreEqual("Rock Concert", value);

            Assert.IsTrue(table.Delete("EVT001"));
            Assert.IsFalse(table.TryGetValue("EVT001", out value));
        }

        // I05: updating one key does not touch the other keys
        [TestMethod]
        public void I05_SmallTable_UpdateOneKey_OthersUnchanged()
        {
            HashTable<string, int> table = new HashTable<string, int>(1);
            table.Insert("A", 1);
            table.Insert("B", 2);
            table.Insert("C", 3);

            table.Update("B", 99);

            int a, b, c;
            table.TryGetValue("A", out a);
            table.TryGetValue("B", out b);
            table.TryGetValue("C", out c);
            Assert.AreEqual(1, a);
            Assert.AreEqual(99, b);
            Assert.AreEqual(3, c);
        }

        // I06: after many resizes, deleting half the keys leaves exactly the other half
        [TestMethod]
        public void I06_ResizeThenDeleteHalf_RemainingCorrect()
        {
            HashTable<int, int> table = new HashTable<int, int>(1);
            for (int i = 0; i < 50; i++)
            {
                table.Insert(i, i);
            }

            for (int i = 0; i < 50; i += 2)
            {
                Assert.IsTrue(table.Delete(i));   // delete the even keys
            }

            Assert.AreEqual(25, table.GetCount());
            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(i % 2 == 1, table.Search(i));   // odd keys still there, even keys gone
            }
        }

        // I07 : GetAllValues reflects updates made after resizing
        [TestMethod]
        public void I07_UpdateAfterResize_GetAllValuesShowsNewValue()
        {
            HashTable<string, int> table = new HashTable<string, int>(2);
            table.Insert("A", 1);
            table.Insert("B", 2);
            table.Insert("C", 3);   // causes resizes along the way

            table.Update("B", 20);

            int[] values = table.GetAllValues();
            Array.Sort(values);
            CollectionAssert.AreEqual(new[] { 1, 3, 20 }, values);
        }
    }
}
