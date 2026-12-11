/* ============================================================================
   WARNING: DESTRUCTIVE SCRIPT
   Running this script will DROP all existing tables (EventVendors, Events,
   Vendors, Venues, Clients, Staff) and permanently DELETE all stored data
   before recreating the schema from scratch.
   ============================================================================ */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

IF DB_ID('EventManagementSystemDB') IS NULL
    CREATE DATABASE EventManagementSystemDB COLLATE SQL_Latin1_General_CP1_CI_AS;

USE EventManagementSystemDB;

-- Drop tables in reverse dependency order for clean rebuilds
IF OBJECT_ID('dbo.EventVendors', 'U') IS NOT NULL DROP TABLE dbo.EventVendors;
IF OBJECT_ID('dbo.Events',       'U') IS NOT NULL DROP TABLE dbo.Events;
IF OBJECT_ID('dbo.Vendors',      'U') IS NOT NULL DROP TABLE dbo.Vendors;
IF OBJECT_ID('dbo.Venues',       'U') IS NOT NULL DROP TABLE dbo.Venues;
IF OBJECT_ID('dbo.Clients',      'U') IS NOT NULL DROP TABLE dbo.Clients;
IF OBJECT_ID('dbo.Staff',        'U') IS NOT NULL DROP TABLE dbo.Staff;

-- Staff accounts and login lockout tracking
CREATE TABLE dbo.Staff (
    StaffID             INT IDENTITY(1,1) NOT NULL,
    StaffName           NVARCHAR(100)     NOT NULL,
    Role                NVARCHAR(20)      NOT NULL,
    Email               NVARCHAR(100)     NOT NULL,
    Username            NVARCHAR(50)      NOT NULL,
    PasswordHash        NVARCHAR(256)     NOT NULL,
    IsActive            BIT               NOT NULL CONSTRAINT DF_Staff_IsActive            DEFAULT (1),
    FailedLoginAttempts INT               NOT NULL CONSTRAINT DF_Staff_FailedLoginAttempts DEFAULT (0),
    LockoutUntil        DATETIME2         NULL,
    MustChangePassword  BIT               NOT NULL CONSTRAINT DF_Staff_MustChangePassword  DEFAULT (1),

    CONSTRAINT PK_Staff PRIMARY KEY (StaffID),
    CONSTRAINT UQ_Staff_Username UNIQUE (Username),
    CONSTRAINT UQ_Staff_Email    UNIQUE (Email),
    CONSTRAINT CK_Staff_StaffName   CHECK (LEN(LTRIM(RTRIM(StaffName))) > 0),
    CONSTRAINT CK_Staff_Role        CHECK (Role IN ('Administrator', 'Manager', 'Coordinator')),
    CONSTRAINT CK_Staff_Email       CHECK (LEN(LTRIM(RTRIM(Email))) > 0),
    CONSTRAINT CK_Staff_Username    CHECK (LEN(Username) BETWEEN 3 AND 30),
    CONSTRAINT CK_Staff_FailedLogin CHECK (FailedLoginAttempts >= 0)
);

-- Individual and corporate clients
CREATE TABLE dbo.Clients (
    ClientID   INT IDENTITY(1,1) NOT NULL,
    FullName   NVARCHAR(100)     NOT NULL,
    Phone      NVARCHAR(20)      NOT NULL,
    Email      NVARCHAR(100)     NULL,
    Address    NVARCHAR(200)     NULL,
    ClientType NVARCHAR(20)      NOT NULL,

    CONSTRAINT PK_Clients PRIMARY KEY (ClientID),
    CONSTRAINT CK_Clients_FullName   CHECK (LEN(LTRIM(RTRIM(FullName))) > 0),
    CONSTRAINT CK_Clients_Phone      CHECK (LEN(LTRIM(RTRIM(Phone))) > 0),
    CONSTRAINT CK_Clients_ClientType CHECK (ClientType IN ('Individual', 'Corporate'))
);

