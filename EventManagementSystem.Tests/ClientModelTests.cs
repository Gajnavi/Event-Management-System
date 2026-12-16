using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    // ClientModel tests for v0.3.1 (10).
    // Required: name, phone, client type. Optional: email, address (blank , null).
    [TestClass]
    public class ClientModelTests
    {
        // Helper: a client with valid details
        private static ClientModel ValidClient()
        {
            return new ClientModel("Ali Khan", "57001234", "ali@mail.com", "Port Louis", "Individual");
        }

        // CL01: valid details , all saved, ID starts at 0
        [TestMethod]
        public void CL01_Constructor_ValidDetails_AllSaved()
        {
            ClientModel client = ValidClient();

            Assert.AreEqual(0, client.GetClientId());
            Assert.AreEqual("Ali Khan", client.GetFullName());
            Assert.AreEqual("57001234", client.GetPhone());
            Assert.AreEqual("ali@mail.com", client.GetEmail());
            Assert.AreEqual("Port Louis", client.GetAddress());
            Assert.AreEqual("Individual", client.GetClientType());
        }

        // CL02: constructor with ID 5 , ID saved
        [TestMethod]
        public void CL02_ConstructorWithId_IdSaved()
        {
            ClientModel client = new ClientModel(5, "Ali Khan", "57001234", null, null, "Individual");

            Assert.AreEqual(5, client.GetClientId());
        }

        // CL03: ID 0 , error
        [TestMethod]
        public void CL03_ConstructorWithId_ZeroId_Throws()
        {
            TestHelpers.AssertThrows<ArgumentOutOfRangeException>(
                () => new ClientModel(0, "Ali Khan", "57001234", null, null, "Individual"));
        }

        // CL04: "  Ali Khan  " , spaces removed
        [TestMethod]
        public void CL04_SetFullName_TrimsSpaces()
        {
            ClientModel client = ValidClient();

            client.SetFullName("  Ali Khan  ");

            Assert.AreEqual("Ali Khan", client.GetFullName());
        }

        // CL05: name null , error
        [TestMethod]
        public void CL05_SetFullName_Null_Throws()
        {
            ClientModel client = ValidClient();

            TestHelpers.AssertThrows<ArgumentNullException>(() => client.SetFullName(null));
        }

        // CL06: name only spaces , error (empty after trimming)
        [TestMethod]
        public void CL06_SetFullName_OnlySpaces_Throws()
        {
            ClientModel client = ValidClient();

            TestHelpers.AssertThrows<ArgumentException>(() => client.SetFullName("   "));
        }

        // CL07: name exactly 100 characters , accepted (boundary)
        [TestMethod]
        public void CL07_SetFullName_100Chars_Accepted()
        {
            ClientModel client = ValidClient();
            string name = new string('A', 100);

            client.SetFullName(name);

            Assert.AreEqual(name, client.GetFullName());
        }

        // CL08: name 101 characters , error (boundary)
        [TestMethod]
        public void CL08_SetFullName_101Chars_Throws()
        {
            ClientModel client = ValidClient();

            TestHelpers.AssertThrows<ArgumentException>(() => client.SetFullName(new string('A', 101)));
        }

        // CL09: blank email and address , saved as null (they are optional)
        [TestMethod]
        public void CL09_BlankEmailAndAddress_SavedAsNull()
        {
            ClientModel client = new ClientModel("Ali Khan", "57001234", "   ", "", "Individual");

            Assert.IsNull(client.GetEmail());
            Assert.IsNull(client.GetAddress());
        }

        // CL10: phone 21 characters , error
        [TestMethod]
        public void CL10_SetPhone_21Chars_Throws()
        {
            ClientModel client = ValidClient();

            TestHelpers.AssertThrows<ArgumentException>(() => client.SetPhone(new string('1', 21)));
        }
    }
}
