using System;

namespace EventManagementSystem.Security
{
    // The logged-in user, held in memory by the user interface (D31)
    // Only AuthenticationService creates a session
    // The fingerprint is a SHA-256 of the stored password hash; the hash itself is never kept (A6)
    internal class UserSession
    {
        private readonly int staffId;
        private readonly string staffName;
        private readonly string loginUsername;
        private readonly DateTime loginTimeUtc;
        private string role;
        private bool mustChangePassword;
        private byte[] passwordFingerprint;
        private DateTime lastActivityUtc;
        private bool isEnded;

        internal UserSession(int staffId, string staffName, string loginUsername, string role, bool mustChangePassword,
            byte[] passwordFingerprint, DateTime loginTimeUtc)
        {
            this.staffId = staffId;
            this.staffName = staffName;
            this.loginUsername = loginUsername;
            this.role = role;
            this.mustChangePassword = mustChangePassword;
            this.passwordFingerprint = passwordFingerprint;
            this.loginTimeUtc = loginTimeUtc;
            lastActivityUtc = loginTimeUtc;
        }

        public int GetStaffId()
        {
            return staffId;
        }

        public string GetLoginUsername()
        {
            return loginUsername;
        }

        public string GetStaffName()
        {
            return staffName;
        }

        // The last role confirmed by the database
        public string GetRole()
        {
            return role;
        }

        public bool GetMustChangePassword()
        {
            return mustChangePassword;
        }

        public DateTime GetLoginTimeUtc()
        {
            return loginTimeUtc;
        }

        public DateTime GetLastActivityUtc()
        {
            return lastActivityUtc;
        }

        public bool GetIsEnded()
        {
            return isEnded;
        }

        public void End()
        {
            isEnded = true;
        }

        internal byte[] GetPasswordFingerprint()
        {
            return passwordFingerprint;
        }

        internal void SetPasswordFingerprint(byte[] fingerprint)
        {
            passwordFingerprint = fingerprint;
        }

        internal void Refresh(string currentRole, bool currentMustChangePassword, DateTime nowUtc)
        {
            role = currentRole;
            mustChangePassword = currentMustChangePassword;
            lastActivityUtc = nowUtc;
        }
    }
}
