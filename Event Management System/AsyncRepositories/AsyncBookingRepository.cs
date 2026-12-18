using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.Database;
using EventManagementSystem.Rules;
using EventManagementSystem.Services;

namespace EventManagementSystem.AsyncRepositories
{
    internal class AsyncBookingRepository
    {
        private const string EventColumns =
            @"EventID, ClientID, StaffID, VenueID, EventName, EventType, OtherEventType, EventDescription,
              EventDate, GuestCount, Status, CancellationReason, CancelledAt, CancelledByStaffID";

        // ---------------- Transactions ----------------

        // Create a new Enquiry (A1) with optional vendors, all or nothing
        public async Task<ServiceResult<int>> CreateEnquiryAsync(EventModel newEvent, int[] vendorIds,
            DateTime mauritiusToday)
        {
            int[] sortedVendors = SortedCopy(vendorIds);

            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        //the assigned staff member must be active
                        bool staffActive = await LockStaffAsync(connection, transaction, newEvent.GetStaffId())
                            .ConfigureAwait(false);
                        if (!staffActive)
                        {
                            transaction.Rollback();
                            return ServiceResult<int>.Failure(ServiceErrorCodes.InactiveReference,
                                "The assigned staff member does not exist or is inactive.");
                        }

                        //Venue must exist and be active
                        VenueModel venue = await LockVenueAsync(connection, transaction, newEvent.GetVenueId())
                            .ConfigureAwait(false);
                        ServiceResult<bool> check = EventRules.ValidateVenueForBooking(venue);
                        if (!check.GetIsSuccess())
                        {
                            transaction.Rollback();
                            return ServiceResult<int>.Failure(check.GetErrorCode(), check.GetMessage());
                        }

                        // each vendor must exist and be active
                        for (int i = 0; i < sortedVendors.Length; i++)
                        {
                            VendorModel vendor = await LockVendorAsync(connection, transaction, sortedVendors[i])
                                .ConfigureAwait(false);
                            if (vendor == null || !vendor.GetIsActive())
                            {
                                transaction.Rollback();
                                return ServiceResult<int>.Failure(ServiceErrorCodes.InactiveReference,
                                    "A selected vendor does not exist or is inactive.");
                            }
                        }

                        // 4. Insert the event (always Enquiry) and  vendor links
                        string insert = @"INSERT INTO dbo.Events (ClientID, StaffID, VenueID, EventName, EventType,
                                OtherEventType, EventDescription, EventDate, GuestCount, Status)
                            VALUES (@ClientID, @StaffID, @VenueID, @Name, @Type, @Other, @Description, @Date,
                                @Guests, 'Enquiry');
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                        int eventId;
                        using (SqlCommand command = new SqlCommand(insert, connection, transaction))
                        {
                            command.Parameters.Add(Int("@ClientID", newEvent.GetClientId()));
                            command.Parameters.Add(Int("@StaffID", newEvent.GetStaffId()));
                            command.Parameters.Add(Int("@VenueID", newEvent.GetVenueId()));
                            command.Parameters.Add(Text("@Name", newEvent.GetEventName(), 100));
                            command.Parameters.Add(Text("@Type", newEvent.GetEventType(), 30));
                            command.Parameters.Add(Text("@Other", newEvent.GetOtherEventType(), 100));
                            command.Parameters.Add(Text("@Description", newEvent.GetEventDescription(), 500));
                            command.Parameters.Add(DateParameter("@Date", newEvent.GetEventDate()));
                            command.Parameters.Add(Int("@Guests", newEvent.GetGuestCount()));
                            eventId = (int)await command.ExecuteScalarAsync().ConfigureAwait(false);
                        }

                        for (int i = 0; i < sortedVendors.Length; i++)
                        {
                            string link = "INSERT INTO dbo.EventVendors (EventID, VendorID) VALUES (@EventID, @VendorID)";
                            using (SqlCommand command = new SqlCommand(link, connection, transaction))
                            {
                                command.Parameters.Add(Int("@EventID", eventId));
                                command.Parameters.Add(Int("@VendorID", sortedVendors[i]));
                                await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                            }
                        }

