using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using EventManagementSystem.Database;

namespace EventManagementSystem.AsyncRepositories
{
    internal class AsyncVenueRepository
    {
        private VenueModel MapVenue(SqlDataReader reader)
        {
            return new VenueModel(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetBoolean(4)
            );
        }

        // Retrieve all venues from the database
        public async Task<HashTable<int, VenueModel>> GetAllVenuesAsync(
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // A new hash table for every call, so concurrent calls never share one
            HashTable<int, VenueModel> venues =
                new HashTable<int, VenueModel>(16);

            string query = @"SELECT VenueID, Name,
                Location, Capacity, IsActive
                FROM dbo.Venues";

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
                            VenueModel venue = MapVenue(reader);

                            venues.Insert(
                                venue.GetVenueId(), venue);
                        }
                    }
                }
            }

            return venues;
        }

        // Retrieve a specific venue by its ID
        public async Task<VenueModel> GetVenueByIdAsync(int venueId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
           
            if (venueId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(venueId));
            }

            string query = @"SELECT VenueID, Name,
                Location, Capacity, IsActive
                FROM dbo.Venues
                WHERE VenueID = @VenueID";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@VenueID", SqlDbType.Int).Value = venueId;

                    using (SqlDataReader reader = await command
                        .ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            return MapVenue(reader);
                        }
                    }
                }
            }

            // Return null if the venue does not exist
            return null;
        }

        // Insert a new venue and return it with the generated ID
        public async Task<VenueModel> InsertVenueAsync(VenueModel venue,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Validate the venue
            if (venue == null)
            {
                throw new ArgumentNullException(nameof(venue));
            }

            // Ensure the venue ID is 0 (not yet persisted)
            if (venue.GetVenueId() != 0)
            {
                throw new ArgumentException(
                    "Venue has already been persisted.",
                    nameof(venue));
            }

            string query = @"INSERT INTO dbo.Venues
                 (Name, Location, Capacity, IsActive)
                 VALUES
                 (@Name, @Location, @Capacity, @IsActive);

                 SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@Name",
                        SqlDbType.NVarChar, 100).Value = venue.GetName();

                    command.Parameters.Add("@Location",
                        SqlDbType.NVarChar, 100).Value = venue.GetLocation();

                    command.Parameters.Add("@Capacity",
                        SqlDbType.Int).Value = venue.GetCapacity();

                    command.Parameters.Add("@IsActive",
                        SqlDbType.Bit).Value = venue.GetIsActive();

                    // Check for cancellation before executing the INSERT.
                    // Caller cancellation is not applied once execution begins.
                    cancellationToken.ThrowIfCancellationRequested();

                    int venueId = (int)await command
                        .ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(false);

                    // Return a new VenueModel with the generated ID
                    return new VenueModel(
                        venueId,
                        venue.GetName(),
                        venue.GetLocation(),
                        venue.GetCapacity(),
                        venue.GetIsActive()
                    );
                }
            }
        }

        // Update an existing venue in the database
        public async Task<bool> UpdateVenueAsync(VenueModel venue,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Validate the venue
            if (venue == null)
            {
                throw new ArgumentNullException(nameof(venue));
            }

            // Ensure the venue has a valid persisted ID
            if (venue.GetVenueId() <= 0)
            {
                throw new ArgumentException(
                    "Venue has not been persisted.",
                    nameof(venue));
            }

            string query = @"UPDATE dbo.Venues
                 SET Name = @Name,
                     Location = @Location,
                     Capacity = @Capacity,
                     IsActive = @IsActive
                 WHERE VenueID = @VenueID;";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@Name",
                        SqlDbType.NVarChar, 100).Value = venue.GetName();

                    command.Parameters.Add("@Location",
                        SqlDbType.NVarChar, 100).Value = venue.GetLocation();

                    command.Parameters.Add("@Capacity",
                        SqlDbType.Int).Value = venue.GetCapacity();

                    command.Parameters.Add("@IsActive",
                        SqlDbType.Bit).Value = venue.GetIsActive();

                    command.Parameters.Add("@VenueID",
                        SqlDbType.Int).Value = venue.GetVenueId();

                    // Writes are not cancelled once sent (see InsertVenueAsync)
                    cancellationToken.ThrowIfCancellationRequested();

                    int rowsAffected = await command
                        .ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);

                    return rowsAffected > 0;
                }
            }
        }

        // Delete a venue that has no associated events
        public async Task<bool> DeleteVenueAsync(int venueId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // Validate the venue ID
            if (venueId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(venueId));
            }

            // Delete only if no associated events exist
            string query = @"DELETE FROM dbo.Venues
                 WHERE VenueID = @VenueID
                 AND NOT EXISTS (
                     SELECT 1
                     FROM dbo.Events
                     WHERE VenueID = @VenueID
                 );";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@VenueID",
                        SqlDbType.Int).Value = venueId;

                    // Writes are not cancelled once sent (see InsertVenueAsync)
                    cancellationToken.ThrowIfCancellationRequested();

                    int rowsAffected = await command
                        .ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);

                    return rowsAffected > 0;
                }
            }
        }
    }
}
