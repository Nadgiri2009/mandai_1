SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.PethMaster', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.PethMaster (
            PethId INT IDENTITY(1,1) PRIMARY KEY,
            MarketId INT NULL,
            ExternalPethId INT NOT NULL,
            PethName NVARCHAR(150) NOT NULL,
            PethNameMr NVARCHAR(150) NOT NULL,
            PethNameEn NVARCHAR(150) NOT NULL,
            IsActive BIT NOT NULL CONSTRAINT DF_PethMaster_IsActive DEFAULT 1,
            CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_PethMaster_CreatedAt DEFAULT SYSUTCDATETIME(),
            UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_PethMaster_UpdatedAt DEFAULT SYSUTCDATETIME(),
            CONSTRAINT FK_PethMaster_Markets FOREIGN KEY (MarketId) REFERENCES dbo.Markets(MarketId),
            CONSTRAINT UQ_PethMaster_ExternalId UNIQUE (ExternalPethId)
        );
    END
    ELSE
    BEGIN
        IF COL_LENGTH(N'dbo.PethMaster', N'PethId') IS NULL
            THROW 51010, 'Existing PethMaster is missing PethId; migrate it manually before continuing.', 1;

        IF COL_LENGTH(N'dbo.PethMaster', N'MarketId') IS NULL
            ALTER TABLE dbo.PethMaster ADD MarketId INT NULL;
        IF COL_LENGTH(N'dbo.PethMaster', N'ExternalPethId') IS NULL
            ALTER TABLE dbo.PethMaster ADD ExternalPethId INT NULL;
        IF COL_LENGTH(N'dbo.PethMaster', N'PethName') IS NULL
            ALTER TABLE dbo.PethMaster ADD PethName NVARCHAR(150) NULL;
        IF COL_LENGTH(N'dbo.PethMaster', N'PethNameMr') IS NULL
            ALTER TABLE dbo.PethMaster ADD PethNameMr NVARCHAR(150) NULL;
        IF COL_LENGTH(N'dbo.PethMaster', N'PethNameEn') IS NULL
            ALTER TABLE dbo.PethMaster ADD PethNameEn NVARCHAR(150) NULL;
        IF COL_LENGTH(N'dbo.PethMaster', N'IsActive') IS NULL
            ALTER TABLE dbo.PethMaster ADD IsActive BIT NOT NULL
                CONSTRAINT DF_PethMaster_IsActive_Compat DEFAULT 1;
        IF COL_LENGTH(N'dbo.PethMaster', N'CreatedAt') IS NULL
            ALTER TABLE dbo.PethMaster ADD CreatedAt DATETIME2 NOT NULL
                CONSTRAINT DF_PethMaster_CreatedAt_Compat DEFAULT SYSUTCDATETIME();
        IF COL_LENGTH(N'dbo.PethMaster', N'UpdatedAt') IS NULL
            ALTER TABLE dbo.PethMaster ADD UpdatedAt DATETIME2 NOT NULL
                CONSTRAINT DF_PethMaster_UpdatedAt_Compat DEFAULT SYSUTCDATETIME();

        EXEC(N'UPDATE dbo.PethMaster
               SET ExternalPethId=COALESCE(ExternalPethId,PethId)
               WHERE ExternalPethId IS NULL');

        IF COL_LENGTH(N'dbo.PethMaster', N'PethName') IS NOT NULL
        BEGIN
            EXEC(N'UPDATE dbo.PethMaster
                   SET PethNameMr=COALESCE(NULLIF(LTRIM(RTRIM(PethNameMr)),N''''),LTRIM(RTRIM(PethName))),
                       PethNameEn=COALESCE(NULLIF(LTRIM(RTRIM(PethNameEn)),N''''),LTRIM(RTRIM(PethName)))
                   WHERE NULLIF(LTRIM(RTRIM(PethNameMr)),N'''') IS NULL
                      OR NULLIF(LTRIM(RTRIM(PethNameEn)),N'''') IS NULL');
            EXEC(N'UPDATE dbo.PethMaster
                   SET PethName=COALESCE(NULLIF(LTRIM(RTRIM(PethName)),N''''),NULLIF(LTRIM(RTRIM(PethNameEn)),N''''),LTRIM(RTRIM(PethNameMr)))
                   WHERE NULLIF(LTRIM(RTRIM(PethName)),N'''') IS NULL');
        END;

        IF EXISTS (
            SELECT 1 FROM dbo.PethMaster
            WHERE ExternalPethId IS NULL
               OR NULLIF(LTRIM(RTRIM(PethName)),N'') IS NULL
               OR NULLIF(LTRIM(RTRIM(PethNameMr)),N'') IS NULL
               OR NULLIF(LTRIM(RTRIM(PethNameEn)),N'') IS NULL
        )
            THROW 51011, 'Existing PethMaster rows need real source IDs and names before migration.', 1;

        IF EXISTS (
            SELECT 1 FROM dbo.PethMaster
            WHERE LEN(PethName) > 150 OR LEN(PethNameMr) > 150 OR LEN(PethNameEn) > 150
        )
            THROW 51012, 'Existing Peth names exceed the supported 150-character limit; migrate them manually.', 1;

        IF EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id=OBJECT_ID(N'dbo.PethMaster')
              AND name=N'MarketId'
              AND TYPE_NAME(user_type_id)<>N'int'
        )
            THROW 51013, 'Existing PethMaster.MarketId must be an integer before migration.', 1;

        IF EXISTS (
            SELECT 1 FROM sys.key_constraints
            WHERE parent_object_id=OBJECT_ID(N'dbo.PethMaster')
              AND name=N'UQ_PethMaster_Market_Name'
        )
            ALTER TABLE dbo.PethMaster DROP CONSTRAINT UQ_PethMaster_Market_Name;
        ELSE IF EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id=OBJECT_ID(N'dbo.PethMaster')
              AND name=N'UQ_PethMaster_Market_Name'
        )
            DROP INDEX UQ_PethMaster_Market_Name ON dbo.PethMaster;

        IF EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id=OBJECT_ID(N'dbo.PethMaster')
              AND name=N'MarketId'
              AND is_nullable=0
        )
        BEGIN
            DECLARE @PethMarketForeignKey sysname;
            DECLARE @PethMarketForeignKeySql nvarchar(500);
            SELECT TOP (1) @PethMarketForeignKey=fk.name
            FROM sys.foreign_keys fk
            INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id
            INNER JOIN sys.columns c ON c.object_id=fkc.parent_object_id
                AND c.column_id=fkc.parent_column_id
            WHERE fk.parent_object_id=OBJECT_ID(N'dbo.PethMaster')
              AND c.name=N'MarketId';
            IF @PethMarketForeignKey IS NOT NULL
            BEGIN
                SET @PethMarketForeignKeySql=N'ALTER TABLE dbo.PethMaster DROP CONSTRAINT '
                    + QUOTENAME(@PethMarketForeignKey);
                EXEC sp_executesql @PethMarketForeignKeySql;
            END;

            ALTER TABLE dbo.PethMaster ALTER COLUMN MarketId INT NULL;
        END;

        ALTER TABLE dbo.PethMaster ALTER COLUMN PethName NVARCHAR(150) NOT NULL;

        ALTER TABLE dbo.PethMaster ALTER COLUMN ExternalPethId INT NOT NULL;
        ALTER TABLE dbo.PethMaster ALTER COLUMN PethNameMr NVARCHAR(150) NOT NULL;
        ALTER TABLE dbo.PethMaster ALTER COLUMN PethNameEn NVARCHAR(150) NOT NULL;

        IF NOT EXISTS (
            SELECT 1
            FROM sys.foreign_keys fk
            INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id
            INNER JOIN sys.columns c ON c.object_id=fkc.parent_object_id
                AND c.column_id=fkc.parent_column_id
            WHERE fk.parent_object_id=OBJECT_ID(N'dbo.PethMaster')
              AND fk.referenced_object_id=OBJECT_ID(N'dbo.Markets')
              AND c.name=N'MarketId'
        )
            ALTER TABLE dbo.PethMaster
            ADD CONSTRAINT FK_PethMaster_Markets FOREIGN KEY (MarketId)
                REFERENCES dbo.Markets(MarketId);

        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id=OBJECT_ID(N'dbo.PethMaster')
              AND name=N'UQ_PethMaster_ExternalId'
        )
            ALTER TABLE dbo.PethMaster
            ADD CONSTRAINT UQ_PethMaster_ExternalId UNIQUE (ExternalPethId);
    END;

    IF OBJECT_ID(N'dbo.ZoneMaster', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ZoneMaster (
            ZoneId INT IDENTITY(1,1) PRIMARY KEY,
            ZoneCode VARCHAR(30) NULL,
            ZoneName NVARCHAR(150) NOT NULL,
            ZoneNameMr NVARCHAR(150) NULL,
            IsActive BIT NOT NULL CONSTRAINT DF_ZoneMaster_IsActive DEFAULT 1,
            CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ZoneMaster_CreatedAt DEFAULT SYSUTCDATETIME(),
            UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_ZoneMaster_UpdatedAt DEFAULT SYSUTCDATETIME(),
            CONSTRAINT UQ_ZoneMaster_Name UNIQUE (ZoneName)
        );
    END;

    IF OBJECT_ID(N'dbo.GaleOtaCustomerMaster', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.GaleOtaCustomerMaster (
            CustomerMasterId INT IDENTITY(1,1) PRIMARY KEY,
            SourceType VARCHAR(10) NOT NULL,
            PTNNumber NVARCHAR(30) NULL,
            GaleOtaNumber NVARCHAR(30) NULL,
            FirstNameMr NVARCHAR(150) NULL,
            MiddleNameMr NVARCHAR(150) NULL,
            LastNameMr NVARCHAR(150) NULL,
            BusinessType NVARCHAR(150) NULL,
            IsActive BIT NOT NULL CONSTRAINT DF_GaleOtaCustomerMaster_IsActive DEFAULT 1,
            CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_GaleOtaCustomerMaster_CreatedAt DEFAULT SYSUTCDATETIME(),
            UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_GaleOtaCustomerMaster_UpdatedAt DEFAULT SYSUTCDATETIME(),
            CONSTRAINT CK_GaleOtaCustomerMaster_Source CHECK (SourceType IN ('Gale','Ota'))
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.GaleOtaCustomerMaster')
          AND name=N'IX_GaleOtaCustomerMaster_PTN'
    )
        CREATE INDEX IX_GaleOtaCustomerMaster_PTN
            ON dbo.GaleOtaCustomerMaster(PTNNumber)
            INCLUDE (SourceType, GaleOtaNumber);

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.GaleOtaCustomerMaster')
          AND name=N'UX_GaleOtaCustomerMaster_OtaNumber'
    )
        CREATE UNIQUE INDEX UX_GaleOtaCustomerMaster_OtaNumber
            ON dbo.GaleOtaCustomerMaster(GaleOtaNumber)
            WHERE SourceType='Ota' AND GaleOtaNumber IS NOT NULL;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.GaleOtaCustomerMaster')
          AND name=N'UX_GaleOtaCustomerMaster_GalePtn'
    )
        CREATE UNIQUE INDEX UX_GaleOtaCustomerMaster_GalePtn
            ON dbo.GaleOtaCustomerMaster(PTNNumber)
            WHERE SourceType='Gale' AND PTNNumber IS NOT NULL;

    IF COL_LENGTH(N'dbo.Receipts', N'PethId') IS NULL
        ALTER TABLE dbo.Receipts ADD PethId INT NULL;
    IF COL_LENGTH(N'dbo.Receipts', N'ZoneId') IS NULL
        ALTER TABLE dbo.Receipts ADD ZoneId INT NULL;

    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys
        WHERE parent_object_id=OBJECT_ID(N'dbo.Receipts')
          AND name=N'FK_Receipts_PethMaster'
    )
        ALTER TABLE dbo.Receipts
        ADD CONSTRAINT FK_Receipts_PethMaster FOREIGN KEY(PethId)
            REFERENCES dbo.PethMaster(PethId);

    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys
        WHERE parent_object_id=OBJECT_ID(N'dbo.Receipts')
          AND name=N'FK_Receipts_ZoneMaster'
    )
        ALTER TABLE dbo.Receipts
        ADD CONSTRAINT FK_Receipts_ZoneMaster FOREIGN KEY(ZoneId)
            REFERENCES dbo.ZoneMaster(ZoneId);

    IF OBJECT_ID(N'dbo.MasterImportHistory', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.MasterImportHistory (
            ImportId BIGINT IDENTITY(1,1) PRIMARY KEY,
            MasterType VARCHAR(20) NOT NULL,
            FileName NVARCHAR(260) NOT NULL,
            ImportedBy INT NULL FOREIGN KEY REFERENCES dbo.Users(UserId),
            ImportedAt DATETIME2 NOT NULL CONSTRAINT DF_MasterImportHistory_ImportedAt DEFAULT SYSUTCDATETIME(),
            TotalCount INT NOT NULL,
            ValidCount INT NOT NULL,
            InvalidCount INT NOT NULL,
            DuplicateCount INT NOT NULL,
            InsertedCount INT NOT NULL,
            UpdatedCount INT NOT NULL,
            UnchangedCount INT NOT NULL,
            Status VARCHAR(20) NOT NULL,
            ReportJson NVARCHAR(MAX) NULL,
            CONSTRAINT CK_MasterImportHistory_MasterType
                CHECK (MasterType IN ('Peth','Gale','Ota','Zone')),
            CONSTRAINT CK_MasterImportHistory_Status
                CHECK (Status IN ('Preview','Committed','Cancelled','Failed'))
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
