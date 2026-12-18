# Event-Management-System
CST2550 group coursework – Event Management System in C#

## Project overview
A desktop Event Management System for an events company. Staff sign in with role-based access (Administrator, Manager, Coordinator) to manage clients, venues, vendors, staff and events. Events follow the lifecycle Enquiry → Confirmed → Completed, or → Cancelled, and the system prevents double-booking a venue on the same date and confirming more guests than a venue holds.

Built with C# 7.3, .NET Framework 4.7.2, Windows Forms, SQL Server and ADO.NET with asynchronous database operations and custom generic data structures (hash table and linked list).

### Version history
| Version | Content |
|---|---|
| v0.1 | Initial custom hash table |
| v0.2 | Hash table with dynamic resizing |
| v0.3 / v0.3.1 | Domain models and application structure |
| v0.4 | SQL Server database integration |
| v0.5 | Asynchronous database repositories |
| v0.6 | Business services, rules, authentication, authorisation and security |
| v0.7 | WinForms integration and secure administrator provisioning |
| v0.8 | Recommendation algorithms and AI agent (planned) |
| v0.9 | Final integration and formal testing (planned) |
| v1.0 | Final release (planned) |

## Prerequisites
- Windows with .NET Framework 4.7.2
- Visual Studio (C# 7.3)
- SQL Server with Windows authentication

## Solution
`Event Management System.slnx` contains three projects:

| Project | Purpose |
|---|---|
| Event Management System | v0.6 backend: models, data structures, repositories, rules, services, security |
| Winform CST2550 | WinForms application (normal startup project) |
| EventManagementSystem.AdminSetup | One-off console tool that sets the first Administrator password |

Both front-end projects reference the backend with a relative project reference. Backend classes stay `internal`; `Properties/AssemblyInfo.cs` in the backend grants access to `Winform CST2550` and `EventManagementSystem.AdminSetup` only.

## Database setup
1. Open SQL Server Management Studio and connect to the instance with Windows Authentication (default: `(local)\EMS2022`).
2. Check that `EventManagementSystemDB` exists.
   - If it exists, **do not run `schema.sql`** — it drops every table.
   - Only on a new, empty server: run `DATABASE/schema.sql`, then `DATABASE/seed_data.sql`.

## Connection string
Each executable reads its own `App.config`. The connection string name must stay `EMSConnection`:

```
Data Source=(local)\EMS2022;Initial Catalog=EventManagementSystemDB;Integrated Security=True;
```

If your instance has a different name, change only `Data Source=` in **both**:
- `Winform CST2550/App.config`
- `EventManagementSystem.AdminSetup/App.config`

Never put a SQL user name or password in these files.

## Administrator provisioning (run once)
The seed accounts store the placeholder `REPLACE_WITH_PBKDF2_HASH`, so nobody can sign in until an Administrator is set up.

1. In Visual Studio, right-click **EventManagementSystem.AdminSetup** → **Debug** → **Start New Instance**.
2. Check the server and database shown, then enter the Administrator username (seed: `admin`).
3. Type `PROVISION` to confirm.
4. Enter a temporary password twice (8–128 characters, with an uppercase letter, a lowercase letter, a digit and a special character).

The tool only changes an active Administrator whose hash is still the placeholder. It never overwrites a real password. For any later password problem, use **Reset password** on the Staff page while signed in as another Administrator.

## Launching the application
1. Right-click **Winform CST2550** → **Set as Startup Project** (this setting is per machine and is not committed).
2. Press **F5** and sign in with the temporary password. The application asks for a new password before opening the dashboard.

## v0.8 integration points
Calendar venue availability and staff workload use interim calculations from real records, marked `TODO: v0.8` in `Winform CST2550/appdata.cs`:
- `GetVenueAvailability` → `RecommendationService` venue availability
- `GetStaffWorkloads` → `RecommendationService` staff workload and recommendation

The v0.8 recommendation service and AI assistant are not part of v0.7.
