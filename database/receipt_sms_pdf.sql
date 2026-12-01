IF OBJECT_ID('dbo.ReceiptDownloadTokens', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReceiptDownloadTokens (
        TokenHash VARBINARY(32) NOT NULL PRIMARY KEY,
        ReceiptId BIGINT NOT NULL FOREIGN KEY REFERENCES dbo.Receipts(ReceiptId),
        ExpiresAt DATETIME2 NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        LastDownloadedAt DATETIME2 NULL
    );
    CREATE INDEX IX_ReceiptDownloadTokens_Receipt
        ON dbo.ReceiptDownloadTokens(ReceiptId, ExpiresAt);
END;

IF OBJECT_ID('dbo.ReceiptSmsNotifications', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReceiptSmsNotifications (
        NotificationId BIGINT IDENTITY PRIMARY KEY,
        ReceiptId BIGINT NOT NULL FOREIGN KEY REFERENCES dbo.Receipts(ReceiptId),
        NotificationType VARCHAR(20) NOT NULL,
        MobileNumber VARCHAR(10) NOT NULL,
        Status VARCHAR(20) NOT NULL,
        ProviderResponse NVARCHAR(1000) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        SentAt DATETIME2 NULL,
        CONSTRAINT CK_ReceiptSmsNotifications_Type
            CHECK (NotificationType IN ('Paid', 'Resend')),
        CONSTRAINT CK_ReceiptSmsNotifications_Status
            CHECK (Status IN ('Sending', 'Sent', 'Failed'))
    );
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.ReceiptSmsNotifications')
      AND name = 'UX_ReceiptSmsNotifications_InitialPaid'
)
    CREATE UNIQUE INDEX UX_ReceiptSmsNotifications_InitialPaid
        ON dbo.ReceiptSmsNotifications(ReceiptId)
        WHERE NotificationType = 'Paid';

IF NOT EXISTS (
    SELECT 1 FROM dbo.Permissions WHERE PermissionCode = 'Receipt.SmsResend'
)
    INSERT INTO dbo.Permissions(PermissionCode, PermissionName)
    VALUES('Receipt.SmsResend', 'Resend paid receipt SMS with PDF link');

INSERT INTO dbo.RolePermissions(RoleId, PermissionId)
SELECT r.RoleId, p.PermissionId
FROM dbo.Roles r
CROSS JOIN dbo.Permissions p
WHERE r.RoleName IN ('SuperAdmin', 'Admin', 'Market Officer')
  AND p.PermissionCode = 'Receipt.SmsResend'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.RolePermissions rp
      WHERE rp.RoleId = r.RoleId AND rp.PermissionId = p.PermissionId
  );
