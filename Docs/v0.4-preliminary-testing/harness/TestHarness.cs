using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Transactions;
using EventManagementSystem.Repositories;

// Temporary preliminary integration test harness for EMS v0.4.
// Compiled outside the project from the same source files; all writes run
// inside a TransactionScope that is never completed, so they are rolled back.
namespace EventManagementSystem
{
    internal partial class TestHarness
    {
        private static int passed = 0;
        private static int failed = 0;

        private static void Report(string id, string repo, string desc,
            string expected, string actual, bool ok)
        {
            Console.WriteLine(id + " | " + repo + " | " + desc + " | " +
                expected + " | " + actual + " | " + (ok ? "PASS" : "FAIL"));
            if (ok) { passed++; } else { failed++; }
        }

        private static void Check<T>(string id, string repo, string desc, T expected, T actual)
        {
            bool ok = EqualityComparer<T>.Default.Equals(expected, actual);
            Report(id, repo, desc, Show(expected), Show(actual), ok);
        }

        private static string Show(object value)
        {
            if (value == null) { return "null"; }
            if (value is DateTime) { return ((DateTime)value).ToString("yyyy-MM-dd HH:mm:ss"); }
            return value.ToString();
        }

        // Expect an exact ArgumentException subtype with the given parameter name
        private static void CheckArg<TEx>(string id, string repo, string desc,
            Action op, string paramName) where TEx : ArgumentException
        {
            string expected = typeof(TEx).Name + "(" + paramName + ")";
            try
            {
                op();
                Report(id, repo, desc, expected, "no exception", false);
            }
            catch (ArgumentException ex)
            {
                string actual = ex.GetType().Name + "(" + ex.ParamName + ")";
                Report(id, repo, desc, expected, actual,
                    ex.GetType() == typeof(TEx) && ex.ParamName == paramName);
            }
        }

        // Expect a SqlException with a specific error number (and optional constraint name)
        private static void CheckSql(string id, string repo, string desc,
            Action op, int number, string mustContain)
        {
            string expected = "SqlException " + number + (mustContain == null ? "" : " (" + mustContain + ")");
            try
            {
                using (TransactionScope scope = NewScope())
                {
                    op();
                }
                Report(id, repo, desc, expected, "no exception", false);
            }
            catch (SqlException ex)
            {
                bool ok = ex.Number == number &&
                    (mustContain == null || ex.Message.Contains(mustContain));
                Report(id, repo, desc, expected, "SqlException " + ex.Number + ": " + Trim(ex.Message), ok);
            }
        }

        private static string Trim(string message)
        {
            message = message.Replace("\r", " ").Replace("\n", " ");
            // Cut before "The duplicate key value is (...)" so no data values are printed
            int cut = message.IndexOf("The duplicate key value");
            if (cut > 0) { message = message.Substring(0, cut); }
            return message.Length > 110 ? message.Substring(0, 110) + "..." : message;
        }

        // A transaction that is never completed, so all work is rolled back
        private static TransactionScope NewScope()
        {
            TransactionOptions options = new TransactionOptions();
            options.IsolationLevel = IsolationLevel.ReadCommitted;
            options.Timeout = TimeSpan.FromMinutes(2);
            return new TransactionScope(TransactionScopeOption.RequiresNew, options);
        }

        // Confirms the ambient transaction was not escalated to a distributed transaction
        private static bool IsLocalTransaction()
        {
            return Transaction.Current != null &&
                Transaction.Current.TransactionInformation.DistributedIdentifier == Guid.Empty;
        }

        private static int CountLinkedList<T>(LinkedList<T> list)
        {
            int count = 0;
            list.ForEach(delegate (T item) { count++; });
            return count;
        }

        static int Main(string[] args)
        {
            string phases = args.Length > 0 ? args[0] : "ABCDEF";

            // Use the project's own App.config in place (path passed by run-tests.ps1)
            if (args.Length > 1)
            {
                AppDomain.CurrentDomain.SetData("APP_CONFIG_FILE", args[1]);
            }

            try
            {
                if (phases.Contains("A")) { PhaseA(); }
                if (phases.Contains("B")) { PhaseB(); }
                if (phases.Contains("C")) { PhaseC(); }
                if (phases.Contains("D")) { PhaseD(); }
                if (phases.Contains("E")) { PhaseE(); }
                if (phases.Contains("F")) { PhaseF(); }
            }
            catch (Exception ex)
            {
                Console.WriteLine("UNEXPECTED EXCEPTION: " + ex);
                failed++;
            }

            Console.WriteLine();
            Console.WriteLine("Passed: " + passed + "  Failed: " + failed);
            return failed == 0 ? 0 : 1;
        }

