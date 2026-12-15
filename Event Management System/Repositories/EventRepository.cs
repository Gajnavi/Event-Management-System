using System;
using System.Data;
using System.Data.SqlClient;
using EventManagementSystem.Database;

namespace EventManagementSystem.Repositories
{
    // Events are never permanently deleted (blocked by a database trigger)
    // Cancellation is done through UpdateEvent by setting the status to Cancelled
    // Vendors are linked to events through EventVendorRepository
    internal class EventRepository
    {
        // Columns are listed in the same order as the EventModel constructor
        private const string SelectColumns = @"SELECT EventID, ClientID,
                StaffID, VenueID, EventName, EventType, OtherEventType,
                EventDescription, EventDate, GuestCount, Status,
                CancellationReason, CancelledAt, CancelledByStaffID
                FROM dbo.Events";

        // Convert a database record into an EventModel
        // OtherEventType, EventDescription and the cancellation fields can be NULL
        private EventModel MapEvent(SqlDataReader reader)
        {
            string otherEventType = null;
            string eventDescription = null;
            string cancellationReason = null;
            DateTime? cancelledAt = null;
            int? cancelledByStaffId = null;

            if (!reader.IsDBNull(6))
            {
                otherEventType = reader.GetString(6);
            }

            if (!reader.IsDBNull(7))
            {
                eventDescription = reader.GetString(7);
            }

            if (!reader.IsDBNull(11))
            {
                cancellationReason = reader.GetString(11);
            }

            if (!reader.IsDBNull(12))
            {
                cancelledAt = reader.GetDateTime(12);
            }

            if (!reader.IsDBNull(13))
            {
                cancelledByStaffId = reader.GetInt32(13);
            }

            return new EventModel(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetString(4),
                reader.GetString(5),
                otherEventType,
                eventDescription,
                reader.GetDateTime(8),
                reader.GetInt32(9),
                reader.GetString(10),
                cancellationReason,
                cancelledAt,
                cancelledByStaffId
            );
        }

