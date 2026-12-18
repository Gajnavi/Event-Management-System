using System;
using System.Threading.Tasks;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Repositories;
    using EventManagementSystem.Security;
    using EventManagementSystem.Services;

    // A clock we control, so time-based rules (session timeout, "today") can be tested.
    internal class FakeClock : Clock
    {
        private DateTime utcNow;

        public FakeClock(DateTime utcNow)
        {
            this.utcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
        }

        public override DateTime GetUtcNow()
        {
            return utcNow;
        }

        public void Advance(TimeSpan amount)
        {
            utcNow = utcNow.Add(amount);
        }
    }

    // Helpers for the v0.6 tests.
    internal static class V06TestHelpers
    {
        // 1,000 rounds instead of 600,000 so the tests run fast. Checking a password
        // always uses the number of rounds saved inside the hash, so login still works.
        public static readonly PasswordHasher FastHasher = new PasswordHasher(1000);

        // Saves a new staff member with a password we know. Returns their username.
        public static async Task<string> CreateStaffAsync(string role, string password, bool mustChangePassword)
        {
            string username = DbTestHelpers.Unique("t");
            string hash = await FastHasher.HashPasswordAsync(password);

            StaffModel staff = new StaffModel("Test " + role, role, username + "@ems.mu", username, hash);
            staff.SetMustChangePassword(mustChangePassword);
            new StaffRepository().InsertStaff(staff);

            return username;
        }

        // Builds the login service the same way the app does, using the real clock.
        public static AuthenticationService NewAuthService(out AuthorisationService authorisation)
        {
            Clock clock = new Clock();
            AsyncStaffSecurityRepository security = new AsyncStaffSecurityRepository();
            authorisation = new AuthorisationService(security, clock);
            return new AuthenticationService(security, authorisation, FastHasher, clock);
        }
    }
}