        // ---------------- Phase A: ClientRepository ----------------
        private static void PhaseA()
        {
            string r = "Client";
            ClientRepository repo = new ClientRepository();

            HashTable<int, ClientModel> all = repo.GetAllClients();
            Check("A01", r, "GetAllClients returns all rows in hash table", 4, all.GetCount());
            Check("A02", r, "Hash table contains ClientID 3", true, all.Search(3));

            ClientModel existing = repo.GetClientById(1);
            Check("A03", r, "GetClientById(1) returns existing client", "Anjali Doorgakant",
                existing == null ? null : existing.GetFullName());

            ClientModel marc = repo.GetClientById(3);
            Check("A04", r, "NULL Email maps to C# null", null, marc.GetEmail());
            Check("A05", r, "NULL Address maps to C# null", null, marc.GetAddress());

            Check("A06", r, "GetClientById(nonexistent) returns null", true, repo.GetClientById(999999) == null);
            CheckArg<ArgumentOutOfRangeException>("A07", r, "GetClientById(0) rejected", delegate { repo.GetClientById(0); }, "clientId");
            CheckArg<ArgumentOutOfRangeException>("A08", r, "GetClientById(-1) rejected", delegate { repo.GetClientById(-1); }, "clientId");
            CheckArg<ArgumentNullException>("A09", r, "InsertClient(null) rejected", delegate { repo.InsertClient(null); }, "client");
            CheckArg<ArgumentException>("A10", r, "InsertClient(persisted) rejected", delegate { repo.InsertClient(existing); }, "client");
            CheckArg<ArgumentNullException>("A11", r, "UpdateClient(null) rejected", delegate { repo.UpdateClient(null); }, "client");
            CheckArg<ArgumentException>("A12", r, "UpdateClient(unsaved) rejected",
                delegate { repo.UpdateClient(new ClientModel("Test", "123", null, null, "Individual")); }, "client");
            CheckArg<ArgumentOutOfRangeException>("A13", r, "DeleteClient(0) rejected", delegate { repo.DeleteClient(0); }, "clientId");

            // Clients 1-4 all have events (Confirmed/Enquiry/Completed/Cancelled)
            int newId = 0;
            using (TransactionScope scope = NewScope())
            {
                Check("A14", r, "DeleteClient(1) blocked: has Confirmed event", false, repo.DeleteClient(1));
                Check("A15", r, "DeleteClient(4) blocked: has only Cancelled event", false, repo.DeleteClient(4));
                Check("A16", r, "DeleteClient(nonexistent) returns false", false, repo.DeleteClient(999999));

                ClientModel inserted = repo.InsertClient(
                    new ClientModel("  V04 Test Client  ", "+230 0000 0000", "", null, "Individual"));
                newId = inserted.GetClientId();
                Check("A17", r, "InsertClient returns positive generated ID", true, newId > 0);

                ClientModel fetched = repo.GetClientById(newId);
                Check("A18", r, "Inserted client retrievable (name trimmed)", "V04 Test Client", fetched.GetFullName());
                Check("A19", r, "Empty Email stored as NULL", null, fetched.GetEmail());
                Check("A20", r, "Null Address stored as NULL", null, fetched.GetAddress());

                fetched.SetFullName("V04 Test Client Updated");
                fetched.SetEmail("v04.test@example.invalid");
                fetched.SetAddress("Test Address");
                fetched.SetClientType("Corporate");
                Check("A21", r, "UpdateClient returns true", true, repo.UpdateClient(fetched));

                ClientModel updated = repo.GetClientById(newId);
                Check("A22", r, "Updated name persisted", "V04 Test Client Updated", updated.GetFullName());
                Check("A23", r, "Updated Email persisted", "v04.test@example.invalid", updated.GetEmail());
                Check("A24", r, "Updated ClientType persisted", "Corporate", updated.GetClientType());

                ClientModel ghost = new ClientModel(999999, "Ghost", "1", null, null, "Individual");
                Check("A25", r, "UpdateClient(nonexistent) returns false", false, repo.UpdateClient(ghost));

                Check("A26", r, "DeleteClient(temp client without events) returns true", true, repo.DeleteClient(newId));
                Check("A27", r, "Deleted client no longer exists", true, repo.GetClientById(newId) == null);
                Check("A28", r, "All operations used one local (non-distributed) transaction", true, IsLocalTransaction());
            }

            CheckSql("A29", r, "Invalid ClientType rejected by CK_Clients_ClientType",
                delegate { repo.InsertClient(new ClientModel("V04 Bad", "1", null, null, "VIP")); }, 547, "CK_Clients_ClientType");

            Check("A30", r, "After rollback: client count unchanged", 4, repo.GetAllClients().GetCount());
            Check("A31", r, "After rollback: temp ID absent", true, repo.GetClientById(newId) == null);
        }

