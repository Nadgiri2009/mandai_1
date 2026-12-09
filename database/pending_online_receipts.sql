IF OBJECT_ID(N'dbo.PendingReceiptPayments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PendingReceiptPayments (
        OrderId             VARCHAR(100) NOT NULL PRIMARY KEY,
        UserId              INT NOT NULL FOREIGN KEY REFERENCES dbo.Users(UserId),
        ReceiptDataJson     NVARCHAR(MAX) NOT NULL,
        Status              VARCHAR(20) NOT NULL CONSTRAINT DF_PendingReceiptPayments_Status DEFAULT 'Pending',
        ReceiptId           BIGINT NULL FOREIGN KEY REFERENCES dbo.Receipts(ReceiptId),
        CreatedAt           DATETIME2 NOT NULL CONSTRAINT DF_PendingReceiptPayments_CreatedAt DEFAULT SYSUTCDATETIME(),
        CompletedAt         DATETIME2 NULL
    );
END;
