# Event-Management-System

CST2550 Group Coursework – Event Management System in C#

## Project Overview

A desktop Event Management System (EMS) designed for an events company. Staff sign in with role-based access (Administrator, Manager, Coordinator) to manage clients, venues, vendors, staff and events.

Events follow the lifecycle Enquiry → Confirmed → Completed, or → Cancelled. The system prevents double-booking a venue on the same date and confirming events where the guest count exceeds the venue capacity.

The system is built with C# 7.3, .NET Framework 4.7.2, Windows Forms, SQL Server and ADO.NET, with asynchronous database operations and custom generic data structures, including a hash table and linked list.

The system also incorporates an Intelligent Booking Studio, venue recommendation algorithms, staff workload analysis and an AI Assistant powered by the Anthropic Claude API. These functionalities support event planning, venue selection, staff allocation and AI-assisted event enquiry preparation.

## Version History

| Version | Content |
|---|---|
| v0.1 | Initial custom hash table |
| v0.2 | Hash table with dynamic resizing |
| v0.3 / v0.3.1 | Domain models and application structure |
| v0.4 | SQL Server database integration |
| v0.5 | Asynchronous database repositories |
| v0.6 | Business services, rules, authentication, authorisation and security |
| v0.7 | WinForms integration, secure administrator provisioning and application refinements |
| v0.8 | Recommendation algorithms, Intelligent Booking Studio and AI integration |
| v0.9 | Final integration and formal testing (planned) |
| v1.0 | Final release (planned) |

## Prerequisites

- Windows operating system
- .NET Framework 4.7.2
- Visual Studio with C# 7.3 support
- SQL Server with Windows Authentication
- SQL Server Management Studio (SSMS)

### Optional Requirements for AI Features

- Valid Anthropic API key
- Active internet connection
- Sufficient Anthropic API credits

An Anthropic API key is not required to operate the core Event Management System.

## Solution Structure

`Event Management System.slnx` contains three projects:

| Project | Purpose |
|---|---|
| Event Management System | Backend containing models, custom data structures, repositories, business rules, services and security |
| Winform CST2550 | Windows Forms application and normal startup project |
| EventManagementSystem.AdminSetup | One-off console tool for initial Administrator password provisioning |

Both front-end projects reference the backend through relative project references.

Backend classes remain `internal`. The backend's `Properties/AssemblyInfo.cs` grants access to `Winform CST2550` and `EventManagementSystem.AdminSetup` only.

## Database Setup

Open SQL Server Management Studio (SSMS) and connect to the SQL Server instance using Windows Authentication.

The default development instance is:

```text
(local)\EMS2022
```

Two database installation methods are available.

### Option A – Restore the Demonstration Database (Recommended)

The demonstration database backup, `EventManagementSystemDB.bak`, contains populated records for demonstration and assessment purposes.

This option is recommended for assessors and users who wish to explore the application with existing demonstration data.

#### Restoration Instructions

1. Open SQL Server Management Studio (SSMS).
2. Connect to your SQL Server instance using Windows Authentication.
3. In Object Explorer, right-click **Databases**.
4. Select **Restore Database**.
5. Under Source, select **Device**.
6. Click the browse button (`...`).
7. Click **Add**.
8. Locate and select `EventManagementSystemDB.bak`.
9. Click **OK**.
10. Select the latest full backup set.
11. Ensure the destination database is named `EventManagementSystemDB`.
12. Click **OK** to restore the database.
13. Refresh the Databases folder in Object Explorer.

If the original database file paths are unavailable on your computer, use the **Files** tab in the Restore Database window to relocate the database files to valid SQL Server directories.

The SQL Server service must have permission to access the backup file.

#### Restoring Over an Existing Database

If `EventManagementSystemDB` already exists:

1. Back up the existing database before proceeding.
2. Open the Restore Database window.
3. Navigate to the **Options** tab.
4. Select **Overwrite the existing database (WITH REPLACE)**.
5. Select **Close existing connections to destination database**.
6. Complete the restoration.

WARNING: Restoring over an existing database replaces its records, including existing staff accounts and password hashes.

#### Demonstration Database Contents

| Entity | Number of Records |
|---|---:|
| Clients | 20 |
| Venues | 10 |
| Vendors | 12 |
| Staff | 3 |
| Events | 30 |
| Event-vendor relationships | 40 |

The demonstration events include:

| Event Status | Number of Events |
|---|---:|
| Enquiry | 9 |
| Confirmed | 10 |
| Completed | 7 |
| Cancelled | 4 |
| Total | 30 |

The populated database allows users and assessors to explore the dashboard, calendar, event management, venue availability, staff workload and recommendation functionalities.

Do not execute `schema.sql` after restoring the demonstration database, as this will drop the existing tables and remove the restored records.

### Option B – Fresh Database Installation

This option is intended for users who wish to initialise a new database instead of restoring the demonstration backup.

1. Open SQL Server Management Studio.
2. Connect to the SQL Server instance using Windows Authentication.
3. Check whether `EventManagementSystemDB` already exists.
4. On a new installation, execute `DATABASE/schema.sql`.
5. Execute `DATABASE/seed_data.sql`.
6. Complete the Administrator provisioning process described below.

