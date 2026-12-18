namespace EventManagementSystem.Services
{
    // Fixed error codes returned by the service layer
    // The future user interface can compare these values instead of parsing messages
    internal static class ServiceErrorCodes
    {
        // Input or business-rule validation failed
        public const string ValidationFailed = "ValidationFailed";

        // The requested or referenced record does not exist
        public const string NotFound = "NotFound";

        // Login failed (generic: never says whether the account exists, is inactive or is locked)
        public const string AuthenticationFailed = "AuthenticationFailed";

        // No valid session was supplied
        public const string NotAuthenticated = "NotAuthenticated";

        // The session has ended, timed out or is no longer valid
        public const string SessionExpired = "SessionExpired";

        // The account must change its password before normal operations
        public const string PasswordChangeRequired = "PasswordChangeRequired";

        // The user's role does not allow this operation
        public const string PermissionDenied = "PermissionDenied";

        // The requested event status change is not allowed
        public const string InvalidStatusTransition = "InvalidStatusTransition";

        // The venue is already booked on that date
        public const string VenueUnavailable = "VenueUnavailable";

        // The guest count exceeds the venue capacity
        public const string CapacityExceeded = "CapacityExceeded";

        // A unique value (username, email, venue name and location, vendor link) already exists
        public const string DuplicateValue = "DuplicateValue";

        // The record is still referenced or in use and cannot be removed or changed this way
        public const string InUse = "InUse";

        // A referenced staff member, venue or vendor is inactive
        public const string InactiveReference = "InactiveReference";

        // The last active Administrator cannot be deactivated or demoted
        public const string LastAdministrator = "LastAdministrator";

        // Another user changed the same data at the same time; nothing was saved
        public const string ConcurrencyConflict = "ConcurrencyConflict";

        // Any other database failure (connection lost, timeout, unexpected error)
        // If a change was being saved, it may or may not have been saved
        public const string DatabaseError = "DatabaseError";
    }
}
