SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF DB_NAME()<>N'MandaiSystemDb'
        THROW 51010, 'This migration is restricted to MandaiSystemDb.', 1;

    IF OBJECT_ID(N'dbo.New_Receipts', N'U') IS NULL
        THROW 51011, 'dbo.New_Receipts is required before this migration can run.', 1;
    IF OBJECT_ID(N'dbo.Payment', N'U') IS NULL
        THROW 51012, 'dbo.Payment is required before this migration can run.', 1;

    IF COL_LENGTH(N'dbo.New_Receipts', N'PTNNumber') IS NULL
        ALTER TABLE dbo.New_Receipts ADD PTNNumber NVARCHAR(30) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'PreviousAmountPaid') IS NULL
        ALTER TABLE dbo.New_Receipts ADD PreviousAmountPaid DECIMAL(18,2) NULL;

    IF EXISTS (
        SELECT IdempotencyKey
        FROM dbo.New_Receipts
        WHERE IdempotencyKey IS NOT NULL
        GROUP BY IdempotencyKey
        HAVING COUNT(*)>1
    )
        THROW 51013, 'Duplicate New_Receipts idempotency keys prevent safe duplicate protection.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.New_Receipts')
          AND name=N'UX_New_Receipts_IdempotencyKey'
    )
        CREATE UNIQUE INDEX UX_New_Receipts_IdempotencyKey
            ON dbo.New_Receipts(IdempotencyKey)
            WHERE IdempotencyKey IS NOT NULL;

    IF EXISTS (
        SELECT TransactionReference
        FROM dbo.Payment
        WHERE RecordType='PendingReceiptPayment'
          AND Status='Pending'
          AND TransactionReference IS NOT NULL
        GROUP BY TransactionReference
        HAVING COUNT(*)>1
    )
        THROW 51014, 'Duplicate pending payment idempotency keys prevent safe duplicate protection.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.Payment')
          AND name=N'UX_Payment_PendingReceipt_IdempotencyKey'
    )
        CREATE UNIQUE INDEX UX_Payment_PendingReceipt_IdempotencyKey
            ON dbo.Payment(TransactionReference)
            WHERE RecordType='PendingReceiptPayment'
              AND Status='Pending'
              AND TransactionReference IS NOT NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
