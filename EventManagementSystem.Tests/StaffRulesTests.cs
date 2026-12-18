using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Rules;

    // StaffRules tests for v0.6 (13). No database needed.
    [TestClass]
    public class StaffRulesTests
    {
        // RS01: only Administrator, Manager and Coordinator are roles
        [TestMethod]
        public void RS01_IsValidRole_OnlyThreeRoles()
        {
            Assert.IsTrue(StaffRules.IsValidRole("Administrator"));
            Assert.IsTrue(StaffRules.IsValidRole("Manager"));
            Assert.IsTrue(StaffRules.IsValidRole("Coordinator"));
            Assert.IsFalse(StaffRules.IsValidRole("admin"));
        }

        // RS02: username "ab" -> invalid, "abc" -> valid (checks fix for D10)
        [TestMethod]
        public void RS02_ValidateUsername_MinimumThree()
        {
            Assert.IsFalse(StaffRules.ValidateUsername("ab").GetIsSuccess());
            Assert.IsTrue(StaffRules.ValidateUsername("abc").GetIsSuccess());
        }

        // RS03: 30 characters -> valid, 31 -> invalid (checks fix for D10)
        [TestMethod]
        public void RS03_ValidateUsername_MaximumThirty()
        {
            Assert.IsTrue(StaffRules.ValidateUsername(new string('a', 30)).GetIsSuccess());
            Assert.IsFalse(StaffRules.ValidateUsername(new string('a', 31)).GetIsSuccess());
        }

        // RS04: spaces or hyphens in a username -> invalid
        [TestMethod]
        public void RS04_ValidateUsername_BadCharacters_Invalid()
        {
            Assert.IsFalse(StaffRules.ValidateUsername("john doe").GetIsSuccess());
            Assert.IsFalse(StaffRules.ValidateUsername("john-doe").GetIsSuccess());
        }

        // RS05: "  Admin " -> "admin" (trimmed and lower case)
        [TestMethod]
        public void RS05_NormaliseUsername_TrimsAndLowercases()
        {
            Assert.AreEqual("admin", StaffRules.NormaliseUsername("  Admin "));
        }

        // RS06: "Passw0rd!" -> meets the password policy
        [TestMethod]
        public void RS06_ValidatePasswordPolicy_Strong_Valid()
        {
            Assert.IsTrue(StaffRules.ValidatePasswordPolicy("Passw0rd!").GetIsSuccess());
        }

        // RS07: no capital letter, or too short -> invalid
        [TestMethod]
        public void RS07_ValidatePasswordPolicy_NoUpperOrTooShort_Invalid()
        {
            Assert.IsFalse(StaffRules.ValidatePasswordPolicy("password1!").GetIsSuccess());
            Assert.IsFalse(StaffRules.ValidatePasswordPolicy("Pass1!").GetIsSuccess());
        }

        // RS08: no special character -> invalid
        [TestMethod]
        public void RS08_ValidatePasswordPolicy_NoSpecial_Invalid()
        {
            Assert.IsFalse(StaffRules.ValidatePasswordPolicy("Password1").GetIsSuccess());
        }

        // RS09: new password the same as the old one -> invalid
        [TestMethod]
        public void RS09_ValidatePasswordChange_SameAsOld_Invalid()
        {
            Assert.IsFalse(StaffRules.ValidatePasswordChange("Passw0rd!", "Passw0rd!").GetIsSuccess());
        }

        // RS10: usernames made from names -> "priya.ramdin", "kevin.liwanpo"
        [TestMethod]
        public void RS10_GenerateUsernameBase_FromNames()
        {
            Assert.AreEqual("priya.ramdin", StaffRules.GenerateUsernameBase("Priya Ramdin"));
            Assert.AreEqual("kevin.liwanpo", StaffRules.GenerateUsernameBase("Kevin Li Wan Po"));
        }

        // RS11: accents removed (Zoe Muller written with accents -> "zoe.muller"); blank name -> "staff"
        [TestMethod]
        public void RS11_GenerateUsernameBase_AccentsAndBlank()
        {
            Assert.AreEqual("zoe.muller", StaffRules.GenerateUsernameBase("Zo\u00e9 M\u00fcller"));
            Assert.AreEqual("staff", StaffRules.GenerateUsernameBase("   "));
        }

        // RS12: first try = the name itself, 2nd try adds "2", a short name gets padded to 3 characters
        [TestMethod]
        public void RS12_BuildUsernameCandidate_Suffixes()
        {
            Assert.AreEqual("priya.ramdin", StaffRules.BuildUsernameCandidate("priya.ramdin", 0));
            Assert.AreEqual("priya.ramdin2", StaffRules.BuildUsernameCandidate("priya.ramdin", 1));
            Assert.AreEqual("jo1", StaffRules.BuildUsernameCandidate("jo", 0));
        }

        // RS13: a 40-character name is cut so the username stays within 30 characters
        [TestMethod]
        public void RS13_BuildUsernameCandidate_LongName_CutTo30()
        {
            string candidate = StaffRules.BuildUsernameCandidate(new string('a', 40), 1);

            Assert.AreEqual(30, candidate.Length);
            Assert.IsTrue(candidate.EndsWith("2"));
        }
    }
}
