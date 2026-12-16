using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // HashTable tests for v0.2 (29). v0.1 could not be tested.
    // H01-H14: features from v0.1. H15-H29: new in v0.2.
    [TestClass]
    public class HashTableTests
    {
        // H01: size 0 : error
        [TestMethod]
        public void H01_Constructor_ZeroCapacity_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => new HashTable<string, string>(0));
        }

        // H02: negative size : error
        [TestMethod]
        public void H02_Constructor_NegativeCapacity_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => new HashTable<string, string>(-5));
        }

        // H03: add new key : works
        [TestMethod]
        public void H03_Insert_NewKey_ReturnsTrue()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            Assert.IsTrue(table.Insert("EVT001", "Concert"));
        }

        // H04: add same key twice : refused, first value kept
        [TestMethod]
        public void H04_Insert_DuplicateKey_ReturnsFalseAndKeepsOriginal()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("EVT001", "Concert");

            bool inserted = table.Insert("EVT001", "Wedding");

            string value;
            table.TryGetValue("EVT001", out value);
            Assert.IsFalse(inserted);
            Assert.AreEqual("Concert", value);
        }

        // H05: add with null key : error
        [TestMethod]
        public void H05_Insert_NullKey_Throws()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            TestHelpers.AssertThrows<ArgumentNullException>(() => table.Insert(null, "Concert"));
        }

        // H06: search existing key : found
        [TestMethod]
        public void H06_Search_ExistingKey_ReturnsTrue()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("EVT001", "Concert");

            Assert.IsTrue(table.Search("EVT001"));
        }

        // H07: search missing key : not found
        [TestMethod]
        public void H07_Search_MissingKey_ReturnsFalse()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("EVT001", "Concert");

            Assert.IsFalse(table.Search("EVT999"));
        }

        // H08: search null key : error
        [TestMethod]
        public void H08_Search_NullKey_Throws()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            TestHelpers.AssertThrows<ArgumentNullException>(() => table.Search(null));
        }

        // H09: read existing key : correct value
        [TestMethod]
        public void H09_TryGetValue_ExistingKey_ReturnsValue()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("EVT001", "Concert");

            string value;
            bool found = table.TryGetValue("EVT001", out value);

            Assert.IsTrue(found);
            Assert.AreEqual("Concert", value);
        }

        // H10: read missing key : false, null
        [TestMethod]
        public void H10_TryGetValue_MissingKey_ReturnsFalseAndDefault()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            string value;
            bool found = table.TryGetValue("EVT999", out value);

            Assert.IsFalse(found);
            Assert.IsNull(value);
        }

        // H11: update existing key : new value saved
        [TestMethod]
        public void H11_Update_ExistingKey_ChangesValue()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("EVT001", "Concert");

            bool updated = table.Update("EVT001", "Jazz Concert");

            string value;
            table.TryGetValue("EVT001", out value);
            Assert.IsTrue(updated);
            Assert.AreEqual("Jazz Concert", value);
        }

        // H12: update missing key : refused, not added
        [TestMethod]
        public void H12_Update_MissingKey_ReturnsFalseAndDoesNotInsert()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            bool updated = table.Update("EVT999", "Ghost Event");

            Assert.IsFalse(updated);
            Assert.IsFalse(table.Search("EVT999"));
        }

        // H13: delete existing key : gone
        [TestMethod]
        public void H13_Delete_ExistingKey_RemovesIt()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("EVT001", "Concert");

            Assert.IsTrue(table.Delete("EVT001"));
            Assert.IsFalse(table.Search("EVT001"));
        }

        // H14: delete missing key : false
        [TestMethod]
        public void H14_Delete_MissingKey_ReturnsFalse()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            Assert.IsFalse(table.Delete("EVT999"));
        }

        // H15: new table : count 0 (D05)
        [TestMethod]
        public void H15_GetCount_NewTable_IsZero()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            Assert.AreEqual(0, table.GetCount());
        }

        // H16: add 3 : count 3
        [TestMethod]
        public void H16_GetCount_AfterThreeInserts_IsThree()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("A", "1");
            table.Insert("B", "2");
            table.Insert("C", "3");

            Assert.AreEqual(3, table.GetCount());
        }

        // H17: duplicate add : count unchanged
        [TestMethod]
        public void H17_GetCount_DuplicateInsert_CountUnchanged()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("A", "1");

            table.Insert("A", "999");

            Assert.AreEqual(1, table.GetCount());
        }

        // H18: delete : count down; missing delete : unchanged
        [TestMethod]
        public void H18_GetCount_AfterDeletes_CorrectCount()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("A", "1");
            table.Insert("B", "2");

            table.Delete("A");
            Assert.AreEqual(1, table.GetCount());

            table.Delete("Z");
            Assert.AreEqual(1, table.GetCount());
        }

        // H19: size 11 : capacity 11
        [TestMethod]
        public void H19_GetCapacity_ReturnsStartingCapacity()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);

            Assert.AreEqual(11, table.GetCapacity());
        }

        // H20: size 4: 3 items stays 4, 4th item grows to 8 (D01)
        [TestMethod]
        public void H20_Resize_CapacityDoublesWhenThresholdExceeded()
        {
            HashTable<string, string> table = new HashTable<string, string>(4);
            table.Insert("A", "1");
            table.Insert("B", "2");
            table.Insert("C", "3");
            Assert.AreEqual(4, table.GetCapacity());

            table.Insert("D", "4");
            Assert.AreEqual(8, table.GetCapacity());
        }

        // H21: 20 items, several resizes : all still readable
        [TestMethod]
        public void H21_Resize_AllEntriesStillRetrievable()
        {
            HashTable<string, int> table = new HashTable<string, int>(4);

            for (int i = 0; i < 20; i++)
            {
                table.Insert("EVT" + i, i);
            }

            for (int i = 0; i < 20; i++)
            {
                int value;
                Assert.IsTrue(table.TryGetValue("EVT" + i, out value));
                Assert.AreEqual(i, value);
            }
        }

        // H22: 3 items / size 10 : load factor 0.3
        [TestMethod]
        public void H22_GetLoadFactor_IsCountDividedByCapacity()
        {
            HashTable<string, string> table = new HashTable<string, string>(10);
            table.Insert("A", "1");
            table.Insert("B", "2");
            table.Insert("C", "3");

            Assert.AreEqual(0.3, table.GetLoadFactor(), 0.0001);
        }

        // H23: 1,000 adds : never over 75% full
        [TestMethod]
        public void H23_GetLoadFactor_NeverExceedsThreshold()
        {
            HashTable<int, int> table = new HashTable<int, int>(1);

            for (int i = 0; i < 1000; i++)
            {
                table.Insert(i, i);

                Assert.IsTrue(table.GetLoadFactor() <= 0.75,
                    "Load factor was " + table.GetLoadFactor() + " after " + (i + 1) + " inserts");
            }
        }

        // H24: ForEach visits all 3, values add to 6
        [TestMethod]
        public void H24_ForEach_VisitsEveryEntryOnce()
        {
            HashTable<string, int> table = new HashTable<string, int>(11);
            table.Insert("A", 1);
            table.Insert("B", 2);
            table.Insert("C", 3);
            int visited = 0;
            int total = 0;

            table.ForEach(entry =>
            {
                visited++;
                total += entry.GetValue();
            });

            Assert.AreEqual(3, visited);
            Assert.AreEqual(6, total);
        }

        // H25: ForEach null : error
        [TestMethod]
        public void H25_ForEach_NullAction_ThrowsArgumentNull()
        {
            HashTable<string, int> table = new HashTable<string, int>(11);

            TestHelpers.AssertThrows<ArgumentNullException>(() => table.ForEach(null));
        }

        // H26: GetAllValues : 1, 2, 3 (sorted first)
        [TestMethod]
        public void H26_GetAllValues_ReturnsEveryValue()
        {
            HashTable<string, int> table = new HashTable<string, int>(11);
            table.Insert("A", 1);
            table.Insert("B", 2);
            table.Insert("C", 3);

            int[] values = table.GetAllValues();

            Array.Sort(values);

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, values);
        }

        // H27: GetAllValues on empty table : empty array
        [TestMethod]
        public void H27_GetAllValues_EmptyTable_ReturnsEmptyArray()
        {
            HashTable<string, int> table = new HashTable<string, int>(11);

            int[] values = table.GetAllValues();

            Assert.IsNotNull(values);
            Assert.AreEqual(0, values.Length);
        }

        // H28: Clear : all gone, count 0
        [TestMethod]
        public void H28_Clear_RemovesAllEntriesAndResetsCount()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("A", "1");
            table.Insert("B", "2");

            table.Clear();

            Assert.AreEqual(0, table.GetCount());
            Assert.IsFalse(table.Search("A"));
            Assert.IsFalse(table.Search("B"));
        }

        // H29: after Clear : same key can be added again
        [TestMethod]
        public void H29_Clear_TableIsReusable()
        {
            HashTable<string, string> table = new HashTable<string, string>(11);
            table.Insert("A", "1");
            table.Clear();

            Assert.IsTrue(table.Insert("A", "New"));
            Assert.AreEqual(1, table.GetCount());
        }
    }
}
