using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Services;

namespace EventManagementSystem.Security
{
    // Permission matrix (A9) and the session check run at the start of every protected operation (D4)
    internal class AuthorisationService
    {
        public const string ManageEvents = "ManageEvents";
        public const string ManageClients = "ManageClients";
        public const string ManageVenues = "ManageVenues";
        public const string ManageVendors = "ManageVendors";
        public const string ViewStaffList = "ViewStaffList";
        public const string ChangeOwnPassword = "ChangeOwnPassword";
        public const string AdministerStaff = "AdministerStaff";

        // A5: sessions end after 30 minutes without activity
        public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);

        private readonly AsyncStaffSecurityRepository securityRepository;
        private readonly Clock clock;

        public AuthorisationService(AsyncStaffSecurityRepository securityRepository, Clock clock)
        {
            this.securityRepository = securityRepository;
            this.clock = clock;
        }

        // All three roles manage events, clients, venues and vendors and can view staff
        // Only Administrators manage staff accounts (create, edit, deactivate, unlock, reset)
        public static bool RoleHasPermission(string role, string permission)
        {
            if (!StaffRules.IsValidRole(role))
            {
                return false;
            }

            if (permission == AdministerStaff)
            {
                return role == StaffRules.Administrator;
            }

            return permission == ManageEvents || permission == ManageClients || permission == ManageVenues
                || permission == ManageVendors || permission == ViewStaffList || permission == ChangeOwnPassword;
        }

        // Checks, in order: session present and not ended, not idle, account still active
        // with the same password (fingerprint), password change not pending, role allows it
        public async Task<ServiceResult<bool>> ValidateAsync(UserSession session, string permission)
        {
            if (session == null)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.NotAuthenticated, "Please log in.");
            }

            DateTime nowUtc = clock.GetUtcNow();

            if (session.GetIsEnded() || nowUtc - session.GetLastActivityUtc() > IdleTimeout)
            {
                session.End();
                return ServiceResult<bool>.Failure(ServiceErrorCodes.SessionExpired,
                    "Your session has expired. Please log in again.");
            }

            StaffSummary state;
            try
            {
                // Fresh read: active, role and must-change flag, only if the password is unchanged
                state = await securityRepository.GetSessionStateAsync(session.GetStaffId(),
                    session.GetPasswordFingerprint()).ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }

            if (state == null)
            {
                session.End();
                return ServiceResult<bool>.Failure(ServiceErrorCodes.SessionExpired,
                    "Your session is no longer valid. Please log in again.");
            }

            session.Refresh(state.GetRole(), state.GetMustChangePassword(), nowUtc);

            if (state.GetMustChangePassword() && permission != ChangeOwnPassword)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.PasswordChangeRequired,
                    "You must change your password before continuing.");
            }

            if (!RoleHasPermission(state.GetRole(), permission))
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.PermissionDenied,
                    "You do not have permission to do this.");
            }

            return ServiceResult<bool>.Success(true);
        }
    }
}
