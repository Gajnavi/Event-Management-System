using System;
using System.Data;
using System.Data.SqlClient;
using EventManagementSystem.Database;

namespace EventManagementSystem.Repositories
{
    internal class ClientRepository
    {
        // Convert a database record into a ClientModel
        // Email and Address are optional, so they can be NULL
        private ClientModel MapClient(SqlDataReader reader)
        {
            string email = null;
            string address = null;

            if (!reader.IsDBNull(3))
            {
                email = reader.GetString(3);
            }

            if (!reader.IsDBNull(4))
            {
                address = reader.GetString(4);
            }

            return new ClientModel(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                email,
                address,
                reader.GetString(5)
            );
        }

        // Retrieve all clients from the database
        public HashTable<int, ClientModel> GetAllClients()
        {
            HashTable<int, ClientModel> clients =
                new HashTable<int, ClientModel>(16);

            string query = @"SELECT ClientID, FullName, Phone,
                Email, Address, ClientType
                FROM dbo.Clients";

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
                            ClientModel client = MapClient(reader);

                            // Add the client to the hash table
                            clients.Insert(
                                client.GetClientId(), client);
                        }
                    }
                }
            }

            return clients;
        }

        // Retrieve a specific client by its ID
        public ClientModel GetClientById(int clientId)
        {
            // Check if the client ID is valid
            if (clientId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(clientId));
            }

            string query = @"SELECT ClientID, FullName, Phone,
                Email, Address, ClientType
                FROM dbo.Clients
                WHERE ClientID = @ClientID";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add(
                        "@ClientID", SqlDbType.Int).Value = clientId;

                    using (SqlDataReader reader =
                        command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapClient(reader);
                        }
                    }
                }
            }

            // Return null if the client does not exist
            return null;
        }

        // Insert a new client and return it with the generated ID
        public ClientModel InsertClient(ClientModel client)
        {
            // Validate the client
            if (client == null)
            {
                throw new ArgumentNullException(nameof(client));
            }

            // Ensure the client ID is 0 (not yet persisted)
            if (client.GetClientId() != 0)
            {
                throw new ArgumentException(
                    "Client has already been persisted.",
                    nameof(client));
            }

            string query = @"INSERT INTO dbo.Clients
                 (FullName, Phone, Email, Address, ClientType)
                 VALUES
                 (@FullName, @Phone, @Email, @Address, @ClientType);

                 SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@FullName",
                        SqlDbType.NVarChar, 100).Value = client.GetFullName();

                    command.Parameters.Add("@Phone",
                        SqlDbType.NVarChar, 20).Value = client.GetPhone();

                    // Store NULL when the optional fields are empty
                    command.Parameters.Add("@Email",
                        SqlDbType.NVarChar, 100).Value =
                        (object)client.GetEmail() ?? DBNull.Value;

                    command.Parameters.Add("@Address",
                        SqlDbType.NVarChar, 200).Value =
                        (object)client.GetAddress() ?? DBNull.Value;

                    command.Parameters.Add("@ClientType",
                        SqlDbType.NVarChar, 20).Value = client.GetClientType();

                    // Get the generated ID
                    int clientId = (int)command.ExecuteScalar();

                    // Return a new ClientModel with the generated ID
                    return new ClientModel(
                        clientId,
                        client.GetFullName(),
                        client.GetPhone(),
                        client.GetEmail(),
                        client.GetAddress(),
                        client.GetClientType()
                    );
                }
            }
        }

        // Update an existing client in the database
        public bool UpdateClient(ClientModel client)
        {
            // Validate the client
            if (client == null)
            {
                throw new ArgumentNullException(nameof(client));
            }

            // Ensure the client has a valid persisted ID
            if (client.GetClientId() <= 0)
            {
                throw new ArgumentException(
                    "Client has not been persisted.",
                    nameof(client));
            }

            string query = @"UPDATE dbo.Clients
                 SET FullName = @FullName,
                     Phone = @Phone,
                     Email = @Email,
                     Address = @Address,
                     ClientType = @ClientType
                 WHERE ClientID = @ClientID;";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@FullName",
                        SqlDbType.NVarChar, 100).Value = client.GetFullName();

                    command.Parameters.Add("@Phone",
                        SqlDbType.NVarChar, 20).Value = client.GetPhone();

                    command.Parameters.Add("@Email",
                        SqlDbType.NVarChar, 100).Value =
                        (object)client.GetEmail() ?? DBNull.Value;

                    command.Parameters.Add("@Address",
                        SqlDbType.NVarChar, 200).Value =
                        (object)client.GetAddress() ?? DBNull.Value;

                    command.Parameters.Add("@ClientType",
                        SqlDbType.NVarChar, 20).Value = client.GetClientType();

                    command.Parameters.Add("@ClientID",
                        SqlDbType.Int).Value = client.GetClientId();

                    // Update the existing record and return the result
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }
        }

        // Delete a client that has no associated events
        public bool DeleteClient(int clientId)
        {
            // Check if the client ID is valid
            if (clientId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(clientId));
            }

            // Delete only if the client has no events of any status
            string query = @"DELETE FROM dbo.Clients
                 WHERE ClientID = @ClientID
                 AND NOT EXISTS (
                     SELECT 1
                     FROM dbo.Events
                     WHERE ClientID = @ClientID
                 );";

            using (SqlConnection connection =
                DatabaseConnection.CreateConnection())
            {
                connection.Open();

                using (SqlCommand command =
                    new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@ClientID",
                        SqlDbType.Int).Value = clientId;

                    // Execute the deletion and return the result
                    int rowsAffected = command.ExecuteNonQuery();

                    return rowsAffected > 0;
                }
            }
        }
    }
}
