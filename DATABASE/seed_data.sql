USE EventManagementSystemDB;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Demo staff accounts (replace placeholder hashes with app-generated PBKDF2 hashes)
    INSERT INTO dbo.Staff (StaffName, Role, Email, Username, PasswordHash, MustChangePassword)
    VALUES
     (N'System Administrator', N'Administrator', N'admin@ems.mu',   N'admin',  N'REPLACE_WITH_PBKDF2_HASH', 1),
     (N'Priya Ramdin',         N'Manager',       N'priya.r@ems.mu', N'priyar', N'REPLACE_WITH_PBKDF2_HASH', 1),
     (N'Kevin Li Wan Po',      N'Coordinator',   N'kevin.l@ems.mu', N'kevinl', N'REPLACE_WITH_PBKDF2_HASH', 1);

    -- Demo clients
    INSERT INTO dbo.Clients (FullName, Phone, Email, Address, ClientType)
    VALUES
     (N'Anjali Doorgakant',    N'+230 5712 3456', N'anjali.d@mail.mu',   N'Royal Road, Curepipe',   N'Individual'),
     (N'Island Tech Ltd',      N'+230 212 4000',  N'events@islandtech.mu',N'Ebene Cybercity, Ebene', N'Corporate'),
     (N'Marc Dupont',          N'+33 6 12 34 56 78', NULL,               NULL,                      N'Individual'),
     (N'Ocean Bank Mauritius', N'+230 208 9000',  N'hr@oceanbank.mu',    N'Port Louis',             N'Corporate');

    -- Demo venues
    INSERT INTO dbo.Venues (Name, Location, Capacity)
    VALUES
     (N'Lagoon Pavilion',     N'Grand Baie', 200),
     (N'Garden Hall',         N'Moka',        60),
     (N'Conference Centre A', N'Ebene',      120);

    -- Demo vendors
    INSERT INTO dbo.Vendors (CompanyName, ServiceType, ContactName, Phone, Email, ServiceDescription)
    VALUES
     (N'Saveurs Catering',      N'Catering',    N'Ravi Bholah', N'+230 5800 1111', N'contact@saveurs.mu', NULL),
     (N'Lens & Light Studio',   N'Photography', N'Sarah Ng',    N'+230 5800 2222', N'hello@lenslight.mu', NULL),
     (N'Bloom Decor',           N'Decoration',  NULL,           N'+230 5800 3333', NULL,                  NULL),
     (N'Fireworks Ile Maurice', N'Other',       N'Jean Pierre', N'+230 5800 4444', NULL,                  N'Fireworks displays');

    -- Demo events covering Confirmed, Enquiry, Completed, and Cancelled states
    INSERT INTO dbo.Events
     (ClientID, StaffID, VenueID, EventName, EventType, EventDescription, EventDate, GuestCount, Status,
      OtherEventType, CancellationReason, CancelledAt, CancelledByStaffID)
    VALUES
     (1, 3, 1, N'Doorgakant Wedding',        N'Wedding',         N'Beach ceremony and dinner', '2027-02-14', 150, N'Confirmed', NULL, NULL, NULL, NULL),
     (3, 3, 2, N'Marc 40th Birthday',        N'Birthday',        NULL,                         '2027-01-20',  40, N'Enquiry',   NULL, NULL, NULL, NULL),
     (2, 2, 3, N'Island Tech Annual Meet',   N'Corporate Event', N'Yearly staff meeting',      '2026-11-15',  80, N'Completed', NULL, NULL, NULL, NULL),
     (4, 2, 1, N'Ocean Bank Conference',     N'Conference',      NULL,                         '2027-03-10',   0, N'Cancelled', NULL, N'Client postponed to next year', '2026-12-01T08:30:00', 2),
     (2, 3, 2, N'Island Tech Product Launch',N'Other',           NULL,                         '2027-01-20',  50, N'Enquiry',   N'Product launch', NULL, NULL, NULL);

    -- Assign vendors to events
    INSERT INTO dbo.EventVendors (EventID, VendorID)
    VALUES
     (1, 1), (1, 2), (1, 3), (1, 4),
     (3, 1),
     (2, 3);

    COMMIT TRANSACTION;
    PRINT 'EMS seed data inserted successfully.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    PRINT 'Error inserting seed data: ' + ERROR_MESSAGE();
    THROW;
END CATCH;