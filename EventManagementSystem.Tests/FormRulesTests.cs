using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using Winform_CST2550;

    [TestClass]
    public class FormRulesTests
    {
        // FR01: a normal email -> no error
        [TestMethod]
        public void FR01_Email_Valid_NoError()
        {
            Assert.IsNull(FormRules.Email("anjali.d@mail.mu"));
        }

        // FR02: "notanemail" -> "Enter a valid email address."
        [TestMethod]
        public void FR02_Email_Invalid_Message()
        {
            Assert.AreEqual("Enter a valid email address.", FormRules.Email("notanemail"));
        }

        // FR03: email left blank -> required for staff, but fine where it is optional
        [TestMethod]
        public void FR03_Email_Blank_RequiredVsOptional()
        {
            Assert.AreEqual("Email address is required.", FormRules.Email("  "));
            Assert.IsNull(FormRules.OptionalEmail("  "));
        }

        // FR04: phone with spaces -> no error
        [TestMethod]
        public void FR04_Phone_WithSpaces_NoError()
        {
            Assert.IsNull(FormRules.Phone("+230 5712 3456"));
        }

        // FR05: phone with only 5 digits -> error
        [TestMethod]
        public void FR05_Phone_TooShort_Error()
        {
            Assert.IsNotNull(FormRules.Phone("12345"));
        }

        // FR06: username "ab" -> error, "abc" -> OK, 31 characters -> error (boundaries)
        [TestMethod]
        public void FR06_Username_Boundaries()
        {
            Assert.IsNotNull(FormRules.Username("ab"));
            Assert.IsNull(FormRules.Username("abc"));
            Assert.IsNotNull(FormRules.Username(new string('a', 31)));
        }

        // FR07: username with a space -> error
        [TestMethod]
        public void FR07_Username_WithSpace_Error()
        {
            Assert.IsNotNull(FormRules.Username("John Doe"));
        }

        // FR08: "Passw0rd!" -> OK; no capital letter -> error
        [TestMethod]
        public void FR08_PasswordPolicy_StrongVsWeak()
        {
            Assert.IsNull(FormRules.PasswordPolicy("Passw0rd!"));
            Assert.IsNotNull(FormRules.PasswordPolicy("password1!"));
        }

        // FR09: new password the same as the current one -> error
        [TestMethod]
        public void FR09_PasswordChange_SameAsCurrent_Error()
        {
            Assert.AreEqual("The new password must be different from the current password.",
                FormRules.PasswordChange("Passw0rd!", "Passw0rd!"));
        }

        // FR10: "Other" needs a description; other types ignore it (the form drops it before saving)
        [TestMethod]
        public void FR10_OtherPairing_Cases()
        {
            Assert.IsNotNull(FormRules.OtherPairing("Other", "", "Other event type"));
            Assert.IsNull(FormRules.OtherPairing("Other", "Fireworks", "Other event type"));
            Assert.IsNull(FormRules.OtherPairing("Wedding", "", "Other event type"));
        }

        // FR11: required text blank -> "is required"; 101 characters -> "cannot exceed"
        [TestMethod]
        public void FR11_RequiredText_BlankAndTooLong()
        {
            Assert.AreEqual("Name is required.", FormRules.RequiredText("  ", "Name", 100));
            Assert.AreEqual("Name cannot exceed 100 characters.", FormRules.RequiredText(new string('a', 101), "Name", 100));
        }

        // FR12: allowed and blocked status changes
        [TestMethod]
        public void FR12_CanTransition_AllowedAndBlocked()
        {
            Assert.IsTrue(FormRules.CanTransition("Enquiry", "Confirmed"));
            Assert.IsTrue(FormRules.CanTransition("Confirmed", "Completed"));
            Assert.IsFalse(FormRules.CanTransition("Enquiry", "Completed"));
            Assert.IsFalse(FormRules.CanTransition("Cancelled", "Confirmed"));
        }

        // FR13: Completed and Cancelled are final; Confirmed and Completed hold the venue
        [TestMethod]
        public void FR13_IsFinal_And_HoldsVenue()
        {
            Assert.IsTrue(FormRules.IsFinal("Cancelled"));
            Assert.IsFalse(FormRules.IsFinal("Confirmed"));
            Assert.IsTrue(FormRules.HoldsVenue("Confirmed"));
            Assert.IsFalse(FormRules.HoldsVenue("Enquiry"));
        }

        // FR14: "  Ali   Khan " -> "Ali Khan"
        [TestMethod]
        public void FR14_NormaliseName_RemovesExtraSpaces()
        {
            Assert.AreEqual("Ali Khan", FormRules.NormaliseName("  Ali   Khan "));
        }
    }
}
