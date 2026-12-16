using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using EventManagementSystem.Database;

namespace EventManagementSystem.AsyncRepositories
{
    // Asynchronous version of Repositories.EventVendorRepository
    // EventVendors is a junction table with a composite key (EventID, VendorID),
    // so associations are returned in the custom LinkedList rather than a hash table
    // ConfigureAwait(false) is used because this layer never needs to return to the UI thread
    internal class AsyncEventVendorRepository
    {
        // Convert a database record into an EventVendorModel
        private EventVendorModel MapEventVendor(SqlDataReader reader)
        {
            return new EventVendorModel(
                reader.GetInt32(0),
                reader.GetInt32(1)
            );
        }

        // Retrieve all event-vendor associations
        public async Task<LinkedList<EventVendorModel>> GetAllEventVendorsAsync(
            CancellationToken cancellationToken = default(CancellationToken))
        {
            string query = @"SELECT EventID, VendorID
                FROM dbo.EventVendors
                ORDER BY EventID, VendorID";

            return await GetEventVendorsAsync(query, null, 0, cancellationToken)
                .ConfigureAwait(false);
        }

        // Retrieve all vendors linked to a specific event
        public async Task<LinkedList<EventVendorModel>> GetEventVendorsByEventIdAsync(
            int eventId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Check if the event ID is valid
            // (seen by the caller when the returned task is awaited)
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(eventId));
            }

            string query = @"SELECT EventID, VendorID
                FROM dbo.EventVendors
                WHERE EventID = @ID
                ORDER BY VendorID";

            return await GetEventVendorsAsync(query, "@ID", eventId, cancellationToken)
                .ConfigureAwait(false);
        }

        // Retrieve all events linked to a specific vendor
        public async Task<LinkedList<EventVendorModel>> GetEventVendorsByVendorIdAsync(
            int vendorId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Check if the vendor ID is valid
            if (vendorId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vendorId));
            }

            string query = @"SELECT EventID, VendorID
                FROM dbo.EventVendors
                WHERE VendorID = @ID
                ORDER BY EventID";

            return await GetEventVendorsAsync(query, "@ID", vendorId, cancellationToken)
                .ConfigureAwait(false);
        }

        // Run a select query and add each association to a linked list
        // The ID parameter is only added when a name is given
        // This helper reads from the database, so unlike the mapping helper it is asynchronous
        private async Task<LinkedList<EventVendorModel>> GetEventVendorsAsync(
            string query, string parameterName, int id,
            CancellationToken cancellationToken)
        {
            // A new linked list for every call, so concurrent calls never share one
            LinkedList<EventVendorModel> eventVendors =
                new LinkedList<EventVendorModel>();

            // The using blocks close the reader and return the connection to the pool,
            // even if an exception or cancellation happens part-way through
            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    if (parameterName != null)
                    {
                        command.Parameters.Add(
                            parameterName, SqlDbType.Int).Value = id;
                    }

                    using (SqlDataReader reader = await command
                        .ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            // Add the association to the linked list
                            eventVendors.Insert(MapEventVendor(reader));
                        }
                    }
                }
            }

            return eventVendors;
        }

        // Check whether an event is already linked to a vendor
        public async Task<bool> EventVendorExistsAsync(int eventId, int vendorId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Check if the IDs are valid
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(eventId));
            }

            if (vendorId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vendorId));
            }

            string query = @"SELECT COUNT(*)
                FROM dbo.EventVendors
                WHERE EventID = @EventID
                AND VendorID = @VendorID";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventId;

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = vendorId;

                    // This is a read, so it can be cancelled at any point
                    int count = (int)await command
                        .ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

                    return count > 0;
                }
            }
        }

        // Link a vendor to an event
        // Returns false if the association already exists,
        // the vendor is inactive or the event is Completed or Cancelled
        public async Task<bool> InsertEventVendorAsync(EventVendorModel eventVendor,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Validate the association
            if (eventVendor == null)
            {
                throw new ArgumentNullException(nameof(eventVendor));
            }

            // Insert only if the same association does not already exist,
            // the vendor is active and the event is not Completed or Cancelled
            // Invalid event or vendor IDs are rejected by the foreign keys
            string query = @"INSERT INTO dbo.EventVendors
                 (EventID, VendorID)
                 SELECT @EventID, @VendorID
                 WHERE NOT EXISTS (
                     SELECT 1
                     FROM dbo.EventVendors
                     WHERE EventID = @EventID
                     AND VendorID = @VendorID
                 )
                 AND NOT EXISTS (
                     SELECT 1
                     FROM dbo.Vendors
                     WHERE VendorID = @VendorID
                     AND IsActive = 0
                 )
                 AND NOT EXISTS (
                     SELECT 1
                     FROM dbo.Events
                     WHERE EventID = @EventID
                     AND Status IN ('Completed', 'Cancelled')
                 );";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventVendor.GetEventId();

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = eventVendor.GetVendorId();

                    // Last point where cancellation is accepted;
                    // once the INSERT is sent it is allowed to finish
                    cancellationToken.ThrowIfCancellationRequested();

                    int rowsAffected = await command
                        .ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);

                    return rowsAffected > 0;
                }
            }
        }

        // Remove a vendor from an event
        // Associations of Completed or Cancelled events are kept as history
        public async Task<bool> DeleteEventVendorAsync(int eventId, int vendorId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Check if the IDs are valid
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(eventId));
            }

            if (vendorId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vendorId));
            }

            // Delete only if the event is not Completed or Cancelled
            string query = @"DELETE FROM dbo.EventVendors
                 WHERE EventID = @EventID
                 AND VendorID = @VendorID
                 AND NOT EXISTS (
                     SELECT 1
                     FROM dbo.Events
                     WHERE EventID = @EventID
                     AND Status IN ('Completed', 'Cancelled')
                 );";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventId;

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = vendorId;

                    // Writes are not cancelled once sent (see InsertEventVendorAsync)
                    cancellationToken.ThrowIfCancellationRequested();

                    int rowsAffected = await command
                        .ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);

                    return rowsAffected > 0;
                }
            }
        }
    }
}
