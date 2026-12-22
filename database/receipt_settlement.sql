IF OBJECT_ID(N'dbo.ReceiptSettlement', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReceiptSettlement
    (
        ReceiptId BIGINT NOT NULL
            CONSTRAINT PK_ReceiptSettlement PRIMARY KEY
            CONSTRAINT FK_ReceiptSettlement_Receipts
                REFERENCES dbo.Receipts(ReceiptId),
        CustomerId INT NOT NULL
            CONSTRAINT FK_ReceiptSettlement_Customers
                REFERENCES dbo.Customers(CustomerId),
        PropertyId INT NOT NULL
            CONSTRAINT FK_ReceiptSettlement_Properties
                REFERENCES dbo.PropertyDetails(PropertyId),
        PethId INT NULL
            CONSTRAINT FK_ReceiptSettlement_PethMaster
                REFERENCES dbo.PethMaster(PethId),
        PethNameSnapshot NVARCHAR(150) NULL,
        PreviousPendingAmount DECIMAL(18,2) NOT NULL,
        CurrentAmount DECIMAL(18,2) NOT NULL,
        TotalPayableAmount DECIMAL(18,2) NOT NULL,
        AmountReceived DECIMAL(18,2) NOT NULL,
        RemainingPendingAmount DECIMAL(18,2) NOT NULL,
        CreatedAt DATETIME2 NOT NULL
            CONSTRAINT DF_ReceiptSettlement_CreatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2 NOT NULL
            CONSTRAINT DF_ReceiptSettlement_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_ReceiptSettlement_Amounts CHECK
        (
            PreviousPendingAmount >= 0 AND
            CurrentAmount >= 0 AND
            TotalPayableAmount = PreviousPendingAmount + CurrentAmount AND
            AmountReceived >= 0 AND
            RemainingPendingAmount >= 0 AND
            TotalPayableAmount = AmountReceived + RemainingPendingAmount
        )
    );
END;

IF OBJECT_ID(N'dbo.ReceiptSettlement', N'U') IS NOT NULL
   AND NOT EXISTS
   (
       SELECT 1
       FROM sys.indexes
       WHERE object_id = OBJECT_ID(N'dbo.ReceiptSettlement')
         AND name = N'IX_ReceiptSettlement_PropertyBalance'
   )
BEGIN
    CREATE INDEX IX_ReceiptSettlement_PropertyBalance
        ON dbo.ReceiptSettlement(PropertyId, RemainingPendingAmount);
END;
