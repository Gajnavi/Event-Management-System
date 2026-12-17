using System;
using System.Text;
using System.Text.RegularExpressions;
using EventManagementSystem.Services;

namespace EventManagementSystem.Rules
{
    // Shared validation and normalisation rules (no database access)
    // Covers text fields, email (D10), phone (D11), standard categories (D13),
    // venue names (D14), and the client, venue and vendor field rules
    // Validate methods return a successful result when valid, otherwise a failure
    // with ValidationFailed and a message that never repeats the entered value
    internal static class CommonRules
    {
        // The category that requires a custom description (D13)
        public const string Other = "Other";

        // Column lengths from the database schema
        public const int MaxEmailLength = 100;
        public const int MaxOtherDescriptionLength = 100;
        public const int MaxNameLength = 100;
        public const int MaxAddressLength = 200;

        private const int MaxEmailLocalPartLength = 64;

        // Standard categories (D13); values must match exactly
        private static readonly string[] ClientTypes = { "Individual", "Corporate" };
        private static readonly string[] ServiceTypes =
            { "Organiser", "Catering", "Decoration", "Photography", "Music", "Other" };
        private static readonly string[] EventTypes =
            { "Wedding", "Birthday", "Corporate Event", "Conference", "Seminar", "Other" };

        // Email: ASCII local part @ domain labels 
        private static readonly Regex EmailPattern = new Regex(
            @"\A[A-Za-z0-9._%+'-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}\z",
            RegexOptions.CultureInvariant);

        // Phone after normalisation: optional leading + and 7 to 15 digits (D11)
        private static readonly Regex PhonePattern = new Regex(
            @"\A\+?[0-9]{7,15}\z",
            RegexOptions.CultureInvariant);

        private static readonly ServiceResult<bool> Valid = ServiceResult<bool>.Success(true);

        // General text
        // Trim an optional value and convert an empty value to null (D10)
        public static string NormaliseOptionalText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Trim();
        }

        // Trim and replace every run of whitespace inside the text with one space (D14)
        public static string NormaliseName(string value)
        {
            if (value == null)
            {
                return null;
            }

            StringBuilder builder = new StringBuilder(value.Length);
            bool previousWasSpace = false;

            foreach (char character in value.Trim())
            {
                if (char.IsWhiteSpace(character))
                {
                    if (!previousWasSpace)
                    {
                        builder.Append(' ');
                    }
                    previousWasSpace = true;
                }
                else
                {
                    builder.Append(character);
                    previousWasSpace = false;
                }
            }

            return builder.ToString();
        }

        // Compare two names after normalisation, ignoring case (D14)
        public static bool NamesEqual(string first, string second)
        {
            string normalisedFirst = NormaliseName(first);
            string normalisedSecond = NormaliseName(second);

            if (normalisedFirst == null || normalisedSecond == null)
            {
                return normalisedFirst == null && normalisedSecond == null;
            }

            return string.Equals(normalisedFirst, normalisedSecond, StringComparison.OrdinalIgnoreCase);
        }

        // A required text field: not blank and within the maximum length after trimming
        public static ServiceResult<bool> ValidateRequiredText(string value, string fieldName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Invalid(fieldName + " is required.");
            }

            if (value.Trim().Length > maxLength)
            {
                return Invalid(fieldName + " cannot exceed " + maxLength + " characters.");
            }

