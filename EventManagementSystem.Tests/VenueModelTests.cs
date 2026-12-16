using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // VenueModel tests for v0.3.1 (8).
    // Required: name, location, capacity (above 0). New venues start active.
    [TestClass]
    public class VenueModelTests
    {
        // Helper: a venue with valid details
        private static VenueModel ValidVenue()
        {
            return new VenueModel("Grand Hall", "Port Louis", 200);
        }

        // VN01: valid details , all saved, ID 0, active by default
        [TestMethod]
        public void VN01_Constructor_ValidDetails_AllSavedAndActive()
        {
            VenueModel venue = ValidVenue();

            Assert.AreEqual(0, venue.GetVenueId());
            Assert.AreEqual("Grand Hall", venue.GetName());
            Assert.AreEqual("Port Louis", venue.GetLocation());
            Assert.AreEqual(200, venue.GetCapacity());
            Assert.IsTrue(venue.GetIsActive());
        }

        // VN02: constructor with ID and inactive , both saved
        [TestMethod]
        public void VN02_ConstructorWithId_IdAndInactiveSaved()
        {
            VenueModel venue = new VenueModel(3, "Grand Hall", "Port Louis", 200, false);

            Assert.AreEqual(3, venue.GetVenueId());
            Assert.IsFalse(venue.GetIsActive());
        }

        // VN03: negative ID , error
        [TestMethod]
        public void VN03_ConstructorWithId_NegativeId_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(
                () => new VenueModel(-1, "Grand Hall", "Port Louis", 200, true));
        }

        // VN04: empty name , error
        [TestMethod]
        public void VN04_SetName_Empty_Throws()
        {
            VenueModel venue = ValidVenue();

            TestHelpers.AssertThrows<ArgumentException>(() => venue.SetName(""));
        }

        // VN05: location exactly 100 characters , accepted (boundary)
        [TestMethod]
        public void VN05_SetLocation_100Chars_Accepted()
        {
            VenueModel venue = ValidVenue();
            string location = new string('L', 100);

            venue.SetLocation(location);

            Assert.AreEqual(location, venue.GetLocation());
        }

        // VN06: location 101 characters , error (boundary)
        [TestMethod]
        public void VN06_SetLocation_101Chars_Throws()
        {
            VenueModel venue = ValidVenue();

            TestHelpers.AssertThrows<ArgumentException>(() => venue.SetLocation(new string('L', 101)));
        }

        // VN07: capacity 0 , error
        [TestMethod]
        public void VN07_SetCapacity_Zero_Throws()
        {
            VenueModel venue = ValidVenue();

            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(() => venue.SetCapacity(0));
        }

        // VN08: capacity 1 , accepted (smallest allowed, boundary)
        [TestMethod]
        public void VN08_SetCapacity_One_Accepted()
        {
            VenueModel venue = ValidVenue();

            venue.SetCapacity(1);

            Assert.AreEqual(1, venue.GetCapacity());
        }
    }
}
