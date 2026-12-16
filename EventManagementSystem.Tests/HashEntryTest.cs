using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{

    // UNIT TESTS - HashEntry<TKey, TValue> (4 tests)
    [TestClass]
    public class HashEntryTests
    {
        // E01: constructor stores the key
        [TestMethod]
        public void E01_Constructor_StoresKey()
        {
            HashEntry<string, int> entry = new HashEntry<string, int>("EVT001", 100);

            Assert.AreEqual("EVT001", entry.GetKey());
        }

        // E02: constructor stores the value
        [TestMethod]
        public void E02_Constructor_StoresValue()
        {
            HashEntry<string, int> entry = new HashEntry<string, int>("EVT001", 100);

            Assert.AreEqual(100, entry.GetValue());
        }

        // E03: SetValue changes the value
        [TestMethod]
        public void E03_SetValue_UpdatesValue()
        {
            HashEntry<string, int> entry = new HashEntry<string, int>("EVT001", 100);

            entry.SetValue(250);

            Assert.AreEqual(250, entry.GetValue());
        }

        // E04: SetValue must never change the key
        [TestMethod]
        public void E04_SetValue_DoesNotChangeKey()
        {
            HashEntry<string, int> entry = new HashEntry<string, int>("EVT001", 100);

            entry.SetValue(250);

            Assert.AreEqual("EVT001", entry.GetKey());
        }
    }
}