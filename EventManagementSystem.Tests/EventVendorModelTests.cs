using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // EventVendorModel tests for v0.3.1 (3).
    // Links one event to one vendor. Both IDs must be above 0.
    [TestClass]
    public class EventVendorModelTests
    {
        // EVV01: event 5 + vendor 9 - both saved
        [TestMethod]
        public void EVV01_Constructor_ValidIds_Saved()
        {
            EventVendorModel link = new EventVendorModel(5, 9);

            Assert.AreEqual(5, link.GetEventId());
            Assert.AreEqual(9, link.GetVendorId());
        }

        // EVV02: event ID 0 - error
        [TestMethod]
        public void EVV02_Constructor_ZeroEventId_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => new EventVendorModel(0, 9));
        }

        // EVV03: vendor ID -1 - error
        [TestMethod]
        public void EVV03_Constructor_NegativeVendorId_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => new EventVendorModel(5, -1));
        }
    }
}
