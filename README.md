# Event Management System (EMS)

CST2550 group coursework, Middlesex University. A desktop Event Management System for an events company in Mauritius, written in C# with Windows Forms and SQL Server.

Staff sign in with role-based access to manage **clients, venues, vendors, staff and events**. Each event moves through a fixed lifecycle (Enquiry → Confirmed → Completed, or Cancelled). The system prevents double-booking a venue on the same date and refuses to confirm more guests than a venue holds. Version 0.8 added intelligent staff allocation, venue recommendation and an AI assistant.

All data is held and searched in the team's own data structures, a **generic hash table** with separate chaining and dynamic resizing, and a **generic singly linked list**. No built-in collection classes or third-party libraries are used for storing the data.

---

## Contents
1. [Features](#features)
2. [Technology](#technology)
3. [Prerequisites](#prerequisites)
4. [Solution structure](#solution-structure)
5. [Setting up the database](#setting-up-the-database)
6. [Connection string](#connection-string)
7. [Setting up the first Administrator](#setting-up-the-first-administrator-run-once)
8. [Running the application](#running-the-application)
9. [Using the application](#using-the-application)
10. [AI features (optional)](#ai-features-optional)
11. [Data structures](#data-structures)
12. [Running the tests](#running-the-tests)
13. [Version history](#version-history)
14. [Troubleshooting](#troubleshooting)
15. [Team](#team)

---

## Features

- **Secure sign-in:** passwords hashed with PBKDF2-SHA256 (600,000 rounds, random salt). Accounts lock for 15 minutes after 3 wrong passwords, and sessions end after 30 minutes without activity. A new or reset account must change its password at first sign-in.
- **Roles:**
  | Role | Events, clients, venues, vendors | View staff | Manage staff (create, edit, deactivate, unlock, reset password) |
  |---|---|---|---|
  | Administrator | ✔ | ✔ | ✔ |
  | Manager | ✔ | ✔ | – |
  | Coordinator | ✔ | ✔ | – |
- **Events:** create enquiries, confirm, complete or cancel (a reason is required), assign vendors, and reschedule. The rules block past dates, double bookings and over-capacity confirmations.
- **Calendar, board and list views** of events, with venue availability colours: reserved, enquiry, too small, available.
- **Booking documents:** a proposal (for an enquiry) or a booking confirmation (for a confirmed event), opened in the browser with the company branding.
- **Quick Search (Ctrl + K)** across events, clients, venues and vendors.
- **Booking Studio (v0.8):** recommends the least busy staff member and the smallest free venue that fits the guests, with a manual override.
- **AI Venue Advisor and AI Assistant (v0.8):** the AI ranks suitable venues with reasons, and answers questions about events, venues and staff. The assistant can *prepare* an enquiry, but nothing is saved until the user presses **Confirm**.
- **Settings:** dark mode per user, and company name, colour and contact line (Administrator only).

## Technology

| Item | Used |
|---|---|
| Language | C# 7.3 |
| Framework | .NET Framework 4.7.2 |
| User interface | Windows Forms |
| Database | SQL Server 2022 Express (Windows Authentication), ADO.NET with async calls |
| Data structures | Custom `HashTable<TKey,TValue>` and `LinkedList<T>` |
| Tests | MSTest 2.2.10 |
| AI (optional) | Anthropic Claude Messages API over HTTPS |

## Prerequisites

- Windows 10 or 11 with .NET Framework 4.7.2 or later
- Visual Studio 2022 with the **.NET desktop development** workload
- SQL Server 2022 Express (or any SQL Server edition), with an instance such as `EMS2022`
- SQL Server Management Studio (SSMS)
- *Optional:* an Anthropic API key for the AI features

## Solution structure

Open **`Event Management System.slnx`** in Visual Studio.

| Project | Purpose |
|---|---|
| `Event Management System` | Backend: data structures, models, repositories (sync and async), business rules, services, security, recommendation service and AI agent |
| `Winform CST2550` | The Windows Forms application (startup project) |
| `EventManagementSystem.AdminSetup` | One-off console tool that sets the first Administrator's password |
| `EventManagementSystem.Tests` | MSTest test project (on the testing branch): unit, integration, database, concurrency, security, AI and performance tests |

```
DATABASE/
  schema.sql            creates the database, tables, constraints and triggers
  seed_data.sql         sample staff, clients, venues, vendors and events
  database_tests.sql    checks of the database rules
Event Management System/
  DataStructures/       HashTable, HashEntry, LinkedList, Node
  Models/               Client, Venue, Event, EventVendor, Staff, Vendor
  Repositories/         SQL access (one per table)
  AsyncRepositories/    async SQL access and booking transactions
  Rules/                validation and business rules
  Security/             password hashing, sessions, permissions
  Services/             application services and RecommendationService
  Agent/                AI client, Venue Advisor, AI Assistant and its tools
Winform CST2550/        screens, forms and the booking document builder
EventManagementSystem.AdminSetup/
EventManagementSystem.Tests/   (testing branch only)
```

Backend classes are `internal`. `Properties/AssemblyInfo.cs` in the backend grants access to the WinForms app, the AdminSetup tool and the test project only.

## Setting up the database

1. Open **SSMS** and connect to your instance with **Windows Authentication** (default `(local)\EMS2022`). Tick **Trust server certificate** if asked.
2. **File → Open → File…** → `DATABASE/schema.sql` → **Execute (F5)**.
3. Open `DATABASE/seed_data.sql` → **Execute (F5)**. The messages should end with *"EMS seed data inserted successfully."*

> ⚠️ `schema.sql` deletes and recreates every table. Run it only on a new database, or when you want to reset all data. Always run `schema.sql` **before** `seed_data.sql`. Running the seed twice fails with a duplicate key error.

The seed data includes 3 staff accounts (`admin`, `priyar`, `kevinl`), 4 clients, 3 venues, 4 vendors and 5 events.

## Connection string

Each program reads the connection string named **`EMSConnection`** from its own `App.config`. Nothing is hard-coded:

```
Data Source=(local)\EMS2022;Initial Catalog=EventManagementSystemDB;Integrated Security=True;
```

If your SQL Server instance has a different name, change only `Data Source=` in all of these:
- `Winform CST2550/App.config`
- `EventManagementSystem.AdminSetup/App.config`
- `EventManagementSystem.Tests/App.config`

Never put a SQL user name or password in these files. Windows Authentication is used.

## Setting up the first Administrator (run once)

The seed accounts store the placeholder `REPLACE_WITH_PBKDF2_HASH`, so **nobody can sign in until an Administrator is set up**. The database lives on each person's own PC, so everyone (including markers) runs this once on their own machine.

1. In Visual Studio, right-click **EventManagementSystem.AdminSetup → Debug → Start New Instance**.
2. Check the server and database shown, then enter the username **`admin`**.
3. Type **`PROVISION`** to confirm.
4. Enter a temporary password twice. It needs 8–128 characters, with an uppercase letter, a lowercase letter, a digit and a special character, e.g. `Temp#Pass1`.

The tool only changes an active Administrator whose password is still the placeholder. Running it again is refused, and it never overwrites a real password. For later password problems, sign in as an Administrator and use **Staff → Reset password**.

> If you also want to run the tests, run them **before** this step (see [Running the tests](#running-the-tests)).

## Running the application

1. Right-click **Winform CST2550 → Set as Startup Project**.
2. Press **F5**.
3. Sign in as `admin` with the temporary password. You'll be asked to choose a new password before the dashboard opens.

## Using the application

| Page | What you can do |
|---|---|
| **Dashboard** | Today's figures, events that need attention (bell icon), upcoming events |
| **Events** | Calendar, board and list views. Create an event (always starts as an Enquiry), then edit, assign vendors, confirm, complete, cancel (with a reason) or reschedule. Open the booking document or a full-screen presentation view |
| **Booking Studio** | Pick a date and guest count to see the recommended staff member and suitable venues, smallest first. Optionally ask the AI Venue Advisor to rank them |
| **AI Assistant** | Ask questions such as *"Which venues are free on 20 June for 120 guests?"*. If you ask it to book something, review the prepared enquiry and press **Confirm and create** or **Discard** |
| **Clients / Venues / Vendors** | Add, edit, search; deactivate instead of deleting records that are in use |
| **Staff** | Administrators create accounts (a temporary password is shown once), edit, deactivate, unlock and reset passwords. Other roles can only view |
| **Settings** | Change your password, switch dark mode, and (Administrator) set the company name, colour and contact line used on documents |

- **Quick Search:** press **Ctrl + K** anywhere, or click the search bar, to find events, clients, venues and vendors.
- **Calendar colours:** red = venue reserved (Confirmed or Completed event), orange = enquiry only, grey = venue too small, green = available.
- **Event rules:** new and rescheduled events can't be in the past. A venue holds one Confirmed event per day. Confirmed events need at least 1 guest and no more than the venue's capacity. An event can only be completed on or after its date. Completed and Cancelled events are final.

## AI features (optional)

The app works fully without AI. The AI pages show *"not configured"* until a key is set.

1. Get an API key from the Anthropic Console.
2. Set it as a Windows user environment variable, then **restart Visual Studio**:
   ```
   setx ANTHROPIC_API_KEY "your-key-here"
   ```
3. *(Optional)* choose a model: `setx EMS_AI_MODEL "model-name"`. The default is `claude-sonnet-5-5`.

Safety measures:
- The AI only sees what its tools return. Staff data sent to it contains no emails, usernames or password details.
- It can't change or delete records. It can only prepare an enquiry, which the user must confirm.
- Venue suggestions are checked against the real list, so a venue the AI invents is ignored.
- If the AI refuses, gives an unreadable reply, or the internet is down, a clear message is shown and the normal (non-AI) lists still work.

## Data structures

| Structure | Used for | Key operations | Time complexity |
|---|---|---|---|
| `HashTable<TKey,TValue>`: separate chaining with linked-list buckets; doubles in size when the load factor passes 0.75 | Storing and searching clients, venues, vendors, staff and events by ID | Insert, Search, TryGetValue, Update, Delete | O(1) average, O(n) worst case |
| | | Resize | O(n), amortised O(1) per insert |
| | | ForEach, GetAllValues | O(n) |
| `LinkedList<T>`: singly linked | Hash table buckets; lists of events and vendor links returned by queries | Insert (at end) | O(n) |
| | | Search, Delete, TryFind | O(n) |
| | | ForEach, Clear | O(n), O(1) |

Measured performance on the team's test machine:
- **Hash table:** 1,000 searches took about **0.1 ms** whether it held 1,000 or 100,000 items.
- **Linked list:** searching for the last item took about 10× longer for every 10× more items.
- **At 30,000 items**, the same 1,000 searches took 0.16 ms in the hash table and 135 ms in the linked list.

## Running the tests

The test project `EventManagementSystem.Tests` contains **425 automated tests**. They're on the **testing** branch, with a tag for each tested version (`test-v0.2` … `test-v0.9`). To run them, check out the testing branch first.

1. **Reset the database:** in SSMS, run `schema.sql`, then `seed_data.sql`. The database tests expect the seed data exactly as the script leaves it.
2. **Run the tests before AdminSetup.** Test LG06 checks that the seed admin account still has its placeholder password.
3. In Visual Studio: **Build → Rebuild Solution**, then **Test → Test Explorer → Run All Tests** (the double green arrow).
4. All tests should pass, with 0 failed and 0 not run.

Notes:
- No internet or AI key is needed. The AI tests use a fake AI client with fixed replies.
- Database tests add their own records with random names. Reset the database before each full run.
- **Performance tests** (category `Performance`, P01–P10) only record timings. Run them one at a time on a **Release** build and read the times under *Open additional output*. Reset the database afterwards, because P09 adds 1,000 events.
- After testing, run the AdminSetup tool to use the app.

| Test type | Examples |
|---|---|
| Unit | Hash table, linked list, models, business rules, password hashing, screen form rules |
| Integration (database) | Repositories and services against SQL Server |
| Concurrency | Many async database calls at once |
| Security | Lockout, session timeout, permissions, HTML escaping, AI data limits |
| AI (fake client) | Venue Advisor and AI Assistant: invented venues, refusals, timeouts, the Confirm step |
| Regression | The whole suite is rerun on every version |
| Performance | Hash table vs linked list timings at 1,000 / 10,000 / 100,000 items |

## Version history

| Version | Content |
|---|---|
| v0.1 | Initial custom hash table and linked list |
| v0.2 | Hash table with dynamic resizing, count, ForEach and GetAllValues |
| v0.3 / v0.3.1 | Domain models (client, venue, event, event–vendor link, staff, vendor) matching the database |
| v0.4 | SQL Server database integration (repositories) |
| v0.5 | Asynchronous database repositories |
| v0.6 | Business rules, services, authentication, authorisation and password security |
| v0.7 | WinForms application, booking documents and secure Administrator setup tool |
| v0.8 | Intelligent staff allocation, venue recommendation, AI Venue Advisor and AI Assistant |
| v0.9 | Formal system testing and performance evaluation |
| v1.0 | Final application verification and release |

## Troubleshooting

| Problem | Fix |
|---|---|
| *"The database could not be reached"* | Start the **SQL Server (EMS2022)** service (Windows Services), and check `Data Source` in `App.config` |
| Can't sign in as `admin` | Run the AdminSetup tool (see above). It's needed once on every PC |
| *"Violation of UNIQUE KEY constraint … admin@ems.mu"* when seeding | Run `schema.sql` first, then `seed_data.sql` |
| Account locked | Wait 15 minutes, or ask an Administrator to unlock it on the Staff page |
| AI pages say *"not configured"* | Set `ANTHROPIC_API_KEY` and restart Visual Studio |
| Solution Explorer is empty or shows `Name cannot begin with '<'` | The `.slnx` file has a Git merge conflict. Restore it from the last commit |
| Tests show "Not run" | Use **Run All Tests** (double arrow), not "Repeat Last Run". If they still don't run, check **Build → Rebuild** shows 0 errors |
| Database tests fail | Reset the database (`schema.sql`, then `seed_data.sql`) and run the tests before AdminSetup |

## Team

| Role | Name |
|---|---|
| Scrum Master | Brian Kamuchisa |
| Secretary | Tawonga T Kagura |
| Developer | Bhavish Seesurn |
| Developer | Gajnavi Luchmun |
| Tester | Yukta Bocho Naiko |

Meeting minutes are on the `minutes-of-meeting` branch.
