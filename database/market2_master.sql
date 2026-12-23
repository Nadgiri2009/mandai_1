SET XACT_ABORT ON;

IF DB_NAME()<>N'MandaiSystemDb'
    THROW 51020, 'This migration is restricted to MandaiSystemDb.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.MasterImportHistory', N'U') IS NULL
       OR OBJECT_ID(N'dbo.ExcelImportBatch', N'U') IS NULL
       OR OBJECT_ID(N'dbo.ExcelImportStaging', N'U') IS NULL
        THROW 51021, 'The existing generic Excel import tables are required.', 1;

    IF COL_LENGTH(N'dbo.MasterImportHistory', N'SourceHash') IS NULL
        ALTER TABLE dbo.MasterImportHistory ADD SourceHash BINARY(32) NULL;
    IF COL_LENGTH(N'dbo.MasterImportHistory', N'BatchId') IS NULL
        ALTER TABLE dbo.MasterImportHistory ADD BatchId UNIQUEIDENTIFIER NULL;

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
        SELECT 1 FROM sys.foreign_keys
        WHERE parent_object_id=OBJECT_ID(N'dbo.MasterImportHistory')
          AND name=N'FK_MasterImportHistory_ExcelImportBatch'
    )
        EXEC(N'ALTER TABLE dbo.MasterImportHistory WITH CHECK
              ADD CONSTRAINT FK_MasterImportHistory_ExcelImportBatch
              FOREIGN KEY (BatchId) REFERENCES dbo.ExcelImportBatch(BatchId);');

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.MasterImportHistory')
          AND name=N'UX_MasterImportHistory_Market2_SourceHash'
    )
        EXEC(N'CREATE UNIQUE INDEX UX_MasterImportHistory_Market2_SourceHash
              ON dbo.MasterImportHistory(SourceHash)
              WHERE MasterType=''Market2'' AND Status=''Committed'' AND SourceHash IS NOT NULL;');

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id=OBJECT_ID(N'dbo.MasterImportHistory')
          AND name=N'UX_MasterImportHistory_Market2_BatchId'
    )
        EXEC(N'CREATE UNIQUE INDEX UX_MasterImportHistory_Market2_BatchId
              ON dbo.MasterImportHistory(BatchId)
              WHERE MasterType=''Market2'' AND BatchId IS NOT NULL;');

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
