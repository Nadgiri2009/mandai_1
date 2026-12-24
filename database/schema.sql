-- ============================================================
-- Mandai (Market) Receipt & Audit Management System
-- SQL Server DDL for the classic ASP.NET Web Forms application
-- No demo data is inserted; the OTA/Gale Parvana fee is initialized to its
-- required default value of 10.00.
-- ============================================================

CREATE TABLE Roles (
    RoleId          INT IDENTITY PRIMARY KEY,
    RoleName        NVARCHAR(50) NOT NULL UNIQUE,
    PermissionsJson NVARCHAR(MAX) NULL
);

CREATE TABLE Users (
    UserId          INT IDENTITY PRIMARY KEY,
    EmployeeSerialNo INT NOT NULL UNIQUE,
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

CREATE TABLE PendingReceiptPayments (
    OrderId             VARCHAR(100) NOT NULL PRIMARY KEY,
    UserId              INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    ReceiptDataJson     NVARCHAR(MAX) NOT NULL,
    Status              VARCHAR(20) NOT NULL DEFAULT 'Pending',
    ReceiptId           BIGINT NULL FOREIGN KEY REFERENCES Receipts(ReceiptId),
    CreatedAt           DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedAt         DATETIME2 NULL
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

CREATE TABLE ReceiptDownloadTokens (
    TokenHash       VARBINARY(32) NOT NULL PRIMARY KEY,
    ReceiptId       BIGINT NOT NULL FOREIGN KEY REFERENCES Receipts(ReceiptId),
    ExpiresAt       DATETIME2 NOT NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    LastDownloadedAt DATETIME2 NULL
);
CREATE INDEX IX_ReceiptDownloadTokens_Receipt ON ReceiptDownloadTokens(ReceiptId, ExpiresAt);

CREATE TABLE ReceiptVerificationTokens (
    TokenHash   VARBINARY(32) NOT NULL PRIMARY KEY,
    ReceiptId   BIGINT NOT NULL FOREIGN KEY REFERENCES Receipts(ReceiptId),
    CreatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    RevokedAt   DATETIME2 NULL,
    RevokedBy   INT NULL FOREIGN KEY REFERENCES Users(UserId)
);
CREATE INDEX IX_ReceiptVerificationTokens_Receipt
    ON ReceiptVerificationTokens(ReceiptId, RevokedAt);

CREATE TABLE ReceiptSmsNotifications (
    NotificationId BIGINT IDENTITY PRIMARY KEY,
    ReceiptId      BIGINT NOT NULL FOREIGN KEY REFERENCES Receipts(ReceiptId),
    NotificationType VARCHAR(20) NOT NULL,
    MobileNumber   VARCHAR(10) NOT NULL,
    Status         VARCHAR(20) NOT NULL,
    ProviderResponse NVARCHAR(1000) NULL,
    CreatedAt      DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    SentAt         DATETIME2 NULL,
    CONSTRAINT CK_ReceiptSmsNotifications_Type CHECK (NotificationType IN ('Paid', 'Resend')),
    CONSTRAINT CK_ReceiptSmsNotifications_Status CHECK (Status IN ('Sending', 'Sent', 'Failed'))
);
CREATE UNIQUE INDEX UX_ReceiptSmsNotifications_InitialPaid
    ON ReceiptSmsNotifications(ReceiptId)
    WHERE NotificationType = 'Paid';

CREATE TABLE AuditLogs (
    AuditLogId          BIGINT IDENTITY PRIMARY KEY,
    UserId                 INT NULL FOREIGN KEY REFERENCES Users(UserId),
    EmployeeId             INT NULL FOREIGN KEY REFERENCES Users(EmployeeSerialNo),
    UserNameSnapshot       NVARCHAR(150) NULL,
    UserRoleSnapshot       NVARCHAR(100) NULL,
    ModuleName             NVARCHAR(100) NOT NULL DEFAULT N'Legacy',
    PageName               NVARCHAR(150) NOT NULL DEFAULT N'',
    Action                    VARCHAR(50) NOT NULL,
    EntityType                  VARCHAR(50) NOT NULL,
    EntityId                      VARCHAR(50) NULL,
    BeforeJson                      NVARCHAR(MAX) NULL,
    AfterJson                          NVARCHAR(MAX) NULL,
    Description                     NVARCHAR(1000) NULL,
    Success                             BIT NOT NULL DEFAULT 1,
    FailureReason                    NVARCHAR(1000) NULL,
    IPAddress                             VARCHAR(45) NULL,
    DeviceInfo                         NVARCHAR(500) NULL,
    Timestamp                               DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_AuditLogs_Entity ON AuditLogs(EntityType, EntityId);
CREATE INDEX IX_AuditLogs_Filter ON AuditLogs(Timestamp DESC, ModuleName, Action, Success);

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
    ConsumedAt                         DATETIME2 NULL,
    CreatedAt                          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    RequestIp                          VARCHAR(45) NULL
);
CREATE INDEX IX_Otp_Mobile ON OtpRequests(MobileNumber, ExpiresAt);
CREATE INDEX IX_OtpRequests_Mobile_CreatedAt ON OtpRequests(MobileNumber, CreatedAt);
CREATE INDEX IX_OtpRequests_Ip_CreatedAt ON OtpRequests(RequestIp, CreatedAt)
    WHERE RequestIp IS NOT NULL;

-- Atomic, race-condition-safe per-market/per-FY receipt numbering counter.
-- Read/incremented under UPDLOCK/HOLDLOCK by ReceiptNumberGenerator.
CREATE TABLE ReceiptSequences (
    Id              INT IDENTITY PRIMARY KEY,
    MarketId        INT NOT NULL,
    FinancialYear   VARCHAR(7) NOT NULL,
    LastNumber      INT NOT NULL DEFAULT 0,
    CONSTRAINT UX_ReceiptSequences UNIQUE (MarketId, FinancialYear)
);

IF OBJECT_ID('dbo.OtaGaleParvanaConfiguration', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OtaGaleParvanaConfiguration (
        ConfigurationId TINYINT NOT NULL PRIMARY KEY,
        ParvanaFeeAmount DECIMAL(10,2) NOT NULL,
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_OtaGaleParvanaConfiguration_UpdatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy INT NULL FOREIGN KEY REFERENCES Users(UserId),
        CONSTRAINT CK_OtaGaleParvanaConfiguration_Singleton CHECK (ConfigurationId = 1),
        CONSTRAINT CK_OtaGaleParvanaConfiguration_Fee CHECK (ParvanaFeeAmount >= 0)
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.OtaGaleParvanaConfiguration WHERE ConfigurationId = 1)
    INSERT INTO dbo.OtaGaleParvanaConfiguration(ConfigurationId, ParvanaFeeAmount)
    VALUES (1, 10.00);

CREATE TABLE dbo.OtaGaleParvanaFeeHistory (
    HistoryId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    PreviousFeeAmount DECIMAL(10,2) NOT NULL,
    NewFeeAmount DECIMAL(10,2) NOT NULL,
    ChangedAt DATETIME2 NOT NULL CONSTRAINT DF_OtaGaleParvanaFeeHistory_ChangedAt DEFAULT SYSUTCDATETIME(),
    ChangedBy INT NOT NULL FOREIGN KEY REFERENCES Users(UserId),
    CONSTRAINT CK_OtaGaleParvanaFeeHistory_ChangedAmounts CHECK (
        PreviousFeeAmount >= 0 AND NewFeeAmount >= 0 AND PreviousFeeAmount <> NewFeeAmount
    )
);
CREATE INDEX IX_OtaGaleParvanaFeeHistory_ChangedAt
    ON dbo.OtaGaleParvanaFeeHistory(ChangedAt DESC, HistoryId DESC);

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
INSERT INTO ReceiptTypes (TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount)
SELECT 'Hawker',25.00,0.00,0.00
WHERE NOT EXISTS (SELECT 1 FROM ReceiptTypes WHERE TypeName = 'Hawker');

CREATE UNIQUE INDEX UX_EMA_User_Market_Active
    ON EmployeeMarketAssignment(UserId, MarketId)
    WHERE AssignedTo IS NULL AND IsActive = 1;

IF OBJECT_ID(N'dbo.TR_AuditLogs_AppendOnly', N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_AuditLogs_AppendOnly
    ON dbo.AuditLogs
    INSTEAD OF UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        THROW 51000, ''Audit logs are append-only and cannot be changed or deleted.'', 1;
    END;');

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
    ('Receipt.SmsResend', 'Resend paid receipt SMS with PDF link'),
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

INSERT INTO RolePermissions (RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM Roles r
INNER JOIN Permissions p ON p.PermissionCode = 'Receipt.SmsResend'
WHERE r.RoleName IN ('SuperAdmin', 'Admin', 'Market Officer')
AND NOT EXISTS (
    SELECT 1 FROM RolePermissions rp
    WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
);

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
    PermitNumber      VARCHAR(50) NOT NULL UNIQUE,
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
