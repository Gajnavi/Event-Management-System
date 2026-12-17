using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.Services
{
    // Venue management (D14, D20, D21); reads, inserts and deletes reuse the v0.5 AsyncVenueRepository
    internal class VenueService
    {
        private readonly AsyncVenueRepository venueRepository;
        private readonly AsyncBookingRepository bookingRepository;
        private readonly AuthorisationService authorisation;

        public VenueService(AsyncVenueRepository venueRepository, AsyncBookingRepository bookingRepository,
            AuthorisationService authorisation)
        {
            this.venueRepository = venueRepository;
            this.bookingRepository = bookingRepository;
            this.authorisation = authorisation;
        }

        public async Task<ServiceResult<HashTable<int, VenueModel>>> GetAllVenuesAsync(UserSession session)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess())
            {
                return ServiceResult<HashTable<int, VenueModel>>.Failure(allowed.GetErrorCode(), allowed.GetMessage());
            }

            try
            {
                HashTable<int, VenueModel> venues = await venueRepository.GetAllVenuesAsync().ConfigureAwait(false);
                return ServiceResult<HashTable<int, VenueModel>>.Success(venues);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<HashTable<int, VenueModel>>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<HashTable<int, VenueModel>>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<VenueModel>> CreateVenueAsync(UserSession session, string name,
            string location, int capacity)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return ServiceResult<VenueModel>.Failure(allowed.GetErrorCode(), allowed.GetMessage()); }

            name = CommonRules.NormaliseName(name);
            location = CommonRules.NormaliseName(location);

            ServiceResult<bool> check = CommonRules.ValidateVenueDetails(name, location, capacity);
            if (!check.GetIsSuccess()) { return ServiceResult<VenueModel>.Failure(check.GetErrorCode(), check.GetMessage()); }

            try
            {
                VenueModel created = await venueRepository.InsertVenueAsync(new VenueModel(name, location, capacity))
                    .ConfigureAwait(false);
                return ServiceResult<VenueModel>.Success(created);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<VenueModel>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<VenueModel>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Capacity cannot go below a Confirmed event's guests (trigger 50002 -> InUse)
        public async Task<ServiceResult<bool>> UpdateVenueAsync(UserSession session, int venueId, string name,
            string location, int capacity)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            name = CommonRules.NormaliseName(name);
            location = CommonRules.NormaliseName(location);

            ServiceResult<bool> check = CommonRules.ValidateVenueDetails(name, location, capacity);
            if (!check.GetIsSuccess()) { return check; }

            try
            {
                int updated = await bookingRepository.UpdateVenueDetailsAsync(venueId, name, location, capacity)
                    .ConfigureAwait(false);
                return Found(updated);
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

        // Refused while Enquiry or Confirmed events use the venue (one local transaction)
        public async Task<ServiceResult<bool>> DeactivateVenueAsync(UserSession session, int venueId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                return await bookingRepository.DeactivateVenueOrVendorAsync(true, venueId).ConfigureAwait(false);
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

        public async Task<ServiceResult<bool>> ReactivateVenueAsync(UserSession session, int venueId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                return Found(await bookingRepository.ReactivateVenueAsync(venueId).ConfigureAwait(false));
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

        // Only a venue that was never used can be deleted (the foreign key refuses it: InUse)
        public async Task<ServiceResult<bool>> DeleteVenueAsync(UserSession session, int venueId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                // The v0.5 repository deletes only when no events use the venue (D21)
                bool deleted = await venueRepository.DeleteVenueAsync(venueId).ConfigureAwait(false);
                if (!deleted && await venueRepository.GetVenueByIdAsync(venueId).ConfigureAwait(false) != null)
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.InUse,
                        "This venue has events and cannot be deleted. Deactivate it instead.");
                }

                return Found(deleted ? 1 : 0);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, true);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        private Task<ServiceResult<bool>> Allowed(UserSession session)
        {
            return authorisation.ValidateAsync(session, AuthorisationService.ManageVenues);
        }

        private static ServiceResult<bool> Found(int rowsAffected)
        {
            if (rowsAffected == 0)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, "The venue does not exist.");
            }

            return ServiceResult<bool>.Success(true);
        }
    }
}
