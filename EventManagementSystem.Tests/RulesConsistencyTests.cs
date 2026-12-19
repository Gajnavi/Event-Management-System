using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Rules;
    using Winform_CST2550;

    [TestClass]
    public class RulesConsistencyTests
    {
        private static readonly string[] Emails =
            { "anjali.d@mail.mu", "notanemail", "a..b@mail.com", "ali@-mail.com", ".ali@mail.com", "ali@mail.c", "  ", "o'neil@mail.co.uk" };

        private static readonly string[] Phones =
            { "+230 5712 3456", "57001234", "12345", "abc1234567", "1234567", "1234567890123456", "+44-20-7946-0958", "" };

        private static readonly string[] Usernames =
            { "admin", "ab", "abc", "John Doe", "john-doe", "priya.ramdin", "  Admin ", "user_01", "" };

        private static readonly string[] Passwords =
            { "Passw0rd!", "password1!", "PASSWORD1!", "Password1", "Pass1!", "Passw0rd !", "", "Abcdefg1#" };

        private static readonly string[] Statuses = { "Enquiry", "Confirmed", "Completed", "Cancelled" };

        // RCN01: every test email gets the same verdict from the screens and the backend
        [TestMethod]
        public void RCN01_Email_SameVerdict()
        {
            foreach (string email in Emails)
            {
                Assert.AreEqual(CommonRules.ValidateEmail(email).GetIsSuccess(), FormRules.Email(email) == null,
                    "Email \"" + email + "\" is judged differently");
            }
        }

        // RCN02: every test phone number gets the same verdict
        [TestMethod]
        public void RCN02_Phone_SameVerdict()
        {
            foreach (string phone in Phones)
            {
                Assert.AreEqual(CommonRules.ValidatePhone(phone).GetIsSuccess(), FormRules.Phone(phone) == null,
                    "Phone \"" + phone + "\" is judged differently");
            }
        }

        // RCN03: every test username gets the same verdict
        [TestMethod]
        public void RCN03_Username_SameVerdict()
        {
            foreach (string username in Usernames)
            {
                Assert.AreEqual(StaffRules.ValidateUsername(username).GetIsSuccess(), FormRules.Username(username) == null,
                    "Username \"" + username + "\" is judged differently");
            }
        }

        // RCN04: every test password gets the same verdict
        [TestMethod]
        public void RCN04_Password_SameVerdict()
        {
            foreach (string password in Passwords)
            {
                Assert.AreEqual(StaffRules.ValidatePasswordPolicy(password).GetIsSuccess(), FormRules.PasswordPolicy(password) == null,
                    "Password \"" + password + "\" is judged differently");
            }
        }

        // RCN05: all 16 status changes are allowed or blocked the same way
        [TestMethod]
        public void RCN05_StatusTransitions_SameVerdict()
        {
            foreach (string from in Statuses)
            {
                foreach (string to in Statuses)
                {
                    Assert.AreEqual(EventRules.CanTransition(from, to), FormRules.CanTransition(from, to),
                        from + " -> " + to + " is judged differently");
                }
            }
        }

        // RCN06: every option shown in the screens' drop-down lists is accepted by the backend
        [TestMethod]
        public void RCN06_DropDownOptions_AllAcceptedByBackend()
        {
            foreach (string role in FormRules.Roles) { Assert.IsTrue(StaffRules.IsValidRole(role), role); }
            foreach (string type in FormRules.ClientTypes) { Assert.IsTrue(CommonRules.IsValidClientType(type), type); }
            foreach (string type in FormRules.EventTypes) { Assert.IsTrue(CommonRules.IsValidEventType(type), type); }
            foreach (string type in FormRules.ServiceTypes) { Assert.IsTrue(CommonRules.IsValidServiceType(type), type); }
            foreach (string status in FormRules.Statuses) { Assert.IsTrue(EventRules.IsValidStatus(status), status); }
        }
    }
}
