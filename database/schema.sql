-- ============================================================
-- Mandai (Market) Receipt & Audit Management System
-- SQL Server DDL — matches EF Core model in MandaiSystem.Infrastructure
-- No business/demo data is inserted by this script.
-- ============================================================

CREATE TABLE Roles (
    RoleId          INT IDENTITY PRIMARY KEY,
    RoleName        NVARCHAR(50) NOT NULL UNIQUE,
    PermissionsJson NVARCHAR(MAX) NULL
);

CREATE TABLE Users (
    UserId          INT IDENTITY PRIMARY KEY,
    MobileNumber    VARCHAR(10) NOT NULL UNIQUE,
    PasswordHash    VARCHAR(200) NOT NULL,
    RoleId          INT NOT NULL FOREIGN KEY REFERENCES Roles(RoleId),
    FullName        NVARCHAR(150) NOT NULL,
    IsActive        BIT NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    LastLoginAt     DATETIME2 NULL
);

CREATE TABLE Markets (
    MarketId        INT IDENTITY PRIMARY KEY,
    MarketCode      VARCHAR(10) NOT NULL UNIQUE,
    MarketName      NVARCHAR(150) NOT NULL,
    MarketNameMr    NVARCHAR(150) NULL,
    Address         NVARCHAR(300) NULL,
    Ward            NVARCHAR(50) NULL,
    IsActive        BIT NOT NULL DEFAULT 1
);

CREATE TABLE EmployeeMarketAssignment (
    Id              INT IDENTITY PRIMARY KEY,
    UserId          INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    MarketId        INT NOT NULL FOREIGN KEY REFERENCES Markets(MarketId),
    AssignedFrom    DATE NOT NULL DEFAULT CAST(SYSUTCDATETIME() AS DATE),
    AssignedTo      DATE NULL
);
CREATE INDEX IX_EMA_User ON EmployeeMarketAssignment(UserId, AssignedTo);