WARNING: `schema.sql` drops existing tables. Do not execute it against an existing database containing records that must be preserved.

## Connection String Configuration

Each executable reads its own `App.config` file.

The connection string name must remain:

```text
EMSConnection
```

The default connection string is:

```text
Data Source=(local)\EMS2022;Initial Catalog=EventManagementSystemDB;Integrated Security=True;
```

If your SQL Server instance has a different name, change the `Data Source` value in both configuration files:

- `Winform CST2550/App.config`
- `EventManagementSystem.AdminSetup/App.config`

Ensure that the database name matches the restored or newly created database.

The application uses Windows Authentication to establish the database connection.

SQL Server usernames and passwords must not be hardcoded into the application or committed to the repository.

## Administrator Provisioning

### Option A – Restored Demonstration Database

If the supplied demonstration database backup has been restored, Administrator provisioning is not required because the staff accounts have already been configured.

Use the authorised demonstration login credentials provided separately to the assessor.

Existing credentials from a previous local database may no longer work after restoration because the backup contains its own staff accounts and password hashes.

### Option B – Fresh Database Installation

Administrator provisioning is required only when using a newly seeded database containing the password placeholder:

```text
REPLACE_WITH_PBKDF2_HASH
```

The placeholder prevents users from signing in until an Administrator account has been securely provisioned.

#### Provisioning Instructions

1. Open the solution in Visual Studio.
2. Right-click **EventManagementSystem.AdminSetup**.
3. Select **Debug** → **Start New Instance**.
4. Verify the SQL Server instance and database displayed.
5. Enter the Administrator username. The default seeded username is `admin`.
6. Type `PROVISION` to confirm.
7. Enter a temporary password.
8. Re-enter the temporary password for confirmation.

The temporary password must contain:

- Between 8 and 128 characters
- At least one uppercase letter
- At least one lowercase letter
- At least one digit
- At least one special character

The provisioning tool only modifies an active Administrator account whose password hash is still the placeholder.

It does not overwrite an existing valid password hash.

For subsequent password problems, use the **Reset Password** functionality on the Staff page while signed in as another authorised Administrator.

## Launching the Application

### Launching Through Visual Studio

1. Open `Event Management System.slnx` in Visual Studio.
2. Right-click **Winform CST2550**.
3. Select **Set as Startup Project**.
4. Build the solution.
5. Press **F5** to launch the application.
6. Sign in using valid staff credentials.

The startup project setting is machine-specific and is not committed to the repository.

For newly provisioned Administrator accounts, the application requires the temporary password to be changed before accessing the dashboard.

### Launching the Compiled Application

1. Build the solution in Visual Studio.
2. Locate the compiled WinForms executable in the corresponding build output directory.
3. Ensure that the executable and its required dependencies remain together.
4. Ensure that the executable configuration file contains the correct database connection string.
5. Launch the executable.
6. Sign in using valid staff credentials.

To enable external AI-powered features, follow the Anthropic API configuration instructions before launching the executable.

## Core System Functionalities

The Event Management System provides the following functionalities:

- Secure staff authentication
- Role-based access control
- Dashboard and event statistics
- Client management
- Venue management
- Vendor management
- Staff management
- Event creation and modification
- Event confirmation, completion and cancellation
- Venue availability checking
- Venue capacity validation
- Prevention of conflicting venue bookings
- Calendar and event scheduling
- Staff allocation
- Vendor allocation
- Staff workload analysis
- Intelligent venue and staff recommendations
- AI-assisted event planning

## Intelligent Booking and AI Integration

The Event Management System includes intelligent recommendation and AI-powered functionalities to support event planning and decision-making.

### Intelligent Booking Studio

The Intelligent Booking Studio assists users with:

- Venue availability checking
- Venue capacity evaluation
- Venue recommendations
- Staff workload analysis
- Staff recommendations

Local recommendation functionalities operate independently of the external Anthropic API.

### AI Assistant and AI Advisor

The application integrates the Anthropic Claude API to support:

- Natural-language assistance
- AI-assisted event enquiry preparation
- AI-powered venue advice
- Event planning assistance

AI-assisted operations remain subject to applicable business rules, validation and user authorisation.

AI-generated recommendations are intended to assist users in making decisions and do not replace the application's business rules or validation mechanisms.

## Anthropic API Configuration

A valid Anthropic API key is required to enable external AI-powered functionalities.

Users and assessors may configure their own authorised Anthropic API key.

API keys can be obtained from the Anthropic Console:

https://console.anthropic.com/

An active internet connection and sufficient API credits are required.

### Step 1 – Open Command Prompt

Press `Windows + R`, enter `cmd`, and press Enter.

### Step 2 – Configure the API Key

Run the following command:

```cmd
set "ANTHROPIC_API_KEY=YOUR_ACTUAL_API_KEY"
```

Replace `YOUR_ACTUAL_API_KEY` with a valid Anthropic API key.

No confirmation message is displayed after executing this command. This is normal.

### Step 3 – Verify the Configuration

Run the following command:

```cmd
if defined ANTHROPIC_API_KEY echo CONFIGURED
```