        // Retrieve all events from the database
        public HashTable<int, EventModel> GetAllEvents()
        {
            HashTable<int, EventModel> events =
                new HashTable<int, EventModel>(16);

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(SelectColumns, connection))
                {
                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            EventModel eventRecord = MapEvent(reader);

                            // Add the event to the hash table
                            events.Insert(
                                eventRecord.GetEventId(), eventRecord);
                        }
                    }
                }
            }

            return events;
        }

        // Retrieve a specific event by its ID
        public EventModel GetEventById(int eventId)
        {
            // Check if the event ID is valid
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(eventId));
            }

            string query = SelectColumns + " WHERE EventID = @EventID";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@EventID", SqlDbType.Int).Value = eventId;

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapEvent(reader);
                        }
                    }
                }
            }

            // Return null if the event does not exist
            return null;
        }

        // Insert a new event and return it with the generated ID
        public EventModel InsertEvent(EventModel eventRecord)
        {
            // Validate the event
            if (eventRecord == null)
            {
                throw new ArgumentNullException(nameof(eventRecord));
            }

            // Ensure the event ID is 0 (not yet persisted)
            if (eventRecord.GetEventId() != 0)
            {
                throw new ArgumentException(
                    "Event has already been persisted.",
                    nameof(eventRecord));
            }

            string query = @"INSERT INTO dbo.Events
                 (ClientID, StaffID, VenueID, EventName, EventType,
                  OtherEventType, EventDescription, EventDate, GuestCount,
                  Status, CancellationReason, CancelledAt, CancelledByStaffID)
                 VALUES
                 (@ClientID, @StaffID, @VenueID, @EventName, @EventType,
                  @OtherEventType, @EventDescription, @EventDate, @GuestCount,
                  @Status, @CancellationReason, @CancelledAt, @CancelledByStaffID);

                 SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddEventParameters(command, eventRecord);

                    // Get the generated ID
                    int eventId = (int)command.ExecuteScalar();

                    // Return a new EventModel with the generated ID
                    return new EventModel(
                        eventId,
                        eventRecord.GetClientId(),
                        eventRecord.GetStaffId(),
                        eventRecord.GetVenueId(),
                        eventRecord.GetEventName(),
                        eventRecord.GetEventType(),
                        eventRecord.GetOtherEventType(),
                        eventRecord.GetEventDescription(),
                        eventRecord.GetEventDate(),
                        eventRecord.GetGuestCount(),
                        eventRecord.GetStatus(),
                        eventRecord.GetCancellationReason(),
                        eventRecord.GetCancelledAt(),
                        eventRecord.GetCancelledByStaffId()
                    );
                }
            }
        }

        // Update an existing event in the database
        public bool UpdateEvent(EventModel eventRecord)
        {
            // Validate the event
            if (eventRecord == null)
            {
                throw new ArgumentNullException(nameof(eventRecord));
            }

            // Ensure the event has a valid persisted ID
            if (eventRecord.GetEventId() <= 0)
            {
                throw new ArgumentException(
                    "Event has not been persisted.",
                    nameof(eventRecord));
            }

            string query = @"UPDATE dbo.Events
                 SET ClientID = @ClientID,
                     StaffID = @StaffID,
                     VenueID = @VenueID,
                     EventName = @EventName,
                     EventType = @EventType,
                     OtherEventType = @OtherEventType,
                     EventDescription = @EventDescription,
                     EventDate = @EventDate,
                     GuestCount = @GuestCount,
                     Status = @Status,
                     CancellationReason = @CancellationReason,
                     CancelledAt = @CancelledAt,
                     CancelledByStaffID = @CancelledByStaffID
                 WHERE EventID = @EventID;";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddEventParameters(command, eventRecord);

                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventRecord.GetEventId();

                    // Update the existing record and return the result
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }
        }

        // Add the event values used by both insert and update
        private void AddEventParameters(SqlCommand command, EventModel eventRecord)
        {
            command.Parameters.Add("@ClientID",
                SqlDbType.Int).Value = eventRecord.GetClientId();

            command.Parameters.Add("@StaffID",
                SqlDbType.Int).Value = eventRecord.GetStaffId();

            command.Parameters.Add("@VenueID",
                SqlDbType.Int).Value = eventRecord.GetVenueId();

            command.Parameters.Add("@EventName",
                SqlDbType.NVarChar, 100).Value = eventRecord.GetEventName();

            command.Parameters.Add("@EventType",
                SqlDbType.NVarChar, 30).Value = eventRecord.GetEventType();

            // Store NULL when the optional fields are empty
            command.Parameters.Add("@OtherEventType",
                SqlDbType.NVarChar, 100).Value =
                (object)eventRecord.GetOtherEventType() ?? DBNull.Value;

            command.Parameters.Add("@EventDescription",
                SqlDbType.NVarChar, 500).Value =
                (object)eventRecord.GetEventDescription() ?? DBNull.Value;

            // EventDate is a DATE column, so only the date part is stored
            command.Parameters.Add("@EventDate",
                SqlDbType.Date).Value = eventRecord.GetEventDate();

            command.Parameters.Add("@GuestCount",
                SqlDbType.Int).Value = eventRecord.GetGuestCount();

            command.Parameters.Add("@Status",
                SqlDbType.NVarChar, 20).Value = eventRecord.GetStatus();

            command.Parameters.Add("@CancellationReason",
                SqlDbType.NVarChar, 500).Value =
                (object)eventRecord.GetCancellationReason() ?? DBNull.Value;

            // The cancellation date and staff ID are only set for cancelled events
            if (eventRecord.GetCancelledAt().HasValue)
            {
                command.Parameters.Add("@CancelledAt",
                    SqlDbType.DateTime2).Value = eventRecord.GetCancelledAt().Value;
            }
            else
            {
                command.Parameters.Add("@CancelledAt",
                    SqlDbType.DateTime2).Value = DBNull.Value;
            }

            if (eventRecord.GetCancelledByStaffId().HasValue)
            {
                command.Parameters.Add("@CancelledByStaffID",
                    SqlDbType.Int).Value = eventRecord.GetCancelledByStaffId().Value;
            }
            else
            {
                command.Parameters.Add("@CancelledByStaffID",
                    SqlDbType.Int).Value = DBNull.Value;
            }
        }
    }
}
