using System;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.AsyncRepositories;
    using EventManagementSystem.Security;
    using EventManagementSystem.Services;

    // Clock and AuthorisationService tests for v0.6 (7). No database needed:
    // these checks all happen before the database is used.
    [TestClass]
    public class ClockAndAuthorisationTests
    {
        private static UserSession Session(DateTime loginUtc)
        {
            return new UserSession(1, "Test", "tester", "Manager", false, new byte[32], loginUtc);
        }

        // CK01: 22:00 UTC on 31 Dec -> already 1 Jan in Mauritius (UTC+4)
        [TestMethod]
        public void CK01_GetMauritiusToday_CrossesMidnight()
        {
            FakeClock clock = new FakeClock(new DateTime(2026, 12, 31, 22, 0, 0));

            Assert.AreEqual(new DateTime(2027, 1, 1), clock.GetMauritiusToday());
        }

        // CK02: converting a local (non-UTC) time -> error
        [TestMethod]
        public void CK02_ToMauritiusTime_LocalTime_Throws()
        {
            Clock clock = new Clock();
            DateTime local = DateTime.SpecifyKind(new DateTime(2027, 1, 1), DateTimeKind.Local);

            TestHelpers.AssertThrows<ArgumentException>(() => clock.ToMauritiusTime(local));
        }

        // AU01: every role can manage events; only Administrator can manage staff
        [TestMethod]
        public void AU01_RoleHasPermission_AdminOnlyForStaff()
        {
            Assert.IsTrue(AuthorisationService.RoleHasPermission("Coordinator", AuthorisationService.ManageEvents));
            Assert.IsFalse(AuthorisationService.RoleHasPermission("Coordinator", AuthorisationService.AdministerStaff));
            Assert.IsFalse(AuthorisationService.RoleHasPermission("Manager", AuthorisationService.AdministerStaff));
            Assert.IsTrue(AuthorisationService.RoleHasPermission("Administrator", AuthorisationService.AdministerStaff));
        }

        // AU02: an unknown role gets no permissions at all
        [TestMethod]
        public void AU02_RoleHasPermission_UnknownRole_None()
        {
            Assert.IsFalse(AuthorisationService.RoleHasPermission("Banana", AuthorisationService.ManageEvents));
        }

        // AU03: not logged in (no session) -> NotAuthenticated
        [TestMethod]
        public async Task AU03_ValidateAsync_NoSession_NotAuthenticated()
        {
            AuthorisationService authorisation = new AuthorisationService(new AsyncStaffSecurityRepository(), new Clock());

            ServiceResult<bool> result = await authorisation.ValidateAsync(null, AuthorisationService.ManageEvents);

            Assert.AreEqual(ServiceErrorCodes.NotAuthenticated, result.GetErrorCode());
        }

        // AU04: idle for 31 minutes (limit is 30) -> SessionExpired, and the session is ended
        [TestMethod]
        public async Task AU04_ValidateAsync_Idle31Minutes_SessionExpired()
        {
            DateTime login = new DateTime(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);
            FakeClock clock = new FakeClock(login);
            UserSession session = Session(login);
            AuthorisationService authorisation = new AuthorisationService(new AsyncStaffSecurityRepository(), clock);
            clock.Advance(TimeSpan.FromMinutes(31));

            ServiceResult<bool> result = await authorisation.ValidateAsync(session, AuthorisationService.ManageEvents);

            Assert.AreEqual(ServiceErrorCodes.SessionExpired, result.GetErrorCode());
            Assert.IsTrue(session.GetIsEnded());
        }

        // AU05: a session that was logged out -> SessionExpired
        [TestMethod]
        public async Task AU05_ValidateAsync_LoggedOut_SessionExpired()
        {
            DateTime login = new DateTime(2027, 1, 10, 9, 0, 0, DateTimeKind.Utc);
            UserSession session = Session(login);
            session.End();
            AuthorisationService authorisation =
                new AuthorisationService(new AsyncStaffSecurityRepository(), new FakeClock(login));

            ServiceResult<bool> result = await authorisation.ValidateAsync(session, AuthorisationService.ManageEvents);

            Assert.AreEqual(ServiceErrorCodes.SessionExpired, result.GetErrorCode());
        }
    }
}
