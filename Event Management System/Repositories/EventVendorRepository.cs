using System;
using System.Data;
using System.Data.SqlClient;
using EventManagementSystem.Database;

namespace EventManagementSystem.Repositories
{
    // EventVendors is a junction table with a composite key (EventID, VendorID)
    // There is no single ID to use as a hash table key, so the
    // associations are returned in the custom LinkedList instead
    internal class EventVendorRepository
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
        public LinkedList<EventVendorModel> GetAllEventVendors()
        {
            string query = @"SELECT EventID, VendorID
                FROM dbo.EventVendors
                ORDER BY EventID, VendorID";

            return GetEventVendors(query, null, 0);
        }

        // Retrieve all vendors linked to a specific event
        public LinkedList<EventVendorModel> GetEventVendorsByEventId(int eventId)
        {
            // Check if the event ID is valid
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(eventId));
            }

            string query = @"SELECT EventID, VendorID
                FROM dbo.EventVendors
                WHERE EventID = @ID
                ORDER BY VendorID";

            return GetEventVendors(query, "@ID", eventId);
        }

        // Retrieve all events linked to a specific vendor
        public LinkedList<EventVendorModel> GetEventVendorsByVendorId(int vendorId)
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

            return GetEventVendors(query, "@ID", vendorId);
        }

        // Run a select query and add each association to a linked list
        // The ID parameter is only added when a name is given
        private LinkedList<EventVendorModel> GetEventVendors(
            string query, string parameterName, int id)
        {
            LinkedList<EventVendorModel> eventVendors =
                new LinkedList<EventVendorModel>();

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    if (parameterName != null)
                    {
                        command.Parameters.Add(
                            parameterName, SqlDbType.Int).Value = id;
                    }

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        while (reader.Read())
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
        public bool EventVendorExists(int eventId, int vendorId)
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
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventId;

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = vendorId;

                    int count = (int)command.ExecuteScalar();

                    return count > 0;
                }
            }
        }

        // Link a vendor to an event
        // Returns false if the association already exists,
        // the vendor is inactive or the event is Completed or Cancelled
        public bool InsertEventVendor(EventVendorModel eventVendor)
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
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventVendor.GetEventId();

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = eventVendor.GetVendorId();

                    // Execute the insert and return the result
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }
        }

        // Remove a vendor from an event
        // Associations of Completed or Cancelled events are kept as history
        public bool DeleteEventVendor(int eventId, int vendorId)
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
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@EventID",
                        SqlDbType.Int).Value = eventId;

                    command.Parameters.Add("@VendorID",
                        SqlDbType.Int).Value = vendorId;

                    // Execute the deletion and return the result
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }
        }
    }
}
