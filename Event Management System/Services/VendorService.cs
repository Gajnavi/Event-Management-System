using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.Services
{
    // Vendor management (D11, D13, D15, D16); reads and inserts reuse the v0.5 AsyncVendorRepository
    // Vendors are never deleted, only deactivated (trigger 50005)
    internal class VendorService
    {
        private readonly AsyncVendorRepository vendorRepository;
        private readonly AsyncBookingRepository bookingRepository;
        private readonly AuthorisationService authorisation;

        public VendorService(AsyncVendorRepository vendorRepository, AsyncBookingRepository bookingRepository,
            AuthorisationService authorisation)
        {
            this.vendorRepository = vendorRepository;
            this.bookingRepository = bookingRepository;
            this.authorisation = authorisation;
        }

        public async Task<ServiceResult<HashTable<int, VendorModel>>> GetAllVendorsAsync(UserSession session)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess())
            {
                return ServiceResult<HashTable<int, VendorModel>>.Failure(allowed.GetErrorCode(), allowed.GetMessage());
            }

            try
            {
                HashTable<int, VendorModel> vendors = await vendorRepository.GetAllVendorsAsync().ConfigureAwait(false);
                return ServiceResult<HashTable<int, VendorModel>>.Success(vendors);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<HashTable<int, VendorModel>>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<HashTable<int, VendorModel>>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<VendorModel>> CreateVendorAsync(UserSession session, string companyName,
            string serviceType, string serviceDescription, string contactName, string phone, string email)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return ServiceResult<VendorModel>.Failure(allowed.GetErrorCode(), allowed.GetMessage()); }

            VendorModel vendor;
            ServiceResult<bool> check = Prepare(0, companyName, serviceType, serviceDescription, contactName,
                phone, email, out vendor);
            if (!check.GetIsSuccess()) { return ServiceResult<VendorModel>.Failure(check.GetErrorCode(), check.GetMessage()); }

            try
            {
                VendorModel created = await vendorRepository.InsertVendorAsync(vendor).ConfigureAwait(false);
                return ServiceResult<VendorModel>.Success(created);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<VendorModel>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<VendorModel>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<bool>> UpdateVendorAsync(UserSession session, int vendorId, string companyName,
            string serviceType, string serviceDescription, string contactName, string phone, string email)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            VendorModel vendor;
            ServiceResult<bool> check = Prepare(vendorId, companyName, serviceType, serviceDescription, contactName,
                phone, email, out vendor);
            if (!check.GetIsSuccess()) { return check; }

            try
            {
                return Found(await bookingRepository.UpdateVendorDetailsAsync(vendor).ConfigureAwait(false));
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

        // Refused while the vendor is linked to Enquiry or Confirmed events (D15; one local transaction)
        public async Task<ServiceResult<bool>> DeactivateVendorAsync(UserSession session, int vendorId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                return await bookingRepository.DeactivateVenueOrVendorAsync(false, vendorId).ConfigureAwait(false);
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

        public async Task<ServiceResult<bool>> ReactivateVendorAsync(UserSession session, int vendorId)
        {
            ServiceResult<bool> allowed = await Allowed(session).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                return Found(await bookingRepository.ReactivateVendorAsync(vendorId).ConfigureAwait(false));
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

        // Normalise and validate the details, then build the model (vendorId 0 = new vendor)
        private static ServiceResult<bool> Prepare(int vendorId, string companyName, string serviceType,
            string serviceDescription, string contactName, string phone, string email, out VendorModel vendor)
        {
            vendor = null;
            companyName = CommonRules.NormaliseName(companyName);
            serviceDescription = CommonRules.NormaliseOtherDescription(serviceType, serviceDescription);
            contactName = CommonRules.NormaliseOptionalText(contactName);
            phone = CommonRules.NormaliseOptionalText(phone);
            if (phone != null)
            {
                phone = CommonRules.NormalisePhone(phone);
            }
            email = CommonRules.NormaliseOptionalText(email);

            ServiceResult<bool> check = CommonRules.ValidateVendorDetails(companyName, serviceType,
                serviceDescription, contactName, phone, email);
            if (!check.GetIsSuccess()) { return check; }

            if (vendorId == 0)
            {
                vendor = new VendorModel(companyName, serviceType, serviceDescription, contactName, phone, email);
            }
            else
            {
                vendor = new VendorModel(vendorId, companyName, serviceType, serviceDescription, contactName,
                    phone, email, true);
            }

            return check;
        }

        private Task<ServiceResult<bool>> Allowed(UserSession session)
        {
            return authorisation.ValidateAsync(session, AuthorisationService.ManageVendors);
        }

        private static ServiceResult<bool> Found(int rowsAffected)
        {
            if (rowsAffected == 0)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, "The vendor does not exist.");
            }

            return ServiceResult<bool>.Success(true);
        }
    }
}
