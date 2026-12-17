using System;

namespace EventManagementSystem.Services
{
    // The outcome of a service operation
    // Expected business outcomes (validation, permissions, conflicts) are returned as a failure
    // result instead of an exception, so the caller can show a clear message
    internal class ServiceResult<T>
    {
        private readonly bool isSuccess;
        private readonly T value;
        private readonly string errorCode;
        private readonly string message;

        // Private constructor: results are created only through Success and Failure
        private ServiceResult(bool isSuccess, T value, string errorCode, string message)
        {
            this.isSuccess = isSuccess;
            this.value = value;
            this.errorCode = errorCode;
            this.message = message;
        }

        // Create a successful result holding a value
        public static ServiceResult<T> Success(T value)
        {
            return new ServiceResult<T>(true, value, null, null);
        }

        // Create a failed result with an error code and a user-readable message
        public static ServiceResult<T> Failure(string errorCode, string message)
        {
            // Check if the error code is null or empty
            if (string.IsNullOrWhiteSpace(errorCode))
            {
                throw new ArgumentException("Error code cannot be empty.", nameof(errorCode));
            }

            // Check if the message is null or empty
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("Message cannot be empty.", nameof(message));
            }

            return new ServiceResult<T>(false, default(T), errorCode, message);
        }

        public bool GetIsSuccess()
        {
            return isSuccess;
        }

        // Return the value of a successful result
        // Reading the value of a failed result is a programming error
        public T GetValue()
        {
            if (!isSuccess)
            {
                throw new InvalidOperationException(
                    "A failed result has no value. Check GetIsSuccess() first.");
            }

            return value;
        }

        // Return the error code (null for a successful result)
        public string GetErrorCode()
        {
            return errorCode;
        }

        // Return the user-readable message (null for a successful result)
        public string GetMessage()
        {
            return message;
        }
    }
}