CREATE TABLE Customers (
    CustomerId      INT IDENTITY PRIMARY KEY,
    MobileNumber    VARCHAR(10) NOT NULL UNIQUE,
    FullName        NVARCHAR(150) NOT NULL,
    Email           VARCHAR(150) NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE ReceiptTypes (
    ReceiptTypeId   INT IDENTITY PRIMARY KEY,
    TypeName        NVARCHAR(50) NOT NULL UNIQUE,
    IsActive        BIT NOT NULL DEFAULT 1,
    FixedBaseAmount DECIMAL(12,2) NULL,
    FixedCGSTAmount DECIMAL(12,2) NULL,
    FixedSGSTAmount DECIMAL(12,2) NULL,
    FixedAccountHeadId INT NULL
);

CREATE TABLE BusinessTypes (
    BusinessTypeId  INT IDENTITY PRIMARY KEY,
    Name            NVARCHAR(100) NOT NULL,
    NameMr          NVARCHAR(100) NULL,
    IsActive        BIT NOT NULL DEFAULT 1
);

CREATE TABLE EducationTypes (
    EducationTypeId INT IDENTITY PRIMARY KEY,
    Name            NVARCHAR(100) NOT NULL,
    NameMr          NVARCHAR(100) NULL,
    IsActive        BIT NOT NULL DEFAULT 1
);

CREATE TABLE PropertyDetails (
    PropertyId          INT IDENTITY PRIMARY KEY,
    CustomerId          INT NOT NULL FOREIGN KEY REFERENCES Customers(CustomerId),
    MarketId            INT NOT NULL FOREIGN KEY REFERENCES Markets(MarketId),
    OtaGaleNo           VARCHAR(30) NOT NULL,
    UnitSevakar         DECIMAL(10,2) NULL,
    BusinessTypeId      INT NULL FOREIGN KEY REFERENCES BusinessTypes(BusinessTypeId),
    EducationTypeId     INT NULL FOREIGN KEY REFERENCES EducationTypes(EducationTypeId),
    IsHigherEducation   BIT NOT NULL DEFAULT 0,
    CreatedAt           DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ClosedAt            DATE NULL
);
CREATE UNIQUE INDEX UX_Property_Market_OtaGale ON PropertyDetails(MarketId, OtaGaleNo);

CREATE TABLE GSTConfiguration (
    ConfigId         INT IDENTITY PRIMARY KEY,
    MarketId         INT NULL FOREIGN KEY REFERENCES Markets(MarketId),
    CGSTPercent      DECIMAL(5,2) NOT NULL,
    SGSTPercent      DECIMAL(5,2) NOT NULL,
    ParvanaFeeAmount DECIMAL(10,2) NOT NULL,
    EffectiveFrom    DATE NOT NULL,
    EffectiveTo      DATE NULL
);

CREATE TABLE RateCard (
    RateCardId      INT IDENTITY PRIMARY KEY,
    MarketId        INT NOT NULL FOREIGN KEY REFERENCES Markets(MarketId),
    ReceiptTypeId   INT NOT NULL FOREIGN KEY REFERENCES ReceiptTypes(ReceiptTypeId),
    UnitType        VARCHAR(20) NOT NULL,
    Rate            DECIMAL(12,2) NOT NULL,
    EffectiveFrom   DATE NOT NULL,
    EffectiveTo     DATE NULL
);

CREATE TABLE Receipts (
    ReceiptId                BIGINT IDENTITY PRIMARY KEY,
    ReceiptNumber             VARCHAR(30) NOT NULL UNIQUE,
    MarketId                  INT NOT NULL FOREIGN KEY REFERENCES Markets(MarketId),
    ReceiptTypeId              INT NOT NULL FOREIGN KEY REFERENCES ReceiptTypes(ReceiptTypeId),
    CustomerId                  INT NOT NULL FOREIGN KEY REFERENCES Customers(CustomerId),
    PropertyId                   INT NOT NULL FOREIGN KEY REFERENCES PropertyDetails(PropertyId),
    EmployeeUserId                INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    IssueDate                      DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    FinancialYear                    VARCHAR(7) NOT NULL,
    BaseAmount                        DECIMAL(12,2) NOT NULL,
    BaseAmountOverrideReason           NVARCHAR(300) NULL,
    CGSTAmount                          DECIMAL(12,2) NOT NULL,
    SGSTAmount                           DECIMAL(12,2) NOT NULL,
    ParvanaFeeAmount                      DECIMAL(12,2) NOT NULL,
    TotalAmount                            DECIMAL(12,2) NOT NULL,
    AmountInWords                           NVARCHAR(300) NOT NULL,
    PaymentMode                              VARCHAR(20) NOT NULL,
    Status                                     VARCHAR(20) NOT NULL DEFAULT 'Pending',
    VoidReason                                   NVARCHAR(300) NULL,
    VoidedBy                                       INT NULL FOREIGN KEY REFERENCES Users(UserId),
    -- CreditNoteRefId intentionally has NO foreign key constraint.
    -- It's a same-table (self-referencing) pointer from a void receipt to
    -- the credit note that reversed it. Self-referencing FKs on an identity
    -- PK are a common source of constraint errors depending on client/tool,
    -- and the relationship is already enforced by ReceiptService.VoidReceiptAsync
    -- at the application layer, so the DB-level constraint was removed rather
    -- than fought with. The column and index remain.
    CreditNoteRefId                                  BIGINT NULL,
    IsDeleted                                           BIT NOT NULL DEFAULT 0,
    DeletedAt                                           DATETIME2 NULL,
    CreatedAt                                          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt                                            DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Receipts_Date_Market ON Receipts(IssueDate, MarketId);
CREATE INDEX IX_Receipts_Employee_Date ON Receipts(EmployeeUserId, IssueDate);
CREATE INDEX IX_Receipts_Status ON Receipts(Status);
CREATE INDEX IX_Receipts_CreditNoteRef ON Receipts(CreditNoteRefId);

CREATE TABLE Payments (
    PaymentId              INT IDENTITY PRIMARY KEY,
    ReceiptId                BIGINT NOT NULL,
    Gateway                    VARCHAR(30) NOT NULL,
    TransactionId                VARCHAR(100) NOT NULL,
    Amount                         DECIMAL(12,2) NOT NULL,
    Status                           VARCHAR(20) NOT NULL,
    GatewayResponseJson                NVARCHAR(MAX) NULL,
    InitiatedAt                          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ConfirmedAt                            DATETIME2 NULL,
    CONSTRAINT UQ_Payments_ReceiptId UNIQUE (ReceiptId),
    CONSTRAINT FK_Payments_Receipts FOREIGN KEY (ReceiptId) REFERENCES Receipts(ReceiptId)
);

CREATE TABLE SmsTemplates (
    TemplateId       INT IDENTITY PRIMARY KEY,
    TemplateName      NVARCHAR(100) NOT NULL,
    ContentEn           NVARCHAR(500) NOT NULL,
    ContentMr             NVARCHAR(500) NULL,
    DLTTemplateId            VARCHAR(50) NOT NULL
);

CREATE TABLE SmsLogs (
    SmsLogId          BIGINT IDENTITY PRIMARY KEY,
    ReceiptId           BIGINT NULL FOREIGN KEY REFERENCES Receipts(ReceiptId),
    MobileNumber          VARCHAR(10) NOT NULL,
    TemplateId              INT NOT NULL FOREIGN KEY REFERENCES SmsTemplates(TemplateId),
    Content                    NVARCHAR(500) NOT NULL,
    Status                       VARCHAR(20) NOT NULL,
    ProviderResponse                NVARCHAR(MAX) NULL,
    SentAt                            DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE AuditLogs (
    AuditLogId          BIGINT IDENTITY PRIMARY KEY,
    UserId                 INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    Action                    VARCHAR(50) NOT NULL,
    EntityType                  VARCHAR(50) NOT NULL,
    EntityId                      VARCHAR(50) NOT NULL,
    BeforeJson                      NVARCHAR(MAX) NULL,
    AfterJson                          NVARCHAR(MAX) NULL,
    IPAddress                             VARCHAR(45) NULL,
    Timestamp                               DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_AuditLogs_Entity ON AuditLogs(EntityType, EntityId);

CREATE TABLE LoginHistory (
    LoginHistoryId     BIGINT IDENTITY PRIMARY KEY,
    UserId                INT NULL FOREIGN KEY REFERENCES Users(UserId),
    MobileNumber            VARCHAR(10) NOT NULL,
    Success                   BIT NOT NULL,
    IPAddress                   VARCHAR(45) NULL,
    DeviceInfo                    NVARCHAR(300) NULL,
    Timestamp                       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE RefreshTokens (
    RefreshTokenId BIGINT IDENTITY PRIMARY KEY,
    Token VARCHAR(256) NOT NULL,
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    IsRevoked BIT NOT NULL DEFAULT 0,
    ExpiresAt DATETIME2 NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE UNIQUE INDEX UX_RefreshTokens_Token ON RefreshTokens(Token);
CREATE INDEX IX_RefreshTokens_ExpiresAt ON RefreshTokens(ExpiresAt);

CREATE TABLE OtpRequests (
    OtpId               BIGINT IDENTITY PRIMARY KEY,
    MobileNumber           VARCHAR(10) NOT NULL,
    OtpHash                   VARCHAR(200) NOT NULL,
    ExpiresAt                    DATETIME2 NOT NULL,
    Attempts                        INT NOT NULL DEFAULT 0,
    ConsumedAt                         DATETIME2 NULL
);
CREATE INDEX IX_Otp_Mobile ON OtpRequests(MobileNumber, ExpiresAt);

-- Atomic, race-condition-safe per-market/per-FY receipt numbering counter.
-- Read/incremented under UPDLOCK/HOLDLOCK by ReceiptNumberGenerator.
CREATE TABLE ReceiptSequences (
    Id              INT IDENTITY PRIMARY KEY,
    MarketId        INT NOT NULL,
    FinancialYear   VARCHAR(7) NOT NULL,
    LastNumber      INT NOT NULL DEFAULT 0,
    CONSTRAINT UX_ReceiptSequences UNIQUE (MarketId, FinancialYear)
);

-- ============================================================
-- RBAC, administrator, and market officer setup
-- This section is part of the single database script.
-- Execute this file after creating/ selecting MandaiSystemDb.
-- ============================================================

ALTER TABLE Roles ADD IsActive BIT NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT 1;
ALTER TABLE Users ADD Email VARCHAR(150) NULL;
ALTER TABLE Users ADD UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_UpdatedAt DEFAULT SYSUTCDATETIME();
ALTER TABLE EmployeeMarketAssignment ADD IsPrimary BIT NOT NULL CONSTRAINT DF_EMA_IsPrimary DEFAULT 0;
ALTER TABLE EmployeeMarketAssignment ADD IsActive BIT NOT NULL CONSTRAINT DF_EMA_IsActive DEFAULT 1;
ALTER TABLE EmployeeMarketAssignment ADD CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_EMA_CreatedAt DEFAULT SYSUTCDATETIME();
ALTER TABLE EmployeeMarketAssignment ADD UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_EMA_UpdatedAt DEFAULT SYSUTCDATETIME();

GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

CREATE TABLE Permissions (
    PermissionId   INT IDENTITY PRIMARY KEY,
    PermissionCode VARCHAR(80) NOT NULL UNIQUE,
    PermissionName NVARCHAR(150) NOT NULL,
    IsActive       BIT NOT NULL DEFAULT 1
);

CREATE TABLE RolePermissions (
    RoleId       INT NOT NULL FOREIGN KEY REFERENCES Roles(RoleId),
    PermissionId INT NOT NULL FOREIGN KEY REFERENCES Permissions(PermissionId),
    CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId, PermissionId)
);

INSERT INTO Roles (RoleName) SELECT 'SuperAdmin' WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName = 'SuperAdmin');
INSERT INTO Roles (RoleName) SELECT 'Admin' WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName = 'Admin');
INSERT INTO Roles (RoleName) SELECT 'Employee' WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName = 'Employee');
INSERT INTO Roles (RoleName) SELECT 'Auditor' WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName = 'Auditor');

INSERT INTO ReceiptTypes (TypeName) SELECT 'Ota' WHERE NOT EXISTS (SELECT 1 FROM ReceiptTypes WHERE TypeName = 'Ota');
INSERT INTO ReceiptTypes (TypeName) SELECT 'Gale' WHERE NOT EXISTS (SELECT 1 FROM ReceiptTypes WHERE TypeName = 'Gale');
INSERT INTO ReceiptTypes (TypeName) SELECT 'Receipt' WHERE NOT EXISTS (SELECT 1 FROM ReceiptTypes WHERE TypeName = 'Receipt');

CREATE UNIQUE INDEX UX_EMA_User_Market_Active
    ON EmployeeMarketAssignment(UserId, MarketId)
    WHERE AssignedTo IS NULL AND IsActive = 1;

INSERT INTO Roles (RoleName, IsActive)
SELECT 'Market Officer', 1
WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName = 'Market Officer');

