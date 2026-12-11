IF COL_LENGTH(N'dbo.OtpRequests', N'CreatedAt') IS NULL
    ALTER TABLE dbo.OtpRequests ADD CreatedAt DATETIME2 NOT NULL
        CONSTRAINT DF_OtpRequests_CreatedAt DEFAULT SYSUTCDATETIME() WITH VALUES;

IF COL_LENGTH(N'dbo.OtpRequests', N'RequestIp') IS NULL
    ALTER TABLE dbo.OtpRequests ADD RequestIp VARCHAR(45) NULL;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.OtpRequests')
      AND name = N'IX_OtpRequests_Mobile_CreatedAt'
)
    EXEC(N'CREATE INDEX IX_OtpRequests_Mobile_CreatedAt
        ON dbo.OtpRequests(MobileNumber, CreatedAt);');

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.OtpRequests')
      AND name = N'IX_OtpRequests_Ip_CreatedAt'
)
    EXEC(N'CREATE INDEX IX_OtpRequests_Ip_CreatedAt
        ON dbo.OtpRequests(RequestIp, CreatedAt)
        WHERE RequestIp IS NOT NULL;');
