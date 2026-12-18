using System;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.Services
{
    // Login, logout, password changes, administrator reset and unlock (D05-D09, D22-D24, A2-A6)
    // Passwords are hashed BEFORE any database write, so no lock is held during hashing
    // Every login failure gives the same message (A4)
    internal class AuthenticationService
    {
        private const string LoginFailedMessage = "Invalid username or password.";

        private readonly AsyncStaffSecurityRepository securityRepository;
        private readonly AuthorisationService authorisation;
        private readonly PasswordHasher hasher;
        private readonly Clock clock;

        public AuthenticationService(AsyncStaffSecurityRepository securityRepository,
            AuthorisationService authorisation, PasswordHasher hasher, Clock clock)
        {
            this.securityRepository = securityRepository;
            this.authorisation = authorisation;
            this.hasher = hasher;
            this.clock = clock;
        }

        public async Task<ServiceResult<UserSession>> LoginAsync(string username, string password)
        {
            string normalised = StaffRules.NormaliseUsername(username);

            if (!StaffRules.ValidateUsername(normalised).GetIsSuccess() || password == null
                || password.Length == 0 || password.Length > StaffRules.MaxPasswordLength)
            {
                return Failed();
            }

            try
            {
                StaffModel record = await securityRepository.GetLoginRecordAsync(normalised).ConfigureAwait(false);

                // Unknown, inactive or locked: do the same slow work, count nothing, fail (A4, D07)
                if (record == null || !record.GetIsActive() || record.GetLockoutUntil().HasValue)
                {
                    await hasher.VerifyAgainstDummyAsync(password).ConfigureAwait(false);
                    return Failed();
                }

                string verifiedHash = record.GetPasswordHash();
                bool correct = await hasher.VerifyPasswordAsync(password, verifiedHash).ConfigureAwait(false);

                if (!correct)
                {
                    await securityRepository.RecordFailedLoginAsync(record.GetStaffId(), verifiedHash)
                        .ConfigureAwait(false);
                    return Failed();
                }

                // 0 rows: the account changed while the password was being checked
                int updated = await securityRepository.RecordSuccessfulLoginAsync(record.GetStaffId(), verifiedHash)
                    .ConfigureAwait(false);
                if (updated == 0)
                {
                    return Failed();
                }

                UserSession session = new UserSession(record.GetStaffId(), record.GetStaffName(), record.GetUsername(), record.GetRole(),
                    record.GetMustChangePassword(), Fingerprint(verifiedHash), clock.GetUtcNow());

                return ServiceResult<UserSession>.Success(session);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<UserSession>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<UserSession>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public void Logout(UserSession session)
        {
            if (session != null)
            {
                session.End();
            }
        }

        // Voluntary change (D22, A6): this session continues; any other session ends
        public async Task<ServiceResult<bool>> ChangeOwnPasswordAsync(UserSession session,
            string currentPassword, string newPassword)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.ChangeOwnPassword).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            ServiceResult<bool> policy = StaffRules.ValidatePasswordChange(currentPassword, newPassword);
            if (!policy.GetIsSuccess()) { return policy; }

            try
            {
                StaffModel record = await securityRepository.GetLoginRecordAsync(
                    LoginNameOf(session)).ConfigureAwait(false);

                if (record == null || record.GetStaffId() != session.GetStaffId())
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.SessionExpired,
                        "Your session is no longer valid. Please log in again.");
                }

                string oldHash = record.GetPasswordHash();
                bool correct = await hasher.VerifyPasswordAsync(currentPassword, oldHash).ConfigureAwait(false);
                if (!correct)
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.AuthenticationFailed,
                        "The current password is incorrect.");
                }

                string newHash = await hasher.HashPasswordAsync(newPassword).ConfigureAwait(false);

                int updated = await securityRepository.ChangeOwnPasswordAsync(session.GetStaffId(), oldHash, newHash)
                    .ConfigureAwait(false);
                if (updated == 0)
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.ConcurrencyConflict,
                        "The password was changed by someone else. Please log in again.");
                }

                session.SetPasswordFingerprint(Fingerprint(newHash));
                session.Refresh(session.GetRole(), false, clock.GetUtcNow());
                return ServiceResult<bool>.Success(true);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Administrator reset (D23): temporary password that must be changed at the next login
        public async Task<ServiceResult<bool>> AdminResetPasswordAsync(UserSession session, int staffId,
            string temporaryPassword)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.AdministerStaff).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            if (staffId == session.GetStaffId())
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed,
                    "Use Change Password to change your own password.");
            }

            ServiceResult<bool> policy = StaffRules.ValidatePasswordPolicy(temporaryPassword);
            if (!policy.GetIsSuccess()) { return policy; }

            try
            {
                string newHash = await hasher.HashPasswordAsync(temporaryPassword).ConfigureAwait(false);
                int updated = await securityRepository.AdminResetPasswordAsync(session.GetStaffId(), staffId, newHash)
                    .ConfigureAwait(false);
                return RowsToResult(updated);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<bool>> UnlockAccountAsync(UserSession session, int staffId)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.AdministerStaff).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                int updated = await securityRepository.UnlockAsync(session.GetStaffId(), staffId).ConfigureAwait(false);
                return RowsToResult(updated);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // SHA-256 of the stored hash, matching SQL Server HASHBYTES('SHA2_256', PasswordHash)
        // PasswordHash is NVARCHAR, which SQL Server stores as UTF-16 (Encoding.Unicode)
        internal static byte[] Fingerprint(string storedHash)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.Unicode.GetBytes(storedHash));
            }
        }

        private string LoginNameOf(UserSession session)
        {
            return session.GetLoginUsername();
        }

        private static ServiceResult<bool> RowsToResult(int rowsAffected)
        {
            if (rowsAffected == 0)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound,
                    "The staff member was not found, or you are no longer allowed to do this.");
            }

            return ServiceResult<bool>.Success(true);
        }

        private static ServiceResult<UserSession> Failed()
        {
            return ServiceResult<UserSession>.Failure(ServiceErrorCodes.AuthenticationFailed, LoginFailedMessage);
        }
    }
}
