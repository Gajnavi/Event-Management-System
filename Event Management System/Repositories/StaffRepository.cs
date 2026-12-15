using System;
using System.Data;
using System.Data.SqlClient;
using EventManagementSystem.Database;

namespace EventManagementSystem.Repositories
{
    // Staff are never permanently deleted (blocked by a database trigger)
    // Deactivation is done through UpdateStaff by setting IsActive to false
    // Password hashing, login and lockout rules belong to a later version
    internal class StaffRepository
    {
        // Convert a database record into a StaffModel
        // LockoutUntil can be NULL
        private StaffModel MapStaff(SqlDataReader reader)
        {
            DateTime? lockoutUntil = null;

            if (!reader.IsDBNull(8))
            {
                lockoutUntil = reader.GetDateTime(8);
            }

            return new StaffModel(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetBoolean(6),
                reader.GetInt32(7),
                lockoutUntil,
                reader.GetBoolean(9)
            );
        }

        // Retrieve all staff from the database
        public HashTable<int, StaffModel> GetAllStaff()
        {
            HashTable<int, StaffModel> staff =
                new HashTable<int, StaffModel>(16);

            string query = @"SELECT StaffID, StaffName, Role, Email,
                Username, PasswordHash, IsActive, FailedLoginAttempts,
                LockoutUntil, MustChangePassword
                FROM dbo.Staff";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            StaffModel member = MapStaff(reader);

                            // Add the staff member to the hash table
                            staff.Insert(
                                member.GetStaffId(), member);
                        }
                    }
                }
            }

            return staff;
        }

        // Retrieve a specific staff member by its ID
        public StaffModel GetStaffById(int staffId)
        {
            // Check if the staff ID is valid
            if (staffId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(staffId));
            }

            string query = @"SELECT StaffID, StaffName, Role, Email,
                Username, PasswordHash, IsActive, FailedLoginAttempts,
                LockoutUntil, MustChangePassword
                FROM dbo.Staff
                WHERE StaffID = @StaffID";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@StaffID", SqlDbType.Int).Value = staffId;

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapStaff(reader);
                        }
                    }
                }
            }

            // Return null if the staff member does not exist
            return null;
        }

        // Insert a new staff member and return it with the generated ID
        // The password must already be hashed before it reaches this method
        public StaffModel InsertStaff(StaffModel staff)
        {
            // Validate the staff member
            if (staff == null)
            {
                throw new ArgumentNullException(nameof(staff));
            }

            // Ensure the staff ID is 0 (not yet persisted)
            if (staff.GetStaffId() != 0)
            {
                throw new ArgumentException(
                    "Staff member has already been persisted.",
                    nameof(staff));
            }

            string query = @"INSERT INTO dbo.Staff
                 (StaffName, Role, Email, Username, PasswordHash,
                  IsActive, FailedLoginAttempts, LockoutUntil,
                  MustChangePassword)
                 VALUES
                 (@StaffName, @Role, @Email, @Username, @PasswordHash,
                  @IsActive, @FailedLoginAttempts, @LockoutUntil,
                  @MustChangePassword);

                 SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddStaffParameters(command, staff);

                    // Get the generated ID
                    int staffId = (int)command.ExecuteScalar();

                    // Return a new StaffModel with the generated ID
                    return new StaffModel(
                        staffId,
                        staff.GetStaffName(),
                        staff.GetRole(),
                        staff.GetEmail(),
                        staff.GetUsername(),
                        staff.GetPasswordHash(),
                        staff.GetIsActive(),
                        staff.GetFailedLoginAttempts(),
                        staff.GetLockoutUntil(),
                        staff.GetMustChangePassword()
                    );
                }
            }
        }

        // Update an existing staff member in the database
        public bool UpdateStaff(StaffModel staff)
        {
            // Validate the staff member
            if (staff == null)
            {
                throw new ArgumentNullException(nameof(staff));
            }

            // Ensure the staff member has a valid persisted ID
            if (staff.GetStaffId() <= 0)
            {
                throw new ArgumentException(
                    "Staff member has not been persisted.",
                    nameof(staff));
            }

            string query = @"UPDATE dbo.Staff
                 SET StaffName = @StaffName,
                     Role = @Role,
                     Email = @Email,
                     Username = @Username,
                     PasswordHash = @PasswordHash,
                     IsActive = @IsActive,
                     FailedLoginAttempts = @FailedLoginAttempts,
                     LockoutUntil = @LockoutUntil,
                     MustChangePassword = @MustChangePassword
                 WHERE StaffID = @StaffID;";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddStaffParameters(command, staff);

                    command.Parameters.Add("@StaffID",
                        SqlDbType.Int).Value = staff.GetStaffId();

                    // Update the existing record and return the result
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }
        }

        // Add the staff values used by both insert and update
        private void AddStaffParameters(SqlCommand command, StaffModel staff)
        {
            command.Parameters.Add("@StaffName",
                SqlDbType.NVarChar, 100).Value = staff.GetStaffName();

            command.Parameters.Add("@Role",
                SqlDbType.NVarChar, 20).Value = staff.GetRole();

            command.Parameters.Add("@Email",
                SqlDbType.NVarChar, 100).Value = staff.GetEmail();

            command.Parameters.Add("@Username",
                SqlDbType.NVarChar, 50).Value = staff.GetUsername();

            command.Parameters.Add("@PasswordHash",
                SqlDbType.NVarChar, 256).Value = staff.GetPasswordHash();

            command.Parameters.Add("@IsActive",
                SqlDbType.Bit).Value = staff.GetIsActive();

            command.Parameters.Add("@FailedLoginAttempts",
                SqlDbType.Int).Value = staff.GetFailedLoginAttempts();

            // Store NULL when the account is not locked
            if (staff.GetLockoutUntil().HasValue)
            {
                command.Parameters.Add("@LockoutUntil",
                    SqlDbType.DateTime2).Value = staff.GetLockoutUntil().Value;
            }
            else
            {
                command.Parameters.Add("@LockoutUntil",
                    SqlDbType.DateTime2).Value = DBNull.Value;
            }

            command.Parameters.Add("@MustChangePassword",
                SqlDbType.Bit).Value = staff.GetMustChangePassword();
        }
    }
}
