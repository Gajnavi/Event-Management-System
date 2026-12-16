using System;
using System.Data;
using System.Data.SqlClient;
using EventManagementSystem.Database;

namespace EventManagementSystem.Repositories
{
    internal class VenueRepository
    {
        // Convert a database record into a VenueModel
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
        public HashTable<int, VenueModel> GetAllVenues()
        {
            HashTable<int, VenueModel> venues =
                new HashTable<int, VenueModel>(16);

            string query = @"SELECT VenueID, Name,
                Location, Capacity, IsActive
                FROM dbo.Venues";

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
        public VenueModel GetVenueById(int venueId)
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
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@VenueID", SqlDbType.Int).Value = venueId;

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapVenue(reader);
                        }
                    }
                }
            }

            return null;
        }
        public VenueModel InsertVenue(VenueModel venue)
        {
            // Validate the venue.
            if (venue == null)
            {
                throw new ArgumentNullException(nameof(venue));
            }

            // Ensure the venue ID is 0 (not yet persisted).
            if (venue.GetVenueId() != 0)
            {
                throw new ArgumentException(
                    "Venue has already been persisted.",
                    nameof(venue));
            }
            // Insert the venue using parameterised SQL.
            string query = @"INSERT INTO dbo.Venues
                 (Name, Location, Capacity, IsActive)
                 VALUES
                 (@Name, @Location, @Capacity, @IsActive);

                 SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                connection.Open();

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

                    // Retrieve the automatically generated VenueID.
                    int venueId = (int)command.ExecuteScalar();

                    // Return a new VenueModel with the generated ID.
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
        // Update an existing venue in the database.
        public bool UpdateVenue(VenueModel venue)
        {
            // Validate the venue.
            if (venue == null)
            {
                throw new ArgumentNullException(nameof(venue));
            }
            // Ensure the venue has a valid persisted ID.
            if (venue.GetVenueId() <= 0)
            {
                throw new ArgumentException(
                    "Venue has not been persisted.",
                    nameof(venue));
            }

            // Update the venue using parameterised SQL.
            string query = @"UPDATE dbo.Venues
                 SET Name = @Name,
                     Location = @Location,
                     Capacity = @Capacity,
                     IsActive = @IsActive
                 WHERE VenueID = @VenueID;";
            // Return whether the update was successful.
            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command = new SqlCommand(query, connection))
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

                    // Execute the update and return the result.
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;

                }
            }
        }

        // Delete a venue that has no associated events.
        public bool DeleteVenue(int venueId)
        {
            // Validate the venue ID.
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

            // Create the database connection
            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@VenueID",
    SqlDbType.Int).Value = venueId;

                    // Execute the deletion and return the result.
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }


        }

    }
}

