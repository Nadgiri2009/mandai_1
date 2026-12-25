SET XACT_ABORT ON;

IF DB_NAME()<>N'MandaiSystemDb'
    THROW 51030, 'This migration is restricted to MandaiSystemDb.', 1;

IF OBJECT_ID(N'dbo.PropertyDetails', N'U') IS NULL
    THROW 51031, 'dbo.PropertyDetails is required before this migration can run.', 1;
IF OBJECT_ID(N'dbo.New_Receipts', N'U') IS NULL
    THROW 51032, 'dbo.New_Receipts is required before this migration can run.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.PropertyDetails', N'GaleLocation') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD GaleLocation NVARCHAR(200) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'GaleOwner') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD GaleOwner NVARCHAR(150) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'OwnerAddress') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD OwnerAddress NVARCHAR(500) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'OwnerMobileNumber') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD OwnerMobileNumber VARCHAR(10) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'GSTRegistered') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD GSTRegistered BIT NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'GSTIN') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD GSTIN VARCHAR(15) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'BankAccountNumber') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD BankAccountNumber VARCHAR(18) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'AccountHolderName') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD AccountHolderName NVARCHAR(150) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'IFSCCode') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD IFSCCode VARCHAR(11) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'Branch') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD Branch NVARCHAR(150) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'OwnerPermanentLocation') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD OwnerPermanentLocation NVARCHAR(500) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'RentType') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD RentType VARCHAR(10) NULL;
    IF COL_LENGTH(N'dbo.PropertyDetails', N'RentAmount') IS NULL
        ALTER TABLE dbo.PropertyDetails ADD RentAmount DECIMAL(12,2) NULL;

    IF OBJECT_ID(N'dbo.CK_PropertyDetails_GSTRegistration', N'C') IS NULL
        EXEC(N'ALTER TABLE dbo.PropertyDetails WITH CHECK
              ADD CONSTRAINT CK_PropertyDetails_GSTRegistration CHECK
              (
                  GSTRegistered IS NULL
                  OR (GSTRegistered=0 AND NULLIF(LTRIM(RTRIM(GSTIN)), '''') IS NULL)
                  OR (GSTRegistered=1 AND NULLIF(LTRIM(RTRIM(GSTIN)), '''') IS NOT NULL)
              )');

    IF OBJECT_ID(N'dbo.CK_PropertyDetails_RentTypeAmount', N'C') IS NULL
        EXEC(N'ALTER TABLE dbo.PropertyDetails WITH CHECK
              ADD CONSTRAINT CK_PropertyDetails_RentTypeAmount CHECK
              (
                  (RentType IS NULL AND RentAmount IS NULL)
                  OR (RentType IN (''Monthly'',''Yearly'') AND RentAmount IS NOT NULL AND RentAmount>=0)
              )');

    IF COL_LENGTH(N'dbo.New_Receipts', N'GaleNoSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD GaleNoSnapshot NVARCHAR(50) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'GaleLocationSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD GaleLocationSnapshot NVARCHAR(200) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'GaleOwnerSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD GaleOwnerSnapshot NVARCHAR(150) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'OwnerAddressSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD OwnerAddressSnapshot NVARCHAR(500) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'OwnerMobileNumberSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD OwnerMobileNumberSnapshot VARCHAR(10) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'GSTRegisteredSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD GSTRegisteredSnapshot BIT NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'GSTINSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD GSTINSnapshot VARCHAR(15) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'RentTypeSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD RentTypeSnapshot VARCHAR(10) NULL;
    IF COL_LENGTH(N'dbo.New_Receipts', N'RentAmountSnapshot') IS NULL
        ALTER TABLE dbo.New_Receipts ADD RentAmountSnapshot DECIMAL(12,2) NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