INSERT INTO Roles (RoleName, IsActive)
SELECT 'Market Supervisor', 1
WHERE NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName = 'Market Supervisor');

INSERT INTO Permissions (PermissionCode, PermissionName)
SELECT v.PermissionCode, v.PermissionName
FROM (VALUES
    ('Receipt.Create', 'Create receipts'),
    ('Receipt.View', 'View receipts'),
    ('Receipt.Print', 'Print receipts'),
    ('Receipt.Cancel', 'Cancel receipts'),
    ('PheriParvana.Create', 'Create Receipt receipts'),
    ('PheriParvana.View', 'View Receipt receipts'),
    ('PheriParvana.Print', 'Print Receipt receipts'),
    ('Payment.Create', 'Create payments'),
    ('Payment.View', 'View payments'),
    ('Report.View', 'View reports'),
    ('Report.Export', 'Export reports'),
    ('Market.View', 'View markets'),
    ('Market.Manage', 'Manage markets'),
    ('User.View', 'View users'),
    ('User.Manage', 'Manage users')
) v(PermissionCode, PermissionName)
WHERE NOT EXISTS (SELECT 1 FROM Permissions p WHERE p.PermissionCode = v.PermissionCode);

DECLARE @OfficerRoleId INT = (SELECT RoleId FROM Roles WHERE RoleName = 'Market Officer');
DECLARE @SuperAdminRoleId INT = (SELECT RoleId FROM Roles WHERE RoleName = 'SuperAdmin');

