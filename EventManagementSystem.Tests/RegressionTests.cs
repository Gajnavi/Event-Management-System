using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // REGRESSION TESTS (7 tests)
    // These guard the "risky" parts of the code that are easy to break in later versions.
    // Re-run the WHOLE suite after every new version from the devs.
    [TestClass]
    [DoNotParallelize]
    public class RegressionTests
    {
        // R01: keys with negative hash codes still land in a valid bucket
        [TestMethod]
        public void R01_NegativeHashCodeKeys_StoredAndRetrieved()
        {
            HashTable<int, string> table = new HashTable<int, string>(7);

            Assert.IsTrue(table.Insert(-1, "Minus one"));
            Assert.IsTrue(table.Insert(-15, "Minus fifteen"));
            Assert.IsTrue(table.Insert(int.MinValue, "Min value"));

            Assert.IsTrue(table.Search(-1));
            Assert.IsTrue(table.Search(-15));
            Assert.IsTrue(table.Search(int.MinValue));
        }

        // R02: a deleted key can be inserted again
        [TestMethod]
        public void R02_DeleteThenReinsertSameKey_Works()
        {
            HashTable<string, string> table = new HashTable<string, string>(7);
            table.Insert("EVT001", "Concert");
            table.Delete("EVT001");

            Assert.IsTrue(table.Insert("EVT001", "New Concert"));

            string value;
            table.TryGetValue("EVT001", out value);
            Assert.AreEqual("New Concert", value);
        }

        // R03: Update must change the existing entry, not add a second copy
        [TestMethod]
        public void R03_Update_DoesNotCreateDuplicateEntry()
        {
            HashTable<string, string> table = new HashTable<string, string>(7);
            table.Insert("EVT001", "Concert");
            table.Update("EVT001", "Jazz Concert");

            Assert.AreEqual(1, table.GetCount());
            Assert.IsTrue(table.Delete("EVT001"));
            Assert.IsFalse(table.Search("EVT001"));
        }

        // R04: Display on a one-item list prints that item exactly once
        [TestMethod]
        public void R04_Display_SingleItem_PrintedExactlyOnce()
        {
            LinkedList<string> list = new LinkedList<string>();
            list.Insert("Only");

            string output = TestHelpers.CaptureConsole(() => list.Display());

            CollectionAssert.AreEqual(new[] { "Only" }, TestHelpers.Lines(output));
        }

        // R05: deleting the only item empties the list, and the list can be reused
        [TestMethod]
        public void R05_DeleteOnlyItem_ListEmptyThenReusable()
        {
            LinkedList<string> list = new LinkedList<string>();
            list.Insert("A");

            Assert.IsTrue(list.Delete("A"));
            string output = TestHelpers.CaptureConsole(() => list.Display());
            StringAssert.Contains(output, "List is empty!");

            list.Insert("B");
            Assert.IsTrue(list.Search("B"));
        }

        // R06: scale check - 10,000 records inserted, all found, all deleted, count back to 0
        [TestMethod]
        public void R06_LargeDataSet_10000Records_AllOperationsCorrect()
        {
            HashTable<string, int> table = new HashTable<string, int>(16);
            const int n = 10000;

            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(table.Insert("EVT" + i, i));
            }
            Assert.AreEqual(n, table.GetCount());

            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(table.Search("EVT" + i));
            }
            for (int i = 0; i < n; i++)
            {
                Assert.IsTrue(table.Delete("EVT" + i));
            }
            Assert.AreEqual(0, table.GetCount());
        }

        // R07 (NEW v0.2): count stays correct through a mix of every operation
        [TestMethod]
        public void R07_MixedOperations_CountStaysAccurate()
        {
            HashTable<string, string> table = new HashTable<string, string>(4);

            table.Insert("A", "1");   // 1
            table.Insert("B", "2");   // 2
            table.Insert("C", "3");   // 3
            table.Insert("A", "x");   // duplicate - still 3
            table.Update("B", "22");  // update - still 3
            table.Delete("Z");        // missing - still 3
            table.Delete("A");        // 2
            table.Insert("D", "4");   // 3

            Assert.AreEqual(3, table.GetCount());
            Assert.AreEqual(3, table.GetAllValues().Length);
        }
    }
}
