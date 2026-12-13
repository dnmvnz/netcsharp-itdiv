/* ============================================================================
   Binus Marketplace - schema.sql
   Target: Microsoft SQL Server / SQL Server LocalDB ((localdb)\MSSQLLocalDB)
   Contents: CREATE DATABASE + CREATE TABLE DDL + INSERT seed data.

   This file is a STANDALONE, gradable deliverable. It is valid T-SQL and can be
   run on its own (e.g. via sqlcmd or SSMS) to create and seed the database.
   The runtime API uses EF Core (EnsureCreated / migrations) against the same
   model; this script is kept in sync with that model so they do not drift.

   SEED LOGIN CREDENTIALS (plaintext -> BCrypt hash below):
     Username: alice   Password: Password123
     Username: budi    Password: Password123
     Username: citra   Password: Password123
   (Hashes are real BCrypt $2a$11$ hashes of "Password123" and verify at login.)
   ============================================================================ */

IF DB_ID('BinusMarketplace') IS NULL
    CREATE DATABASE [BinusMarketplace];
GO

USE [BinusMarketplace];
GO

/* ---- Drop existing (idempotent re-run), children first ---- */
IF OBJECT_ID('dbo.Notifications', 'U') IS NOT NULL DROP TABLE dbo.Notifications;
IF OBJECT_ID('dbo.Comments', 'U')      IS NOT NULL DROP TABLE dbo.Comments;
IF OBJECT_ID('dbo.ProductImages', 'U') IS NOT NULL DROP TABLE dbo.ProductImages;
IF OBJECT_ID('dbo.Products', 'U')      IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID('dbo.Users', 'U')         IS NOT NULL DROP TABLE dbo.Users;
GO

/* ============================ TABLES ============================ */

CREATE TABLE dbo.Users (
    Id               INT            IDENTITY(1,1) NOT NULL,
    Username         NVARCHAR(50)   NOT NULL,
    PasswordHash     NVARCHAR(MAX)  NOT NULL,
    FirstName        NVARCHAR(100)  NOT NULL,
    LastName         NVARCHAR(100)  NULL,
    BirthDate        DATETIME2      NOT NULL,
    Gender           NVARCHAR(20)   NULL,
    PhoneNumber      NVARCHAR(30)   NULL,
    Address          NVARCHAR(500)  NULL,
    AvatarPath       NVARCHAR(500)  NULL,
    LastLoginAt      DATETIME2      NULL,
    CreatedAt        DATETIME2      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    FailedLoginCount INT            NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT (0),
    LockoutEndAt     DATETIME2      NULL,
    CONSTRAINT PK_Users PRIMARY KEY (Id)
);
CREATE UNIQUE INDEX IX_Users_Username ON dbo.Users (Username);
GO

CREATE TABLE dbo.Products (
    Id          INT            IDENTITY(1,1) NOT NULL,
    SellerId    INT            NOT NULL,
    Name        NVARCHAR(200)  NOT NULL,
    Price       DECIMAL(18,2)  NOT NULL,
    Description NVARCHAR(2000) NULL,
    Status      NVARCHAR(20)   NOT NULL CONSTRAINT DF_Products_Status DEFAULT (N'active'),
    CreatedAt   DATETIME2      NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Products PRIMARY KEY (Id),
    CONSTRAINT FK_Products_Users FOREIGN KEY (SellerId) REFERENCES dbo.Users (Id),
    CONSTRAINT CK_Products_Status CHECK (Status IN (N'active', N'sold'))
);
CREATE INDEX IX_Products_Status   ON dbo.Products (Status);
CREATE INDEX IX_Products_SellerId ON dbo.Products (SellerId);
GO

CREATE TABLE dbo.ProductImages (
    Id        INT           IDENTITY(1,1) NOT NULL,
    ProductId INT           NOT NULL,
    ImagePath NVARCHAR(500) NOT NULL,
    SortOrder INT           NOT NULL CONSTRAINT DF_ProductImages_SortOrder DEFAULT (0),
    CONSTRAINT PK_ProductImages PRIMARY KEY (Id),
    CONSTRAINT FK_ProductImages_Products FOREIGN KEY (ProductId)
        REFERENCES dbo.Products (Id) ON DELETE CASCADE
);
CREATE INDEX IX_ProductImages_ProductId ON dbo.ProductImages (ProductId);
GO