            return Valid;
        }

        // An optional text field: may be empty, otherwise within the maximum length after trimming
        public static ServiceResult<bool> ValidateOptionalText(string value, string fieldName, int maxLength)
        {
            string normalised = NormaliseOptionalText(value);

            if (normalised != null && normalised.Length > maxLength)
            {
                return Invalid(fieldName + " cannot exceed " + maxLength + " characters.");
            }

            return Valid;
        }

        //Email (D10)

        // A required email address (staff)
        public static ServiceResult<bool> ValidateEmail(string email)
        {
            string normalised = NormaliseOptionalText(email);

            if (normalised == null)
            {
                return Invalid("Email address is required.");
            }

            if (normalised.Length > MaxEmailLength)
            {
                return Invalid("Email address cannot exceed " + MaxEmailLength + " characters.");
            }

            if (!IsEmailFormatValid(normalised))
            {
                return Invalid("Enter a valid email address.");
            }

            return Valid;
        }

        // An optional email address (clients and vendors): empty is allowed and stored as NULL
        public static ServiceResult<bool> ValidateOptionalEmail(string email)
        {
            if (NormaliseOptionalText(email) == null)
            {
                return Valid;
            }

            return ValidateEmail(email);
        }

        private static bool IsEmailFormatValid(string email)
        {
            if (!EmailPattern.IsMatch(email))
            {
                return false;
            }

            int atIndex = email.IndexOf('@');
            string localPart = email.Substring(0, atIndex);
            string domain = email.Substring(atIndex + 1);

            // The local part cannot start or end with a dot or contain two dots together
            if (localPart.Length > MaxEmailLocalPartLength ||
                localPart.StartsWith(".", StringComparison.Ordinal) ||
                localPart.EndsWith(".", StringComparison.Ordinal) ||
                localPart.Contains(".."))
            {
                return false;
            }

            // Domain labels cannot start or end with a hyphen
            foreach (string label in domain.Split('.'))
            {
                if (label.StartsWith("-", StringComparison.Ordinal) ||
                    label.EndsWith("-", StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        //Phone (D11) 

        // Remove spaces (any whitespace) and hyphens; an empty value becomes null
        // Duplicate phone numbers are allowed, so no uniqueness check exists
        public static string NormalisePhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                return null;
            }

            StringBuilder builder = new StringBuilder(phone.Length);

            foreach (char character in phone)
            {
                if (!char.IsWhiteSpace(character) && character != '-')
                {
                    builder.Append(character);
                }
            }

            return builder.ToString();
        }

        // A required phone number (clients)
        public static ServiceResult<bool> ValidatePhone(string phone)
        {
            string normalised = NormalisePhone(phone);

            if (normalised == null)
            {
                return Invalid("Phone number is required.");
            }

            if (!PhonePattern.IsMatch(normalised))
            {
                return Invalid("Phone number must contain 7 to 15 digits, optionally starting with +.");
            }

            return Valid;
        }

        // An optional phone number (vendors)
        public static ServiceResult<bool> ValidateOptionalPhone(string phone)
        {
            if (NormalisePhone(phone) == null)
            {
                return Valid;
            }

            return ValidatePhone(phone);
        }

        //Standard categories (D13) 

        public static bool IsValidClientType(string clientType)
        {
            return IsInList(clientType, ClientTypes);
        }

        public static bool IsValidServiceType(string serviceType)
        {
            return IsInList(serviceType, ServiceTypes);
        }

        public static bool IsValidEventType(string eventType)
        {
            return IsInList(eventType, EventTypes);
        }

        // The custom description is kept only for Other
        public static string NormaliseOtherDescription(string type, string description)
        {
            if (type != Other)
            {
                return null;
            }

            return NormaliseOptionalText(description);
        }

        // Other requires a custom description; a standard category must not have one (D13, D26)
        public static ServiceResult<bool> ValidateOtherPairing(string type, string description, string fieldName)
        {
            string normalised = NormaliseOptionalText(description);

            if (type == Other)
            {
                if (normalised == null)
                {
                    return Invalid(fieldName + " is required when Other is selected.");
                }

                if (normalised.Length > MaxOtherDescriptionLength)
                {
                    return Invalid(fieldName + " cannot exceed " + MaxOtherDescriptionLength + " characters.");
                }

                return Valid;
            }

            if (normalised != null)
            {
                return Invalid(fieldName + " must be empty unless Other is selected.");
            }

            return Valid;
        }

        //Entity field rules

        // Client fields (D10, D11, D13)
        public static ServiceResult<bool> ValidateClientDetails(string fullName, string phone,
            string email, string address, string clientType)
        {
            ServiceResult<bool> result = ValidateRequiredText(fullName, "Full name", MaxNameLength);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidatePhone(phone);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateOptionalEmail(email);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateOptionalText(address, "Address", MaxAddressLength);
            if (!result.GetIsSuccess()) { return result; }

            if (!IsValidClientType(clientType))
            {
                return Invalid("Client type must be Individual or Corporate.");
            }

            return Valid;
        }

        // Venue fields (D14, D21: capacity must be positive)
        public static ServiceResult<bool> ValidateVenueDetails(string name, string location, int capacity)
        {
            ServiceResult<bool> result = ValidateRequiredText(NormaliseName(name), "Venue name", MaxNameLength);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateRequiredText(NormaliseName(location), "Location", MaxNameLength);
            if (!result.GetIsSuccess()) { return result; }

            if (capacity <= 0)
            {
                return Invalid("Capacity must be greater than 0.");
            }

            return Valid;
        }

        // Vendor fields (D10, D11, D13, D15)
        public static ServiceResult<bool> ValidateVendorDetails(string companyName, string serviceType,
            string serviceDescription, string contactName, string phone, string email)
        {
            ServiceResult<bool> result = ValidateRequiredText(companyName, "Company name", MaxNameLength);
            if (!result.GetIsSuccess()) { return result; }

            if (!IsValidServiceType(serviceType))
            {
                return Invalid("Service type is not one of the standard service types.");
            }

            result = ValidateOtherPairing(serviceType, serviceDescription, "Service description");
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateOptionalText(contactName, "Contact name", MaxNameLength);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateOptionalPhone(phone);
            if (!result.GetIsSuccess()) { return result; }

            return ValidateOptionalEmail(email);
        }

        //Helpers
        private static bool IsInList(string value, string[] allowedValues)
        {
            if (value == null)
            {
                return false;
            }

            foreach (string allowed in allowedValues)
            {
                if (string.Equals(value, allowed, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static ServiceResult<bool> Invalid(string message)
        {
            return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, message);
        }
    }
}