-- Event locations and max guest capacities
CREATE TABLE dbo.Venues (
    VenueID  INT IDENTITY(1,1) NOT NULL,
    Name     NVARCHAR(100)     NOT NULL,
    Location NVARCHAR(100)     NOT NULL,
    Capacity INT               NOT NULL,
    IsActive BIT               NOT NULL CONSTRAINT DF_Venues_IsActive DEFAULT (1),

    CONSTRAINT PK_Venues PRIMARY KEY (VenueID),
    CONSTRAINT UQ_Venues_Name_Location UNIQUE (Name, Location),
    CONSTRAINT CK_Venues_Name     CHECK (LEN(LTRIM(RTRIM(Name))) > 0),
    CONSTRAINT CK_Venues_Location CHECK (LEN(LTRIM(RTRIM(Location))) > 0),
    CONSTRAINT CK_Venues_Capacity CHECK (Capacity > 0)
);

-- External service providers
CREATE TABLE dbo.Vendors (
    VendorID           INT IDENTITY(1,1) NOT NULL,
    CompanyName        NVARCHAR(100)     NOT NULL,
    ServiceType        NVARCHAR(30)      NOT NULL,
    ContactName        NVARCHAR(100)     NULL,
    Phone              NVARCHAR(20)      NULL,
    Email              NVARCHAR(100)     NULL,
    IsActive           BIT               NOT NULL CONSTRAINT DF_Vendors_IsActive DEFAULT (1),
    ServiceDescription NVARCHAR(100)     NULL,

    CONSTRAINT PK_Vendors PRIMARY KEY (VendorID),
    CONSTRAINT CK_Vendors_CompanyName CHECK (LEN(LTRIM(RTRIM(CompanyName))) > 0),
    CONSTRAINT CK_Vendors_ServiceType CHECK (ServiceType IN
        ('Organiser', 'Catering', 'Decoration', 'Photography', 'Music', 'Other')),
    -- Require ServiceDescription only when ServiceType is Other
    CONSTRAINT CK_Vendors_ServiceDescription CHECK (
        (ServiceType = 'Other'  AND ServiceDescription IS NOT NULL AND LEN(LTRIM(RTRIM(ServiceDescription))) > 0)
     OR (ServiceType <> 'Other' AND ServiceDescription IS NULL)
    )
);

-- Allow multiple NULL emails while keeping non-NULL emails unique
CREATE UNIQUE NONCLUSTERED INDEX UX_Vendors_Email
    ON dbo.Vendors (Email)
    WHERE Email IS NOT NULL;

-- Core event bookings and lifecycle status rules
CREATE TABLE dbo.Events (
    EventID            INT IDENTITY(1,1) NOT NULL,
    ClientID           INT               NOT NULL,
    StaffID            INT               NOT NULL,
    VenueID            INT               NOT NULL,
    EventName          NVARCHAR(100)     NOT NULL,
    EventType          NVARCHAR(30)      NOT NULL,
    EventDescription   NVARCHAR(500)     NULL,
    EventDate          DATE              NOT NULL,
    GuestCount         INT               NOT NULL,
    Status             NVARCHAR(20)      NOT NULL CONSTRAINT DF_Events_Status DEFAULT ('Enquiry'),
    OtherEventType     NVARCHAR(100)     NULL,
    CancellationReason NVARCHAR(500)     NULL,
    CancelledAt        DATETIME2         NULL,
    CancelledByStaffID INT               NULL,

    CONSTRAINT PK_Events PRIMARY KEY (EventID),
    CONSTRAINT FK_Events_Clients     FOREIGN KEY (ClientID)           REFERENCES dbo.Clients (ClientID),
    CONSTRAINT FK_Events_Staff       FOREIGN KEY (StaffID)            REFERENCES dbo.Staff (StaffID),
    CONSTRAINT FK_Events_Venues      FOREIGN KEY (VenueID)            REFERENCES dbo.Venues (VenueID),
    CONSTRAINT FK_Events_CancelledBy FOREIGN KEY (CancelledByStaffID) REFERENCES dbo.Staff (StaffID),

    CONSTRAINT CK_Events_EventName CHECK (LEN(LTRIM(RTRIM(EventName))) > 0),
    CONSTRAINT CK_Events_EventType CHECK (EventType IN
        ('Wedding', 'Birthday', 'Corporate Event', 'Conference', 'Seminar', 'Other')),
    CONSTRAINT CK_Events_Status CHECK (Status IN
        ('Enquiry', 'Confirmed', 'Completed', 'Cancelled')),
    -- Confirmed/Completed events need at least 1 guest; Enquiry/Cancelled allow 0
    CONSTRAINT CK_Events_GuestCount CHECK (
        (Status IN ('Enquiry', 'Cancelled')   AND GuestCount >= 0)
     OR (Status IN ('Confirmed', 'Completed') AND GuestCount > 0)
    ),
    -- Require OtherEventType only when EventType is Other
    CONSTRAINT CK_Events_OtherEventType CHECK (
        (EventType = 'Other'  AND OtherEventType IS NOT NULL AND LEN(LTRIM(RTRIM(OtherEventType))) > 0)
     OR (EventType <> 'Other' AND OtherEventType IS NULL)
    ),
    -- Cancellation metadata must be populated together when Status is Cancelled
    CONSTRAINT CK_Events_Cancellation CHECK (
        (Status = 'Cancelled'
            AND CancellationReason IS NOT NULL AND LEN(LTRIM(RTRIM(CancellationReason))) > 0
            AND CancelledAt IS NOT NULL
            AND CancelledByStaffID IS NOT NULL)
     OR (Status <> 'Cancelled'
            AND CancellationReason IS NULL
            AND CancelledAt IS NULL
            AND CancelledByStaffID IS NULL)
    )
);

