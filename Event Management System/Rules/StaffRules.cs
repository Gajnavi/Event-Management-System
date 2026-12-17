using System;
using System.Globalization;
using System.Text;
using EventManagementSystem.Services;

namespace EventManagementSystem.Rules
{
    // Staff validation rules (no database access)
    // Covers roles (D13), username format (D12), username generation (D27, A8),
    // the password policy (D22, D24) and staff fields (D10)
    internal static class StaffRules
    {
        // Staff roles (D04, D13)
        public const string Administrator = "Administrator";
        public const string Manager = "Manager";
        public const string Coordinator = "Coordinator";

        // Username rules (D12)
        public const int MinUsernameLength = 3;
        public const int MaxUsernameLength = 30;

        // Base used when a name contains no usable ASCII letters or digits (A8)
        public const string FallbackUsernameBase = "staff";

        // Maximum usernames tried when concurrent creations collide (A8)
        public const int MaxUsernameAttempts = 20;

        // Password rules (D22)
        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 128;

        public const int MaxStaffNameLength = 100;

        private static readonly ServiceResult<bool> Valid = ServiceResult<bool>.Success(true);

        //Roles 

        public static bool IsValidRole(string role)
        {
            return role == Administrator || role == Manager || role == Coordinator;
        }

        //  Staff fields 

        // Staff name, mandatory email (D10) and role
        public static ServiceResult<bool> ValidateStaffDetails(string staffName, string email, string role)
        {
            ServiceResult<bool> result = CommonRules.ValidateRequiredText(staffName, "Staff name", MaxStaffNameLength);
            if (!result.GetIsSuccess()) { return result; }

            result = CommonRules.ValidateEmail(email);
            if (!result.GetIsSuccess()) { return result; }

            if (!IsValidRole(role))
            {
                return Invalid("Role must be Administrator, Manager or Coordinator.");
            }

            return Valid;
        }

        //  Username format (D12) 

        // Usernames are compared and stored in lowercase without surrounding spaces
        public static string NormaliseUsername(string username)
        {
            if (username == null)
            {
                return null;
            }

            return username.Trim().ToLowerInvariant();
        }

        // Validate the normalised username: 3-30 characters, a-z, 0-9, underscore and period
        public static ServiceResult<bool> ValidateUsername(string username)
        {
            string normalised = NormaliseUsername(username);

            if (string.IsNullOrEmpty(normalised))
            {
                return Invalid("Username is required.");
            }

            if (normalised.Length < MinUsernameLength || normalised.Length > MaxUsernameLength)
            {
                return Invalid("Username must be between " + MinUsernameLength + " and "
                    + MaxUsernameLength + " characters.");
            }

            foreach (char character in normalised)
            {
                if (!IsUsernameCharacter(character))
                {
                    return Invalid("Username can contain only letters a-z, digits, underscores and periods.");
                }
            }

            return Valid;
        }

        private static bool IsUsernameCharacter(char character)
        {
            return (character >= 'a' && character <= 'z')
                || (character >= '0' && character <= '9')
                || character == '_'
                || character == '.';
        }

        //Username generation (D27, A8) 

        // Build the username base from a staff name:
        
        public static string GenerateUsernameBase(string staffName)
        {
            if (string.IsNullOrWhiteSpace(staffName))
            {
                return FallbackUsernameBase;
            }

            string[] words = staffName.Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            string firstWord = null;
            StringBuilder remainingWords = new StringBuilder();

            foreach (string word in words)
            {
                string cleaned = CleanWord(word);

                // Words with no usable characters are skipped
                if (cleaned.Length == 0)
                {
                    continue;
                }

                if (firstWord == null)
                {
                    firstWord = cleaned;
                }
                else
                {
                    remainingWords.Append(cleaned);
                }
            }

            if (firstWord == null)
            {
                return FallbackUsernameBase;
            }

            if (remainingWords.Length == 0)
            {
                return firstWord;
            }

            return firstWord + "." + remainingWords.ToString();
        }

        // Return the username to try for a given attempt (0 = first attempt):
        public static string BuildUsernameCandidate(string usernameBase, int attempt)
        {
            if (string.IsNullOrEmpty(usernameBase))
            {
                throw new ArgumentException("Username base cannot be empty.", nameof(usernameBase));
            }

            if (attempt < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attempt), "Attempt cannot be negative.");
            }

            string suffix;

            if (usernameBase.Length < MinUsernameLength)
            {
                suffix = (attempt + 1).ToString(CultureInfo.InvariantCulture);

                // A one-character base needs a two-digit number to meet the minimum length (D12)
                while (usernameBase.Length + suffix.Length < MinUsernameLength)
                {
                    suffix = "0" + suffix;
                }
            }
            else if (attempt == 0)
            {
                suffix = string.Empty;
            }
            else
            {
                suffix = (attempt + 1).ToString(CultureInfo.InvariantCulture);
            }

            string trimmedBase = usernameBase;
            int maxBaseLength = MaxUsernameLength - suffix.Length;

            if (trimmedBase.Length > maxBaseLength)
            {
                trimmedBase = trimmedBase.Substring(0, maxBaseLength);
            }

            trimmedBase = trimmedBase.TrimEnd('.');

            return trimmedBase + suffix;
        }

        // Lowercase a word, remove accents, keep only a-z and 0-9
        private static string CleanWord(string word)
        {
            string decomposed = word.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder builder = new StringBuilder(decomposed.Length);

            foreach (char character in decomposed)
            {
                // Accent marks are separate characters after decomposition
                if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                // Everything else (symbols, letters with no a-z form) is dropped (A8)
                if ((character >= 'a' && character <= 'z') || (character >= '0' && character <= '9'))
                {
                    builder.Append(character);
                }
            }

            return builder.ToString();
        }

        //Passwords (D22, D24)

        // 8-128 characters with an uppercase letter, a lowercase letter, a digit and a special character
        // A special character is anything that is not a letter, a digit or whitespace
        // Spaces are allowed; the password is never trimmed or included in a message
        public static ServiceResult<bool> ValidatePasswordPolicy(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return Invalid("Password is required.");
            }

            if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
            {
                return Invalid("Password must be between " + MinPasswordLength + " and "
                    + MaxPasswordLength + " characters.");
            }

            bool hasUpper = false;
            bool hasLower = false;
            bool hasDigit = false;
            bool hasSpecial = false;

            foreach (char character in password)
            {
                if (char.IsUpper(character))
                {
                    hasUpper = true;
                }
                else if (char.IsLower(character))
                {
                    hasLower = true;
                }
                else if (char.IsDigit(character))
                {
                    hasDigit = true;
                }
                else if (!char.IsLetterOrDigit(character) && !char.IsWhiteSpace(character))
                {
                    hasSpecial = true;
                }
            }

            if (!hasUpper || !hasLower || !hasDigit || !hasSpecial)
            {
                return Invalid("Password must contain at least one uppercase letter, one lowercase letter, "
                    + "one digit and one special character.");
            }

            return Valid;
        }

        //the new password must meet the policy and differ from the current one (D24)
        public static ServiceResult<bool> ValidatePasswordChange(string currentPassword, string newPassword)
        {
            ServiceResult<bool> result = ValidatePasswordPolicy(newPassword);
            if (!result.GetIsSuccess()) { return result; }

            if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            {
                return Invalid("The new password must be different from the current password.");
            }

            return Valid;
        }

        private static ServiceResult<bool> Invalid(string message)
        {
            return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, message);
        }
    }
}