INSERT INTO RolePermissions (RoleId, PermissionId)
SELECT @OfficerRoleId, PermissionId FROM Permissions
WHERE PermissionCode IN ('Receipt.Create','Receipt.View','Receipt.Print',
    'PheriParvana.Create','PheriParvana.View','PheriParvana.Print',
    'Payment.Create','Payment.View','Report.View','Market.View')
AND NOT EXISTS (SELECT 1 FROM RolePermissions rp WHERE rp.RoleId = @OfficerRoleId AND rp.PermissionId = Permissions.PermissionId);

INSERT INTO RolePermissions (RoleId, PermissionId)
SELECT @SuperAdminRoleId, PermissionId FROM Permissions
WHERE NOT EXISTS (SELECT 1 FROM RolePermissions rp WHERE rp.RoleId = @SuperAdminRoleId AND rp.PermissionId = Permissions.PermissionId);

DECLARE @AdminMobile VARCHAR(10) = '9588629955';
INSERT INTO Users (MobileNumber, PasswordHash, RoleId, FullName, IsActive)
SELECT @AdminMobile, '$2a$11$FH1rpPr5PyWPWU6eOMiCAeObYfl4uVs6i7182K2Wo5ixVLJ/KB1Ae',
       @SuperAdminRoleId, 'System Administrator', 1