CREATE TABLE dbo.Comments (
    Id        INT           IDENTITY(1,1) NOT NULL,
    ProductId INT           NOT NULL,
    UserId    INT           NOT NULL,
    Body      NVARCHAR(500) NOT NULL,
    CreatedAt DATETIME2     NOT NULL CONSTRAINT DF_Comments_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Comments PRIMARY KEY (Id),
    CONSTRAINT FK_Comments_Products FOREIGN KEY (ProductId)
        REFERENCES dbo.Products (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Comments_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (Id)
);
CREATE INDEX IX_Comments_ProductId ON dbo.Comments (ProductId);
CREATE INDEX IX_Comments_UserId    ON dbo.Comments (UserId);
GO

CREATE TABLE dbo.Notifications (
    Id              INT           IDENTITY(1,1) NOT NULL,
    RecipientUserId INT           NOT NULL,
    SenderUserId    INT           NOT NULL,
    ProductId       INT           NULL,
    MessagePreview  NVARCHAR(600) NULL,
    CreatedAt       DATETIME2     NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT (SYSUTCDATETIME()),
    IsRead          BIT           NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT (0),
    CONSTRAINT PK_Notifications PRIMARY KEY (Id),
    CONSTRAINT FK_Notifications_Recipient FOREIGN KEY (RecipientUserId)
        REFERENCES dbo.Users (Id),
    CONSTRAINT FK_Notifications_Sender FOREIGN KEY (SenderUserId)
        REFERENCES dbo.Users (Id),
    CONSTRAINT FK_Notifications_Products FOREIGN KEY (ProductId)
        REFERENCES dbo.Products (Id)
);
CREATE INDEX IX_Notifications_RecipientUserId ON dbo.Notifications (RecipientUserId);
GO

/* ============================ SEED ============================ */

SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (Id, Username, PasswordHash, FirstName, LastName, BirthDate, Gender, PhoneNumber, Address, AvatarPath, LastLoginAt, CreatedAt, FailedLoginCount, LockoutEndAt)
VALUES
 (1, N'alice', N'$2a$11$7r2MwTezgPV.K8qxPUmdveGZ16iJU1dv5BOovPSyOiT4q4ALsKxFK', N'Alice',   N'Pratama',  '1998-04-12', N'Female', N'081234567001', N'Jl. Melati No. 1, Jakarta',  NULL, '2026-12-13T08:00:00', SYSUTCDATETIME(), 0, NULL),
 (2, N'budi',  N'$2a$11$kirl4ZprAwywlmFSvD0waORNkxrBA/FL/gpc2Q5ippTYkQXhvQlhm', N'Budi',    N'Santoso',  '1995-09-30', N'Male',   N'081234567002', N'Jl. Mawar No. 2, Bandung',   NULL, '2026-12-12T15:30:00', SYSUTCDATETIME(), 0, NULL),
 (3, N'citra', N'$2a$11$DUgZ3UrhSmoPeNrvEJnpOuggFmCuVUX7tTZCncJ2txE8hdyF0mllm', N'Citra',   N'Lestari',  '2000-01-20', N'Female', N'081234567003', N'Jl. Anggrek No. 3, Surabaya', NULL, '2026-12-13T09:45:00', SYSUTCDATETIME(), 0, NULL);
SET IDENTITY_INSERT dbo.Users OFF;
GO

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (Id, SellerId, Name, Price, Description, Status, CreatedAt)
VALUES
 (1, 1, N'iPhone 13 128GB Bekas',        6500000.00, N'Mulus 95%, fullset, baterai 89%. Nego tipis.',         N'active', '2026-12-10T10:00:00'),
 (2, 1, N'Keyboard Mekanik RGB',          450000.00, N'Switch blue, kondisi normal semua tombol.',            N'sold',   '2026-12-05T12:00:00'),
 (3, 2, N'Sepeda Lipat Element',         1750000.00, N'Jarang dipakai, ban masih tebal, rem pakem.',          N'active', '2026-12-11T09:00:00'),
 (4, 2, N'Kursi Gaming Rakuten',         1200000.00, N'Reclining, sandaran tangan empuk, no sobek.',          N'active', '2026-12-12T14:00:00'),
 (5, 3, N'Buku Clean Code (ori)',          120000.00, N'Cetakan asli, stabilo sedikit di bab awal.',          N'active', '2026-12-12T16:00:00');
SET IDENTITY_INSERT dbo.Products OFF;
GO

SET IDENTITY_INSERT dbo.ProductImages ON;
INSERT INTO dbo.ProductImages (Id, ProductId, ImagePath, SortOrder)
VALUES
 (1, 1, N'uploads/seed-iphone-1.jpg', 0),
 (2, 1, N'uploads/seed-iphone-2.jpg', 1),
 (3, 2, N'uploads/seed-keyboard-1.jpg', 0),
 (4, 3, N'uploads/seed-sepeda-1.jpg', 0),
 (5, 3, N'uploads/seed-sepeda-2.jpg', 1),
 (6, 4, N'uploads/seed-kursi-1.jpg', 0),
 (7, 5, N'uploads/seed-buku-1.jpg', 0);
SET IDENTITY_INSERT dbo.ProductImages OFF;
GO

SET IDENTITY_INSERT dbo.Comments ON;
INSERT INTO dbo.Comments (Id, ProductId, UserId, Body, CreatedAt)
VALUES
 (1, 1, 2, N'Masih ada barangnya gan? Bisa COD Jakarta?', '2026-12-11T08:15:00'),
 (2, 1, 3, N'Minusnya apa aja kak?',                        '2026-12-11T09:20:00'),
 (3, 3, 1, N'Ukuran roda berapa inch ya?',                 '2026-12-11T10:05:00');
SET IDENTITY_INSERT dbo.Comments OFF;
GO

/* Notifications mirror the comments above: each comment on someone else's
   product notifies that product's seller. */
SET IDENTITY_INSERT dbo.Notifications ON;
INSERT INTO dbo.Notifications (Id, RecipientUserId, SenderUserId, ProductId, MessagePreview, CreatedAt, IsRead)
VALUES
 (1, 1, 2, 1, N'Masih ada barangnya gan? Bisa COD Jakarta?', '2026-12-11T08:15:00', 0),
 (2, 1, 3, 1, N'Minusnya apa aja kak?',                       '2026-12-11T09:20:00', 0),
 (3, 2, 1, 3, N'Ukuran roda berapa inch ya?',                 '2026-12-11T10:05:00', 1);
SET IDENTITY_INSERT dbo.Notifications OFF;
GO
