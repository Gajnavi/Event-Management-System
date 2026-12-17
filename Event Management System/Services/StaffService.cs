using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.Services
{
    // Staff lists and staff administration (D04, D12, D17, D18, D23, D27, A8, A9)
    // Viewing staff is allowed for every role; all changes are Administrator-only
    internal class StaffService
    {
        private readonly AsyncStaffRepository staffRepository;
        private readonly AsyncStaffSecurityRepository securityRepository;
        private readonly AuthorisationService authorisation;
        private readonly PasswordHasher hasher;

        public StaffService(AsyncStaffRepository staffRepository, AsyncStaffSecurityRepository securityRepository,
            AuthorisationService authorisation, PasswordHasher hasher)
        {
            this.staffRepository = staffRepository;
            this.securityRepository = securityRepository;
            this.authorisation = authorisation;
            this.hasher = hasher;
        }

        // Every staff member, sorted by name; lockout details only for Administrators (A4)
        public async Task<ServiceResult<LinkedList<StaffSummary>>> GetStaffAsync(UserSession session, bool activeOnly)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.ViewStaffList).ConfigureAwait(false);
            if (!allowed.GetIsSuccess())
            {
                return ServiceResult<LinkedList<StaffSummary>>.Failure(allowed.GetErrorCode(), allowed.GetMessage());
            }

            bool isAdministrator = session.GetRole() == StaffRules.Administrator;

            try
            {
                LinkedList<StaffSummary> staff = await securityRepository.GetStaffSummariesAsync(activeOnly,
                    isAdministrator).ConfigureAwait(false);
                return ServiceResult<LinkedList<StaffSummary>>.Success(staff);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<LinkedList<StaffSummary>>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<LinkedList<StaffSummary>>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Create a staff account with a generated username and a temporary password (D12, D23, A8)
        public async Task<ServiceResult<StaffSummary>> CreateStaffAsync(UserSession session, string staffName,
            string role, string email, string temporaryPassword)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.AdministerStaff).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return Fail<StaffSummary>(allowed); }

            staffName = CommonRules.NormaliseName(staffName);
            email = CommonRules.NormaliseOptionalText(email);

            ServiceResult<bool> check = StaffRules.ValidateStaffDetails(staffName, email, role);
            if (!check.GetIsSuccess()) { return Fail<StaffSummary>(check); }

            check = StaffRules.ValidatePasswordPolicy(temporaryPassword);
            if (!check.GetIsSuccess()) { return Fail<StaffSummary>(check); }

            try
            {
                // Hash once, before any database write (L6)
                string hash = await hasher.HashPasswordAsync(temporaryPassword).ConfigureAwait(false);

                HashTable<int, StaffModel> existing = await staffRepository.GetAllStaffAsync().ConfigureAwait(false);
                StaffModel[] allStaff = existing.GetAllValues();
                string usernameBase = StaffRules.GenerateUsernameBase(staffName);

                for (int attempt = 0; attempt < StaffRules.MaxUsernameAttempts; attempt++)
                {
                    string candidate = StaffRules.BuildUsernameCandidate(usernameBase, attempt);

                    // Usernames of inactive staff are never reused
                    if (UsernameTaken(allStaff, candidate))
                    {
                        continue;
                    }

                    try
                    {
                        StaffModel created = await staffRepository.InsertStaffAsync(
                            new StaffModel(staffName, role, email, candidate, hash)).ConfigureAwait(false);

                        return ServiceResult<StaffSummary>.Success(new StaffSummary(created.GetStaffId(),
                            created.GetStaffName(), created.GetRole(), created.GetEmail(), created.GetUsername(),
                            true, true, 0, null));
                    }
                    catch (SqlException ex)
                    {
                        // Another user took this username at the same moment: a definite failure,
                        // nothing was written, so the next suffix is tried (A8)
                        if (!IsUsernameClash(ex))
                        {
                            throw;
                        }
                    }
                }

                return ServiceResult<StaffSummary>.Failure(ServiceErrorCodes.ConcurrencyConflict,
                    "A free username could not be found. Please try again.");
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<StaffSummary>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<StaffSummary>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Name and email only; the username stays the same (D27)
        public async Task<ServiceResult<bool>> UpdateStaffDetailsAsync(UserSession session, int staffId,
            string staffName, string email)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.AdministerStaff).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            staffName = CommonRules.NormaliseName(staffName);
            email = CommonRules.NormaliseOptionalText(email);

            ServiceResult<bool> check = StaffRules.ValidateStaffDetails(staffName, email, StaffRules.Coordinator);
            if (!check.GetIsSuccess()) { return check; }

            try
            {
                int updated = await securityRepository.UpdateStaffDetailsAsync(session.GetStaffId(), staffId,
                    staffName, email).ConfigureAwait(false);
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

        public async Task<ServiceResult<bool>> ChangeRoleAsync(UserSession session, int staffId, string role)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.AdministerStaff).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            if (!StaffRules.IsValidRole(role))
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed,
                    "Role must be Administrator, Manager or Coordinator.");
            }

            return await RunAdministrationAsync(session, staffId, role).ConfigureAwait(false);
        }

        // Refused while the staff member has Enquiry or Confirmed events (D17)
        // and for the last active Administrator (D18)
        public async Task<ServiceResult<bool>> DeactivateStaffAsync(UserSession session, int staffId)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.AdministerStaff).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            return await RunAdministrationAsync(session, staffId, null).ConfigureAwait(false);
        }

        public async Task<ServiceResult<bool>> ReactivateStaffAsync(UserSession session, int staffId)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.AdministerStaff).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                int updated = await securityRepository.ReactivateAsync(session.GetStaffId(), staffId)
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

        private async Task<ServiceResult<bool>> RunAdministrationAsync(UserSession session, int staffId, string newRole)
        {
            try
            {
                return await securityRepository.DeactivateOrChangeRoleAsync(session.GetStaffId(), staffId, newRole)
                    .ConfigureAwait(false);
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

        private static bool UsernameTaken(StaffModel[] allStaff, string candidate)
        {
            for (int i = 0; i < allStaff.Length; i++)
            {
                if (string.Equals(allStaff[i].GetUsername(), candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsUsernameClash(SqlException ex)
        {
            return (ex.Number == 2627 || ex.Number == 2601) && ex.Message.Contains("UQ_Staff_Username");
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

        private static ServiceResult<T> Fail<T>(ServiceResult<bool> result)
        {
            return ServiceResult<T>.Failure(result.GetErrorCode(), result.GetMessage());
        }
    }
}