        // ---------------- Phase B: VendorRepository ----------------
        private static void PhaseB()
        {
            string r = "Vendor";
            VendorRepository repo = new VendorRepository();

            HashTable<int, VendorModel> all = repo.GetAllVendors();
            Check("B01", r, "GetAllVendors returns all rows in hash table", 4, all.GetCount());

            VendorModel saveurs = repo.GetVendorById(1);
            Check("B02", r, "GetVendorById(1) returns existing vendor", "Saveurs Catering", saveurs.GetCompanyName());
            Check("B03", r, "NULL ServiceDescription maps to null (non-Other)", null, saveurs.GetServiceDescription());

            VendorModel bloom = repo.GetVendorById(3);
            Check("B04", r, "NULL ContactName maps to null", null, bloom.GetContactName());
            Check("B05", r, "NULL Email maps to null", null, bloom.GetEmail());

            VendorModel fireworks = repo.GetVendorById(4);
            Check("B06", r, "Other vendor maps ServiceDescription", "Fireworks displays", fireworks.GetServiceDescription());
            Check("B07", r, "IsActive mapped", true, fireworks.GetIsActive());

            Check("B08", r, "GetVendorById(nonexistent) returns null", true, repo.GetVendorById(999999) == null);
            CheckArg<ArgumentOutOfRangeException>("B09", r, "GetVendorById(0) rejected", delegate { repo.GetVendorById(0); }, "vendorId");
            CheckArg<ArgumentNullException>("B10", r, "InsertVendor(null) rejected", delegate { repo.InsertVendor(null); }, "vendor");
            CheckArg<ArgumentException>("B11", r, "InsertVendor(persisted) rejected", delegate { repo.InsertVendor(saveurs); }, "vendor");
            CheckArg<ArgumentNullException>("B12", r, "UpdateVendor(null) rejected", delegate { repo.UpdateVendor(null); }, "vendor");
            CheckArg<ArgumentException>("B13", r, "UpdateVendor(unsaved) rejected",
                delegate { repo.UpdateVendor(new VendorModel("X", "Music", null, null, null, null)); }, "vendor");

            int newId = 0;
            using (TransactionScope scope = NewScope())
            {
                VendorModel inserted = repo.InsertVendor(new VendorModel(
                    "V04 Test Vendor", "Other", "Test balloon service", null, null, null));
                newId = inserted.GetVendorId();
                Check("B14", r, "InsertVendor (Other + description) returns generated ID", true, newId > 0);

                VendorModel fetched = repo.GetVendorById(newId);
                Check("B15", r, "Inserted Other vendor description stored", "Test balloon service", fetched.GetServiceDescription());
                Check("B16", r, "Inserted vendor null Phone stored as NULL", null, fetched.GetPhone());
                Check("B17", r, "Inserted vendor defaults to active", true, fetched.GetIsActive());

                // Second vendor with NULL email: multiple NULL emails are allowed
                VendorModel second = repo.InsertVendor(new VendorModel(
                    "V04 Test Vendor 2", "Music", null, "Test Contact", "000", null));
                Check("B18", r, "Second vendor with NULL email inserted (multiple NULLs allowed)", true, second.GetVendorId() > 0);

                fetched.SetServiceType("Catering");
                fetched.SetServiceDescription(null);
                fetched.SetEmail("v04.vendor@example.invalid");
                fetched.SetIsActive(false);
                Check("B19", r, "UpdateVendor (deactivate, change type) returns true", true, repo.UpdateVendor(fetched));

                VendorModel updated = repo.GetVendorById(newId);
                Check("B20", r, "Updated ServiceType persisted", "Catering", updated.GetServiceType());
                Check("B21", r, "Updated ServiceDescription cleared to NULL", null, updated.GetServiceDescription());
                Check("B22", r, "Updated Email persisted", "v04.vendor@example.invalid", updated.GetEmail());
                Check("B23", r, "Inactive vendor retrievable by ID", false, updated.GetIsActive());

                HashTable<int, VendorModel> withInactive = repo.GetAllVendors();
                VendorModel inactive;
                bool found = withInactive.TryGetValue(newId, out inactive);
                Check("B24", r, "GetAllVendors includes inactive vendor", true, found && !inactive.GetIsActive());

                VendorModel ghost = new VendorModel(999999, "Ghost", "Music", null, null, null, null, true);
                Check("B25", r, "UpdateVendor(nonexistent) returns false", false, repo.UpdateVendor(ghost));
                Check("B26", r, "All operations used one local transaction", true, IsLocalTransaction());
            }

            CheckSql("B27", r, "Other without description rejected by CK_Vendors_ServiceDescription",
                delegate { repo.InsertVendor(new VendorModel("V04 Bad", "Other", null, null, null, null)); }, 547, "CK_Vendors_ServiceDescription");
            CheckSql("B28", r, "Description on non-Other rejected by CK_Vendors_ServiceDescription",
                delegate { repo.InsertVendor(new VendorModel("V04 Bad", "Music", "desc", null, null, null)); }, 547, "CK_Vendors_ServiceDescription");
            CheckSql("B29", r, "Duplicate vendor email rejected by UX_Vendors_Email",
                delegate { repo.InsertVendor(new VendorModel("V04 Dup", "Music", null, null, null, "contact@saveurs.mu")); }, 2601, "UX_Vendors_Email");
            CheckSql("B30", r, "Invalid ServiceType rejected by CK_Vendors_ServiceType",
                delegate { repo.InsertVendor(new VendorModel("V04 Bad", "Plumbing", null, null, null, null)); }, 547, "CK_Vendors_ServiceType");

            Check("B31", r, "After rollback: vendor count unchanged", 4, repo.GetAllVendors().GetCount());
            Check("B32", r, "After rollback: temp vendor absent", true, repo.GetVendorById(newId) == null);
        }
        // ---------------- Phase C: StaffRepository ----------------
        // Password hashes are compared, never printed
        private static void PhaseC()
        {
            string r = "Staff";
            StaffRepository repo = new StaffRepository();
            const string FakeHash = "V04_SYNTHETIC_TEST_HASH_NOT_A_REAL_CREDENTIAL";

            HashTable<int, StaffModel> all = repo.GetAllStaff();
            Check("C01", r, "GetAllStaff returns all rows in hash table", 3, all.GetCount());

            StaffModel admin = repo.GetStaffById(1);
            Check("C02", r, "GetStaffById(1) username", "admin", admin.GetUsername());
            Check("C03", r, "PasswordHash mapped (non-empty, not shown)", true, !string.IsNullOrEmpty(admin.GetPasswordHash()));
            Check("C04", r, "NULL LockoutUntil maps to null", false, admin.GetLockoutUntil().HasValue);
            Check("C05", r, "FailedLoginAttempts mapped", 0, admin.GetFailedLoginAttempts());
            Check("C06", r, "MustChangePassword mapped", true, admin.GetMustChangePassword());
            Check("C07", r, "IsActive mapped", true, admin.GetIsActive());

            Check("C08", r, "GetStaffById(nonexistent) returns null", true, repo.GetStaffById(999999) == null);
            CheckArg<ArgumentOutOfRangeException>("C09", r, "GetStaffById(0) rejected", delegate { repo.GetStaffById(0); }, "staffId");
            CheckArg<ArgumentNullException>("C10", r, "InsertStaff(null) rejected", delegate { repo.InsertStaff(null); }, "staff");
            CheckArg<ArgumentException>("C11", r, "InsertStaff(persisted) rejected", delegate { repo.InsertStaff(admin); }, "staff");
            CheckArg<ArgumentNullException>("C12", r, "UpdateStaff(null) rejected", delegate { repo.UpdateStaff(null); }, "staff");
            CheckArg<ArgumentException>("C13", r, "UpdateStaff(unsaved) rejected",
                delegate { repo.UpdateStaff(new StaffModel("X", "Manager", "x@example.invalid", "xxx", FakeHash)); }, "staff");

            int newId = 0;
            DateTime lockout = new DateTime(2027, 1, 2, 3, 4, 5);
            using (TransactionScope scope = NewScope())
            {
                StaffModel inserted = repo.InsertStaff(new StaffModel(
                    "V04 Test Staff", "Coordinator", "v04.staff@example.invalid", "v04teststaff", FakeHash));
                newId = inserted.GetStaffId();
                Check("C14", r, "InsertStaff returns generated ID", true, newId > 0);

                StaffModel fetched = repo.GetStaffById(newId);
                Check("C15", r, "Inserted staff retrievable", "v04teststaff", fetched.GetUsername());
                Check("C16", r, "PasswordHash stored exactly (compared, not shown)", true, fetched.GetPasswordHash() == FakeHash);
                Check("C17", r, "New staff MustChangePassword = true", true, fetched.GetMustChangePassword());
                Check("C18", r, "New staff FailedLoginAttempts = 0", 0, fetched.GetFailedLoginAttempts());
                Check("C19", r, "New staff LockoutUntil = NULL", false, fetched.GetLockoutUntil().HasValue);

                fetched.SetRole("Manager");
                fetched.SetIsActive(false);
                fetched.SetFailedLoginAttempts(3);
                fetched.SetLockoutUntil(lockout);
                fetched.SetMustChangePassword(false);
                Check("C20", r, "UpdateStaff returns true", true, repo.UpdateStaff(fetched));

                StaffModel updated = repo.GetStaffById(newId);
                Check("C21", r, "Updated Role persisted", "Manager", updated.GetRole());
                Check("C22", r, "Deactivation persisted (IsActive=false)", false, updated.GetIsActive());
                Check("C23", r, "FailedLoginAttempts persisted", 3, updated.GetFailedLoginAttempts());
                Check("C24", r, "LockoutUntil DATETIME2 round-trip", (DateTime?)lockout, updated.GetLockoutUntil());
                Check("C25", r, "MustChangePassword persisted", false, updated.GetMustChangePassword());
                Check("C26", r, "PasswordHash preserved after update", true, updated.GetPasswordHash() == FakeHash);

                updated.SetLockoutUntil(null);
                repo.UpdateStaff(updated);
                Check("C27", r, "LockoutUntil cleared back to NULL", false, repo.GetStaffById(newId).GetLockoutUntil().HasValue);

                StaffModel ghost = new StaffModel(999999, "Ghost", "Manager", "g@example.invalid", "ghost", FakeHash, true, 0, null, true);
                Check("C28", r, "UpdateStaff(nonexistent) returns false", false, repo.UpdateStaff(ghost));
                Check("C29", r, "All operations used one local transaction", true, IsLocalTransaction());
            }

            CheckSql("C30", r, "Duplicate username rejected by UQ_Staff_Username",
                delegate { repo.InsertStaff(new StaffModel("V04 Dup", "Coordinator", "v04.dup@example.invalid", "admin", FakeHash)); }, 2627, "UQ_Staff_Username");
            string existingEmail = admin.GetEmail();
            CheckSql("C31", r, "Duplicate email rejected by UQ_Staff_Email",
                delegate { repo.InsertStaff(new StaffModel("V04 Dup", "Coordinator", existingEmail, "v04dupuser", FakeHash)); }, 2627, "UQ_Staff_Email");
            CheckSql("C32", r, "Invalid Role rejected by CK_Staff_Role",
                delegate { repo.InsertStaff(new StaffModel("V04 Bad", "Intern", "v04.bad@example.invalid", "v04baduser", FakeHash)); }, 547, "CK_Staff_Role");

            Check("C33", r, "After rollback: staff count unchanged", 3, repo.GetAllStaff().GetCount());
            Check("C34", r, "After rollback: temp staff absent", true, repo.GetStaffById(newId) == null);
        }
        // ---------------- Phase D: EventRepository ----------------
        private static EventModel NewEvent(int clientId, int venueId, string type, string other,
            DateTime date, int guests, string status)
        {
            EventModel e = new EventModel(clientId, 3, venueId, "V04 Test Event", type, other, null, date, guests);
            e.SetStatus(status);
            return e;
        }

