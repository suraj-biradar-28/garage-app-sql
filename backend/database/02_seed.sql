-- =====================================================================
-- Sample seed data for local development / demoing the flow end-to-end.
-- Password for ALL seeded accounts is: Passw0rd!
-- The hash below is a real BCrypt hash of that password (work factor 11),
-- generated with the same algorithm BCrypt.Net-Next uses, so it will
-- verify correctly against AuthController.Login.
--
-- NOTE: CreatedAt/UpdatedAt are set in C# (Model property initializers),
-- not as SQL DEFAULT constraints - so raw INSERTs (unlike inserts made
-- through the app/EF Core) must supply these columns explicitly, which
-- this script now does.
-- =====================================================================

USE GarageAppDb;
GO

DECLARE @PasswordHash NVARCHAR(256) = '$2b$11$7Hsa6UlsMC8ROoVcIeBsX.Wcbk12DkoTvc8ro46/k/NGZ95sQIc2W';
DECLARE @Now DATETIME2 = SYSUTCDATETIME();

INSERT INTO Users (Name, Phone, Email, PasswordHash, Role, IsActive, CreatedAt)
VALUES
    ('Platform Admin',     '9000000001', 'admin@garageapp.test',    @PasswordHash, 'Admin',       1, @Now),
    ('Suresh Auto Owner',  '9000000002', 'owner@garageapp.test',    @PasswordHash, 'GarageOwner', 1, @Now),
    ('Priya Customer',     '9000000003', 'customer@garageapp.test', @PasswordHash, 'Customer',    1, @Now);

DECLARE @OwnerId INT = (SELECT UserId FROM Users WHERE Email = 'owner@garageapp.test');

IF @OwnerId IS NULL
BEGIN
    RAISERROR('Seed aborted: owner@garageapp.test was not inserted - check the Users insert above for errors.', 16, 1);
    RETURN;
END

INSERT INTO Garages (OwnerId, GarageName, Phone, Address, City, State, Pincode, Latitude, Longitude, CompletedServices, AverageRating, IsApproved, IsActive, IsOpen, CreatedAt)
VALUES (@OwnerId, 'ABC Auto Garage', '9123456789', '12 MG Road', 'Nagpur', 'Maharashtra', '440001', 21.1458, 79.0882, 2450, 4.7, 1, 1, 1, @Now);

DECLARE @GarageId INT = SCOPE_IDENTITY();

INSERT INTO GarageSlots (GarageId, SlotNumber, Status, UpdatedAt) VALUES
    (@GarageId, 1, 'FREE', @Now),
    (@GarageId, 2, 'FREE', @Now),
    (@GarageId, 3, 'FREE', @Now),
    (@GarageId, 4, 'FREE', @Now);

PRINT 'Seed data inserted. Garage "ABC Auto Garage" is approved with 4/4 slots free.';
PRINT 'Book through the app to see a slot move FREE -> RESERVED -> ENGAGED -> FREE.';
