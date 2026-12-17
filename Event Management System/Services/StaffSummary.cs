using System;

namespace EventManagementSystem.Services
{
    // Staff details returned to the user interface (D7)
    // It never contains the password hash or its fingerprint (A6)
    // Lockout details are only filled in for Administrators (A4); otherwise 0, false and null
    internal class StaffSummary
    {
        private readonly int staffId;
        private readonly string staffName;
        private readonly string role;
        private readonly string email;
        private readonly string username;
        private readonly bool isActive;
        private readonly bool mustChangePassword;
        private readonly int failedLoginAttempts;
        private readonly DateTime? lockoutUntilUtc;

        public StaffSummary(int staffId, string staffName, string role, string email, string username,
            bool isActive, bool mustChangePassword, int failedLoginAttempts, DateTime? lockoutUntilUtc)
        {
            this.staffId = staffId;
            this.staffName = staffName;
            this.role = role;
            this.email = email;
            this.username = username;
            this.isActive = isActive;
            this.mustChangePassword = mustChangePassword;
            this.failedLoginAttempts = failedLoginAttempts;
            this.lockoutUntilUtc = lockoutUntilUtc;
        }

        public int GetStaffId()
        {
            return staffId;
        }

        public string GetStaffName()
        {
            return staffName;
        }

        public string GetRole()
        {
            return role;
        }

        public string GetEmail()
        {
            return email;
        }

        public string GetUsername()
        {
            return username;
        }

        public bool GetIsActive()
        {
            return isActive;
        }

        public bool GetMustChangePassword()
        {
            return mustChangePassword;
        }

        public int GetFailedLoginAttempts()
        {
            return failedLoginAttempts;
        }

        // Set only while the account is currently locked (the database clock decides)
        public DateTime? GetLockoutUntilUtc()
        {
            return lockoutUntilUtc;
        }

        public bool GetIsLocked()
        {
            return lockoutUntilUtc.HasValue;
        }
    }
}