Expected output:

```text
CONFIGURED
```

This confirms that the environment variable has been set without displaying the API key.

It does not independently verify whether the API key is valid or whether sufficient API credits are available.

### Step 4 – Launch the Application

1. Locate the compiled WinForms executable in File Explorer.
2. Right-click the executable.
3. Select **Copy as path**.
4. Return to the same Command Prompt window.
5. Paste the executable path.
6. Press Enter to launch the application.
7. Sign in using valid staff credentials.

The application must be launched from the same Command Prompt session in which the API key was configured.

This allows the application to inherit the configured environment variable.

### Step 5 – Access the AI Features

Navigate to the AI Assistant or Intelligent Booking Studio and select the relevant AI-powered functionality.

### Configuration Persistence

The `set` command configures the API key temporarily for the current Command Prompt session.

Repeat the configuration when launching the application from a new Command Prompt session.

Administrator privileges are not required for this configuration method.

## Security and Credential Management

The application incorporates security measures for staff authentication, database access and external API integration.

### Application Security

- Password hashing using PBKDF2
- Role-based access control
- Password validation
- Secure Administrator provisioning
- Mandatory password change for temporary passwords
- Account lockout mechanisms
- Business rule validation
- Windows Authentication for SQL Server connectivity

### API Credential Security

- API keys are retrieved through environment variables.
- API keys must not be hardcoded into the application.
- API keys must not be stored in source code or configuration files.
- API keys must not be committed to GitHub or Azure DevOps.
- Personal API keys are not included in the coursework submission.
- Users and assessors may configure their own authorised API keys.
- API usage and associated costs depend on the configured Anthropic account.

Demonstration staff credentials, where required, should be provided separately through an authorised private channel.

## Operation Without an API Key

The core Event Management System remains operational without an Anthropic API key.

Available functionalities include:

- Authentication and role-based access control
- Dashboard
- Event management
- Client management
- Venue management
- Vendor management
- Staff management
- Calendar and event scheduling
- Venue availability checking
- Venue capacity validation
- Local venue recommendations
- Local staff recommendations
- Staff workload analysis
- SQL Server database operations

Only external AI-powered functionalities require access to the Anthropic API.

## Troubleshooting

### Database Connection Failure

If the application cannot connect to the database:

- Ensure that the SQL Server service is running.
- Verify the SQL Server instance name.
- Verify that `EventManagementSystemDB` exists.
- Confirm that the connection string contains the correct server name.
- Ensure that Windows Authentication is available.
- Confirm that the current Windows account has the required database permissions.
- Rebuild the application after modifying `App.config`.

### Database Backup Restoration Failure

If the demonstration database cannot be restored:

- Verify that the backup file is accessible to the SQL Server service.
- Ensure that the backup is compatible with the installed SQL Server version.
- Verify that sufficient disk space is available.
- Relocate the database files if the original file paths are unavailable.
- Close existing database connections when restoring over an existing database.
- Verify that the correct backup set has been selected.

### Unable to Sign In

If the application rejects the login credentials:

- Verify the username and password.
- Ensure that the application is connected to the intended database.
- Confirm that the staff account is active.
- Check whether the account is temporarily locked.
- For a fresh database installation, ensure Administrator provisioning has been completed.
- For a restored demonstration database, use the authorised demonstration credentials.

### AI Not Configured

If the application displays an "AI Not Configured" message:

- Verify that `ANTHROPIC_API_KEY` has been configured.
- Ensure that the application was launched from the same Command Prompt session.
- Confirm that the API key is valid.
- Check that sufficient API credits are available.
- Verify that an active internet connection is available.

### Demonstration Records Not Displayed

If the expected demonstration records are not displayed:

- Confirm that the demonstration database backup was successfully restored.
- Verify that the application is connected to the restored database.
- Check the SQL Server instance name in the connection string.
- Ensure that `schema.sql` was not executed after restoration.
- Restart the application.

Database records are stored locally within the configured SQL Server instance. Pulling or cloning the GitHub repository does not automatically synchronise database records between computers.

## Technologies Used

| Technology | Purpose |
|---|---|
| C# 7.3 | Application development |
| .NET Framework 4.7.2 | Application framework |
| Windows Forms | Desktop graphical user interface |
| HTML and CSS | User interface presentation |
| SQL Server | Relational database management |
| ADO.NET | Database connectivity and operations |
| Custom Generic Hash Table | Efficient data indexing and retrieval |
| Custom Linked List | Hash table collision handling |
| PBKDF2 | Password hashing |
| Anthropic Claude API | External AI-powered functionalities |
| GitHub | Source code version control |
| Azure DevOps | Project planning and work item management |

## Development Team

| Team Member | Responsibilities |
|---|---|
| Brian Kamuchisa | Team Leader, Scrum Master, project documentation and AI integration |
| Tawonga T. Kagura | Secretary, meeting documentation, database development and integration |
| Bhavish Seesurn | Custom data structures, algorithms and backend development |
| Gajnavi Luchmun | Windows Forms development, user interface design and application integration |
| Yukta Bocho Naiko | Software testing, quality assurance and application development support |

