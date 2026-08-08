-- =====================================================================
-- GarageApp schema. Mirrors AppDbContext.OnModelCreating exactly.
-- Run this against a fresh SQL Server database if you'd rather not use
-- `dotnet ef migrations` (e.g. no .NET SDK available). If you DO have the
-- SDK, prefer `dotnet ef migrations add InitialCreate && dotnet ef database
-- update` instead and skip this file - don't run both against the same DB.
-- =====================================================================

IF DB_ID('GarageAppDb') IS NULL
BEGIN
    CREATE DATABASE GarageAppDb;
END
GO

USE GarageAppDb;
GO

-- ---------------------------------------------------------------------
-- Users
-- ---------------------------------------------------------------------
CREATE TABLE Users (
    UserId          INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(200)   NOT NULL,
    Phone           NVARCHAR(20)    NOT NULL,
    Email           NVARCHAR(256)   NOT NULL,
    PasswordHash    NVARCHAR(256)   NOT NULL,
    Role            NVARCHAR(20)    NOT NULL, -- Customer | GarageOwner | Admin
    IsActive        BIT             NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UX_Users_Email UNIQUE (Email),
    CONSTRAINT UX_Users_Phone UNIQUE (Phone)
);
GO

-- ---------------------------------------------------------------------
-- Garages
-- ---------------------------------------------------------------------
CREATE TABLE Garages (
    GarageId            INT IDENTITY(1,1) PRIMARY KEY,
    OwnerId             INT             NOT NULL REFERENCES Users(UserId),
    GarageName          NVARCHAR(200)   NOT NULL,
    Phone               NVARCHAR(20)    NOT NULL,
    Address             NVARCHAR(300)   NOT NULL,
    City                NVARCHAR(100)   NOT NULL,
    State               NVARCHAR(100)   NOT NULL,
    Pincode             NVARCHAR(20)    NOT NULL,
    Latitude            FLOAT           NOT NULL,
    Longitude           FLOAT           NOT NULL,
    CompletedServices   INT             NOT NULL DEFAULT 0,
    AverageRating       DECIMAL(3,2)    NOT NULL DEFAULT 0,
    IsApproved          BIT             NOT NULL DEFAULT 0,
    IsActive            BIT             NOT NULL DEFAULT 1,
    IsOpen              BIT             NOT NULL DEFAULT 1,
    CreatedAt           DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

-- ---------------------------------------------------------------------
-- GarageSlots - exactly 4 per garage, enforced by CHECK + application logic
-- ---------------------------------------------------------------------
CREATE TABLE GarageSlots (
    SlotId              INT IDENTITY(1,1) PRIMARY KEY,
    GarageId            INT             NOT NULL REFERENCES Garages(GarageId) ON DELETE CASCADE,
    SlotNumber          INT             NOT NULL,
    Status              NVARCHAR(20)    NOT NULL DEFAULT 'FREE', -- FREE | RESERVED | ENGAGED
    CurrentBookingId    INT             NULL, -- FK added after Bookings table exists
    RowVersion          ROWVERSION      NOT NULL,
    UpdatedAt           DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_GarageSlot_SlotNumber CHECK (SlotNumber BETWEEN 1 AND 4),
    CONSTRAINT UX_GarageSlot_GarageId_SlotNumber UNIQUE (GarageId, SlotNumber)
);
GO

-- ---------------------------------------------------------------------
-- GarageCalls - proof of the call-first rule
-- ---------------------------------------------------------------------
CREATE TABLE GarageCalls (
    CallId              INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId          INT             NOT NULL REFERENCES Users(UserId),
    GarageId            INT             NOT NULL REFERENCES Garages(GarageId),
    CallInitiatedAt     DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    CallStatus          NVARCHAR(30)    NOT NULL DEFAULT 'Initiated' -- Initiated | Expired | ConsumedByBooking
);
CREATE INDEX IX_GarageCalls_Customer_Garage_Status ON GarageCalls (CustomerId, GarageId, CallStatus);
GO

-- ---------------------------------------------------------------------
-- Bookings
-- ---------------------------------------------------------------------
CREATE TABLE Bookings (
    BookingId               INT IDENTITY(1,1) PRIMARY KEY,
    BookingNumber           NVARCHAR(30)    NOT NULL,
    CustomerId              INT             NOT NULL REFERENCES Users(UserId),
    GarageId                INT             NOT NULL REFERENCES Garages(GarageId),
    SlotId                  INT             NOT NULL REFERENCES GarageSlots(SlotId),
    CallId                  INT             NOT NULL REFERENCES GarageCalls(CallId),
    Status                  NVARCHAR(30)    NOT NULL DEFAULT 'BOOKED',
    CustomerLatAtBooking    FLOAT           NULL,
    CustomerLngAtBooking    FLOAT           NULL,
    BookedAt                DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    ArrivedAt               DATETIME2       NULL,
    EngagedAt               DATETIME2       NULL,
    CompletedAt              DATETIME2       NULL,
    CancelledAt              DATETIME2       NULL,
    CONSTRAINT UX_Bookings_BookingNumber UNIQUE (BookingNumber)
);
GO

-- A customer cannot have two simultaneously-active bookings.
CREATE UNIQUE INDEX UX_Booking_OneActivePerCustomer ON Bookings (CustomerId)
    WHERE Status IN ('BOOKED','ON_THE_WAY','ARRIVED','ENGAGED');
GO

-- A slot cannot be attached to two simultaneously-active bookings.
CREATE UNIQUE INDEX UX_Booking_OneActivePerSlot ON Bookings (SlotId)
    WHERE Status IN ('BOOKED','ON_THE_WAY','ARRIVED','ENGAGED');
GO

-- Now that Bookings exists, wire the slot -> current booking FK.
ALTER TABLE GarageSlots
    ADD CONSTRAINT FK_GarageSlots_CurrentBooking FOREIGN KEY (CurrentBookingId) REFERENCES Bookings(BookingId) ON DELETE SET NULL;
GO

-- ---------------------------------------------------------------------
-- Reviews
-- ---------------------------------------------------------------------
CREATE TABLE Reviews (
    ReviewId        INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId      INT             NOT NULL REFERENCES Users(UserId),
    GarageId        INT             NOT NULL REFERENCES Garages(GarageId),
    BookingId       INT             NOT NULL REFERENCES Bookings(BookingId),
    Rating          INT             NOT NULL,
    Comment         NVARCHAR(1000)  NULL,
    CreatedAt       DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Review_Rating CHECK (Rating BETWEEN 1 AND 5),
    CONSTRAINT UX_Reviews_BookingId UNIQUE (BookingId) -- one review per booking
);
GO

PRINT 'GarageApp schema created successfully.';