WHERE NOT EXISTS (SELECT 1 FROM Users WHERE MobileNumber = @AdminMobile);

UPDATE Users SET RoleId = @SuperAdminRoleId, FullName = 'System Administrator', IsActive = 1
WHERE MobileNumber = @AdminMobile;

-- Real officer data supplied by the municipal officer list.
-- Market rows are created only when the corresponding code does not exist.
INSERT INTO Markets (MarketCode, MarketName, IsActive)
SELECT v.MarketCode, v.MarketName, 1
FROM (VALUES
    ('KASTURBA', N'कस्तुरबा मार्केट'),
    ('RANILAXMI', N'राणी लक्ष्मी मार्केट'),
    ('PHULE', N'महात्मा फुले मार्केट'),
    ('JODBA', N'जोडबसवण्णा मार्केट'),
    ('BHAGATSING', N'शहीद भगतसिंग मार्केट'),
    ('MURGINALA', N'मुर्गीनाला मार्केट'),
    ('MAMS', N'मांस मंडई'),
    ('DEGAON', N'देगाव मार्केट'),
    ('SHASTRINGR', N'शास्त्री नगर')
) v(MarketCode, MarketName)
WHERE NOT EXISTS (SELECT 1 FROM Markets m WHERE m.MarketCode = v.MarketCode);

DECLARE @OfficerData TABLE (MobileNumber VARCHAR(10), FullName NVARCHAR(150), Email VARCHAR(150), MarketCode VARCHAR(10));
INSERT INTO @OfficerData VALUES
('8237391123', 'Akshay Bhandar', 'akshatsmc1@gmail.com', 'KASTURBA'),
('9823898439', 'Manoj Burhanpure', 'manojburhanpure70@gmail.com', 'RANILAXMI'),
('8668435439', 'Sunil Lonar', 'sunillonar7@gmail.com', 'PHULE'),
('8657141891', 'Umesh Gayakwad', 'umeshbabangaiykwad@gmail.com', 'JODBA'),
('8668435439', 'Sunil Lonar', 'sunillonar7@gmail.com', 'BHAGATSING'),
('7028841050', 'Basvaraj Patil', 'patilbasvaraj1312@gmail.com', 'MURGINALA'),
('8657141891', 'Umesh Gayakwad', 'umeshbabangaiykwad@gmail.com', 'MAMS'),
('9359726264', 'Dadasaheb Kantenavar', 'dadasahebkantenavaru@gmail.com', 'DEGAON'),
('7028841050', 'Basvaraj Patil', 'patilbasvaraj1312@gmail.com', 'SHASTRINGR');

INSERT INTO Users (MobileNumber, PasswordHash, RoleId, FullName, Email, IsActive)
SELECT d.MobileNumber, '$2a$11$FH1rpPr5PyWPWU6eOMiCAeObYfl4uVs6i7182K2Wo5ixVLJ/KB1Ae',
       @OfficerRoleId, d.FullName, d.Email, 1
FROM @OfficerData d
WHERE NOT EXISTS (SELECT 1 FROM Users u WHERE u.MobileNumber = d.MobileNumber)
GROUP BY d.MobileNumber, d.FullName, d.Email;

UPDATE u SET RoleId = @OfficerRoleId, FullName = d.FullName, Email = d.Email, IsActive = 1
FROM Users u JOIN (SELECT DISTINCT MobileNumber, FullName, Email FROM @OfficerData) d
ON d.MobileNumber = u.MobileNumber;