                        transaction.Commit();
                        return ServiceResult<int>.Success(eventId);
                    }
                    catch (SqlException)
                    {
                        AsyncStaffSecurityRepository.TryRollback(transaction);
                        throw;
                    }
                }
            }
        }

        // Enquiry = Confirmed (newVenueId = 0), or reschedule to a new date and/or venue
        // Locks the venue(s) in ID order, then the event; checks the rules and that the venue is free
        public async Task<ServiceResult<bool>> ConfirmOrRescheduleAsync(int eventId, bool confirm,
            int newVenueId, DateTime newDate, DateTime mauritiusToday)
        {
            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Find the current venue without locking, to keep the Venue -> Event order
                        EventModel unlocked = await ReadEventAsync(connection, transaction, eventId, false)
                            .ConfigureAwait(false);
                        if (unlocked == null)
                        {
                            transaction.Rollback();
                            return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, "The event does not exist.");
                        }

                        int oldVenueId = unlocked.GetVenueId();
                        int targetVenueId = confirm ? oldVenueId : newVenueId;

                        // Lock the lower venue ID 
                        int firstId = Math.Min(oldVenueId, targetVenueId);
                        int secondId = Math.Max(oldVenueId, targetVenueId);
                        VenueModel first = await LockVenueAsync(connection, transaction, firstId).ConfigureAwait(false);
                        VenueModel second = first;
                        if (secondId != firstId)
                        {
                            second = await LockVenueAsync(connection, transaction, secondId).ConfigureAwait(false);
                        }
                        VenueModel targetVenue = targetVenueId == firstId ? first : second;

                        EventModel current = await ReadEventAsync(connection, transaction, eventId, true)
                            .ConfigureAwait(false);

                        ServiceResult<bool> check;
                        DateTime bookingDate;

                        if (current.GetVenueId() != oldVenueId)
                        {
                            check = ServiceResult<bool>.Failure(ServiceErrorCodes.ConcurrencyConflict,
                                "The event was changed by another user. Reload it and try again.");
                            bookingDate = current.GetEventDate();
                        }
                        else if (confirm)
                        {
                            check = EventRules.ValidateConfirm(current, targetVenue, mauritiusToday);
                            bookingDate = current.GetEventDate();
                        }
                        else
                        {
                            check = EventRules.ValidateReschedule(current, newDate, targetVenue, mauritiusToday);
                            bookingDate = newDate.Date;
                        }

                        // A Confirmed booking needs the venue to be free on that date (D20)
                        bool needsFreeVenue = confirm || current.GetStatus() == EventRules.Confirmed;
                        if (check.GetIsSuccess() && needsFreeVenue)
                        {
                            bool free = await IsVenueFreeAsync(connection, transaction, targetVenueId, bookingDate, eventId)
                                .ConfigureAwait(false);
                            if (!free)
                            {
                                check = ServiceResult<bool>.Failure(ServiceErrorCodes.VenueUnavailable,
                                    "The venue is already booked on this date.");
                            }
                        }

                        if (!check.GetIsSuccess())
                        {
                            transaction.Rollback();
                            return check;
                        }

                        string update;
                        if (confirm)
                        {
                            update = "UPDATE dbo.Events SET Status = 'Confirmed' WHERE EventID = @EventID";
                        }
                        else
                        {
                            update = "UPDATE dbo.Events SET VenueID = @VenueID, EventDate = @Date WHERE EventID = @EventID";
                        }

                        using (SqlCommand command = new SqlCommand(update, connection, transaction))
                        {
                            command.Parameters.Add(Int("@EventID", eventId));
                            if (!confirm)
                            {
                                command.Parameters.Add(Int("@VenueID", targetVenueId));
                                command.Parameters.Add(DateParameter("@Date", bookingDate));
                            }
                            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                        }

                        transaction.Commit();
                        return ServiceResult<bool>.Success(true);
                    }
                    catch (SqlException)
                    {
                        AsyncStaffSecurityRepository.TryRollback(transaction);
                        throw;
                    }
                }
            }
        }

        // Deactivate a venue (D20) or vendor (D15): refused while ongoing events use it
        // isVenue = true for a venue, false for a vendor
        public async Task<ServiceResult<bool>> DeactivateVenueOrVendorAsync(bool isVenue, int id)
        {
            using (SqlConnection connection = DatabaseConnection.CreateConnection())
            {
                await connection.OpenAsync().ConfigureAwait(false);

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        bool exists;
                        string countQuery;
                        string update;

                        if (isVenue)
                        {
                            exists = await LockVenueAsync(connection, transaction, id).ConfigureAwait(false) != null;
                            countQuery = @"SELECT COUNT(*) FROM dbo.Events WITH (UPDLOCK, HOLDLOCK)
                                WHERE VenueID = @ID AND Status IN ('Enquiry', 'Confirmed')";
                            update = "UPDATE dbo.Venues SET IsActive = 0 WHERE VenueID = @ID";
                        }
                        else
                        {
                            exists = await LockVendorAsync(connection, transaction, id).ConfigureAwait(false) != null;
                            countQuery = @"SELECT COUNT(*) FROM dbo.EventVendors ev WITH (UPDLOCK, HOLDLOCK)
                                INNER JOIN dbo.Events e ON e.EventID = ev.EventID
                                WHERE ev.VendorID = @ID AND e.Status IN ('Enquiry', 'Confirmed')";
                            update = "UPDATE dbo.Vendors SET IsActive = 0 WHERE VendorID = @ID";
                        }

                        if (!exists)
                        {
                            transaction.Rollback();
                            return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, "The record does not exist.");
                        }

                        int ongoing;
                        using (SqlCommand command = new SqlCommand(countQuery, connection, transaction))
                        {
                            command.Parameters.Add(Int("@ID", id));
                            ongoing = (int)await command.ExecuteScalarAsync().ConfigureAwait(false);
                        }

                        if (ongoing > 0)
                        {
                            transaction.Rollback();
                            return ServiceResult<bool>.Failure(ServiceErrorCodes.InUse,
                                "It is used by " + ongoing + " Enquiry or Confirmed event(s) and cannot be deactivated.");
                        }

                        using (SqlCommand command = new SqlCommand(update, connection, transaction))
                        {
                            command.Parameters.Add(Int("@ID", id));
                            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                        }

                        transaction.Commit();
                        return ServiceResult<bool>.Success(true);
                    }
                    catch (SqlException)
                    {
                        AsyncStaffSecurityRepository.TryRollback(transaction);
                        throw;
                    }
                }
            }
        }


        // Confirmed to Completed (D01, D03); trigger 50001 still guards the capacity
        public async Task<int> CompleteEventAsync(int eventId, DateTime mauritiusToday)
        {
            string query = @"UPDATE dbo.Events SET Status = 'Completed'
                WHERE EventID = @EventID AND Status = 'Confirmed' AND EventDate <= @Today";

            return await ExecuteAsync(query, new SqlParameter[]
            {
                Int("@EventID", eventId), DateParameter("@Today", mauritiusToday)
            }).ConfigureAwait(false);
        }

        // Enquiry or Confirmed to Cancelled, with reason, UTC time and cancelling staff (D02, A10)
        public async Task<int> CancelEventAsync(int eventId, string reason, DateTime cancelledAtUtc, int staffId)
        {
            string query = @"UPDATE dbo.Events SET Status = 'Cancelled', CancellationReason = @Reason,
                    CancelledAt = @At, CancelledByStaffID = @StaffID
                WHERE EventID = @EventID AND Status IN ('Enquiry', 'Confirmed')";

            SqlParameter at = new SqlParameter("@At", SqlDbType.DateTime2);
            at.Value = cancelledAtUtc;

            return await ExecuteAsync(query, new SqlParameter[]
            {
                Int("@EventID", eventId), Text("@Reason", reason, 500), at, Int("@StaffID", staffId)
            }).ConfigureAwait(false);
        }

        // Edit name, type, description and guests; only if the status is still the one that was checked
        public async Task<int> UpdateEventDetailsAsync(EventModel edited, string checkedStatus)
        {
            string query = @"UPDATE dbo.Events SET EventName = @Name, EventType = @Type, OtherEventType = @Other,
                    EventDescription = @Description, GuestCount = @Guests
                WHERE EventID = @EventID AND Status = @Status AND Status IN ('Enquiry', 'Confirmed')";

            return await ExecuteAsync(query, new SqlParameter[]
            {
                Int("@EventID", edited.GetEventId()), Text("@Name", edited.GetEventName(), 100),
                Text("@Type", edited.GetEventType(), 30), Text("@Other", edited.GetOtherEventType(), 100),
                Text("@Description", edited.GetEventDescription(), 500), Int("@Guests", edited.GetGuestCount()),
                Text("@Status", checkedStatus, 20)
            }).ConfigureAwait(false);
        }

        // Reassign an ongoing event to an active staff member
        // The staff row is read with UPDLOCK so a deactivation cannot run at the same moment
        public async Task<int> ReassignStaffAsync(int eventId, int staffId)
        {
            string query = @"UPDATE dbo.Events SET StaffID = @StaffID
                WHERE EventID = @EventID AND Status IN ('Enquiry', 'Confirmed')
                  AND EXISTS (SELECT 1 FROM dbo.Staff s WITH (UPDLOCK, HOLDLOCK)
                              WHERE s.StaffID = @StaffID AND s.IsActive = 1)";

            return await ExecuteAsync(query, new SqlParameter[] { Int("@EventID", eventId), Int("@StaffID", staffId) })
                .ConfigureAwait(false);
        }

        // Link an active vendor to an ongoing event
        public async Task<int> AssignVendorAsync(int eventId, int vendorId)
        {
            string query = @"INSERT INTO dbo.EventVendors (EventID, VendorID)
                SELECT @EventID, @VendorID
                WHERE EXISTS (SELECT 1 FROM dbo.Vendors v WITH (UPDLOCK, HOLDLOCK)
                              WHERE v.VendorID = @VendorID AND v.IsActive = 1)
                  AND EXISTS (SELECT 1 FROM dbo.Events e WITH (UPDLOCK, HOLDLOCK)
                              WHERE e.EventID = @EventID AND e.Status IN ('Enquiry', 'Confirmed'))";

            return await ExecuteAsync(query, new SqlParameter[] { Int("@EventID", eventId), Int("@VendorID", vendorId) })
                .ConfigureAwait(false);
        }

        // Remove a vendor from an ongoing event (history of finished events is kept)
        public async Task<int> RemoveVendorAsync(int eventId, int vendorId)
        {
            string query = @"DELETE FROM dbo.EventVendors
                WHERE EventID = @EventID AND VendorID = @VendorID
                  AND EXISTS (SELECT 1 FROM dbo.Events e WITH (UPDLOCK, HOLDLOCK)
                              WHERE e.EventID = @EventID AND e.Status IN ('Enquiry', 'Confirmed'))";

            return await ExecuteAsync(query, new SqlParameter[] { Int("@EventID", eventId), Int("@VendorID", vendorId) })
                .ConfigureAwait(false);
        }

        // Change venue details only; IsActive changes through its own operations (L5)
        public async Task<int> UpdateVenueDetailsAsync(int venueId, string name, string location, int capacity)
        {
            string query = @"UPDATE dbo.Venues SET Name = @Name, Location = @Location, Capacity = @Capacity
                WHERE VenueID = @VenueID";

            return await ExecuteAsync(query, new SqlParameter[]
            {
                Int("@VenueID", venueId), Text("@Name", name, 100), Text("@Location", location, 100),
                Int("@Capacity", capacity)
            }).ConfigureAwait(false);
        }

        public async Task<int> ReactivateVenueAsync(int venueId)
        {
            return await ExecuteAsync("UPDATE dbo.Venues SET IsActive = 1 WHERE VenueID = @ID",
                new SqlParameter[] { Int("@ID", venueId) }).ConfigureAwait(false);
        }

        // Change vendor details only; IsActive changes through its own operations (L5)
        public async Task<int> UpdateVendorDetailsAsync(VendorModel vendor)
        {
            string query = @"UPDATE dbo.Vendors SET CompanyName = @Company, ServiceType = @Type,
                    ServiceDescription = @Description, ContactName = @Contact, Phone = @Phone, Email = @Email
                WHERE VendorID = @VendorID";

            return await ExecuteAsync(query, new SqlParameter[]
            {
                Int("@VendorID", vendor.GetVendorId()), Text("@Company", vendor.GetCompanyName(), 100),
                Text("@Type", vendor.GetServiceType(), 30), Text("@Description", vendor.GetServiceDescription(), 100),
                Text("@Contact", vendor.GetContactName(), 100), Text("@Phone", vendor.GetPhone(), 20),
                Text("@Email", vendor.GetEmail(), 100)
            }).ConfigureAwait(false);
        }

        public async Task<int> ReactivateVendorAsync(int vendorId)
        {
            return await ExecuteAsync("UPDATE dbo.Vendors SET IsActive = 1 WHERE VendorID = @ID",
                new SqlParameter[] { Int("@ID", vendorId) }).ConfigureAwait(false);
        }

        //Locking reads (inside a transaction)
        private static async Task<bool> LockStaffAsync(SqlConnection connection, SqlTransaction transaction, int staffId)
        {
            string query = "SELECT IsActive FROM dbo.Staff WITH (UPDLOCK, HOLDLOCK) WHERE StaffID = @ID";
            using (SqlCommand command = new SqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(Int("@ID", staffId));
                object value = await command.ExecuteScalarAsync().ConfigureAwait(false);
                return value != null && (bool)value;
            }
        }

        private static async Task<VenueModel> LockVenueAsync(SqlConnection connection, SqlTransaction transaction, int venueId)
        {
            string query = @"SELECT VenueID, Name, Location, Capacity, IsActive
                FROM dbo.Venues WITH (UPDLOCK, HOLDLOCK) WHERE VenueID = @ID";
            using (SqlCommand command = new SqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(Int("@ID", venueId));
                using (SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync().ConfigureAwait(false))
                    {
                        return null;
                    }
                    return new VenueModel(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        reader.GetInt32(3), reader.GetBoolean(4));
                }
            }
        }

        private static async Task<VendorModel> LockVendorAsync(SqlConnection connection, SqlTransaction transaction, int vendorId)
        {
            string query = @"SELECT VendorID, CompanyName, ServiceType, ServiceDescription, ContactName, Phone, Email, IsActive
                FROM dbo.Vendors WITH (UPDLOCK, HOLDLOCK) WHERE VendorID = @ID";
            using (SqlCommand command = new SqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(Int("@ID", vendorId));
                using (SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync().ConfigureAwait(false))
                    {
                        return null;
                    }
                    return new VendorModel(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        NullableText(reader, 3), NullableText(reader, 4), NullableText(reader, 5),
                        NullableText(reader, 6), reader.GetBoolean(7));
                }
            }
        }

        private static async Task<EventModel> ReadEventAsync(SqlConnection connection, SqlTransaction transaction,
            int eventId, bool withLock)
        {
            string hint = withLock ? " WITH (UPDLOCK, HOLDLOCK)" : string.Empty;
            string query = "SELECT " + EventColumns + " FROM dbo.Events" + hint + " WHERE EventID = @ID";
            using (SqlCommand command = new SqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(Int("@ID", eventId));
                using (SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync().ConfigureAwait(false))
                    {
                        return null;
                    }

                    DateTime? cancelledAt = null;
                    if (!reader.IsDBNull(12))
                    {
                        cancelledAt = reader.GetDateTime(12);
                    }

                    int? cancelledBy = null;
                    if (!reader.IsDBNull(13))
                    {
                        cancelledBy = reader.GetInt32(13);
                    }

                    return new EventModel(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
                        reader.GetInt32(3), reader.GetString(4), reader.GetString(5), NullableText(reader, 6),
                        NullableText(reader, 7), reader.GetDateTime(8), reader.GetInt32(9), reader.GetString(10),
                        NullableText(reader, 11), cancelledAt, cancelledBy);
                }
            }
        }

        // The unique index UX_Events_VenueDate_Booked  against double booking
        private static async Task<bool> IsVenueFreeAsync(SqlConnection connection, SqlTransaction transaction,
            int venueId, DateTime date, int excludeEventId)
        {
            string query = @"SELECT COUNT(*) FROM dbo.Events WITH (UPDLOCK, HOLDLOCK)
                WHERE VenueID = @VenueID AND EventDate = @Date AND EventID <> @EventID
                  AND Status IN ('Confirmed', 'Completed')";
            using (SqlCommand command = new SqlCommand(query, connection, transaction))
            {
                command.Parameters.Add(Int("@VenueID", venueId));
                command.Parameters.Add(DateParameter("@Date", date));
                command.Parameters.Add(Int("@EventID", excludeEventId));
                int count = (int)await command.ExecuteScalarAsync().ConfigureAwait(false);
                return count == 0;
            }
        }

        // Copy and sort the vendor IDs (insertion sort) so vendors are always locked in the same order
        private static int[] SortedCopy(int[] values)
        {
            if (values == null)
            {
                return new int[0];
            }

            int[] sorted = new int[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                int value = values[i];
                int j = i - 1;
                while (j >= 0 && sorted[j] > value)
                {
                    sorted[j + 1] = sorted[j];
                    j--;
                }
                sorted[j + 1] = value;
            }

            return sorted;
        }

        private static string NullableText(SqlDataReader reader, int index)
        {
            if (reader.IsDBNull(index))
            {
                return null;
            }
            return reader.GetString(index);
        }

        private static SqlParameter Int(string name, int value)
        {
            return AsyncStaffSecurityRepository.IntParameter(name, value);
        }

        private static SqlParameter Text(string name, string value, int size)
        {
            return AsyncStaffSecurityRepository.TextParameter(name, value, size);
        }

        private static SqlParameter DateParameter(string name, DateTime value)
        {
            SqlParameter parameter = new SqlParameter(name, SqlDbType.Date);
            parameter.Value = value.Date;
            return parameter;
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
    }
}