        private static void PhaseD()
        {
            string r = "Event";
            EventRepository repo = new EventRepository();

            HashTable<int, EventModel> all = repo.GetAllEvents();
            Check("D01", r, "GetAllEvents returns all rows in hash table", 5, all.GetCount());

            EventModel wedding = repo.GetEventById(1);
            Check("D02", r, "GetEventById(1) returns existing event", "Doorgakant Wedding", wedding.GetEventName());
            Check("D03", r, "Foreign keys mapped (Client/Staff/Venue)", "1/3/1",
                wedding.GetClientId() + "/" + wedding.GetStaffId() + "/" + wedding.GetVenueId());
            Check("D04", r, "NULL OtherEventType maps to null", null, wedding.GetOtherEventType());
            Check("D05", r, "SQL DATE maps to DateTime (time 00:00)", new DateTime(2027, 2, 14), wedding.GetEventDate());
            Check("D06", r, "Non-cancelled event: cancellation fields null", true,
                wedding.GetCancellationReason() == null && !wedding.GetCancelledAt().HasValue && !wedding.GetCancelledByStaffId().HasValue);

            EventModel launch = repo.GetEventById(5);
            Check("D07", r, "Other event type maps OtherEventType", "Product launch", launch.GetOtherEventType());

            EventModel cancelled = repo.GetEventById(4);
            Check("D08", r, "Cancelled event status mapped", "Cancelled", cancelled.GetStatus());
            Check("D09", r, "Cancelled event: CancellationReason/CancelledAt(DATETIME2)/CancelledByStaffID mapped", true,
                cancelled.GetCancellationReason() != null && cancelled.GetCancelledAt().HasValue && cancelled.GetCancelledByStaffId().HasValue);
            Check("D10", r, "Cancelled event GuestCount 0 mapped", 0, cancelled.GetGuestCount());

            Check("D11", r, "GetEventById(nonexistent) returns null", true, repo.GetEventById(999999) == null);
            CheckArg<ArgumentOutOfRangeException>("D12", r, "GetEventById(0) rejected", delegate { repo.GetEventById(0); }, "eventId");
            CheckArg<ArgumentNullException>("D13", r, "InsertEvent(null) rejected", delegate { repo.InsertEvent(null); }, "eventRecord");
            CheckArg<ArgumentException>("D14", r, "InsertEvent(persisted) rejected", delegate { repo.InsertEvent(wedding); }, "eventRecord");
            CheckArg<ArgumentNullException>("D15", r, "UpdateEvent(null) rejected", delegate { repo.UpdateEvent(null); }, "eventRecord");
            CheckArg<ArgumentException>("D16", r, "UpdateEvent(unsaved) rejected",
                delegate { repo.UpdateEvent(NewEvent(3, 2, "Birthday", null, new DateTime(2027, 6, 1), 10, "Enquiry")); }, "eventRecord");

            int newId = 0;
            DateTime cancelTime = new DateTime(2026, 12, 16, 10, 30, 0);
            using (TransactionScope scope = NewScope())
            {
                // Time component should be dropped because EventDate is DATE
                EventModel inserted = repo.InsertEvent(
                    NewEvent(3, 2, "Birthday", null, new DateTime(2027, 6, 1, 15, 30, 0), 20, "Enquiry"));
                newId = inserted.GetEventId();
                Check("D17", r, "InsertEvent returns generated ID", true, newId > 0);

                EventModel fetched = repo.GetEventById(newId);
                Check("D18", r, "Inserted event retrievable with default status Enquiry", "Enquiry", fetched.GetStatus());
                Check("D19", r, "Inserted EventDate stored as DATE", new DateTime(2027, 6, 1), fetched.GetEventDate());
                Check("D20", r, "NULL EventDescription stored as NULL", null, fetched.GetEventDescription());

                fetched.SetStatus("Confirmed");
                fetched.SetGuestCount(55);
                fetched.SetEventDescription("V04 test description");
                Check("D21", r, "UpdateEvent Enquiry->Confirmed within capacity returns true", true, repo.UpdateEvent(fetched));

                EventModel confirmed = repo.GetEventById(newId);
                Check("D22", r, "Updated status/guests/description persisted", "Confirmed/55/V04 test description",
                    confirmed.GetStatus() + "/" + confirmed.GetGuestCount() + "/" + confirmed.GetEventDescription());

                confirmed.SetStatus("Cancelled");
                confirmed.SetCancellationReason("V04 test cancellation");
                confirmed.SetCancelledAt(cancelTime);
                confirmed.SetCancelledByStaffId(2);
                Check("D23", r, "UpdateEvent with full cancellation info returns true", true, repo.UpdateEvent(confirmed));

                EventModel afterCancel = repo.GetEventById(newId);
                Check("D24", r, "CancelledAt DATETIME2 round-trip", (DateTime?)cancelTime, afterCancel.GetCancelledAt());
                Check("D25", r, "CancelledByStaffID round-trip", (int?)2, afterCancel.GetCancelledByStaffId());

                // Enquiries do not reserve the venue: same venue/date as Confirmed event 1
                EventModel enquiry = repo.InsertEvent(NewEvent(3, 1, "Birthday", null, new DateTime(2027, 2, 14), 10, "Enquiry"));
                Check("D26", r, "Enquiry allowed on venue/date already Confirmed", true, enquiry.GetEventId() > 0);

                EventModel ghost = new EventModel(999999, 1, 1, 1, "Ghost", "Birthday", null, null,
                    new DateTime(2027, 1, 1), 1, "Enquiry", null, null, null);
                Check("D27", r, "UpdateEvent(nonexistent) returns false", false, repo.UpdateEvent(ghost));
                Check("D28", r, "All operations used one local transaction", true, IsLocalTransaction());
            }

            CheckSql("D29", r, "Guests over venue capacity rejected by TR_Events_ValidateVenueCapacity",
                delegate { repo.InsertEvent(NewEvent(3, 1, "Birthday", null, new DateTime(2027, 7, 1), 250, "Confirmed")); }, 50001, "venue capacity");
            CheckSql("D30", r, "Second Confirmed booking for venue/date rejected by UX_Events_VenueDate_Booked",
                delegate { repo.InsertEvent(NewEvent(3, 1, "Birthday", null, new DateTime(2027, 2, 14), 10, "Confirmed")); }, 2601, "UX_Events_VenueDate_Booked");
            CheckSql("D31", r, "Invalid ClientID rejected by FK_Events_Clients",
                delegate { repo.InsertEvent(NewEvent(999999, 1, "Birthday", null, new DateTime(2027, 7, 2), 10, "Enquiry")); }, 547, "FK_Events_Clients");
            CheckSql("D32", r, "Invalid VenueID rejected by FK_Events_Venues",
                delegate { repo.InsertEvent(NewEvent(3, 999999, "Birthday", null, new DateTime(2027, 7, 2), 10, "Enquiry")); }, 547, "FK_Events_Venues");
            CheckSql("D33", r, "Cancelled without reason rejected by CK_Events_Cancellation",
                delegate { repo.InsertEvent(NewEvent(3, 2, "Birthday", null, new DateTime(2027, 7, 3), 10, "Cancelled")); }, 547, "CK_Events_Cancellation");
            CheckSql("D34", r, "Other without OtherEventType rejected by CK_Events_OtherEventType",
                delegate { repo.InsertEvent(NewEvent(3, 2, "Other", null, new DateTime(2027, 7, 4), 10, "Enquiry")); }, 547, "CK_Events_OtherEventType");
            CheckSql("D35", r, "Confirmed with 0 guests rejected by CK_Events_GuestCount",
                delegate { repo.InsertEvent(NewEvent(3, 2, "Birthday", null, new DateTime(2027, 7, 5), 0, "Confirmed")); }, 547, "CK_Events_GuestCount");
            CheckSql("D36", r, "Invalid Status rejected by CK_Events_Status",
                delegate { repo.InsertEvent(NewEvent(3, 2, "Birthday", null, new DateTime(2027, 7, 6), 10, "Pending")); }, 547, "CK_Events_Status");

            Check("D37", r, "After rollback: event count unchanged", 5, repo.GetAllEvents().GetCount());
            Check("D38", r, "After rollback: temp event absent", true, repo.GetEventById(newId) == null);
            Check("D39", r, "Historical Completed event 3 unchanged", "Completed/2026-11-15",
                repo.GetEventById(3).GetStatus() + "/" + repo.GetEventById(3).GetEventDate().ToString("yyyy-MM-dd"));
        }
        // ---------------- Phase E: EventVendorRepository ----------------
        private static void PhaseE()
        {
            string r = "EventVendor";
            EventVendorRepository repo = new EventVendorRepository();

            Check("E01", r, "GetAllEventVendors returns all associations", 6, CountLinkedList(repo.GetAllEventVendors()));
            Check("E02", r, "Event 1 has multiple vendors (4)", 4, CountLinkedList(repo.GetEventVendorsByEventId(1)));
            Check("E03", r, "Vendor 1 linked to multiple events (2)", 2, CountLinkedList(repo.GetEventVendorsByVendorId(1)));
            Check("E04", r, "Event with no vendors returns empty list", 0, CountLinkedList(repo.GetEventVendorsByEventId(999999)));
            Check("E05", r, "EventVendorExists(1,1) true", true, repo.EventVendorExists(1, 1));
            Check("E06", r, "EventVendorExists(2,1) false", false, repo.EventVendorExists(2, 1));

            CheckArg<ArgumentOutOfRangeException>("E07", r, "GetEventVendorsByEventId(0) rejected", delegate { repo.GetEventVendorsByEventId(0); }, "eventId");
            CheckArg<ArgumentOutOfRangeException>("E08", r, "GetEventVendorsByVendorId(0) rejected", delegate { repo.GetEventVendorsByVendorId(0); }, "vendorId");
            CheckArg<ArgumentOutOfRangeException>("E09", r, "EventVendorExists(0,1) rejected", delegate { repo.EventVendorExists(0, 1); }, "eventId");
            CheckArg<ArgumentOutOfRangeException>("E10", r, "EventVendorExists(1,0) rejected", delegate { repo.EventVendorExists(1, 0); }, "vendorId");
            CheckArg<ArgumentNullException>("E11", r, "InsertEventVendor(null) rejected", delegate { repo.InsertEventVendor(null); }, "eventVendor");
            CheckArg<ArgumentOutOfRangeException>("E12", r, "DeleteEventVendor(-1,1) rejected", delegate { repo.DeleteEventVendor(-1, 1); }, "eventId");
            CheckArg<ArgumentOutOfRangeException>("E13", r, "DeleteEventVendor(1,0) rejected", delegate { repo.DeleteEventVendor(1, 0); }, "vendorId");

            using (TransactionScope scope = NewScope())
            {
                Check("E14", r, "Duplicate association (1,1) not inserted, returns false", false, repo.InsertEventVendor(new EventVendorModel(1, 1)));
                Check("E15", r, "Insert eligible association (2,1) returns true", true, repo.InsertEventVendor(new EventVendorModel(2, 1)));
                Check("E16", r, "Inserted association exists", true, repo.EventVendorExists(2, 1));
                Check("E17", r, "Event 2 now has 2 vendors", 2, CountLinkedList(repo.GetEventVendorsByEventId(2)));
                Check("E18", r, "Remove temporary association (2,1) returns true", true, repo.DeleteEventVendor(2, 1));
                Check("E19", r, "Removed association no longer exists", false, repo.EventVendorExists(2, 1));
                Check("E20", r, "Completed event 3 association kept (delete returns false)", false, repo.DeleteEventVendor(3, 1));
                Check("E21", r, "Historical association (3,1) still exists", true, repo.EventVendorExists(3, 1));
                Check("E22", r, "Delete nonexistent association returns false", false, repo.DeleteEventVendor(5, 1));
                Check("E23", r, "All operations used one local transaction", true, IsLocalTransaction());
            }

            CheckSql("E24", r, "Invalid VendorID rejected by FK_EventVendors_Vendors",
                delegate { repo.InsertEventVendor(new EventVendorModel(1, 999999)); }, 547, "FK_EventVendors_Vendors");
            CheckSql("E25", r, "Invalid EventID rejected by FK_EventVendors_Events",
                delegate { repo.InsertEventVendor(new EventVendorModel(999999, 1)); }, 547, "FK_EventVendors_Events");

            Check("E26", r, "After rollback: association count unchanged", 6, CountLinkedList(repo.GetAllEventVendors()));
            Check("E27", r, "After rollback: (2,1) absent", false, repo.EventVendorExists(2, 1));

            // Added in run 2: vendor assignment restrictions in InsertEventVendor
            VendorRepository vendors = new VendorRepository();

            // Inactive vendors cannot be newly assigned (vendor 2 deactivated inside the transaction)
            using (TransactionScope scope = NewScope())
            {
                VendorModel lens = vendors.GetVendorById(2);
                lens.SetIsActive(false);
                Check("E28", r, "Setup: deactivate vendor 2 (rolled back)", true, vendors.UpdateVendor(lens));
                Check("E29", r, "Inactive vendor 2 not assigned to Enquiry event 2, returns false", false, repo.InsertEventVendor(new EventVendorModel(2, 2)));
                Check("E30", r, "Rejected inactive-vendor association (2,2) does not exist", false, repo.EventVendorExists(2, 2));
                Check("E31", r, "Existing association (1,2) kept after vendor deactivation", true, repo.EventVendorExists(1, 2));
                Check("E32", r, "All operations used one local transaction", true, IsLocalTransaction());
            }

            // Vendors cannot be added to Completed or Cancelled events (vendor 2 active)
            using (TransactionScope scope = NewScope())
            {
                Check("E33", r, "Active vendor 2 not added to Completed event 3, returns false", false, repo.InsertEventVendor(new EventVendorModel(3, 2)));
                Check("E34", r, "Active vendor 2 not added to Cancelled event 4, returns false", false, repo.InsertEventVendor(new EventVendorModel(4, 2)));
                Check("E35", r, "Completed event 3 associations unchanged (1 vendor)", 1, CountLinkedList(repo.GetEventVendorsByEventId(3)));
                Check("E36", r, "Cancelled event 4 associations unchanged (0 vendors)", 0, CountLinkedList(repo.GetEventVendorsByEventId(4)));

                VendorModel temp = vendors.InsertVendor(new VendorModel("V04 Test Vendor", "Music", null, null, null, null));
                Check("E37", r, "New active vendor added to Confirmed event 1, returns true", true, repo.InsertEventVendor(new EventVendorModel(1, temp.GetVendorId())));
                Check("E38", r, "All operations used one local transaction", true, IsLocalTransaction());
            }

            Check("E39", r, "After rollback: vendor 2 active again", true, vendors.GetVendorById(2).GetIsActive());
            Check("E40", r, "After rollback: association count still 6", 6, CountLinkedList(repo.GetAllEventVendors()));
        }

