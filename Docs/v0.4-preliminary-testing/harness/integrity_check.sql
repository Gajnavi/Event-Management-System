SELECT 'Staff' T, COUNT(*) N, MAX(StaffID) MaxID, CHECKSUM_AGG(BINARY_CHECKSUM(*)) CS FROM dbo.Staff
UNION ALL SELECT 'Clients', COUNT(*), MAX(ClientID), CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM dbo.Clients
UNION ALL SELECT 'Venues', COUNT(*), MAX(VenueID), CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM dbo.Venues
UNION ALL SELECT 'Vendors', COUNT(*), MAX(VendorID), CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM dbo.Vendors
UNION ALL SELECT 'Events', COUNT(*), MAX(EventID), CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM dbo.Events
UNION ALL SELECT 'EventVendors', COUNT(*), NULL, CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM dbo.EventVendors;
SELECT 'Triggers' K, COUNT(*) N, SUM(CAST(is_disabled AS int)) Disabled FROM sys.triggers
UNION ALL SELECT 'CheckConstraints', COUNT(*), SUM(CAST(is_disabled AS int) + CAST(is_not_trusted AS int)) FROM sys.check_constraints
UNION ALL SELECT 'ForeignKeys', COUNT(*), SUM(CAST(is_disabled AS int) + CAST(is_not_trusted AS int)) FROM sys.foreign_keys
UNION ALL SELECT 'Indexes', COUNT(*), SUM(CAST(is_disabled AS int)) FROM sys.indexes WHERE OBJECT_SCHEMA_NAME(object_id)='dbo' AND name IS NOT NULL;
SELECT OBJECT_NAME(object_id) T, IDENT_CURRENT(OBJECT_NAME(object_id)) IdentCurrent FROM sys.identity_columns WHERE OBJECT_SCHEMA_NAME(object_id)='dbo';
