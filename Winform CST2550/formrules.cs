using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Winform_CST2550
{
    // The frontend's copy of the backend v0.6 rules (CommonRules, StaffRules, EventRules).
    // The forms check these BEFORE calling the backend, so the user sees the problem
    // straight away and the messages are the same as the backend's.
    // The backend still checks everything again; this class only gives quicker feedback.
    internal static class FormRules
    {
        // Fixed lists (must match the database CHECK constraints exactly)
        public static readonly string[] Roles = { "Administrator", "Manager", "Coordinator" };
        public static readonly string[] ClientTypes = { "Individual", "Corporate" };
        public static readonly string[] EventTypes = { "Wedding", "Birthday", "Corporate Event", "Conference", "Seminar", "Other" };
        public static readonly string[] ServiceTypes = { "Organiser", "Catering", "Decoration", "Photography", "Music", "Other" };
        public static readonly string[] Statuses = { "Enquiry", "Confirmed", "Completed", "Cancelled" };

        // Column lengths from the database
        public const int MaxNameLength = 100;
        public const int MaxAddressLength = 200;
        public const int MaxEmailLength = 100;
        public const int MaxOtherLength = 100;
        public const int MaxEventDescriptionLength = 500;
        public const int MaxCancellationReasonLength = 500;
        public const int MinUsernameLength = 3;
        public const int MaxUsernameLength = 30;
        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 128;

        // Same pattern as the backend's CommonRules
        private static readonly Regex EmailPattern = new Regex(
            @"\A[A-Za-z0-9._%+'-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}\z",
            RegexOptions.CultureInvariant);
        private static readonly Regex PhonePattern = new Regex(@"\A\+?[0-9]{7,15}\z", RegexOptions.CultureInvariant);

        // Roles
        public static bool IsAdministrator(string role)
        {
            return role == "Administrator";
        }

        // Text
        // Trims and turns every run of spaces into one space (names, venue names)
        public static string NormaliseName(string value)
        {
            if (value == null) { return null; }
            StringBuilder builder = new StringBuilder();
            bool lastWasSpace = false;
            foreach (char c in value.Trim())
            {
                if (char.IsWhiteSpace(c))
                {
                    if (!lastWasSpace) { builder.Append(' '); }
                    lastWasSpace = true;
                }
                else
                {
                    builder.Append(c);
                    lastWasSpace = false;
                }
            }
            return builder.ToString();
        }

        // Empty optional text is stored as NULL
        public static string OptionalText(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) { return null; }
            return value.Trim();
        }

        public static string RequiredText(string value, string fieldName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) { return fieldName + " is required."; }
            if (value.Trim().Length > maxLength) { return fieldName + " cannot exceed " + maxLength + " characters."; }
            return null;
        }

        public static string OptionalTextCheck(string value, string fieldName, int maxLength)
        {
            string text = OptionalText(value);
            if (text != null && text.Length > maxLength) { return fieldName + " cannot exceed " + maxLength + " characters."; }
            return null;
        }

        // Email
        // Required email (staff). Returns an error message or null.
        public static string Email(string email)
        {
            string text = OptionalText(email);
            if (text == null) { return "Email address is required."; }
            if (text.Length > MaxEmailLength) { return "Email address cannot exceed " + MaxEmailLength + " characters."; }
            if (!IsEmailFormatValid(text)) { return "Enter a valid email address."; }
            return null;
        }

        // Optional email (clients and vendors): empty is fine
        public static string OptionalEmail(string email)
        {
            if (OptionalText(email) == null) { return null; }
            return Email(email);
        }

        private static bool IsEmailFormatValid(string email)
        {
            if (!EmailPattern.IsMatch(email)) { return false; }

            int at = email.IndexOf('@');
            string local = email.Substring(0, at);
            string domain = email.Substring(at + 1);

            if (local.Length > 64 || local.StartsWith(".") || local.EndsWith(".") || local.Contains(".."))
            {
                return false;
            }

            foreach (string label in domain.Split('.'))
            {
                if (label.StartsWith("-") || label.EndsWith("-")) { return false; }
            }

            return true;
        }

        // Phone
        // Removes spaces and hyphens; empty becomes null. "5701 2345" -> "57012345"
        public static string NormalisePhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) { return null; }
            StringBuilder builder = new StringBuilder();
            foreach (char c in phone)
            {
                if (!char.IsWhiteSpace(c) && c != '-') { builder.Append(c); }
            }
            return builder.ToString();
        }

        // Required phone (clients)
        public static string Phone(string phone)
        {
            string text = NormalisePhone(phone);
            if (text == null) { return "Phone number is required."; }
            if (!PhonePattern.IsMatch(text)) { return "Phone number must contain 7 to 15 digits, optionally starting with +."; }
            return null;
        }

        // Optional phone (vendors)
        public static string OptionalPhone(string phone)
        {
            if (NormalisePhone(phone) == null) { return null; }
            return Phone(phone);
        }

        // "Other" description
        public static string OtherPairing(string type, string description, string fieldName)
        {
            string text = OptionalText(description);
            if (type == "Other")
            {
                if (text == null) { return fieldName + " is required when Other is selected."; }
                if (text.Length > MaxOtherLength) { return fieldName + " cannot exceed " + MaxOtherLength + " characters."; }
            }
            return null; // for other types the form clears the box, so it is never sent
        }

        // Usernames (created by the backend from the staff name)
        public static string NormaliseUsername(string username)
        {
            return username == null ? null : username.Trim().ToLowerInvariant();
        }

        public static string Username(string username)
        {
            string text = NormaliseUsername(username);
            if (string.IsNullOrEmpty(text)) { return "Username is required."; }
            if (text.Length < MinUsernameLength || text.Length > MaxUsernameLength)
            {
                return "Username must be between " + MinUsernameLength + " and " + MaxUsernameLength + " characters.";
            }
            foreach (char c in text)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '.';
                if (!ok) { return "Username can contain only letters a-z, digits, underscores and periods."; }
            }
            return null;
        }

        // Passwords
        // 8-128 characters with an uppercase letter, a lowercase letter, a digit and a special character
        public static string PasswordPolicy(string password)
        {
            if (string.IsNullOrEmpty(password)) { return "Password is required."; }
            if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
            {
                return "Password must be between " + MinPasswordLength + " and " + MaxPasswordLength + " characters.";
            }

            bool upper = false, lower = false, digit = false, special = false;
            foreach (char c in password)
            {
                if (char.IsUpper(c)) { upper = true; }
                else if (char.IsLower(c)) { lower = true; }
                else if (char.IsDigit(c)) { digit = true; }
                else if (!char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)) { special = true; }
            }
            if (!upper || !lower || !digit || !special)
            {
                return "Password must contain at least one uppercase letter, one lowercase letter, one digit and one special character.";
            }
            return null;
        }

        public static string PasswordChange(string currentPassword, string newPassword)
        {
            string problem = PasswordPolicy(newPassword);
            if (problem != null) { return problem; }
            if (currentPassword == newPassword) { return "The new password must be different from the current password."; }
            return null;
        }

        public const string PasswordHint = "8+ characters with an uppercase letter, a lowercase letter, a digit and a symbol.";

        // Event statuses
        // Allowed: Enquiry -> Confirmed or Cancelled, Confirmed -> Completed or Cancelled.
        // Completed and Cancelled are final.
        public static bool CanTransition(string from, string to)
        {
            if (from == "Enquiry") { return to == "Confirmed" || to == "Cancelled"; }
            if (from == "Confirmed") { return to == "Completed" || to == "Cancelled"; }
            return false;
        }

        public static bool IsFinal(string status)
        {
            return status == "Completed" || status == "Cancelled";
        }

        // Only Confirmed and Completed bookings hold the venue for the day
        public static bool HoldsVenue(string status)
        {
            return status == "Confirmed" || status == "Completed";
        }

        // Today in Mauritius (UTC+4), like the backend's Clock
        public static DateTime MauritiusToday()
        {
            return DateTime.UtcNow.AddHours(4).Date;
        }
    }
}
