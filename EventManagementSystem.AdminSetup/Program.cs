using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

namespace EventManagementSystem.AdminSetup
{
    // One-off setup tool: gives the seeded Administrator account a temporary password
    // The operator types the password; nothing is hardcoded, stored in files or printed
    // The Administrator must change the password at first login (MustChangePassword = 1)
    internal static class Program
    {
        private const int ExitSuccess = 0;
        private const int ExitRefused = 1;
        private const int ExitError = 2;

        private const string ConfirmWord = "PROVISION";

        private static int Main()
        {
            // Console tool with no UI thread, so waiting here cannot freeze a window
            return RunAsync().GetAwaiter().GetResult();
        }

        private static async Task<int> RunAsync()
        {
            Console.WriteLine("EMS Administrator setup");
            Console.WriteLine("This tool sets a temporary password on an existing Administrator account");
            Console.WriteLine("that still has the placeholder hash from seed_data.sql. It changes nothing else.");
            Console.WriteLine();

            // Passwords must come from the keyboard, never from a pipe or a file
            if (Console.IsInputRedirected)
            {
                Console.WriteLine("Run this tool in a normal console window. Redirected input is not accepted.");
                return ExitRefused;
            }

            if (!ShowTarget())
            {
                return ExitError;
            }

            string username = ConsoleInput.ReadLine("Administrator username: ");
            ServiceResult<bool> usernameCheck = StaffRules.ValidateUsername(username);
            if (!usernameCheck.GetIsSuccess())
            {
                Console.WriteLine(usernameCheck.GetMessage());
                return ExitRefused;
            }

            AdminProvisioner provisioner = new AdminProvisioner(new AsyncStaffSecurityRepository(), new PasswordHasher());

            try
            {
                int[] status = new int[1];
                StaffModel record = await provisioner.FindProvisionableAsync(username, status).ConfigureAwait(false);
                if (record == null)
                {
                    Console.WriteLine(AdminProvisioner.Describe(status[0]));
                    return ExitRefused;
                }

                Console.WriteLine();
                Console.WriteLine("Account found:");
                Console.WriteLine("  Staff ID : " + record.GetStaffId());
                Console.WriteLine("  Name     : " + record.GetStaffName());
                Console.WriteLine("  Username : " + record.GetUsername());
                Console.WriteLine("  Role     : " + record.GetRole());
                Console.WriteLine();

                string confirm = ConsoleInput.ReadLine("Type " + ConfirmWord + " to set a temporary password for this account: ");
                if (!string.Equals(confirm.Trim(), ConfirmWord, StringComparison.Ordinal))
                {
                    Console.WriteLine("Cancelled. Nothing was changed.");
                    return ExitRefused;
                }

                Console.WriteLine();
                Console.WriteLine("Password rules: 8-128 characters with an uppercase letter, a lowercase letter,");
                Console.WriteLine("a digit and a special character.");

                string password = ConsoleInput.ReadPassword("Temporary password: ");
                ServiceResult<bool> policy = StaffRules.ValidatePasswordPolicy(password);
                if (!policy.GetIsSuccess())
                {
                    Console.WriteLine(policy.GetMessage() + " Nothing was changed.");
                    return ExitRefused;
                }

                string repeat = ConsoleInput.ReadPassword("Type it again: ");
                if (!string.Equals(password, repeat, StringComparison.Ordinal))
                {
                    Console.WriteLine("The passwords do not match. Nothing was changed.");
                    return ExitRefused;
                }

                Console.WriteLine("Hashing the password (this takes a few seconds)...");
                int result = await provisioner.ProvisionAsync(record, password).ConfigureAwait(false);

                Console.WriteLine(AdminProvisioner.Describe(result));
                if (result != AdminProvisioner.Provisioned)
                {
                    return ExitError;
                }

                Console.WriteLine();
                Console.WriteLine("Next: start the WinForms application and log in as '" + record.GetUsername() + "'");
                Console.WriteLine("with the temporary password. You will be asked to choose a new password straight away.");
                return ExitSuccess;
            }
            catch (SqlException ex)
            {
                // Operator tool: the error number helps the team, the details stay out of the console
                if (provisioner.GetWriteAttempted())
                {
                    // The save was sent, so it may or may not have happened; it is never retried automatically
                    Console.WriteLine("The database stopped responding after the new password was sent (SQL error "
                        + ex.Number + "). The password may or may not have been saved.");
                    Console.WriteLine("Do not run the tool again straight away. Check in SQL Server Management Studio whether");
                    Console.WriteLine("the account's PasswordHash is still REPLACE_WITH_PBKDF2_HASH, then tell the team.");
                    return ExitError;
                }

                Console.WriteLine("The database could not be reached or refused the request (SQL error "
                    + ex.Number + "). Nothing was changed.");
                Console.WriteLine("Check that SQL Server is running and that the connection string in App.config is right.");
                return ExitError;
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine(ex.Message);
                return ExitError;
            }
        }

        // Shows which server and database will be changed (never a user name or password)
        private static bool ShowTarget()
        {
            ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["EMSConnection"];
            if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                Console.WriteLine("EMS database connection string is missing from App.config.");
                return false;
            }

            SqlConnectionStringBuilder builder;
            try
            {
                builder = new SqlConnectionStringBuilder(settings.ConnectionString);
            }
            catch (ArgumentException)
            {
                Console.WriteLine("The EMS connection string in App.config is not valid.");
                return false;
            }

            Console.WriteLine("Server   : " + builder.DataSource);
            Console.WriteLine("Database : " + builder.InitialCatalog);
            Console.WriteLine();
            return true;
        }
    }
}
