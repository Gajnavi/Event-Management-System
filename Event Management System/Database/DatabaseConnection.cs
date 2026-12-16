using System;
using System.Configuration;
using System.Data.SqlClient;

namespace EventManagementSystem.Database
{
    internal static class DatabaseConnection
    {
        public static SqlConnection CreateConnection()
        {
            // Retrieve the connection settings from App.config
            ConnectionStringSettings settings =
                ConfigurationManager.ConnectionStrings["EMSConnection"];

            // Validate the connection settings
            if (settings == null ||
                string.IsNullOrWhiteSpace(settings.ConnectionString))
            {
                throw new InvalidOperationException(
                    "EMS database connection string is missing.");
            }

            // Create and return a new SQL Server connection
            return new SqlConnection(settings.ConnectionString);
        }
    }
}