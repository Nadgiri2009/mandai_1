/*
    MandaiSystemDb consolidation preflight — READ ONLY.
    This is a live-schema baseline check, not a migration for the proposed
    27-table target in DATABASE_27_TABLE_TARGET.md.
    This file intentionally contains no CREATE, ALTER, UPDATE, DELETE, MERGE,
    TRUNCATE, DROP, or backup/restore statements.

    Run only against the reviewed database. It captures baseline counts and
    dependency signals; it does not validate or execute the 27-table design.
    No migration or rollback DDL is authorized by this draft.
*/
USE [MandaiSystemDb];
GO
SET NOCOUNT ON;
GO

SELECT
    DB_NAME() AS DatabaseName,
    @@SERVERNAME AS ServerName,
    (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) AS UserTableCount,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE is_disabled = 1) AS DisabledForeignKeys,
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE is_not_trusted = 1) AS UntrustedForeignKeys;
GO

SELECT
    t.name AS TableName,
    SUM(CASE WHEN ps.index_id IN (0, 1) THEN ps.row_count ELSE 0 END) AS [RowCount],
    CAST(SUM(ps.reserved_page_count) * 8.0 / 1024 AS decimal(12, 3)) AS ReservedMB,
    CAST(SUM(ps.used_page_count) * 8.0 / 1024 AS decimal(12, 3)) AS UsedMB
FROM sys.tables AS t
LEFT JOIN sys.dm_db_partition_stats AS ps ON ps.object_id = t.object_id
WHERE t.is_ms_shipped = 0
GROUP BY t.name
ORDER BY t.name;
GO

SELECT
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fkc.parent_object_id) AS ParentTable,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ParentColumn,
    OBJECT_NAME(fkc.referenced_object_id) AS ReferencedTable,
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS ReferencedColumn,
    fk.delete_referential_action_desc AS OnDelete,
    fk.update_referential_action_desc AS OnUpdate,
    fk.is_disabled AS IsDisabled,
    fk.is_not_trusted AS IsNotTrusted
FROM sys.foreign_keys AS fk
JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
ORDER BY ParentTable, ForeignKeyName, fkc.constraint_column_id;
GO

SELECT
    t.name AS CandidateTable,
    SUM(CASE WHEN ps.index_id IN (0, 1) THEN ps.row_count ELSE 0 END) AS [RowCount],
    (SELECT COUNT(*) FROM sys.foreign_keys AS fk
     WHERE fk.parent_object_id = t.object_id OR fk.referenced_object_id = t.object_id) AS ForeignKeyCount
FROM sys.tables AS t
LEFT JOIN sys.dm_db_partition_stats AS ps ON ps.object_id = t.object_id
WHERE t.name IN
    ('LoginHistory', 'AuditLogs', 'MenuItems', 'Orders',
     'ExcelImportBatch', 'ExcelImportStaging', 'MasterImportHistory',
     'GaleOtaCustomerMaster', 'Customers', 'ReceiptNumberSequences', 'ReceiptSequences')
GROUP BY t.object_id, t.name
ORDER BY t.name;
GO

SELECT
    Status,
    COUNT(*) AS BatchCount,
    SUM(TotalRows) AS TotalRows,
    SUM(ValidRows) AS ValidRows,
    SUM(InvalidRows) AS InvalidRows,
    SUM(ImportedRows) AS ImportedRows
FROM dbo.ExcelImportBatch
GROUP BY Status;
GO

SELECT
    WorksheetName,
    COUNT(*) AS StagedRows,
    SUM(CASE WHEN IsValid = 1 THEN 1 ELSE 0 END) AS ValidRows,
    SUM(CASE WHEN IsImported = 1 THEN 1 ELSE 0 END) AS ImportedRows
FROM dbo.ExcelImportStaging
GROUP BY WorksheetName
ORDER BY WorksheetName;
GO

SELECT
    'LoginHistory' AS SourceName,
    COUNT(*) AS SourceRows,
    SUM(CASE WHEN Success = 1 THEN 1 ELSE 0 END) AS SuccessRows,
    SUM(CASE WHEN Success = 0 THEN 1 ELSE 0 END) AS FailureRows
FROM dbo.LoginHistory
UNION ALL
SELECT
    'AuditLogs LOGIN',
    COUNT(*),
    SUM(CASE WHEN Success = 1 THEN 1 ELSE 0 END),
    SUM(CASE WHEN Success = 0 THEN 1 ELSE 0 END)
FROM dbo.AuditLogs
WHERE Action = 'LOGIN';
GO

DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS;
GO

