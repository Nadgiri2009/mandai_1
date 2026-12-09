IF COL_LENGTH(N'dbo.AuditLogs', N'EmployeeId') IS NULL
    ALTER TABLE dbo.AuditLogs ADD EmployeeId INT NULL;
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AuditLogs_Employee'
)
    ALTER TABLE dbo.AuditLogs
    ADD CONSTRAINT FK_AuditLogs_Employee
        FOREIGN KEY (EmployeeId) REFERENCES dbo.Users(EmployeeSerialNo);

IF COL_LENGTH(N'dbo.AuditLogs', N'UserNameSnapshot') IS NULL
    ALTER TABLE dbo.AuditLogs ADD UserNameSnapshot NVARCHAR(150) NULL;
IF COL_LENGTH(N'dbo.AuditLogs', N'UserRoleSnapshot') IS NULL
    ALTER TABLE dbo.AuditLogs ADD UserRoleSnapshot NVARCHAR(100) NULL;
IF COL_LENGTH(N'dbo.AuditLogs', N'ModuleName') IS NULL
    ALTER TABLE dbo.AuditLogs ADD ModuleName NVARCHAR(100) NOT NULL
        CONSTRAINT DF_AuditLogs_ModuleName DEFAULT N'Legacy';
IF COL_LENGTH(N'dbo.AuditLogs', N'PageName') IS NULL
    ALTER TABLE dbo.AuditLogs ADD PageName NVARCHAR(150) NOT NULL
        CONSTRAINT DF_AuditLogs_PageName DEFAULT N'';
IF COL_LENGTH(N'dbo.AuditLogs', N'Description') IS NULL
    ALTER TABLE dbo.AuditLogs ADD Description NVARCHAR(1000) NULL;
IF COL_LENGTH(N'dbo.AuditLogs', N'Success') IS NULL
    ALTER TABLE dbo.AuditLogs ADD Success BIT NOT NULL
        CONSTRAINT DF_AuditLogs_Success DEFAULT 1;
IF COL_LENGTH(N'dbo.AuditLogs', N'FailureReason') IS NULL
    ALTER TABLE dbo.AuditLogs ADD FailureReason NVARCHAR(1000) NULL;
IF COL_LENGTH(N'dbo.AuditLogs', N'DeviceInfo') IS NULL
    ALTER TABLE dbo.AuditLogs ADD DeviceInfo NVARCHAR(500) NULL;

ALTER TABLE dbo.AuditLogs ALTER COLUMN UserId INT NULL;
ALTER TABLE dbo.AuditLogs ALTER COLUMN EntityId VARCHAR(50) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.AuditLogs') AND name=N'IX_AuditLogs_Filter')
    CREATE INDEX IX_AuditLogs_Filter ON dbo.AuditLogs(Timestamp DESC, ModuleName, Action, Success);

IF OBJECT_ID(N'dbo.TR_AuditLogs_AppendOnly', N'TR') IS NULL
    EXEC(N'CREATE TRIGGER dbo.TR_AuditLogs_AppendOnly
    ON dbo.AuditLogs
    INSTEAD OF UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        THROW 51000, ''Audit logs are append-only and cannot be changed or deleted.'', 1;
    END;');
