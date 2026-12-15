# EMS v0.4 – Preliminary Integration Test Evidence

Preliminary developer testing of the v0.4 SQL Server repositories.
This does not replace the formal unit, integration and regression testing
carried out by the team tester.

The test harness was AI-assisted (Claude Code); acknowledge this as required
by the university's AI-use policy.

## Contents

| File | Purpose |
|---|---|
| `test_results_v0.4.txt` | Run 1 (original): build result plus all 179 test rows (`ID \| Repository \| Test \| Expected \| Actual \| Status`). Kept unchanged. |
| `integrity_before.txt` | Database snapshot taken before any testing (row counts, max IDs, per-table checksums, trigger/constraint/index status, identity values) |
| `integrity_after.txt` | Same snapshot after run 1 |
| `test_results_v0.4_run2.txt` | Run 2: full suite after the `InsertEventVendor` correction, 192 test rows |
| `integrity_before_run2.txt`, `integrity_after_run2.txt` | Snapshots taken immediately before and after run 2 |
| `harness/TestHarness.cs` | Test harness source (separate from the production application) |
| `harness/run-tests.ps1` | Builds the solution and compiles/runs the harness |
| `harness/integrity_check.sql` | Read-only query used for the before/after snapshots |

## Results summary – run 1 (original)

| Area | Executed | Passed | Failed | Blocked | Not executed |
|---|---:|---:|---:|---:|---:|
| A – ClientRepository | 31 | 31 | 0 | 0 | 0 |
| B – VendorRepository | 32 | 32 | 0 | 0 | 0 |
| C – StaffRepository | 34 | 34 | 0 | 0 | 0 |
| D – EventRepository | 39 | 39 | 0 | 0 | 0 |
| E – EventVendorRepository | 27 | 27 | 0 | 0 | 0 |
| F – Combined six-table retrieval (6) + VenueRepository regression (10) | 16 | 16 | 0 | 0 | 0 |
| **Total** | **179** | **179** | **0** | **0** | **0** |

Build: succeeded, 0 errors, 0 warnings (MSBuild, Debug, .NET Framework 4.7.2).

Database (EventManagementSystemDB) before and after: Staff 3, Clients 4,
Venues 3, Vendors 4, Events 5, EventVendors 6 (total 25). Row counts, max IDs
and per-table `CHECKSUM_AGG(BINARY_CHECKSUM(*))` values were identical before
and after; all 5 triggers, 20 check constraints, 6 foreign keys and 16 indexes
remained enabled. Rolled-back inserts still consume identity values, so
`IDENT_CURRENT` advances (gaps in future IDs); no stored data changes.

## Run 2 – InsertEventVendor correction

After review, `EventVendorRepository.InsertEventVendor` was corrected so that
it returns `false` (no row inserted) when:

- the vendor is inactive (`Vendors.IsActive = 0`), or
- the event is `Completed` or `Cancelled` (historical associations are not changed).

Both checks use `NOT EXISTS`, so a nonexistent EventID or VendorID still passes
them and is rejected by the foreign keys as before (tests E24/E25). Existing
associations of a vendor that is later deactivated are not removed.

Run 2 repeated the complete suite and added 13 tests (E28–E40):

| Area | Run 1 | Run 2 | Passed | Failed | Blocked | Not executed |
|---|---:|---:|---:|---:|---:|---:|
| A – Client | 31 | 31 | 31 | 0 | 0 | 0 |
| B – Vendor | 32 | 32 | 32 | 0 | 0 | 0 |
| C – Staff | 34 | 34 | 34 | 0 | 0 | 0 |
| D – Event | 39 | 39 | 39 | 0 | 0 | 0 |
| E – EventVendor | 27 | 40 | 40 | 0 | 0 | 0 |
| F – Combined + Venue regression | 16 | 16 | 16 | 0 | 0 | 0 |
| **Total** | **179** | **192** | **192** | **0** | **0** | **0** |

Build: succeeded, 0 errors, 0 warnings. Database counts, max IDs and checksums
were identical before and after run 2.

## Known limitations (for a later business service layer)

These were found during review and deliberately left unchanged, because the
existing models are completed team work and must not be modified:

- `StaffModel.SetUsername()` accepts 1–50 characters, but the database
  constraint `CK_Staff_Username` allows 3–30. Invalid lengths are rejected by
  SQL Server (SqlException 547) rather than by the model.
- `VendorModel` does not check that `ServiceDescription` is required for
  `ServiceType = 'Other'` (and empty otherwise); `EventModel` does not check
  the same rule for `OtherEventType`. Both rules are enforced by the database
  (`CK_Vendors_ServiceDescription`, `CK_Events_OtherEventType`).
- Not enforced by the repositories (application-level rules for a later
  version): event status lifecycle and editing of Completed/Cancelled events,
  booking inactive venues or assigning inactive staff, who may cancel an event,
  and the vendor deactivation/reassignment workflow.

Additional validation for these can be added in a later business service layer
without modifying the existing models.

## How the tests stay safe

- The harness is compiled from the project's source files into a separate
  executable. Nothing is added to `Program.cs` or the `.csproj`.
- Every write test runs inside a `System.Transactions.TransactionScope` that is
  never completed, so SQL Server rolls it back. Each scope also asserts that the
  transaction stayed local (not escalated to a distributed transaction), which
  shows all repository connections shared the same transaction.
- After each phase the harness re-reads the tables on a fresh connection to
  confirm the temporary records are gone.
- Negative tests pass only for the exact expected exception type and parameter
  name, or the exact SQL error number and constraint/trigger name.
- Only synthetic values are used (e.g. `*.example.invalid` emails and a fake
  password hash). Password hashes are compared, never printed.

## Reproducing the tests

Requirements: Windows, Visual Studio with MSBuild (2022 or later, for `.slnx`),
SQL Server instance and database as configured in the project's `App.config`,
and a Windows account with read/write access to that database.

1. Close any running `EventManagementSystem.exe`.
2. Optional: run `harness/integrity_check.sql` in SSMS and keep the output.
3. From PowerShell:

   ```powershell
   cd "<repo>\Docs\v0.4-preliminary-testing\harness"
   powershell -ExecutionPolicy Bypass -File .\run-tests.ps1          # all phases
   powershell -ExecutionPolicy Bypass -File .\run-tests.ps1 -Phases C # one phase
   ```

4. Optional: run `integrity_check.sql` again and compare. Counts, MaxID and CS
   should match; only `IdentCurrent` should have increased.

The tests assume the original 25-record sample data (they check specific IDs
and counts). On a database with different data some expected values will
differ. The script writes the compiled harness to `harness/bin/`, which is
ignored by Git; delete it afterwards if wanted.