-- Prevent double-booking a venue on the same date for active/completed events
CREATE UNIQUE NONCLUSTERED INDEX UX_Events_VenueDate_Booked
    ON dbo.Events (VenueID, EventDate)
    WHERE Status IN ('Confirmed', 'Completed');

-- Indexes for common search filters and foreign key joins
CREATE NONCLUSTERED INDEX IX_Events_EventDate ON dbo.Events (EventDate);
CREATE NONCLUSTERED INDEX IX_Events_Status    ON dbo.Events (Status);
CREATE NONCLUSTERED INDEX IX_Events_ClientID  ON dbo.Events (ClientID);
CREATE NONCLUSTERED INDEX IX_Events_StaffID   ON dbo.Events (StaffID);

-- Junction table linking events to multiple vendors
CREATE TABLE dbo.EventVendors (
    EventID  INT NOT NULL,
    VendorID INT NOT NULL,

    CONSTRAINT PK_EventVendors PRIMARY KEY (EventID, VendorID),
    CONSTRAINT FK_EventVendors_Events  FOREIGN KEY (EventID)  REFERENCES dbo.Events (EventID),
    CONSTRAINT FK_EventVendors_Vendors FOREIGN KEY (VendorID) REFERENCES dbo.Vendors (VendorID)
);
CREATE NONCLUSTERED INDEX IX_EventVendors_VendorID ON dbo.EventVendors (VendorID);

-- Validate venue capacity for Confirmed/Completed bookings
EXEC(N'
CREATE TRIGGER dbo.TR_Events_ValidateVenueCapacity
ON dbo.Events
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN dbo.Venues v ON v.VenueID = i.VenueID
        WHERE i.Status IN (''Confirmed'', ''Completed'')
          AND i.GuestCount > v.Capacity
    )
    BEGIN
        THROW 50001, ''GuestCount cannot exceed the assigned venue capacity for Confirmed or Completed events.'', 1;
    END
END;
');

-- Prevent venue capacity reductions below existing Confirmed/Completed bookings
EXEC(N'
CREATE TRIGGER dbo.TR_Venues_PreventInvalidCapacityReduction
ON dbo.Venues
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF UPDATE(Capacity)
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM inserted i
            INNER JOIN dbo.Events e ON e.VenueID = i.VenueID
            WHERE e.Status IN (''Confirmed'', ''Completed'')
              AND e.GuestCount > i.Capacity
        )
        BEGIN
            THROW 50002, ''Cannot reduce venue capacity below the guest count of existing Confirmed or Completed events.'', 1;
        END
    END
END;
');

-- Prevent permanent deletion of Events
EXEC(N'
CREATE TRIGGER dbo.TR_Events_PreventDelete
ON dbo.Events
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50003, ''Permanent deletion of Events is not allowed. Update Status to Cancelled instead.'', 1;
END;
');

-- Prevent permanent deletion of Staff
EXEC(N'
CREATE TRIGGER dbo.TR_Staff_PreventDelete
ON dbo.Staff
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50004, ''Permanent deletion of Staff is not allowed. Set IsActive = 0 instead.'', 1;
END;
');

-- Prevent permanent deletion of Vendors
EXEC(N'
CREATE TRIGGER dbo.TR_Vendors_PreventDelete
ON dbo.Vendors
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50005, ''Permanent deletion of Vendors is not allowed. Set IsActive = 0 instead.'', 1;
END;
');