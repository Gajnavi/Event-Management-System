using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Database;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.AdminSetup
{
    // Gives an existing Administrator account its first real password
    // Only an active Administrator whose hash is still the seed placeholder can be changed
    // Reuses the backend's PasswordHasher, StaffRules and AsyncStaffSecurityRepository
    // Never creates accounts, never changes the schema, never touches any other account
    internal class AdminProvisioner
    {
        // The value seed_data.sql stores until a real hash is set
        public const string PlaceholderHash = "REPLACE_WITH_PBKDF2_HASH";

        public const int Provisioned = 0;
        public const int NotFound = 1;
        public const int NotAdministrator = 2;
        public const int Inactive = 3;
        public const int AlreadyProvisioned = 4;
        public const int ChangedMeanwhile = 5;
        public const int VerificationFailed = 6;

        private readonly AsyncStaffSecurityRepository securityRepository;
        private readonly PasswordHasher hasher;

        // True once the UPDATE has been sent; after that a failure leaves the result uncertain
        private bool writeAttempted;

        public AdminProvisioner(AsyncStaffSecurityRepository securityRepository, PasswordHasher hasher)
        {
            this.securityRepository = securityRepository;
            this.hasher = hasher;
            this.writeAttempted = false;
        }

        public bool GetWriteAttempted()
        {
            return writeAttempted;
        }

        // Returns the account if it can be provisioned, otherwise null with the reason in status
        public async Task<StaffModel> FindProvisionableAsync(string username, int[] status)
        {
            string normalised = StaffRules.NormaliseUsername(username);
            StaffModel record = await securityRepository.GetLoginRecordAsync(normalised).ConfigureAwait(false);

            status[0] = CheckAccount(record);
            if (status[0] != Provisioned)
            {
                return null;
            }

            return record;
        }

        // Rules for which accounts may be provisioned (no database access, also used by tests)
        public static int CheckAccount(StaffModel record)
        {
            if (record == null)
            {
                return NotFound;
            }

            if (record.GetRole() != StaffRules.Administrator)
            {
                return NotAdministrator;
            }

            if (!record.GetIsActive())
            {
                return Inactive;
            }

            if (!string.Equals(record.GetPasswordHash(), PlaceholderHash, StringComparison.Ordinal))
            {
                return AlreadyProvisioned;
            }

            return Provisioned;
        }

        // Hash first (no database lock is held while hashing), then one compare-and-swap UPDATE
        public async Task<int> ProvisionAsync(StaffModel record, string temporaryPassword)
        {
            string newHash = await hasher.HashPasswordAsync(temporaryPassword).ConfigureAwait(false);

            string query = @"UPDATE dbo.Staff
                SET PasswordHash = @NewHash, MustChangePassword = 1, FailedLoginAttempts = 0, LockoutUntil = NULL
                WHERE StaffID = @StaffID AND Role = @Role AND IsActive = 1 AND PasswordHash = @Placeholder";

            int updated;

            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@NewHash", SqlDbType.NVarChar, 256).Value = newHash;
                    command.Parameters.Add("@StaffID", SqlDbType.Int).Value = record.GetStaffId();
                    command.Parameters.Add("@Role", SqlDbType.NVarChar, 20).Value = StaffRules.Administrator;
                    command.Parameters.Add("@Placeholder", SqlDbType.NVarChar, 256).Value = PlaceholderHash;

                    writeAttempted = true;
                    updated = await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }

            // 0 rows: someone changed the account after it was checked, so nothing was written
            if (updated != 1)
            {
                return ChangedMeanwhile;
            }

            // Read the account back and check the stored hash with the same code the login uses
            StaffModel saved = await securityRepository.GetLoginRecordAsync(record.GetUsername()).ConfigureAwait(false);
            if (saved == null || !saved.GetMustChangePassword())
            {
                return VerificationFailed;
            }

            bool correct = await hasher.VerifyPasswordAsync(temporaryPassword, saved.GetPasswordHash()).ConfigureAwait(false);
            if (!correct)
            {
                return VerificationFailed;
            }

            return Provisioned;
        }

        public static string Describe(int status)
        {
            switch (status)
            {
                case Provisioned:
                    return "Done.";
                case NotFound:
                    return "No staff account has that username.";
                case NotAdministrator:
                    return "That account is not an Administrator. Only Administrator accounts can be set up here.";
                case Inactive:
                    return "That Administrator account is deactivated. Nothing was changed.";
                case AlreadyProvisioned:
                    return "That account already has a real password. Nothing was changed. "
                        + "Use Reset password in the application, signed in as another Administrator.";
                case ChangedMeanwhile:
                    return "The account changed while this tool was running. Nothing was written. Run the tool again.";
                case VerificationFailed:
                    return "The password was written but could not be verified. Do not use this account; tell the team.";
                default:
                    return "Unknown result.";
            }
        }
    }
}
