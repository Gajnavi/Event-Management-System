using System;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // The backend services, created once and shared by every screen.
    internal static class Backend
    {
        public static readonly Clock Clock = new Clock();

        private static readonly AsyncStaffSecurityRepository securityRepository = new AsyncStaffSecurityRepository();
        private static readonly AsyncBookingRepository bookingRepository = new AsyncBookingRepository();
        private static readonly PasswordHasher hasher = new PasswordHasher();

        public static readonly AuthorisationService Authorisation = new AuthorisationService(securityRepository, Clock);
        public static readonly AuthenticationService Auth = new AuthenticationService(securityRepository, Authorisation, hasher, Clock);
        public static readonly ClientService Clients = new ClientService(new AsyncClientRepository(), Authorisation);
        public static readonly VenueService Venues = new VenueService(new AsyncVenueRepository(), bookingRepository, Authorisation);
        public static readonly VendorService Vendors = new VendorService(new AsyncVendorRepository(), bookingRepository, Authorisation);
        public static readonly StaffService Staff = new StaffService(new AsyncStaffRepository(), securityRepository, Authorisation, hasher);
        public static readonly EventService Events = new EventService(new AsyncEventRepository(), new AsyncEventVendorRepository(),
            new AsyncVenueRepository(), bookingRepository, Authorisation, Clock);

        public static event Action SessionEnded;

  
        public static string UnreachableMessage(Exception ex)
        {
            if (ex is InvalidOperationException && ex.Message.Contains("connection string"))
            {
                return "The database could not be reached: " + ex.Message;
            }
            return "The database could not be reached. Check that SQL Server is running and try again.";
        }

        // null when the call worked, otherwise the backend's message to show.
        // A session that is no longer valid also ends the app's session.
        public static string Problem<T>(ServiceResult<T> result)
        {
            if (result.GetIsSuccess())
            {
                return null;
            }

            string code = result.GetErrorCode();
            if (code == ServiceErrorCodes.SessionExpired || code == ServiceErrorCodes.NotAuthenticated)
            {
                if (SessionEnded != null)
                {
                    SessionEnded();
                }
            }
            return result.GetMessage();
        }
    }
}
