using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Rules;
    using EventManagementSystem.Services;

    // CommonRules tests for v0.6 (15). No database needed.
    // Several of these check that defects D11, D12 and D15 are now handled by the rules layer.
    [TestClass]
    public class CommonRulesTests
    {
        // RC01: a normal email -> valid
        [TestMethod]
        public void RC01_ValidateEmail_Normal_Valid()
        {
            Assert.IsTrue(CommonRules.ValidateEmail("anjali.d@mail.mu").GetIsSuccess());
        }

        // RC02: "notanemail" -> invalid (checks fix for D15)
        [TestMethod]
        public void RC02_ValidateEmail_NoAtSign_Invalid()
        {
            ServiceResult<bool> result = CommonRules.ValidateEmail("notanemail");

            Assert.IsFalse(result.GetIsSuccess());
            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // RC03: two dots in a row before the @ -> invalid
        [TestMethod]
        public void RC03_ValidateEmail_DoubleDot_Invalid()
        {
            Assert.IsFalse(CommonRules.ValidateEmail("a..b@mail.com").GetIsSuccess());
        }

        // RC04: domain starting with a hyphen -> invalid
        [TestMethod]
        public void RC04_ValidateEmail_DomainStartsWithHyphen_Invalid()
        {
            Assert.IsFalse(CommonRules.ValidateEmail("ali@-mail.com").GetIsSuccess());
        }

        // RC05: optional email left blank -> valid
        [TestMethod]
        public void RC05_ValidateOptionalEmail_Blank_Valid()
        {
            Assert.IsTrue(CommonRules.ValidateOptionalEmail("   ").GetIsSuccess());
        }

        // RC06: phone with spaces "+230 5712 3456" -> valid (spaces are removed)
        [TestMethod]
        public void RC06_ValidatePhone_WithSpaces_Valid()
        {
            Assert.IsTrue(CommonRules.ValidatePhone("+230 5712 3456").GetIsSuccess());
            Assert.AreEqual("+23057123456", CommonRules.NormalisePhone("+230 5712 3456"));
        }

        // RC07: phone with letters or too few digits -> invalid
        [TestMethod]
        public void RC07_ValidatePhone_LettersOrTooShort_Invalid()
        {
            Assert.IsFalse(CommonRules.ValidatePhone("abc1234567").GetIsSuccess());
            Assert.IsFalse(CommonRules.ValidatePhone("12345").GetIsSuccess());
        }

        // RC08: 7 digits -> valid, 16 digits -> invalid (boundaries)
        [TestMethod]
        public void RC08_ValidatePhone_Boundaries()
        {
            Assert.IsTrue(CommonRules.ValidatePhone("1234567").GetIsSuccess());
            Assert.IsFalse(CommonRules.ValidatePhone("1234567890123456").GetIsSuccess());
        }

        // RC09: "  Ali   Khan " -> "Ali Khan" (extra spaces removed)
        [TestMethod]
        public void RC09_NormaliseName_RemovesExtraSpaces()
        {
            Assert.AreEqual("Ali Khan", CommonRules.NormaliseName("  Ali   Khan "));
        }

        // RC10: "ali khan" and "ALI  KHAN" -> treated as the same name
        [TestMethod]
        public void RC10_NamesEqual_IgnoresCaseAndSpaces()
        {
            Assert.IsTrue(CommonRules.NamesEqual("ali khan", "ALI  KHAN"));
        }

        // RC11: client types -> only "Individual" and "Corporate", exact spelling (checks fix for D11)
        [TestMethod]
        public void RC11_IsValidClientType_OnlyAllowedValues()
        {
            Assert.IsTrue(CommonRules.IsValidClientType("Individual"));
            Assert.IsFalse(CommonRules.IsValidClientType("individual"));
            Assert.IsFalse(CommonRules.IsValidClientType("Banana"));
        }

        // RC12: event types -> "Corporate Event" allowed, "Party" not (checks fix for D11)
        [TestMethod]
        public void RC12_IsValidEventType_OnlyAllowedValues()
        {
            Assert.IsTrue(CommonRules.IsValidEventType("Corporate Event"));
            Assert.IsFalse(CommonRules.IsValidEventType("Party"));
        }

        // RC13: "Other" needs a description; other types must not have one (checks fix for D12)
        [TestMethod]
        public void RC13_ValidateOtherPairing_AllCases()
        {
            Assert.IsFalse(CommonRules.ValidateOtherPairing("Other", null, "Description").GetIsSuccess());
            Assert.IsTrue(CommonRules.ValidateOtherPairing("Other", "Fireworks", "Description").GetIsSuccess());
            Assert.IsFalse(CommonRules.ValidateOtherPairing("Catering", "Something", "Description").GetIsSuccess());
        }

        // RC14: venue with capacity 0 -> invalid
        [TestMethod]
        public void RC14_ValidateVenueDetails_ZeroCapacity_Invalid()
        {
            Assert.IsFalse(CommonRules.ValidateVenueDetails("Grand Hall", "Moka", 0).GetIsSuccess());
        }

        // RC15: a full set of valid client details -> valid
        [TestMethod]
        public void RC15_ValidateClientDetails_AllValid()
        {
            ServiceResult<bool> result = CommonRules.ValidateClientDetails(
                "Ali Khan", "57001234", "ali@mail.com", "Port Louis", "Individual");

            Assert.IsTrue(result.GetIsSuccess());
        }
    }
}
