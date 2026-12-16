using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using EventManagementSystem.Database;

namespace EventManagementSystem.AsyncRepositories
{
    // Asynchronous version of Repositories.EventRepository
    // Events are never permanently deleted (blocked by a database trigger)
    // Cancellation of an event is done through UpdateEventAsync by setting the status to Cancelled
    // ConfigureAwait(false) is used because this layer never needs to return to the UI thread
    internal class AsyncEventRepository
    {
        // Columns are listed in the same order as the EventModel constructor
        private const string SelectColumns = @"SELECT EventID, ClientID,
                StaffID, VenueID, EventName, EventType, OtherEventType,
                EventDescription, EventDate, GuestCount, Status,
                CancellationReason, CancelledAt, CancelledByStaffID
                FROM dbo.Events";

        // Convert a database record into an EventModel
        // OtherEventType, EventDescription and the cancellation fields can be NULL
        // ReadAsync has already loaded the whole row, so reading the columns needs no await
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
        public async Task<HashTable<int, EventModel>> GetAllEventsAsync(
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // A new hash table for every call, so concurrent calls never share one
            HashTable<int, EventModel> events =
                new HashTable<int, EventModel>(16);

            // The using blocks close the reader and return the connection to the pool,
            // even if an exception or cancellation happens part-way through
            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(SelectColumns, connection))
                {
                    using (SqlDataReader reader = await command
                        .ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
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
        public async Task<EventModel> GetEventByIdAsync(int eventId,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            // In an async method this exception is stored in the returned task
            // and is seen by the caller when the task is awaited
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(eventId));
            }

            string query = SelectColumns + " WHERE EventID = @EventID";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@EventID", SqlDbType.Int).Value = eventId;

                    using (SqlDataReader reader = await command
                        .ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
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
        public async Task<EventModel> InsertEventAsync(EventModel eventRecord,
            CancellationToken cancellationToken = default(CancellationToken))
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
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddEventParameters(command, eventRecord);

                    // Check for cancellation before executing the INSERT.
                    // Caller cancellation is not applied once execution begins.
                    cancellationToken.ThrowIfCancellationRequested();

                    int eventId = (int)await command
                        .ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(false);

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
        public async Task<bool> UpdateEventAsync(EventModel eventRecord,
            CancellationToken cancellationToken = default(CancellationToken))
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
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    AddEventParameters(command, eventRecord);

                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventRecord.GetEventId();

                    // Writes are not cancelled once sent (see InsertEventAsync)
                    cancellationToken.ThrowIfCancellationRequested();

                    int rowsAffected = await command
                        .ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);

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
