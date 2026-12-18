using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.Database;
using EventManagementSystem.Services;

namespace EventManagementSystem.AsyncRepositories
{
    // Staff login, password and administration statements (A11)
    // The existing AsyncStaffRepository is unchanged
    internal class AsyncStaffSecurityRepository
    {
        public const int MaxFailedAttempts = 3;
        public const int LockoutMinutes = 15;

        // The acting staff member must still be an active Administrator (D4)
        // UPDLOCK makes two administration statements run one after the other
        private const string ActorIsAdministrator =
            @"EXISTS (SELECT 1 FROM dbo.Staff a WITH (UPDLOCK, HOLDLOCK)
                WHERE a.StaffID = @ActorID AND a.IsActive = 1 AND a.Role = 'Administrator')";

        // Columns read into a StaffSummary; LockoutUntil is only returned while it is in the future
        private const string SummaryColumns =
            @"StaffID, StaffName, Role, Email, Username, IsActive, MustChangePassword, FailedLoginAttempts,
              CASE WHEN LockoutUntil > SYSUTCDATETIME() THEN LockoutUntil ELSE NULL END";

        //Login
        // The login record includes the hash; it is only used inside AuthenticationService
        // LockoutUntil is NULL unless the account is locked right now
        public async Task<StaffModel> GetLoginRecordAsync(string username)
        {
            string query = @"SELECT StaffID, StaffName, Role, Email, Username, PasswordHash, IsActive,
                    FailedLoginAttempts,
                    CASE WHEN LockoutUntil > SYSUTCDATETIME() THEN LockoutUntil ELSE NULL END,
                    MustChangePassword
                FROM dbo.Staff WHERE Username = @Username";

            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;

                    using (SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                    {
                        if (!await reader.ReadAsync().ConfigureAwait(false))
                        {
                            return null;
                        }

                        DateTime? lockoutUntil = null;
                        if (!reader.IsDBNull(8))
                        {
                            lockoutUntil = reader.GetDateTime(8);
                        }

                        return new StaffModel(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                            reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetBoolean(6),
                            reader.GetInt32(7), lockoutUntil, reader.GetBoolean(9));
                    }
                }
            }
        }

        // Wrong password: one atomic statement (A3)
        public async Task<int> RecordFailedLoginAsync(int staffId, string verifiedHash)
        {
            string query = @"UPDATE dbo.Staff SET
                    FailedLoginAttempts = CASE WHEN LockoutUntil IS NOT NULL THEN 1 ELSE FailedLoginAttempts + 1 END,
                    LockoutUntil = CASE
                        WHEN LockoutUntil IS NULL AND FailedLoginAttempts + 1 >= @Max
                            THEN DATEADD(minute, @Minutes, SYSUTCDATETIME())
                        ELSE NULL END
                WHERE StaffID = @StaffID AND IsActive = 1 AND PasswordHash = @Hash
                  AND (LockoutUntil IS NULL OR LockoutUntil <= SYSUTCDATETIME())";

            SqlParameter[] parameters = new SqlParameter[]
            {
                IntParameter("@StaffID", staffId),
                TextParameter("@Hash", verifiedHash, 256),
                IntParameter("@Max", MaxFailedAttempts),
                IntParameter("@Minutes", LockoutMinutes)
            };

            return await ExecuteAsync(query, parameters).ConfigureAwait(false);
        }

        // Correct password: reset the counter only if nothing changed during the check
        // 0 rows means the login must fail
        public async Task<int> RecordSuccessfulLoginAsync(int staffId, string verifiedHash)
        {
            string query = @"UPDATE dbo.Staff SET FailedLoginAttempts = 0, LockoutUntil = NULL
                WHERE StaffID = @StaffID AND IsActive = 1 AND PasswordHash = @Hash
                  AND (LockoutUntil IS NULL OR LockoutUntil <= SYSUTCDATETIME())";

            SqlParameter[] parameters = new SqlParameter[]
            {
                IntParameter("@StaffID", staffId),
                TextParameter("@Hash", verifiedHash, 256)
            };

            return await ExecuteAsync(query, parameters).ConfigureAwait(false);
        }

        // Session check (A6): returns the account only if it is active and its password is unchanged
        // The fingerprint is compared inside SQL, so the hash never leaves the database
        public async Task<StaffSummary> GetSessionStateAsync(int staffId, byte[] passwordFingerprint)
        {
            string query = "SELECT " + SummaryColumns + @" FROM dbo.Staff
                WHERE StaffID = @StaffID AND IsActive = 1
                  AND HASHBYTES('SHA2_256', PasswordHash) = @Fingerprint";

            SqlParameter[] parameters = new SqlParameter[]
            {
                IntParameter("@StaffID", staffId),
                new SqlParameter("@Fingerprint", SqlDbType.VarBinary, 32) { Value = passwordFingerprint }
            };

            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add(parameters[0]);
                    command.Parameters.Add(parameters[1]);

                    using (SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync().ConfigureAwait(false))
                        {
                            return MapSummary(reader);
                        }

                        return null;
                    }
                }
            }
        }

        //Passwords
        // Voluntary change: compare-and-swap on the hash that was verified
        public async Task<int> ChangeOwnPasswordAsync(int staffId, string expectedHash, string newHash)
        {
            string query = @"UPDATE dbo.Staff SET PasswordHash = @NewHash, MustChangePassword = 0
                WHERE StaffID = @StaffID AND IsActive = 1 AND PasswordHash = @OldHash";

            SqlParameter[] parameters = new SqlParameter[]
            {
                IntParameter("@StaffID", staffId),
                TextParameter("@OldHash", expectedHash, 256),
                TextParameter("@NewHash", newHash, 256)
            };

            return await ExecuteAsync(query, parameters).ConfigureAwait(false);
        }

        // Administrator reset: new temporary password, must be changed at next login, lockout cleared
        // IsActive is not touched; the actor cannot reset their own password this way
        public async Task<int> AdminResetPasswordAsync(int actorId, int targetId, string newHash)
        {
            string query = @"UPDATE dbo.Staff SET PasswordHash = @NewHash, MustChangePassword = 1,
                    FailedLoginAttempts = 0, LockoutUntil = NULL
                WHERE StaffID = @TargetID AND @TargetID <> @ActorID AND " + ActorIsAdministrator;

            SqlParameter[] parameters = new SqlParameter[]
            {
                IntParameter("@ActorID", actorId),
                IntParameter("@TargetID", targetId),
                TextParameter("@NewHash", newHash, 256)
            };

            return await ExecuteAsync(query, parameters).ConfigureAwait(false);
        }

        //Administration 

        public async Task<int> UnlockAsync(int actorId, int targetId)
        {
            string query = @"UPDATE dbo.Staff SET FailedLoginAttempts = 0, LockoutUntil = NULL
                WHERE StaffID = @TargetID AND " + ActorIsAdministrator;

            return await ExecuteAsync(query, ActorTarget(actorId, targetId)).ConfigureAwait(false);
        }

        // Name and email only; the username never changes (D27)
        public async Task<int> UpdateStaffDetailsAsync(int actorId, int targetId, string staffName, string email)
        {
            string query = @"UPDATE dbo.Staff SET StaffName = @Name, Email = @Email
                WHERE StaffID = @TargetID AND " + ActorIsAdministrator;

            SqlParameter[] parameters = new SqlParameter[]
            {
                IntParameter("@ActorID", actorId),
                IntParameter("@TargetID", targetId),
                TextParameter("@Name", staffName, 100),
                TextParameter("@Email", email, 100)
            };

            return await ExecuteAsync(query, parameters).ConfigureAwait(false);
        }

        public async Task<int> ReactivateAsync(int actorId, int targetId)
        {
            string query = @"UPDATE dbo.Staff SET IsActive = 1
                WHERE StaffID = @TargetID AND " + ActorIsAdministrator;

            return await ExecuteAsync(query, ActorTarget(actorId, targetId)).ConfigureAwait(false);
        }

        // Staff sorted by name; lockout details are left out unless includeLockout is true (A4)
        public async Task<LinkedList<StaffSummary>> GetStaffSummariesAsync(bool activeOnly, bool includeLockout)
        {
            string columns = SummaryColumns;
            if (!includeLockout)
            {
                columns = @"StaffID, StaffName, Role, Email, Username, IsActive, MustChangePassword, 0,
                    CAST(NULL AS DATETIME2)";
            }

            string query = "SELECT " + columns + " FROM dbo.Staff";
            if (activeOnly)
            {
                query += " WHERE IsActive = 1";
            }
            query += " ORDER BY StaffName, StaffID";

            return await ReadSummariesAsync(query, new SqlParameter[0]).ConfigureAwait(false);
        }

        // Deactivate (D17, D18) or change role, in one local transaction (staff administration)
        // newRole = null means deactivate; otherwise the role is changed
        // Steps: lock every Administrator, the actor and the target (StaffID order);
        // re-check the actor; keep at least one active Administrator; for deactivation,
        // refuse while the target still has Enquiry or Confirmed events; then update
        public async Task<ServiceResult<bool>> DeactivateOrChangeRoleAsync(int actorId, int targetId, string newRole)
        {
            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string lockQuery = @"SELECT StaffID, Role, IsActive FROM dbo.Staff WITH (UPDLOCK, HOLDLOCK)
                            WHERE Role = 'Administrator' OR StaffID = @ActorID OR StaffID = @TargetID
                            ORDER BY StaffID";

                        bool actorIsAdministrator = false;
                        bool targetFound = false;
                        bool targetIsActive = false;
                        string targetRole = null;
                        int activeAdministrators = 0;

                        using (SqlCommand command = new SqlCommand(lockQuery, connection, transaction))
                        {
                            command.Parameters.Add(IntParameter("@ActorID", actorId));
                            command.Parameters.Add(IntParameter("@TargetID", targetId));

                            using (SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                            {
                                while (await reader.ReadAsync().ConfigureAwait(false))
                                {
                                    int id = reader.GetInt32(0);
                                    string role = reader.GetString(1);
                                    bool active = reader.GetBoolean(2);

                                    if (role == "Administrator" && active)
                                    {
                                        activeAdministrators++;
                                    }

                                    if (id == actorId && role == "Administrator" && active)
                                    {
                                        actorIsAdministrator = true;
                                    }

                                    if (id == targetId)
                                    {
                                        targetFound = true;
                                        targetIsActive = active;
                                        targetRole = role;
                                    }
                                }
                            }
                        }

                        ServiceResult<bool> refusal = null;

                        if (!actorIsAdministrator)
                        {
                            refusal = ServiceResult<bool>.Failure(ServiceErrorCodes.PermissionDenied,
                                "You do not have permission to do this.");
                        }
                        else if (!targetFound)
                        {
                            refusal = ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound,
                                "The staff member does not exist.");
                        }
                        else if (targetId == actorId)
                        {
                            refusal = ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed,
                                "You cannot deactivate yourself or change your own role.");
                        }
                        else if (targetRole == "Administrator" && targetIsActive && activeAdministrators <= 1
                            && (newRole == null || newRole != "Administrator"))
                        {
                            refusal = ServiceResult<bool>.Failure(ServiceErrorCodes.LastAdministrator,
                                "At least one active Administrator must remain.");
                        }

                        if (refusal == null && newRole == null)
                        {
                            // Ongoing events must be reassigned first (D17)
                            string eventQuery = @"SELECT COUNT(*) FROM dbo.Events WITH (UPDLOCK, HOLDLOCK)
                                WHERE StaffID = @TargetID AND Status IN ('Enquiry', 'Confirmed')";

                            using (SqlCommand command = new SqlCommand(eventQuery, connection, transaction))
                            {
                                command.Parameters.Add(IntParameter("@TargetID", targetId));
                                int ongoing = (int)await command.ExecuteScalarAsync().ConfigureAwait(false);

                                if (ongoing > 0)
                                {
                                    refusal = ServiceResult<bool>.Failure(ServiceErrorCodes.InUse,
                                        "This staff member still has " + ongoing
                                        + " Enquiry or Confirmed event(s). Reassign them first.");
                                }
                            }
                        }

                        if (refusal != null)
                        {
                            transaction.Rollback();
                            return refusal;
                        }

                        string update;
                        if (newRole == null)
                        {
                            update = "UPDATE dbo.Staff SET IsActive = 0 WHERE StaffID = @TargetID";
                        }
                        else
                        {
                            update = "UPDATE dbo.Staff SET Role = @Role WHERE StaffID = @TargetID";
                        }

                        using (SqlCommand command = new SqlCommand(update, connection, transaction))
                        {
                            command.Parameters.Add(IntParameter("@TargetID", targetId));
                            if (newRole != null)
                            {
                                command.Parameters.Add(TextParameter("@Role", newRole, 20));
                            }
                            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                        }

                        transaction.Commit();
                        return ServiceResult<bool>.Success(true);
                    }
                    catch (SqlException)
                    {
                        TryRollback(transaction);
                        throw;
                    }
                }
            }
        }

        // ---------------- Helpers ----------------

        internal static void TryRollback(SqlTransaction transaction)
        {
            try
            {
                transaction.Rollback();
            }
            catch (InvalidOperationException)
            {
                // The transaction was already ended by the server
            }
            catch (SqlException)
            {
                // The connection is broken; the server rolls back by itself
            }
        }

        internal static SqlParameter IntParameter(string name, int value)
        {
            SqlParameter parameter = new SqlParameter(name, SqlDbType.Int);
            parameter.Value = value;
            return parameter;
        }

        internal static SqlParameter TextParameter(string name, string value, int size)
        {
            SqlParameter parameter = new SqlParameter(name, SqlDbType.NVarChar, size);
            if (value == null)
            {
                parameter.Value = DBNull.Value;
            }
            else
            {
                parameter.Value = value;
            }
            return parameter;
        }

        private static SqlParameter[] ActorTarget(int actorId, int targetId)
        {
            return new SqlParameter[] { IntParameter("@ActorID", actorId), IntParameter("@TargetID", targetId) };
        }

        private static async Task<int> ExecuteAsync(string query, SqlParameter[] parameters)
        {
            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        command.Parameters.Add(parameters[i]);
                    }

                    return await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }
        }

        private static async Task<LinkedList<StaffSummary>> ReadSummariesAsync(string query, SqlParameter[] parameters)
        {
            LinkedList<StaffSummary> summaries = new LinkedList<StaffSummary>();

            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        command.Parameters.Add(parameters[i]);
                    }

                    using (SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync().ConfigureAwait(false))
                        {
                            summaries.Insert(MapSummary(reader));
                        }
                    }
                }
            }

            return summaries;
        }

        // Convert a record selected with SummaryColumns into a StaffSummary
        private static StaffSummary MapSummary(SqlDataReader reader)
        {
            DateTime? lockoutUntil = null;
            if (!reader.IsDBNull(8))
            {
                lockoutUntil = reader.GetDateTime(8);
            }

            return new StaffSummary(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetBoolean(5), reader.GetBoolean(6),
                reader.GetInt32(7), lockoutUntil);
        }
    }
}