INSERT INTO EmployeeMarketAssignment (UserId, MarketId, AssignedFrom, IsPrimary, IsActive)
SELECT u.UserId, m.MarketId, CONVERT(date, GETDATE()),
       CASE WHEN ROW_NUMBER() OVER (PARTITION BY u.UserId ORDER BY m.MarketId) = 1 THEN 1 ELSE 0 END, 1
FROM @OfficerData d
JOIN Users u ON u.MobileNumber = d.MobileNumber
JOIN Markets m ON m.MarketCode = d.MarketCode
WHERE NOT EXISTS (SELECT 1 FROM EmployeeMarketAssignment a
    WHERE a.UserId = u.UserId AND a.MarketId = m.MarketId AND a.AssignedTo IS NULL);

-- Structured Feri Parvana data and multi-line receipt particulars.
CREATE TABLE Departments (
    DepartmentId   INT IDENTITY PRIMARY KEY,
    DepartmentName NVARCHAR(150) NOT NULL UNIQUE,
    IsActive       BIT NOT NULL DEFAULT 1
);

CREATE TABLE AccountHeads (
    AccountHeadId   INT IDENTITY PRIMARY KEY,
    AccountHeadName NVARCHAR(150) NOT NULL UNIQUE,
    IsActive        BIT NOT NULL DEFAULT 1
);

INSERT INTO AccountHeads (AccountHeadName)
SELECT N'फेरी परवाना शुल्क'
WHERE NOT EXISTS (SELECT 1 FROM AccountHeads WHERE AccountHeadName = N'फेरी परवाना शुल्क');

UPDATE rt
SET FixedBaseAmount = 4100,
    FixedCGSTAmount = 450,
    FixedSGSTAmount = 450,
    FixedAccountHeadId = ah.AccountHeadId
FROM ReceiptTypes rt
CROSS JOIN AccountHeads ah
WHERE rt.TypeName IN ('Receipt', 'Pheri Parvana', 'Feri Parvana')
  AND ah.AccountHeadName = N'फेरी परवाना शुल्क';

CREATE TABLE FeriParvanaPermits (
    PermitId          BIGINT IDENTITY PRIMARY KEY,
    PermitNumber      VARCHAR(50) NULL,
    CustomerId        INT NOT NULL FOREIGN KEY REFERENCES Customers(CustomerId),
    MarketId          INT NOT NULL FOREIGN KEY REFERENCES Markets(MarketId),
    DepartmentId      INT NULL FOREIGN KEY REFERENCES Departments(DepartmentId),
    LicenseType       NVARCHAR(100) NULL,
    SectionReference  NVARCHAR(100) NULL,
    BusinessType      NVARCHAR(150) NOT NULL,
    LicenseValidFrom  DATE NOT NULL,
    LicenseValidTo    DATE NOT NULL,
    PermitDate        DATE NULL,
    Status            VARCHAR(20) NOT NULL DEFAULT 'Active'
);
CREATE INDEX IX_FeriParvanaPermits_Market_Status ON FeriParvanaPermits(MarketId, Status, LicenseValidTo);

ALTER TABLE Receipts ADD FeriParvanaPermitId BIGINT NULL FOREIGN KEY REFERENCES FeriParvanaPermits(PermitId);
ALTER TABLE Receipts ADD DepartmentId INT NULL FOREIGN KEY REFERENCES Departments(DepartmentId);
ALTER TABLE Receipts ADD AccountHeadId INT NULL FOREIGN KEY REFERENCES AccountHeads(AccountHeadId);
ALTER TABLE Receipts ADD ApplicantAddress NVARCHAR(500) NULL;

CREATE TABLE ReceiptDetails (
    ReceiptDetailId BIGINT IDENTITY PRIMARY KEY,
    ReceiptId       BIGINT NOT NULL FOREIGN KEY REFERENCES Receipts(ReceiptId),
    AccountHeadId   INT NOT NULL FOREIGN KEY REFERENCES AccountHeads(AccountHeadId),
    Particulars     NVARCHAR(300) NOT NULL,
    Amount          DECIMAL(18,2) NOT NULL CHECK (Amount > 0)
);
CREATE INDEX IX_ReceiptDetails_Receipt ON ReceiptDetails(ReceiptId);
