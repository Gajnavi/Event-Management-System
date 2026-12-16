using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using EventManagementSystem.Database;

namespace EventManagementSystem.AsyncRepositories
{
    // Asynchronous version of Repositories.VendorRepository
    // Vendors are never permanently deleted (blocked by a database trigger)
    // Deactivation is done through UpdateVendorAsync by setting IsActive to false
    // ConfigureAwait(false) is used because this layer never needs to return to the UI thread
    internal class AsyncVendorRepository
    {
        // Convert a database record into a VendorModel
        // ServiceDescription, ContactName, Phone and Email can be NULL
        // ReadAsync has already loaded the whole row, so reading the columns needs no await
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
        public async Task<HashTable<int, VendorModel>> GetAllVendorsAsync(
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // A new hash table for every call, so concurrent calls never share one
            HashTable<int, VendorModel> vendors =
                new HashTable<int, VendorModel>(16);

            string query = @"SELECT VendorID, CompanyName, ServiceType,
                ServiceDescription, ContactName, Phone, Email, IsActive
                FROM dbo.Vendors";

            // The using blocks close the reader and return the connection to the pool,
            // even if an exception or cancellation happens part-way through
            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    using (SqlDataReader reader = await command
                        .ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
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
        public async Task<VendorModel> GetVendorByIdAsync(int vendorId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // In an async method this exception is stored in the returned task
            // and is seen by the caller when the task is awaited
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
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@VendorID", SqlDbType.Int).Value = vendorId;

                    using (SqlDataReader reader = await command
                        .ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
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
        public async Task<VendorModel> InsertVendorAsync(VendorModel vendor,
            CancellationToken cancellationToken = default(CancellationToken))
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
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddVendorParameters(command, vendor);

                    // Check for cancellation before executing the INSERT.
                    // Caller cancellation is not applied once execution begins.
                    cancellationToken.ThrowIfCancellationRequested();

                    int vendorId = (int)await command
                        .ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(false);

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
        public async Task<bool> UpdateVendorAsync(VendorModel vendor,
            CancellationToken cancellationToken = default(CancellationToken))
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
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddVendorParameters(command, vendor);

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = vendor.GetVendorId();

                    // Writes are not cancelled once sent (see InsertVendorAsync)
                    cancellationToken.ThrowIfCancellationRequested();

                    int rowsAffected = await command
                        .ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);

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
