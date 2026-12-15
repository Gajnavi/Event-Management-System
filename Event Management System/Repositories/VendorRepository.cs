using System;
using System.Data;
using System.Data.SqlClient;
using EventManagementSystem.Database;

namespace EventManagementSystem.Repositories
{
    // Vendors are never permanently deleted (blocked by a database trigger)
    // Deactivation is done through UpdateVendor by setting IsActive to false
    internal class VendorRepository
    {
        // Convert a database record into a VendorModel
        // ServiceDescription, ContactName, Phone and Email can be NULL
        private VendorModel MapVendor(SqlDataReader reader)
        {
            string serviceDescription = null;
            string contactName = null;
            string phone = null;
            string email = null;

            if (!reader.IsDBNull(3))
            {
                serviceDescription = reader.GetString(3);
            }

            if (!reader.IsDBNull(4))
            {
                contactName = reader.GetString(4);
            }

            if (!reader.IsDBNull(5))
            {
                phone = reader.GetString(5);
            }

            if (!reader.IsDBNull(6))
            {
                email = reader.GetString(6);
            }

            return new VendorModel(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                serviceDescription,
                contactName,
                phone,
                email,
                reader.GetBoolean(7)
            );
        }

        // Retrieve all vendors (active and inactive) from the database
        public HashTable<int, VendorModel> GetAllVendors()
        {
            HashTable<int, VendorModel> vendors =
                new HashTable<int, VendorModel>(16);

            string query = @"SELECT VendorID, CompanyName, ServiceType,
                ServiceDescription, ContactName, Phone, Email, IsActive
                FROM dbo.Vendors";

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
                            VendorModel vendor = MapVendor(reader);

                            // Add the vendor to the hash table
                            vendors.Insert(
                                vendor.GetVendorId(), vendor);
                        }
                    }
                }
            }

            return vendors;
        }

        // Retrieve a specific vendor by its ID
        public VendorModel GetVendorById(int vendorId)
        {
            // Check if the vendor ID is valid
            if (vendorId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(vendorId));
            }

            string query = @"SELECT VendorID, CompanyName, ServiceType,
                ServiceDescription, ContactName, Phone, Email, IsActive
                FROM dbo.Vendors
                WHERE VendorID = @VendorID";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@VendorID", SqlDbType.Int).Value = vendorId;

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapVendor(reader);
                        }
                    }
                }
            }

            // Return null if the vendor does not exist
            return null;
        }

        // Insert a new vendor and return it with the generated ID
        public VendorModel InsertVendor(VendorModel vendor)
        {
            // Validate the vendor
            if (vendor == null)
            {
                throw new ArgumentNullException(nameof(vendor));
            }

            // Ensure the vendor ID is 0 (not yet persisted)
            if (vendor.GetVendorId() != 0)
            {
                throw new ArgumentException(
                    "Vendor has already been persisted.",
                    nameof(vendor));
            }

            string query = @"INSERT INTO dbo.Vendors
                 (CompanyName, ServiceType, ServiceDescription,
                  ContactName, Phone, Email, IsActive)
                 VALUES
                 (@CompanyName, @ServiceType, @ServiceDescription,
                  @ContactName, @Phone, @Email, @IsActive);

                 SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddVendorParameters(command, vendor);

                    // Get the generated ID
                    int vendorId = (int)command.ExecuteScalar();

                    // Return a new VendorModel with the generated ID
                    return new VendorModel(
                        vendorId,
                        vendor.GetCompanyName(),
                        vendor.GetServiceType(),
                        vendor.GetServiceDescription(),
                        vendor.GetContactName(),
                        vendor.GetPhone(),
                        vendor.GetEmail(),
                        vendor.GetIsActive()
                    );
                }
            }
        }

        // Update an existing vendor in the database
        public bool UpdateVendor(VendorModel vendor)
        {
            // Validate the vendor
            if (vendor == null)
            {
                throw new ArgumentNullException(nameof(vendor));
            }

            // Ensure the vendor has a valid persisted ID
            if (vendor.GetVendorId() <= 0)
            {
                throw new ArgumentException(
                    "Vendor has not been persisted.",
                    nameof(vendor));
            }

            string query = @"UPDATE dbo.Vendors
                 SET CompanyName = @CompanyName,
                     ServiceType = @ServiceType,
                     ServiceDescription = @ServiceDescription,
                     ContactName = @ContactName,
                     Phone = @Phone,
                     Email = @Email,
                     IsActive = @IsActive
                 WHERE VendorID = @VendorID;";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddVendorParameters(command, vendor);

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = vendor.GetVendorId();

                    // Update the existing record and return the result
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }
        }

        // Add the vendor values used by both insert and update
        private void AddVendorParameters(SqlCommand command, VendorModel vendor)
        {
            command.Parameters.Add("@CompanyName",
                SqlDbType.NVarChar, 100).Value = vendor.GetCompanyName();

            command.Parameters.Add("@ServiceType",
                SqlDbType.NVarChar, 30).Value = vendor.GetServiceType();

            // Store NULL when the optional fields are empty
            command.Parameters.Add("@ServiceDescription",
                SqlDbType.NVarChar, 100).Value =
                (object)vendor.GetServiceDescription() ?? DBNull.Value;

            command.Parameters.Add("@ContactName",
                SqlDbType.NVarChar, 100).Value =
                (object)vendor.GetContactName() ?? DBNull.Value;

            command.Parameters.Add("@Phone",
                SqlDbType.NVarChar, 20).Value =
                (object)vendor.GetPhone() ?? DBNull.Value;

            command.Parameters.Add("@Email",
                SqlDbType.NVarChar, 100).Value =
                (object)vendor.GetEmail() ?? DBNull.Value;

            command.Parameters.Add("@IsActive",
                SqlDbType.Bit).Value = vendor.GetIsActive();
        }
    }
}
