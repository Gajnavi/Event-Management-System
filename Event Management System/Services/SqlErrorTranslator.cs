using System.Data.SqlClient;

namespace EventManagementSystem.Services
{
    // Converts a SqlException into a failed ServiceResult with an error code and a readable message
    // Messages never contain SQL text, object names or data values
    // Nothing is retried automatically
    //
    // Usage in a service:
    //     catch (SqlException ex)
    //     {
    //         return SqlErrorTranslator.Translate<int>(ex, false);
    //     }
    internal static class SqlErrorTranslator
    {
        // SQL Server error numbers
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;
        private const int ConstraintConflict = 547;
        private const int StringTruncated = 8152;
        private const int StringTruncatedDetailed = 2628;
        private const int Deadlock = 1205;
        private const int LockTimeout = 1222;

        // Errors raised by the EMS database triggers (schema.sql)
        private const int CapacityExceededByEvent = 50001;
        private const int CapacityReductionBlocked = 50002;
        private const int EventDeleteBlocked = 50003;
        private const int StaffDeleteBlocked = 50004;
        private const int VendorDeleteBlocked = 50005;

        // isDelete: true when the failed statement was a DELETE
        // (a constraint conflict then means other records still use this one)
        public static ServiceResult<T> Translate<T>(SqlException exception, bool isDelete)
        {
            if (exception == null)
            {
                return ServiceResult<T>.Failure(ServiceErrorCodes.DatabaseError, DatabaseErrorMessage);
            }

            // SQL Server can report several errors; a rule error is the useful one
            foreach (SqlError error in exception.Errors)
            {
                string errorCode;
                string message;

                if (TryTranslateError(error, isDelete, out errorCode, out message))
                {
                    return ServiceResult<T>.Failure(errorCode, message);
                }
            }

            // Anything else: lost connection, timeout, login failure, unexpected error
            // The change may or may not have been saved, so the user is told to check
            return ServiceResult<T>.Failure(ServiceErrorCodes.DatabaseError, DatabaseErrorMessage);
        }

        private const string DatabaseErrorMessage =
            "The database operation could not be completed. "
            + "If you were saving a change, check whether it was saved before trying again.";

        private static bool TryTranslateError(SqlError error, bool isDelete,
            out string errorCode, out string message)
        {
            errorCode = ServiceErrorCodes.ValidationFailed;
            message = null;

            switch (error.Number)
            {
                case UniqueIndexViolation:
                case UniqueConstraintViolation:
                    TranslateDuplicate(error.Message, out errorCode, out message);
                    return true;

                case ConstraintConflict:
                    if (isDelete)
                    {
                        errorCode = ServiceErrorCodes.InUse;
                        message = "This record is used by other records and cannot be deleted.";
                    }
                    else
                    {
                        message = "A referenced record no longer exists, or a database rule was not met.";
                    }
                    return true;

                case StringTruncated:
                case StringTruncatedDetailed:
                    message = "A value is too long.";
                    return true;

                case CapacityExceededByEvent:
                    errorCode = ServiceErrorCodes.CapacityExceeded;
                    message = "The guest count exceeds the venue capacity.";
                    return true;

                case CapacityReductionBlocked:
                    errorCode = ServiceErrorCodes.InUse;
                    message = "The capacity cannot be reduced below the guest count of a Confirmed event.";
                    return true;

                case EventDeleteBlocked:
                    message = "Events cannot be deleted. Cancel the event instead.";
                    return true;

                case StaffDeleteBlocked:
                    message = "Staff cannot be deleted. Deactivate the account instead.";
                    return true;

                case VendorDeleteBlocked:
                    message = "Vendors cannot be deleted. Deactivate the vendor instead.";
                    return true;

                case Deadlock:
                case LockTimeout:
                    // The database cancelled the statement, so nothing was saved
                    errorCode = ServiceErrorCodes.ConcurrencyConflict;
                    message = "Another user was changing the same data at the same time. "
                        + "No changes were saved. Please try again.";
                    return true;

                default:
                    return false;
            }
        }

        // Choose the message from the name of the unique index or constraint
        private static void TranslateDuplicate(string text, out string errorCode, out string message)
        {
            if (text == null)
            {
                text = string.Empty;
            }

            errorCode = ServiceErrorCodes.DuplicateValue;

            if (text.Contains("UX_Events_VenueDate_Booked"))
            {
                errorCode = ServiceErrorCodes.VenueUnavailable;
                message = "The venue is already booked on this date.";
            }
            else if (text.Contains("UQ_Staff_Username"))
            {
                message = "This username is already in use.";
            }
            else if (text.Contains("UQ_Staff_Email"))
            {
                message = "This email address is already used by another staff member.";
            }
            else if (text.Contains("UX_Vendors_Email"))
            {
                message = "This email address is already used by another vendor.";
            }
            else if (text.Contains("UQ_Venues_Name_Location"))
            {
                message = "A venue with this name and location already exists.";
            }
            else if (text.Contains("PK_EventVendors"))
            {
                message = "This vendor is already assigned to the event.";
            }
            else
            {
                message = "This value already exists.";
            }
        }
    }
}
