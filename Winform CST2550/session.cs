using EventManagementSystem.Security;

namespace Winform_CST2550
{
    // Who is signed in: the backend's own UserSession, from AuthenticationService.LoginAsync.
    // Every service call passes Session.Current; the backend checks it each time
    // (30-minute idle timeout, role, password unchanged).
    internal static class Session
    {
        public static UserSession Current { get; private set; }

        public static int StaffId
        {
            get { return Current == null ? 0 : Current.GetStaffId(); }
        }

        public static string StaffName
        {
            get { return Current == null ? null : Current.GetStaffName(); }
        }

        public static string Username
        {
            get { return Current == null ? null : Current.GetLoginUsername(); }
        }

        // Kept up to date by the backend on every call (a role change applies straight away)
        public static string Role
        {
            get { return Current == null ? null : Current.GetRole(); }
        }

        public static bool IsAdministrator
        {
            get { return FormRules.IsAdministrator(Role); }
        }

        public static void Start(UserSession session)
        {
            Current = session;
        }

        public static void End()
        {
            if (Current != null)
            {
                Backend.Auth.Logout(Current);
            }
            Current = null;
        }
    }
}
