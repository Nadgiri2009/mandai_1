SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.MasterImportHistory', N'U') IS NULL
        THROW 51020, 'Run database/peth_gale_ota_masters.sql before this migration.', 1;

    IF COL_LENGTH(N'dbo.MasterImportHistory', N'SourceHash') IS NULL
        ALTER TABLE dbo.MasterImportHistory ADD SourceHash BINARY(32) NULL;

    IF OBJECT_ID(N'dbo.CK_MasterImportHistory_MasterType', N'C') IS NULL
       OR OBJECT_DEFINITION(OBJECT_ID(N'dbo.CK_MasterImportHistory_MasterType')) NOT LIKE N'%Market2%'
    BEGIN
        IF OBJECT_ID(N'dbo.CK_MasterImportHistory_MasterType', N'C') IS NOT NULL
            ALTER TABLE dbo.MasterImportHistory
                DROP CONSTRAINT CK_MasterImportHistory_MasterType;
        ALTER TABLE dbo.MasterImportHistory
            ADD CONSTRAINT CK_MasterImportHistory_MasterType
            CHECK (MasterType IN ('Peth', 'Ota', 'Gale', 'Zone', 'Market2'));
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.MasterImportHistory')
          AND name = N'UX_MasterImportHistory_Market2_SourceHash'
    )
        CREATE UNIQUE INDEX UX_MasterImportHistory_Market2_SourceHash
            ON dbo.MasterImportHistory(SourceHash)
            WHERE MasterType = 'Market2'
              AND Status = 'Committed'
              AND SourceHash IS NOT NULL;

    IF OBJECT_ID(N'dbo.Market2MasterRecords', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Market2MasterRecords (
            Market2RecordId BIGINT IDENTITY(1,1) NOT NULL
                CONSTRAINT PK_Market2MasterRecords PRIMARY KEY,
            ImportId BIGINT NOT NULL,
            SourceSheet NVARCHAR(32) NOT NULL,
            ExcelRowNumber INT NOT NULL,
            RecordKind VARCHAR(20) NOT NULL,
            SourceId NVARCHAR(60) NULL,
            SrNo NVARCHAR(60) NULL,
            MandaiCode NVARCHAR(60) NULL,
            GalaOteNumber NVARCHAR(60) NULL,
            PTNNumber NVARCHAR(60) NULL,
            FirstNameMr NVARCHAR(150) NULL,
            MiddleNameMr NVARCHAR(150) NULL,
            LastNameMr NVARCHAR(150) NULL,
            BusinessType NVARCHAR(150) NULL,
            MonthlyRent DECIMAL(18,2) NULL,
            PreviousRent DECIMAL(18,2) NULL,
            PreviousCst DECIMAL(18,2) NULL,
            PreviousGst DECIMAL(18,2) NULL,
            PreviousParvanaFee DECIMAL(18,2) NULL,
            PreviousSevakar DECIMAL(18,2) NULL,
            PreviousTotal DECIMAL(18,2) NULL,
            CurrentRent DECIMAL(18,2) NULL,
            CurrentCst DECIMAL(18,2) NULL,
            CurrentGst DECIMAL(18,2) NULL,
            CurrentParvanaFee DECIMAL(18,2) NULL,
            CurrentSevakar DECIMAL(18,2) NULL,
            CurrentTotal DECIMAL(18,2) NULL,
            GalaArea DECIMAL(18,4) NULL,
            GalaAreaUnit NVARCHAR(60) NULL,
            RawDataJson NVARCHAR(MAX) NOT NULL,
            CONSTRAINT FK_Market2MasterRecords_ImportHistory
                FOREIGN KEY (ImportId) REFERENCES dbo.MasterImportHistory(ImportId),
            CONSTRAINT CK_Market2MasterRecords_RecordKind
                CHECK (RecordKind IN ('Gale', 'Ota', 'Khulijaga', 'LegacyReceipt', 'Raw')),
            CONSTRAINT CK_Market2MasterRecords_ExcelRow
                CHECK (ExcelRowNumber > 0),
            CONSTRAINT CK_Market2MasterRecords_RawJson
                CHECK (ISJSON(RawDataJson) = 1)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Market2MasterRecords')
          AND name = N'UX_Market2MasterRecords_ImportSheetRow'
    )
        CREATE UNIQUE INDEX UX_Market2MasterRecords_ImportSheetRow
            ON dbo.Market2MasterRecords(ImportId, SourceSheet, ExcelRowNumber);

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Market2MasterRecords')
          AND name = N'IX_Market2MasterRecords_PTN'
    )
        CREATE INDEX IX_Market2MasterRecords_PTN
            ON dbo.Market2MasterRecords(ImportId, PTNNumber)
            INCLUDE (RecordKind, SourceSheet, GalaOteNumber, FirstNameMr, MiddleNameMr, LastNameMr)
            WHERE PTNNumber IS NOT NULL;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Market2MasterRecords')
          AND name = N'IX_Market2MasterRecords_GalaOteNumber'
    )
        CREATE INDEX IX_Market2MasterRecords_GalaOteNumber
            ON dbo.Market2MasterRecords(ImportId, RecordKind, GalaOteNumber)
            INCLUDE (PTNNumber, FirstNameMr, MiddleNameMr, LastNameMr)
            WHERE GalaOteNumber IS NOT NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
