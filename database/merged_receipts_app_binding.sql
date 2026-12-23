SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF DB_NAME()<>N'MandaiSystemDb'
        THROW 51004, 'This migration is restricted to MandaiSystemDb.', 1;

    IF OBJECT_ID(N'dbo.New_Receipts', N'U') IS NULL
        THROW 51000, 'dbo.New_Receipts is required before this migration can run.', 1;

    IF COL_LENGTH(N'dbo.New_Receipts', N'VerificationTokenHash') IS NULL
        ALTER TABLE dbo.New_Receipts ADD VerificationTokenHash VARBINARY(32) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'VerificationTokenCreatedAt') IS NULL
        ALTER TABLE dbo.New_Receipts ADD VerificationTokenCreatedAt DATETIME2 NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'VerificationRevokedAt') IS NULL
        ALTER TABLE dbo.New_Receipts ADD VerificationRevokedAt DATETIME2 NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'VerificationRevokedBy') IS NULL
        ALTER TABLE dbo.New_Receipts ADD VerificationRevokedBy INT NULL;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.New_Receipts')
          AND name=N'UX_New_Receipts_DownloadTokenHash'
    )
        EXEC(N'CREATE UNIQUE INDEX UX_New_Receipts_DownloadTokenHash
              ON dbo.New_Receipts(TokenHash)
              WHERE TokenHash IS NOT NULL;');

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.New_Receipts')
          AND name=N'UX_New_Receipts_VerificationTokenHash'
    )
        EXEC(N'CREATE UNIQUE INDEX UX_New_Receipts_VerificationTokenHash
              ON dbo.New_Receipts(VerificationTokenHash)
              WHERE VerificationTokenHash IS NOT NULL;');

    IF EXISTS (
        SELECT 1
        FROM dbo.Receipts s
        INNER JOIN dbo.New_Receipts t ON t.ReceiptId=s.ReceiptId
        WHERE t.ReceiptNumber<>s.ReceiptNumber
           OR t.TotalAmount<>s.TotalAmount
           OR t.Status<>s.Status
    )
        THROW 51001, 'A target receipt ID conflicts with different source receipt data; no rows were copied.', 1;

    SET IDENTITY_INSERT dbo.New_Receipts ON;

    INSERT INTO dbo.New_Receipts
    (
        ReceiptId,ReceiptNumber,MarketId,ReceiptTypeId,CustomerId,PropertyId,EmployeeUserId,
        IssueDate,FinancialYear,BaseAmount,BaseAmountOverrideReason,CGSTAmount,SGSTAmount,
        ParvanaFeeAmount,TotalAmount,AmountInWords,PaymentMode,Status,VoidReason,VoidedBy,
        CreditNoteRefId,CreatedAt,UpdatedAt,FeriParvanaPermitId,DepartmentId,AccountHeadId,
        ApplicantAddress,IdempotencyKey,CustomerCreatedForPayment,PropertyCreatedForPayment,
        DeletedAt,IsDeleted,PethId,ZoneId,MarketLastNumber,ReceiptDetailId,Particulars,DetailAmount,
        TokenCreatedAt,SettlementCreatedAt,SettlementUpdatedAt,SmsCreatedAt,IsReceiptTypeActive
    )
    SELECT
        s.ReceiptId,s.ReceiptNumber,s.MarketId,s.ReceiptTypeId,s.CustomerId,s.PropertyId,s.EmployeeUserId,
        s.IssueDate,s.FinancialYear,s.BaseAmount,s.BaseAmountOverrideReason,s.CGSTAmount,s.SGSTAmount,
        s.ParvanaFeeAmount,s.TotalAmount,s.AmountInWords,s.PaymentMode,s.Status,s.VoidReason,s.VoidedBy,
        s.CreditNoteRefId,s.CreatedAt,s.UpdatedAt,s.FeriParvanaPermitId,s.DepartmentId,s.AccountHeadId,
        s.ApplicantAddress,s.IdempotencyKey,s.CustomerCreatedForPayment,s.PropertyCreatedForPayment,
        s.DeletedAt,s.IsDeleted,s.PethId,s.ZoneId,
        CASE WHEN s.ReceiptNumber LIKE '[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9][0-9][0-9]'
             THEN TRY_CONVERT(INT,RIGHT(s.ReceiptNumber,4)) ELSE NULL END,
        NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL
    FROM dbo.Receipts s
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.New_Receipts t WHERE t.ReceiptId=s.ReceiptId
    );

    SET IDENTITY_INSERT dbo.New_Receipts OFF;

    IF EXISTS (
        SELECT ReceiptId,ReceiptNumber,MarketId,ReceiptTypeId,CustomerId,PropertyId,EmployeeUserId,
               IssueDate,FinancialYear,BaseAmount,BaseAmountOverrideReason,CGSTAmount,SGSTAmount,
               ParvanaFeeAmount,TotalAmount,AmountInWords,PaymentMode,Status,VoidReason,VoidedBy,
               CreditNoteRefId,CreatedAt,UpdatedAt,FeriParvanaPermitId,DepartmentId,AccountHeadId,
               ApplicantAddress,IdempotencyKey,CustomerCreatedForPayment,PropertyCreatedForPayment,
               DeletedAt,IsDeleted,PethId,ZoneId
        FROM dbo.Receipts
        EXCEPT
        SELECT s.ReceiptId,t.ReceiptNumber,t.MarketId,t.ReceiptTypeId,t.CustomerId,t.PropertyId,t.EmployeeUserId,
               t.IssueDate,t.FinancialYear,t.BaseAmount,t.BaseAmountOverrideReason,t.CGSTAmount,t.SGSTAmount,
               t.ParvanaFeeAmount,t.TotalAmount,t.AmountInWords,t.PaymentMode,t.Status,t.VoidReason,t.VoidedBy,
               t.CreditNoteRefId,t.CreatedAt,t.UpdatedAt,t.FeriParvanaPermitId,t.DepartmentId,t.AccountHeadId,
               t.ApplicantAddress,t.IdempotencyKey,t.CustomerCreatedForPayment,t.PropertyCreatedForPayment,
               t.DeletedAt,t.IsDeleted,t.PethId,t.ZoneId
        FROM dbo.New_Receipts t
        INNER JOIN dbo.Receipts s ON s.ReceiptId=t.ReceiptId
    )
        THROW 51002, 'Receipt header reconciliation failed; the transaction has been rolled back.', 1;

    IF EXISTS (
        SELECT t.ReceiptId,t.ReceiptNumber,t.MarketId,t.ReceiptTypeId,t.CustomerId,t.PropertyId,t.EmployeeUserId,
               t.IssueDate,t.FinancialYear,t.BaseAmount,t.BaseAmountOverrideReason,t.CGSTAmount,t.SGSTAmount,
               t.ParvanaFeeAmount,t.TotalAmount,t.AmountInWords,t.PaymentMode,t.Status,t.VoidReason,t.VoidedBy,
               t.CreditNoteRefId,t.CreatedAt,t.UpdatedAt,t.FeriParvanaPermitId,t.DepartmentId,t.AccountHeadId,
               t.ApplicantAddress,t.IdempotencyKey,t.CustomerCreatedForPayment,t.PropertyCreatedForPayment,
               t.DeletedAt,t.IsDeleted,t.PethId,t.ZoneId
        FROM dbo.New_Receipts t
        INNER JOIN dbo.Receipts s ON s.ReceiptId=t.ReceiptId
        EXCEPT
        SELECT s.ReceiptId,s.ReceiptNumber,s.MarketId,s.ReceiptTypeId,s.CustomerId,s.PropertyId,s.EmployeeUserId,
               s.IssueDate,s.FinancialYear,s.BaseAmount,s.BaseAmountOverrideReason,s.CGSTAmount,s.SGSTAmount,
               s.ParvanaFeeAmount,s.TotalAmount,s.AmountInWords,s.PaymentMode,s.Status,s.VoidReason,s.VoidedBy,
               s.CreditNoteRefId,s.CreatedAt,s.UpdatedAt,s.FeriParvanaPermitId,s.DepartmentId,s.AccountHeadId,
               s.ApplicantAddress,s.IdempotencyKey,s.CustomerCreatedForPayment,s.PropertyCreatedForPayment,
               s.DeletedAt,s.IsDeleted,s.PethId,s.ZoneId
        FROM dbo.Receipts s
    )
        THROW 51003, 'Receipt header reconciliation found target-only differences; the transaction has been rolled back.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    BEGIN TRY
        SET IDENTITY_INSERT dbo.New_Receipts OFF;
    END TRY
    BEGIN CATCH
    END CATCH;

    IF @@TRANCOUNT>0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
