IF NOT EXISTS (
    SELECT 1
    FROM dbo.ReceiptTypes
    WHERE LOWER(LTRIM(RTRIM(TypeName))) = 'hawker'
)
BEGIN
    INSERT INTO dbo.ReceiptTypes
        (TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount)
    VALUES
        (N'Hawker',1,25.00,0.00,0.00);
END
ELSE
BEGIN
    UPDATE dbo.ReceiptTypes
    SET FixedBaseAmount=COALESCE(FixedBaseAmount,25.00),
        FixedCGSTAmount=0.00,
        FixedSGSTAmount=0.00
    WHERE LOWER(LTRIM(RTRIM(TypeName)))='hawker';
END;

IF OBJECT_ID(N'dbo.ReceiptVerificationTokens',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReceiptVerificationTokens
    (
        TokenHash VARBINARY(32) NOT NULL
            CONSTRAINT PK_ReceiptVerificationTokens PRIMARY KEY,
        ReceiptId BIGINT NOT NULL
            CONSTRAINT FK_ReceiptVerificationTokens_Receipts
                REFERENCES dbo.Receipts(ReceiptId),
        CreatedAt DATETIME2 NOT NULL
            CONSTRAINT DF_ReceiptVerificationTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
        RevokedAt DATETIME2 NULL,
        RevokedBy INT NULL
            CONSTRAINT FK_ReceiptVerificationTokens_Users
                REFERENCES dbo.Users(UserId)
    );

END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id=OBJECT_ID(N'dbo.ReceiptVerificationTokens')
      AND name=N'IX_ReceiptVerificationTokens_Receipt'
)
    CREATE INDEX IX_ReceiptVerificationTokens_Receipt
        ON dbo.ReceiptVerificationTokens(ReceiptId,RevokedAt);
