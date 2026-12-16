using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // Unit tests for the LinkedList in v0.2 (23 tests in total).
    // L01 to L17 test the features the LinkedList already had in v0.1.
    // L02, L18 and L19 check that defects logged from v0.1 (D04, D02, D03) are now fixed.
    // L20 to L23 test the new things added in v0.2 (ForEach and Clear).
    // DoNotParallelize = run these tests one at a time, because some of them read what is printed on screen.

    [TestClass]
    [DoNotParallelize]
    public class LinkedListTests
    {
        // Shortcut: makes a list and adds the items we give it, in that order.
        private static LinkedList<string> Build(params string[] items)
        {
            LinkedList<string> list = new LinkedList<string>();
            foreach (string item in items)
            {
                list.Insert(item);
            }
            return list;
        }

        // A small rule used to find an entry by its key.
        // It says "yes, this is the one" when the entry's key is the key we are looking for.
        private static bool KeyMatches(HashEntry<string, int> entry, string key)
        {
            return entry.GetKey() == key;
        }

        // SEARCH
        // L01: search an empty list, should say "not found"
        [TestMethod]
        public void L01_Search_EmptyList_ReturnsFalse()
        {
            LinkedList<int> list = new LinkedList<int>();

            Assert.IsFalse(list.Search(5));
        }

        // L02: search an empty list -> should print nothing on screen
        [TestMethod]
        public void L02_Search_EmptyList_PrintsNothing()
        {
            LinkedList<int> list = new LinkedList<int>();

            // Run Search and catch anything it prints
            string output = TestHelpers.CaptureConsole(() => list.Search(5));

            // Nothing should have been printed
            Assert.AreEqual(string.Empty, output);
        }

        // L03: add one item, then search for it, should be found
        [TestMethod]
        public void L03_Insert_SingleItem_SearchFindsIt()
        {
            LinkedList<string> list = Build("Concert");

            Assert.IsTrue(list.Search("Concert"));
        }

        // L04: search for something we never added, should not be found
        [TestMethod]
        public void L04_Search_MissingItem_ReturnsFalse()
        {
            LinkedList<string> list = Build("Concert", "Workshop");

            Assert.IsFalse(list.Search("Wedding"));
        }

        // L05: add 4 items, all 4 should be found
        [TestMethod]
        public void L05_Insert_MultipleItems_AllFound()
        {
            LinkedList<string> list = Build("A", "B", "C", "D");

            Assert.IsTrue(list.Search("A"));
            Assert.IsTrue(list.Search("B"));
            Assert.IsTrue(list.Search("C"));
            Assert.IsTrue(list.Search("D"));
        }

        // DELETE
        // L06: delete from an empty list, should return false and not crash
        [TestMethod]
        public void L06_Delete_EmptyList_ReturnsFalse()
        {
            LinkedList<string> list = new LinkedList<string>();

            Assert.IsFalse(list.Delete("A"));
        }

        // L07: delete the FIRST item, only that one is removed, the rest stay
        [TestMethod]
        public void L07_Delete_Head_RemovesOnlyHead()
        {
            LinkedList<string> list = Build("A", "B", "C");

            Assert.IsTrue(list.Delete("A"));   // A is deleted
            Assert.IsFalse(list.Search("A"));  // A is gone
            Assert.IsTrue(list.Search("B"));   // B is still there
            Assert.IsTrue(list.Search("C"));   // C is still there
        }

        // L08: delete a MIDDLE item, the items before and after it stay connected
        [TestMethod]
        public void L08_Delete_Middle_KeepsNeighbours()
        {
            LinkedList<string> list = Build("A", "B", "C");

            Assert.IsTrue(list.Delete("B"));   // B is deleted
            Assert.IsFalse(list.Search("B"));  // B is gone
            Assert.IsTrue(list.Search("A"));   // A is still there
            Assert.IsTrue(list.Search("C"));   // C is still there
        }

        // L09: delete the LAST item, it is removed, the rest stay
        [TestMethod]
        public void L09_Delete_Last_RemovesIt()
        {
            LinkedList<string> list = Build("A", "B", "C");

            Assert.IsTrue(list.Delete("C"));   // C is deleted
            Assert.IsFalse(list.Search("C"));  // C is gone
            Assert.IsTrue(list.Search("B"));   // B is still there
        }

        // L10: delete something that is not in the list, returns false, nothing changes
        [TestMethod]
        public void L10_Delete_MissingItem_ReturnsFalse()
        {
            LinkedList<string> list = Build("A", "B");

            Assert.IsFalse(list.Delete("Z"));  // Z was never there
            Assert.IsTrue(list.Search("A"));   // A is untouched
            Assert.IsTrue(list.Search("B"));   // B is untouched
        }

        // L11: list is A, B, A. Delete "A", only the FIRST A is removed, so the list is B, A
        [TestMethod]
        public void L11_Delete_Duplicate_RemovesFirstOnly()
        {
            LinkedList<string> list = Build("A", "B", "A");

            Assert.IsTrue(list.Delete("A"));
            string output = TestHelpers.CaptureConsole(() => list.Display());
            CollectionAssert.AreEqual(new[] { "B", "A" }, TestHelpers.Lines(output));
        }

        // DISPLAY
        // L12: display an empty list, should print "List is empty!"
        [TestMethod]
        public void L12_Display_EmptyList_PrintsEmptyMessage()
        {
            LinkedList<string> list = new LinkedList<string>();

            string output = TestHelpers.CaptureConsole(() => list.Display());

            StringAssert.Contains(output, "List is empty!");
        }

        // L13: display a list, items are printed in the same order they were added
        [TestMethod]
        public void L13_Display_PrintsInInsertionOrder()
        {
            LinkedList<string> list = Build("First", "Second", "Third");

            string output = TestHelpers.CaptureConsole(() => list.Display());

            CollectionAssert.AreEqual(new[] { "First", "Second", "Third" }, TestHelpers.Lines(output));
        }

        // TRYFIND(find an entry by its key)
        // L14: look for key "K2", found, and its value is 20
        [TestMethod]
        public void L14_TryFind_Found_ReturnsTrueAndItem()
        {
            LinkedList<HashEntry<string, int>> list = new LinkedList<HashEntry<string, int>>();
            list.Insert(new HashEntry<string, int>("K1", 10));
            list.Insert(new HashEntry<string, int>("K2", 20));

            HashEntry<string, int> result;
            bool found = list.TryFind<string>("K2", KeyMatches, out result);

            Assert.IsTrue(found);
            Assert.AreEqual(20, result.GetValue());
        }

        // L15: look for a key that does not exist, not found, and result is empty (null)
        [TestMethod]
        public void L15_TryFind_NotFound_ReturnsFalseAndDefault()
        {
            LinkedList<HashEntry<string, int>> list = new LinkedList<HashEntry<string, int>>();
            list.Insert(new HashEntry<string, int>("K1", 10));

            HashEntry<string, int> result;
            bool found = list.TryFind<string>("K9", KeyMatches, out result);

            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        // DELETEKEY (delete an entry using its key)

        // L16: delete the middle entry "K2" by its key, K2 is gone, K3 is still there
        [TestMethod]
        public void L16_DeleteByKey_Middle_RemovesEntry()
        {
            LinkedList<HashEntry<string, int>> list = new LinkedList<HashEntry<string, int>>();
            list.Insert(new HashEntry<string, int>("K1", 10));
            list.Insert(new HashEntry<string, int>("K2", 20));
            list.Insert(new HashEntry<string, int>("K3", 30));

            bool deleted = list.DeleteByKey<string>("K2", KeyMatches);

            // "ignored" is only here because TryFind needs somewhere to put its result
            HashEntry<string, int> ignored;
            Assert.IsTrue(deleted);
            Assert.IsFalse(list.TryFind<string>("K2", KeyMatches, out ignored));  // K2 is gone
            Assert.IsTrue(list.TryFind<string>("K3", KeyMatches, out ignored));   // K3 is still there
        }

        // L17: delete using a key that does not exist, returns false
        [TestMethod]
        public void L17_DeleteByKey_Missing_ReturnsFalse()
        {
            LinkedList<HashEntry<string, int>> list = new LinkedList<HashEntry<string, int>>();
            list.Insert(new HashEntry<string, int>("K1", 10));

            Assert.IsFalse(list.DeleteByKey<string>("K9", KeyMatches));
        }

        // null comparer

        // L18: call TryFind without a rule (null), should give a clear ArgumentNullException error
        [TestMethod]
        public void L18_TryFind_NullComparer_ThrowsArgumentNull()
        {
            LinkedList<string> list = Build("A");
            string result;

            TestHelpers.AssertThrows<ArgumentNullException>(() => list.TryFind<string>("A", null, out result));
        }

        // L19: call DeleteByKey without a rule (null), should give a clear ArgumentNullException error
        [TestMethod]
        public void L19_DeleteByKey_NullComparer_ThrowsArgumentNull()
        {
            LinkedList<string> list = Build("A");

            TestHelpers.AssertThrows<ArgumentNullException>(() => list.DeleteByKey<string>("A", null));
        }

        // foreach, do something for each item
        // L20: go through A, B, C and join them together, should give "ABC" (every item, in order)
        [TestMethod]
        public void L20_ForEach_VisitsEveryItemInOrder()
        {
            LinkedList<string> list = Build("A", "B", "C");
            string visited = "";

            list.ForEach(item => visited += item);

            Assert.AreEqual("ABC", visited);
        }

        // L21: ForEach on an empty list, nothing should happen at all
        [TestMethod]
        public void L21_ForEach_EmptyList_ActionNeverCalled()
        {
            LinkedList<string> list = new LinkedList<string>();
            int calls = 0;

            list.ForEach(item => calls++);

            Assert.AreEqual(0, calls);
        }

        // L22: ForEach with no action (null), should give a clear ArgumentNullException error
        [TestMethod]
        public void L22_ForEach_NullAction_ThrowsArgumentNull()
        {
            LinkedList<string> list = Build("A");

            TestHelpers.AssertThrows<ArgumentNullException>(() => list.ForEach(null));
        }

        // clear, empty whole list

        // L23: clear the list, everything is gone, and we can still add new items afterwards
        [TestMethod]
        public void L23_Clear_EmptiesListAndListIsReusable()
        {
            LinkedList<string> list = Build("A", "B", "C");

            list.Clear();

            Assert.IsFalse(list.Search("A"));  // A is gone
            Assert.IsFalse(list.Search("C"));  // C is gone

            list.Insert("D");                  // add something new
            Assert.IsTrue(list.Search("D"));   // and it works
        }
    }
}