        // ---------------- Phase F: combined verification + Venue regression ----------------
        private static void PhaseF()
        {
            string r = "Combined";
            Check("F01", r, "Staff retrievable", 3, new StaffRepository().GetAllStaff().GetCount());
            Check("F02", r, "Clients retrievable", 4, new ClientRepository().GetAllClients().GetCount());
            Check("F03", r, "Venues retrievable", 3, new VenueRepository().GetAllVenues().GetCount());
            Check("F04", r, "Vendors retrievable", 4, new VendorRepository().GetAllVendors().GetCount());
            Check("F05", r, "Events retrievable", 5, new EventRepository().GetAllEvents().GetCount());
            Check("F06", r, "EventVendors retrievable", 6, CountLinkedList(new EventVendorRepository().GetAllEventVendors()));

            r = "Venue";
            VenueRepository venues = new VenueRepository();
            Check("F07", r, "Regression: GetVenueById(1)", "Lagoon Pavilion", venues.GetVenueById(1).GetName());
            Check("F08", r, "Regression: GetVenueById(nonexistent) null", true, venues.GetVenueById(999999) == null);
            Check("F09", r, "Regression: DeleteVenue(1) blocked (has events)", false, venues.DeleteVenue(1));
            int newId = 0;
            using (TransactionScope scope = NewScope())
            {
                VenueModel v = venues.InsertVenue(new VenueModel("V04 Test Venue", "Test Location", 50));
                newId = v.GetVenueId();
                Check("F10", r, "Regression: InsertVenue generated ID", true, newId > 0);
                v.SetCapacity(75);
                Check("F11", r, "Regression: UpdateVenue", true, venues.UpdateVenue(v));
                Check("F12", r, "Regression: DeleteVenue(temp)", true, venues.DeleteVenue(newId));
                Check("F13", r, "Regression: local transaction", true, IsLocalTransaction());
            }
            CheckSql("F14", r, "Capacity below Confirmed guests rejected by TR_Venues_PreventInvalidCapacityReduction",
                delegate { venues.UpdateVenue(new VenueModel(1, "Lagoon Pavilion", "Grand Baie", 100, true)); }, 50002, "reduce venue capacity");
            Check("F15", r, "After rollback: venue count unchanged", 3, venues.GetAllVenues().GetCount());
            Check("F16", r, "Venue 1 capacity unchanged", 200, venues.GetVenueById(1).GetCapacity());
        }
    }
}
