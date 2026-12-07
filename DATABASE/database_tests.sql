USE EventManagementSystemDB;
GO
SET NOCOUNT ON;
GO

-- Negative tests: each block rolls back so seed data stays unchanged

-- T1: Duplicate username (case-insensitive)
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Staff (StaffName, Role, Email, Username, PasswordHash)
    VALUES (N'Copy', N'Coordinator', N'copy@ems.mu', N'ADMIN', N'x');
    ROLLBACK; PRINT 'T1  FAIL  duplicate username was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T1  PASS  duplicate username rejected'; END CATCH;

-- T2: Invalid staff role
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Staff (StaffName, Role, Email, Username, PasswordHash)
    VALUES (N'Bad Role', N'Boss', N'boss@ems.mu', N'boss', N'x');
    ROLLBACK; PRINT 'T2  FAIL  invalid role was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T2  PASS  invalid role rejected'; END CATCH;

-- T3: Duplicate venue name and location
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Venues (Name, Location, Capacity) VALUES (N'lagoon pavilion', N'GRAND BAIE', 50);
    ROLLBACK; PRINT 'T3  FAIL  duplicate venue was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T3  PASS  duplicate venue rejected'; END CATCH;

-- T4: Zero venue capacity
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Venues (Name, Location, Capacity) VALUES (N'Tiny Room', N'Moka', 0);
    ROLLBACK; PRINT 'T4  FAIL  zero capacity was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T4  PASS  zero capacity rejected'; END CATCH;

-- T5: Duplicate non-NULL vendor email
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Vendors (CompanyName, ServiceType, Email) VALUES (N'Copy Catering', N'Catering', N'contact@saveurs.mu');
    ROLLBACK; PRINT 'T5  FAIL  duplicate vendor email was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T5  PASS  duplicate vendor email rejected'; END CATCH;

-- T6: Vendor type Other missing ServiceDescription
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Vendors (CompanyName, ServiceType) VALUES (N'Mystery Co', N'Other');
    ROLLBACK; PRINT 'T6  FAIL  Other vendor without description was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T6  PASS  Other vendor without description rejected'; END CATCH;

-- T7: Double booking same venue and date
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Events (ClientID, StaffID, VenueID, EventName, EventType, EventDate, GuestCount, Status)
    VALUES (2, 3, 1, N'Clash', N'Seminar', '2027-02-14', 20, N'Confirmed');
    ROLLBACK; PRINT 'T7  FAIL  double booking was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T7  PASS  double booking rejected'; END CATCH;

-- T8: Confirmed event with 0 guests
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Events (ClientID, StaffID, VenueID, EventName, EventType, EventDate, GuestCount, Status)
    VALUES (1, 3, 3, N'Empty', N'Seminar', '2027-04-01', 0, N'Confirmed');
    ROLLBACK; PRINT 'T8  FAIL  confirmed event with 0 guests was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T8  PASS  confirmed event with 0 guests rejected'; END CATCH;

-- T9: Cancelled status without cancellation metadata
BEGIN TRY
    BEGIN TRAN;
    UPDATE dbo.Events SET Status = N'Cancelled' WHERE EventID = 2;
    ROLLBACK; PRINT 'T9  FAIL  cancellation without details was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T9  PASS  cancellation without details rejected'; END CATCH;

-- T10: Event type Other missing OtherEventType
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Events (ClientID, StaffID, VenueID, EventName, EventType, EventDate, GuestCount)
    VALUES (1, 3, 3, N'Unknown', N'Other', '2027-05-01', 10);
    ROLLBACK; PRINT 'T10 FAIL  Other event without type was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T10 PASS  Other event without type rejected'; END CATCH;

-- T11: Non-existent ClientID foreign key
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Events (ClientID, StaffID, VenueID, EventName, EventType, EventDate, GuestCount)
    VALUES (999, 3, 3, N'Ghost', N'Seminar', '2027-05-01', 10);
    ROLLBACK; PRINT 'T11 FAIL  invalid client ID was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T11 PASS  invalid client ID rejected'; END CATCH;

-- T12: Duplicate EventID-VendorID pair
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.EventVendors (EventID, VendorID) VALUES (1, 1);
    ROLLBACK; PRINT 'T12 FAIL  duplicate event-vendor pair was accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T12 PASS  duplicate event-vendor pair rejected'; END CATCH;

-- T13: Deleting a client referenced by existing events
BEGIN TRY
    BEGIN TRAN;
    DELETE FROM dbo.Clients WHERE ClientID = 1;
    ROLLBACK; PRINT 'T13 FAIL  client with events was deleted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T13 PASS  client with events cannot be deleted'; END CATCH;

-- Positive tests

-- T14: Multiple vendors allowed with NULL email
BEGIN TRY
    BEGIN TRAN;
    INSERT INTO dbo.Vendors (CompanyName, ServiceType) VALUES (N'No Email A', N'Music');
    INSERT INTO dbo.Vendors (CompanyName, ServiceType) VALUES (N'No Email B', N'Music');
    ROLLBACK; PRINT 'T14 PASS  multiple NULL vendor emails accepted';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T14 FAIL  multiple NULL vendor emails rejected'; END CATCH;

-- T15: Cancelling releases venue/date for a new booking
BEGIN TRY
    BEGIN TRAN;
    UPDATE dbo.Events
       SET Status = N'Cancelled', CancellationReason = N'Test', CancelledAt = SYSUTCDATETIME(), CancelledByStaffID = 2
     WHERE EventID = 1;
    INSERT INTO dbo.Events (ClientID, StaffID, VenueID, EventName, EventType, EventDate, GuestCount, Status)
    VALUES (2, 3, 1, N'Rebook', N'Seminar', '2027-02-14', 20, N'Confirmed');
    ROLLBACK; PRINT 'T15 PASS  cancellation releases venue date';
END TRY
BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; PRINT 'T15 FAIL  ' + ERROR_MESSAGE(); END CATCH;

-- T16: Verify multiple vendors linked to Event 1
DECLARE @n INT = (SELECT COUNT(*) FROM dbo.EventVendors WHERE EventID = 1);
IF @n = 4 PRINT 'T16 PASS  event 1 has 4 vendors'
ELSE PRINT 'T16 FAIL  event 1 has ' + CAST(@n AS VARCHAR(10)) + ' vendors';
GO

-- Summary join output
SELECT e.EventID, e.EventName, e.Status, v.CompanyName AS Vendor, v.ServiceType
FROM dbo.Events e
LEFT JOIN dbo.EventVendors ev ON ev.EventID = e.EventID
LEFT JOIN dbo.Vendors v       ON v.VendorID = ev.VendorID
ORDER BY e.EventID, v.CompanyName;
GO