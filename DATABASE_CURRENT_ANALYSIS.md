# MandaiSystemDb Current Analysis

**Inspection date:** 2026-12-23  
**Mode:** Read-only; no database DDL or data changes were performed.

## Connection and application

- The application is classic ASP.NET Web Forms with C# and raw ADO.NET. `Database.OpenConnection()` reads the `MandaiDb` connection string; `ConnectionStrings.config` targets `localhost\SQLEXPRESS02` / `MandaiSystemDb` using integrated security.
- The server reported `LENOVO\SQLEXPRESS02`, database compatibility level 150, and SIMPLE recovery.
- The repository contains one Web Forms application. No mobile API project, EF migration source directory, stored-procedure source, or separate application repository was available for dependency verification.
- The live database has four `__EFMigrationsHistory` records (EF product version 8.0.8), but this checkout contains no corresponding migration classes. The checked-in SQL scripts declare 37 distinct table names; 18 live tables are not declared there, and `ReceiptVerificationTokens` is declared in the checkout but is not yet live. Treat the live database, not `database/schema.sql`, as the migration baseline.
- Live migration IDs are `20260728105635_BaselineIgnoreExisting`, `20260728105747_AddMarketTypeAndOtaGaleMasters`, `20261130101052_SoftDeleteReceipts`, and `20261130173000_RelaxFeriParvanaLegacyColumns`.

## Catalog summary

| Item | Live count / measurement |
|---|---:|
| User tables | 54 |
| Rows across user tables | 1,599 |
| Columns | 445 |
| Indexes | 130 |
| Unique indexes | 92 |
| Primary-key constraints | 54 |
| Unique constraints | 18 |
| Foreign keys | 79 |
| Default constraints | 92 |
| Check constraints | 28 |
| Views / stored procedures / functions / synonyms | 0 / 0 / 0 / 0 |
| Triggers | 1 (`TR_AuditLogs_AppendOnly`) |
| Foreign keys disabled / untrusted | 0 / 0 |
| Data file allocated / used | 72 MB / 10.125 MB |
| Log file allocated / used | 8 MB / about 1.977 MB |
| Table pages reserved / used | about 6.56 MB / 2.11 MB |

`DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS` returned no violations. The audit trigger is an `INSTEAD OF UPDATE, DELETE` trigger that rejects mutation of audit rows.

### Trigger definition

```sql
CREATE TRIGGER dbo.TR_AuditLogs_AppendOnly
ON dbo.AuditLogs
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 51000, 'Audit logs are append-only and cannot be changed or deleted.', 1;
END;
```

## Current database facts relevant to consolidation

- `GaleOtaCustomerMaster` has 216 active records (113 Gale, 103 Ota). One Ota record lacks a PTN; no duplicate PTN groups or duplicate Ota identifier groups were found.
- `Customers` has 2 rows; `PropertyDetails` has 20. The customer master has no mobile-number field, while `Customers.MobileNumber` and `Customers.FullName` are required. No stable crosswalk between these records was established.
- `MandaiCustomerIdentity` and `GaleOtaRecords` are empty but are queried by receipt-customer lookup and receipt verification code. Their emptiness alone does not make them safe to remove.
- `ExcelImportBatch` is not an abandoned empty table: its one `Previewed` batch has 216 staged rows, 215 marked valid, one invalid, and zero imported. `MasterImportHistory` separately has three committed import summaries (Gale, Ota, Peth).
- `ReceiptSequences` is used by receipt creation and has three market/year counters. `ReceiptNumberSequences` has one counter and no direct SQL reference in this checkout; its value happens to match the counter for market 1 / FY 2026-27, but its global key has no verified market/year mapping.
- `GSTConfiguration` and `OtaGaleParvanaConfiguration` both currently show a Parvana fee of 10.00. They have different scopes, effective/update dates, and application paths; equal current values do not prove duplicate semantics. `OtaGaleParvanaFeeHistory` is a separate history record and is empty.
- `Payments`, `PaymentTransactions`, `PaymentAttempts`, `PendingReceiptPayments`, `ReceiptSettlement`, and `ParvanaAnnualPayment` model different payment/attempt/settlement/annual-payment states. Their rows are not interchangeable. `PaymentAttempts` and `Payments` currently have no matching `ReceiptId` rows.
- Eight duplicate foreign-key groups exist. Some duplicate definitions have different delete actions, so they must not be dropped mechanically.
- `MenuItems` and `Orders` each have zero rows, no foreign keys, no SQL-module dependencies, and no direct SQL use found in this repository. External consumers were not available to inspect; their removal remains conditional.
- Merging or dropping a few small tables will not shrink the 72 MB allocated data file. File shrinking is a separate operational decision and was not performed.

## Table inventory and purpose

The complete 54-table, 445-column catalog follows in the generated appendix. Row counts and allocated table pages are current live values; zero rows do not establish that an object is unused.

| Table | Rows | Purpose / dependency assessment |
|---|---:|---|
| `__EFMigrationsHistory` | 4 | EF schema-version history; retain. |
| `AccountHeads` | 1 | Receipt accounting lookup; referenced by receipt line items and receipts. |
| `AuditLogs` | 400 | Append-only application audit history; retain. |
| `BusinessTypes` | 0 | Property/business lookup referenced by `PropertyDetails`; retain. |
| `Customers` | 2 | Contact/customer root referenced by properties, receipts, and permits. |
| `Departments` | 1 | Permit/receipt department lookup. |
| `EducationTypes` | 0 | Distinct education lookup referenced by `PropertyDetails`; retain. |
| `EmployeeMarketAssignment` | 12 | User-to-market assignment relationship. |
| `ExcelImportBatch` | 1 | Import workbook/batch header; currently has a staged preview. |
| `ExcelImportStaging` | 216 | Per-row import preview/staging data; preserve until reconciled. |
| `FeriParvanaPermits` | 6 | Permit records referenced by receipts and annual payments. |
| `GaleOtaCustomerMaster` | 216 | Imported Gale/Ota identity master used by receipt lookup and import screens. |
| `GaleOtaRecords` | 0 | Source/property identifiers linked to customer identity; queried by receipt lookup. |
| `GSTConfiguration` | 1 | Market/global effective-dated GST and fee configuration. |
| `LicenseTypes` | 1 | Permit license lookup referenced by permits. |
| `LoginHistory` | 218 | Authentication history; written by login code, not read by this application. |
| `MandaiCustomerIdentity` | 0 | PTN/name identity linked to `Customers`; queried by receipt lookup and verification. |
| `MandaiOtpRequests` | 0 | Separate OTP request structure; no current source reference found. |
| `MandaiSettings` | 1 | Key/value settings; no current source reference found. |
| `Markets` | 11 | Market master referenced throughout receipt, property, and assignment workflows. |
| `MasterImportHistory` | 3 | Committed Peth/Gale/Ota import summaries. |
| `MenuItems` | 0 | Generic catalog structure; no repository SQL or database relationship found. |
| `MobileApiIdempotencyRequests` | 21 | Mobile/API idempotency state; preserve pending external-client review. |
| `MobileOtpRequests` | 1 | Device/mobile OTP state; preserve pending external-client review. |
| `MobileSessions` | 0 | Device refresh-session structure; preserve pending external-client review. |
| `Orders` | 0 | Generic order structure; no repository SQL or database relationship found. |
| `OtaGaleParvanaConfiguration` | 1 | Current Ota/Gale-specific fee setting used by receipt and admin code. |
| `OtaGaleParvanaFeeHistory` | 0 | Ota/Gale fee change history used by the admin screen. |
| `OtpRequests` | 189 | Active Web Forms sign-in OTP/rate-limit workflow. |
| `ParvanaAnnualPayment` | 0 | Financial-year permit-payment records; keep separate from general receipt payments. |
| `PaymentAttempts` | 3 | Gateway attempt records; no current source SQL reference, but preserve transaction history. |
| `Payments` | 10 | Gateway payment/order state used by receipt and verification code. |
| `PaymentTransactions` | 0 | Receipt payment/reversal transactions used in outstanding-balance calculations. |
| `PendingReceiptPayments` | 18 | Pending online receipt intents and completion state. |
| `Permissions` | 16 | Permission lookup used by SMS authorization. |
| `PethMaster` | 56 | Peth lookup used by receipt, import, and administration workflows. |
| `PheriParvanaPhoto` | 0 | Permit photo metadata/storage references; retain with permit relationship. |
| `PropertyDetails` | 20 | Customer/market property records used by receipts and customer lookup. |
| `RateCard` | 0 | Market/receipt-type/unit effective-dated rates queried by receipt creation. |
| `ReceiptDetails` | 4 | Receipt account-head line items; retain as child transaction details. |
| `ReceiptDownloadTokens` | 0 | Expiring receipt download tokens used by PDF/SMS code. |
| `ReceiptNumberSequences` | 1 | Legacy/global sequence counter; no verified mapping to market/year key. |
| `Receipts` | 22 | Receipt transactions; root for detail, payment, token, and settlement data. |
| `ReceiptSequences` | 3 | Active per-market/per-financial-year receipt counter used by receipt creation. |
| `ReceiptSettlement` | 2 | Per-receipt settlement snapshot; preserve historical amount/balance state. |
| `ReceiptSmsNotifications` | 0 | Per-receipt SMS notification state used by SMS code. |
| `ReceiptTypes` | 3 | Ota, Gale, and Pheri Parvana type/rate settings. |
| `RefreshTokens` | 92 | Refresh-token records; no current source SQL reference, preserve pending external-client review. |
| `RolePermissions` | 28 | Role-to-permission relationship. |
| `Roles` | 6 | Authorization role master. |
| `SmsLogs` | 0 | SMS provider log structure; do not alter SMS workflow. |
| `SmsTemplates` | 0 | SMS template master; do not alter SMS workflow. |
| `Users` | 9 | Authentication, employee identity, and role root. |
| `ZoneMaster` | 0 | Zone lookup used by receipt and administration screens. |

## Initial conservative consolidation boundary (superseded)

The later [27-table target proposal](./DATABASE_27_TABLE_TARGET.md) supersedes this conservative boundary. The baseline facts and dependencies below remain valid; the 54-to-51 suggestion is historical only.

The only table merge recommended for further design is `LoginHistory` into `AuditLogs`. The application writes both on successful login, and the audit table already contains actor, timestamp, success, IP, and device fields. The `LoginHistory` mobile number must be preserved in the migrated audit event (for example in structured `AfterJson`); existing login events must not be updated because the audit trigger is append-only. A read-only correlation found 35 login-history rows with an audit `LOGIN` event for the same user within two seconds, so deduplication and audit semantics require an explicit migration rule.

`MenuItems` and `Orders` are removal candidates only after the owner confirms there are no external clients, ETL jobs, reports, or integrations. No rows would be migrated from those tables because they are empty.

No customer, payment, rate, import-staging, SMS, mobile-authentication, receipt-detail, or financial-year table merge is approved by this analysis. The detailed table mapping and the read-only migration preflight are in `DATABASE_BEFORE_AFTER_COMPARISON.md`, `DATABASE_CONSOLIDATION_PLAN.md`, and `DATABASE_MIGRATION.sql`.

## Full live column catalog
Types and defaults are read from `sys.columns`, `sys.types`, and constraint catalogs. `MaxLengthBytes` was converted to declared character length for `char`/`varchar`/`nchar`/`nvarchar`.

### dbo.__EFMigrationsHistory
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `MigrationId` | `nvarchar(150)` | NOT NULL |  |  |
| 2 | `ProductVersion` | `nvarchar(32)` | NOT NULL |  |  |

### dbo.AccountHeads
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `AccountHeadId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `AccountHeadName` | `nvarchar(150)` | NOT NULL |  |  |
| 3 | `IsActive` | `bit` | NOT NULL |  | `((1))` |

### dbo.AuditLogs
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `AuditLogId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `UserId` | `int` | NULL |  |  |
| 3 | `Action` | `varchar(50)` | NOT NULL |  |  |
| 4 | `EntityType` | `varchar(50)` | NOT NULL |  |  |
| 5 | `EntityId` | `varchar(50)` | NULL |  |  |
| 6 | `BeforeJson` | `nvarchar(max)` | NULL |  |  |
| 7 | `AfterJson` | `nvarchar(max)` | NULL |  |  |
| 8 | `IPAddress` | `varchar(45)` | NULL |  |  |
| 9 | `Timestamp` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 10 | `EmployeeId` | `int` | NULL |  |  |
| 11 | `UserNameSnapshot` | `nvarchar(150)` | NULL |  |  |
| 12 | `UserRoleSnapshot` | `nvarchar(100)` | NULL |  |  |
| 13 | `ModuleName` | `nvarchar(100)` | NOT NULL |  | `(N'Legacy')` |
| 14 | `PageName` | `nvarchar(150)` | NOT NULL |  | `(N'')` |
| 15 | `Description` | `nvarchar(1000)` | NULL |  |  |
| 16 | `Success` | `bit` | NOT NULL |  | `((1))` |
| 17 | `FailureReason` | `nvarchar(1000)` | NULL |  |  |
| 18 | `DeviceInfo` | `nvarchar(500)` | NULL |  |  |

### dbo.BusinessTypes
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `BusinessTypeId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `Name` | `nvarchar(100)` | NOT NULL |  |  |
| 3 | `NameMr` | `nvarchar(100)` | NULL |  |  |
| 4 | `IsActive` | `bit` | NOT NULL |  | `((1))` |

### dbo.Customers
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `CustomerId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 3 | `FullName` | `nvarchar(150)` | NOT NULL |  |  |
| 4 | `Email` | `varchar(150)` | NULL |  |  |
| 5 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.Departments
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `DepartmentId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `DepartmentName` | `nvarchar(150)` | NOT NULL |  |  |
| 3 | `IsActive` | `bit` | NOT NULL |  | `((1))` |

### dbo.EducationTypes
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `EducationTypeId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `Name` | `nvarchar(100)` | NOT NULL |  |  |
| 3 | `NameMr` | `nvarchar(100)` | NULL |  |  |
| 4 | `IsActive` | `bit` | NOT NULL |  | `((1))` |

### dbo.EmployeeMarketAssignment
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `Id` | `int` | NOT NULL | IDENTITY |  |
| 2 | `UserId` | `int` | NOT NULL |  |  |
| 3 | `MarketId` | `int` | NOT NULL |  |  |
| 4 | `AssignedFrom` | `date` | NOT NULL |  | `(CONVERT([date],sysutcdatetime()))` |
| 5 | `AssignedTo` | `date` | NULL |  |  |
| 6 | `IsPrimary` | `bit` | NOT NULL |  | `((0))` |
| 7 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 8 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 9 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.ExcelImportBatch
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `BatchId` | `uniqueidentifier` | NOT NULL |  |  |
| 2 | `FileName` | `nvarchar(260)` | NOT NULL |  |  |
| 3 | `ImportedBy` | `int` | NOT NULL |  |  |
| 4 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 5 | `TotalRows` | `int` | NOT NULL |  |  |
| 6 | `ValidRows` | `int` | NOT NULL |  |  |
| 7 | `InvalidRows` | `int` | NOT NULL |  |  |
| 8 | `ImportedRows` | `int` | NOT NULL |  | `((0))` |
| 9 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 10 | `CompletedAt` | `datetime2(7)` | NULL |  |  |

### dbo.ExcelImportStaging
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `StagingId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `BatchId` | `uniqueidentifier` | NOT NULL |  |  |
| 3 | `WorksheetName` | `nvarchar(20)` | NOT NULL |  |  |
| 4 | `WorksheetRow` | `int` | NOT NULL |  |  |
| 5 | `RecordJson` | `nvarchar(max)` | NOT NULL |  |  |
| 6 | `IsValid` | `bit` | NOT NULL |  |  |
| 7 | `IsImported` | `bit` | NOT NULL |  | `((0))` |

### dbo.FeriParvanaPermits
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PermitId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `PermitNumber` | `varchar(50)` | NULL |  |  |
| 3 | `CustomerId` | `int` | NOT NULL |  |  |
| 4 | `MarketId` | `int` | NOT NULL |  |  |
| 5 | `DepartmentId` | `int` | NULL |  |  |
| 6 | `LicenseType` | `nvarchar(100)` | NULL |  |  |
| 7 | `SectionReference` | `nvarchar(100)` | NULL |  |  |
| 8 | `BusinessType` | `nvarchar(150)` | NULL |  |  |
| 9 | `LicenseValidFrom` | `date` | NOT NULL |  |  |
| 10 | `LicenseValidTo` | `date` | NOT NULL |  |  |
| 11 | `PermitDate` | `date` | NULL |  |  |
| 12 | `Status` | `varchar(20)` | NOT NULL |  | `('Active')` |
| 13 | `LicenseTypeId` | `int` | NULL |  |  |

### dbo.GaleOtaCustomerMaster
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `CustomerMasterId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `SourceType` | `varchar(10)` | NOT NULL |  |  |
| 3 | `PTNNumber` | `nvarchar(30)` | NULL |  |  |
| 4 | `GaleOtaNumber` | `nvarchar(30)` | NULL |  |  |
| 5 | `FirstNameMr` | `nvarchar(150)` | NULL |  |  |
| 6 | `MiddleNameMr` | `nvarchar(150)` | NULL |  |  |
| 7 | `LastNameMr` | `nvarchar(150)` | NULL |  |  |
| 8 | `BusinessType` | `nvarchar(150)` | NULL |  |  |
| 9 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 10 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 11 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.GaleOtaRecords
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `GaleOtaRecordId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `IdentityId` | `bigint` | NOT NULL |  |  |
| 3 | `RecordKind` | `varchar(10)` | NOT NULL |  |  |
| 4 | `IdentificationNumber` | `nvarchar(64)` | NULL |  |  |
| 5 | `ExternalKey` | `nvarchar(80)` | NOT NULL |  |  |
| 6 | `MarketId` | `int` | NULL |  |  |
| 7 | `PethId` | `int` | NULL |  |  |
| 8 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 9 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.GSTConfiguration
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ConfigId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `MarketId` | `int` | NULL |  |  |
| 3 | `CGSTPercent` | `decimal(5,2)` | NOT NULL |  |  |
| 4 | `SGSTPercent` | `decimal(5,2)` | NOT NULL |  |  |
| 5 | `ParvanaFeeAmount` | `decimal(10,2)` | NOT NULL |  |  |
| 6 | `EffectiveFrom` | `date` | NOT NULL |  |  |
| 7 | `EffectiveTo` | `date` | NULL |  |  |

### dbo.LicenseTypes
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `LicenseTypeId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `LicenseTypeName` | `nvarchar(100)` | NOT NULL |  |  |
| 3 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 4 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.LoginHistory
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `LoginHistoryId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `UserId` | `int` | NULL |  |  |
| 3 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 4 | `Success` | `bit` | NOT NULL |  |  |
| 5 | `IPAddress` | `varchar(45)` | NULL |  |  |
| 6 | `DeviceInfo` | `nvarchar(300)` | NULL |  |  |
| 7 | `Timestamp` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.MandaiCustomerIdentity
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `IdentityId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `CustomerId` | `int` | NULL |  |  |
| 3 | `PtnNumber` | `nvarchar(32)` | NULL |  |  |
| 4 | `FirstNameMarathi` | `nvarchar(150)` | NULL |  |  |
| 5 | `MiddleNameMarathi` | `nvarchar(150)` | NULL |  |  |
| 6 | `LastNameMarathi` | `nvarchar(150)` | NULL |  |  |
| 7 | `BusinessType` | `nvarchar(150)` | NULL |  |  |
| 8 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 9 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 10 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.MandaiOtpRequests
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `OtpRequestId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `UserId` | `int` | NULL |  |  |
| 3 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 4 | `CodeSalt` | `varbinary(16)` | NULL |  |  |
| 5 | `CodeHash` | `varbinary(32)` | NULL |  |  |
| 6 | `CreatedAtUtc` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 7 | `ExpiresAtUtc` | `datetime2(7)` | NOT NULL |  |  |
| 8 | `AttemptCount` | `int` | NOT NULL |  | `((0))` |
| 9 | `IsConsumed` | `bit` | NOT NULL |  | `((0))` |
| 10 | `ClientIp` | `varchar(45)` | NOT NULL |  |  |
| 11 | `SendStatus` | `varchar(12)` | NOT NULL |  |  |

### dbo.MandaiSettings
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `SettingKey` | `varchar(80)` | NOT NULL |  |  |
| 2 | `SettingValue` | `nvarchar(300)` | NOT NULL |  |  |
| 3 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 4 | `UpdatedBy` | `int` | NULL |  |  |

### dbo.Markets
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `MarketId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `MarketCode` | `varchar(10)` | NOT NULL |  |  |
| 3 | `MarketName` | `nvarchar(150)` | NOT NULL |  |  |
| 4 | `MarketNameMr` | `nvarchar(150)` | NULL |  |  |
| 5 | `Address` | `nvarchar(300)` | NULL |  |  |
| 6 | `Ward` | `nvarchar(50)` | NULL |  |  |
| 7 | `IsActive` | `bit` | NOT NULL |  | `((1))` |

### dbo.MasterImportHistory
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ImportId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `MasterType` | `varchar(20)` | NOT NULL |  |  |
| 3 | `FileName` | `nvarchar(260)` | NOT NULL |  |  |
| 4 | `ImportedBy` | `int` | NULL |  |  |
| 5 | `ImportedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 6 | `TotalCount` | `int` | NOT NULL |  |  |
| 7 | `ValidCount` | `int` | NOT NULL |  |  |
| 8 | `InvalidCount` | `int` | NOT NULL |  |  |
| 9 | `DuplicateCount` | `int` | NOT NULL |  |  |
| 10 | `InsertedCount` | `int` | NOT NULL |  |  |
| 11 | `UpdatedCount` | `int` | NOT NULL |  |  |
| 12 | `UnchangedCount` | `int` | NOT NULL |  |  |
| 13 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 14 | `ReportJson` | `nvarchar(max)` | NULL |  |  |

### dbo.MenuItems
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `id` | `char(36)` | NOT NULL |  |  |
| 2 | `name` | `nvarchar(255)` | NOT NULL |  |  |
| 3 | `price` | `decimal(10,2)` | NOT NULL |  |  |
| 4 | `rating` | `float` | NULL |  | `((4.5))` |
| 5 | `img` | `nvarchar(255)` | NOT NULL |  |  |
| 6 | `category` | `nvarchar(255)` | NOT NULL |  |  |
| 7 | `bestseller` | `bit` | NULL |  | `((0))` |
| 8 | `description` | `nvarchar(max)` | NOT NULL |  |  |
| 9 | `available` | `bit` | NULL |  | `((1))` |
| 10 | `createdAt` | `datetimeoffset(7)` | NOT NULL |  |  |
| 11 | `updatedAt` | `datetimeoffset(7)` | NOT NULL |  |  |

### dbo.MobileApiIdempotencyRequests
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `UserId` | `int` | NOT NULL |  |  |
| 2 | `Operation` | `varchar(24)` | NOT NULL |  |  |
| 3 | `IdempotencyKey` | `varchar(64)` | NOT NULL |  |  |
| 4 | `RequestHash` | `binary(32)` | NOT NULL |  |  |
| 5 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 6 | `ResponseJson` | `nvarchar(max)` | NULL |  |  |
| 7 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.MobileOtpRequests
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `OtpId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 3 | `DeviceId` | `varchar(64)` | NOT NULL |  |  |
| 4 | `OtpHash` | `char(64)` | NULL |  |  |
| 5 | `ExpiresAt` | `datetime2(7)` | NOT NULL |  |  |
| 6 | `Attempts` | `int` | NOT NULL |  | `((0))` |
| 7 | `ConsumedAt` | `datetime2(7)` | NULL |  |  |
| 8 | `RequestIp` | `varchar(45)` | NULL |  |  |
| 9 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.MobileSessions
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `SessionId` | `uniqueidentifier` | NOT NULL |  | `(newid())` |
| 2 | `UserId` | `int` | NOT NULL |  |  |
| 3 | `DeviceId` | `varchar(64)` | NOT NULL |  |  |
| 4 | `DeviceName` | `nvarchar(100)` | NULL |  |  |
| 5 | `AppVersion` | `varchar(20)` | NULL |  |  |
| 6 | `RefreshTokenHash` | `char(64)` | NOT NULL |  |  |
| 7 | `PreviousRefreshTokenHash` | `char(64)` | NULL |  |  |
| 8 | `ExpiresAt` | `datetime2(7)` | NOT NULL |  |  |
| 9 | `RevokedAt` | `datetime2(7)` | NULL |  |  |
| 10 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 11 | `LastUsedAt` | `datetime2(7)` | NULL |  |  |

### dbo.Orders
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `id` | `char(36)` | NOT NULL |  |  |
| 2 | `userId` | `char(36)` | NOT NULL |  |  |
| 3 | `orderNumber` | `nvarchar(255)` | NULL |  |  |
| 4 | `items` | `nvarchar(max)` | NOT NULL |  | `(N'[]')` |
| 5 | `totalPrice` | `decimal(10,2)` | NOT NULL |  |  |
| 6 | `totalItems` | `int` | NOT NULL |  |  |
| 7 | `deliveryCharge` | `decimal(10,2)` | NULL |  | `((0))` |
| 8 | `taxAmount` | `decimal(10,2)` | NULL |  | `((0))` |
| 9 | `grandTotal` | `decimal(10,2)` | NOT NULL |  |  |
| 10 | `deliveryAddress` | `nvarchar(max)` | NOT NULL |  | `(N'{}')` |
| 11 | `paymentMethod` | `nvarchar(255)` | NOT NULL |  | `(N'COD')` |
| 12 | `status` | `nvarchar(255)` | NOT NULL |  | `(N'Pending')` |
| 13 | `paymentStatus` | `nvarchar(255)` | NOT NULL |  | `(N'Pending')` |
| 14 | `createdAt` | `datetimeoffset(7)` | NOT NULL |  |  |
| 15 | `updatedAt` | `datetimeoffset(7)` | NOT NULL |  |  |

### dbo.OtaGaleParvanaConfiguration
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ConfigurationId` | `tinyint` | NOT NULL |  |  |
| 2 | `ParvanaFeeAmount` | `decimal(10,2)` | NOT NULL |  |  |
| 3 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 4 | `UpdatedBy` | `int` | NULL |  |  |

### dbo.OtaGaleParvanaFeeHistory
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `HistoryId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `PreviousFeeAmount` | `decimal(10,2)` | NOT NULL |  |  |
| 3 | `NewFeeAmount` | `decimal(10,2)` | NOT NULL |  |  |
| 4 | `ChangedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 5 | `ChangedBy` | `int` | NOT NULL |  |  |

### dbo.OtpRequests
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `OtpId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 3 | `OtpHash` | `varchar(200)` | NOT NULL |  |  |
| 4 | `ExpiresAt` | `datetime2(7)` | NOT NULL |  |  |
| 5 | `Attempts` | `int` | NOT NULL |  | `((0))` |
| 6 | `ConsumedAt` | `datetime2(7)` | NULL |  |  |
| 7 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 8 | `RequestIp` | `varchar(45)` | NULL |  |  |

### dbo.ParvanaAnnualPayment
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ParvanaAnnualPaymentId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `CustomerId` | `int` | NOT NULL |  |  |
| 3 | `PermitId` | `bigint` | NOT NULL |  |  |
| 4 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 5 | `FinancialYear` | `varchar(7)` | NOT NULL |  |  |
| 6 | `FeeAmount` | `decimal(18,2)` | NOT NULL |  |  |
| 7 | `PaymentDate` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 8 | `PaymentMode` | `varchar(20)` | NOT NULL |  |  |
| 9 | `PaymentStatus` | `varchar(20)` | NOT NULL |  |  |
| 10 | `CreatedBy` | `int` | NOT NULL |  |  |
| 11 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.PaymentAttempts
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PaymentAttemptId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 3 | `Gateway` | `varchar(30)` | NOT NULL |  |  |
| 4 | `GatewayOrderId` | `varchar(100)` | NULL |  |  |
| 5 | `GatewayPaymentId` | `varchar(100)` | NULL |  |  |
| 6 | `Amount` | `decimal(12,2)` | NOT NULL |  |  |
| 7 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 8 | `GatewayResponseJson` | `nvarchar(max)` | NULL |  |  |
| 9 | `InitiatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 10 | `ConfirmedAt` | `datetime2(7)` | NULL |  |  |

### dbo.Payments
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PaymentId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 3 | `Gateway` | `varchar(30)` | NOT NULL |  |  |
| 4 | `TransactionId` | `varchar(100)` | NOT NULL |  |  |
| 5 | `Amount` | `decimal(12,2)` | NOT NULL |  |  |
| 6 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 7 | `GatewayResponseJson` | `nvarchar(max)` | NULL |  |  |
| 8 | `InitiatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 9 | `ConfirmedAt` | `datetime2(7)` | NULL |  |  |
| 10 | `GatewayOrderId` | `varchar(100)` | NULL |  |  |

### dbo.PaymentTransactions
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PaymentTransactionId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 3 | `CustomerId` | `int` | NOT NULL |  |  |
| 4 | `PropertyId` | `int` | NOT NULL |  |  |
| 5 | `Amount` | `decimal(18,2)` | NOT NULL |  |  |
| 6 | `PaymentDate` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 7 | `PaymentMode` | `varchar(20)` | NOT NULL |  |  |
| 8 | `TransactionReference` | `nvarchar(120)` | NOT NULL |  |  |
| 9 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 10 | `CreatedBy` | `int` | NOT NULL |  |  |
| 11 | `ReversesPaymentTransactionId` | `bigint` | NULL |  |  |

### dbo.PendingReceiptPayments
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `OrderId` | `varchar(100)` | NOT NULL |  |  |
| 2 | `UserId` | `int` | NOT NULL |  |  |
| 3 | `ReceiptDataJson` | `nvarchar(max)` | NOT NULL |  |  |
| 4 | `Status` | `varchar(20)` | NOT NULL |  | `('Pending')` |
| 5 | `ReceiptId` | `bigint` | NULL |  |  |
| 6 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 7 | `CompletedAt` | `datetime2(7)` | NULL |  |  |

### dbo.Permissions
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PermissionId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `PermissionCode` | `varchar(80)` | NOT NULL |  |  |
| 3 | `PermissionName` | `nvarchar(150)` | NOT NULL |  |  |
| 4 | `IsActive` | `bit` | NOT NULL |  | `((1))` |

### dbo.PethMaster
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PethId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `MarketId` | `int` | NULL |  |  |
| 3 | `PethName` | `nvarchar(150)` | NOT NULL |  |  |
| 4 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 5 | `ExternalPethId` | `int` | NOT NULL |  |  |
| 6 | `PethNameMr` | `nvarchar(150)` | NOT NULL |  |  |
| 7 | `PethNameEn` | `nvarchar(150)` | NOT NULL |  |  |
| 8 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 9 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.PheriParvanaPhoto
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PheriParvanaPhotoId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `PermitId` | `bigint` | NOT NULL |  |  |
| 3 | `OriginalFileName` | `nvarchar(260)` | NOT NULL |  |  |
| 4 | `ContentType` | `varchar(100)` | NOT NULL |  |  |
| 5 | `FileSize` | `bigint` | NOT NULL |  |  |
| 6 | `StorageReference` | `nvarchar(1000)` | NOT NULL |  |  |
| 7 | `UploadedBy` | `int` | NOT NULL |  |  |
| 8 | `UploadedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 9 | `IsRemoved` | `bit` | NOT NULL |  | `((0))` |
| 10 | `RemovedAt` | `datetime2(7)` | NULL |  |  |
| 11 | `RemovedBy` | `int` | NULL |  |  |

### dbo.PropertyDetails
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `PropertyId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `CustomerId` | `int` | NOT NULL |  |  |
| 3 | `MarketId` | `int` | NOT NULL |  |  |
| 4 | `OtaGaleNo` | `varchar(30)` | NOT NULL |  |  |
| 5 | `UnitSevakar` | `decimal(10,2)` | NULL |  |  |
| 6 | `BusinessTypeId` | `int` | NULL |  |  |
| 7 | `EducationTypeId` | `int` | NULL |  |  |
| 8 | `IsHigherEducation` | `bit` | NOT NULL |  | `((0))` |
| 9 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 10 | `ClosedAt` | `date` | NULL |  |  |
| 11 | `PropertyType` | `varchar(10)` | NULL |  |  |

### dbo.RateCard
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `RateCardId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `MarketId` | `int` | NOT NULL |  |  |
| 3 | `ReceiptTypeId` | `int` | NOT NULL |  |  |
| 4 | `UnitType` | `varchar(20)` | NOT NULL |  |  |
| 5 | `Rate` | `decimal(12,2)` | NOT NULL |  |  |
| 6 | `EffectiveFrom` | `date` | NOT NULL |  |  |
| 7 | `EffectiveTo` | `date` | NULL |  |  |

### dbo.ReceiptDetails
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ReceiptDetailId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 3 | `AccountHeadId` | `int` | NOT NULL |  |  |
| 4 | `Particulars` | `nvarchar(300)` | NOT NULL |  |  |
| 5 | `Amount` | `decimal(18,2)` | NOT NULL |  |  |

### dbo.ReceiptDownloadTokens
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `TokenHash` | `varbinary(32)` | NOT NULL |  |  |
| 2 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 3 | `ExpiresAt` | `datetime2(7)` | NOT NULL |  |  |
| 4 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 5 | `LastDownloadedAt` | `datetime2(7)` | NULL |  |  |

### dbo.ReceiptNumberSequences
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `SequenceId` | `tinyint` | NOT NULL |  |  |
| 2 | `LastNumber` | `int` | NOT NULL |  |  |

### dbo.Receipts
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ReceiptId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `ReceiptNumber` | `varchar(30)` | NOT NULL |  |  |
| 3 | `MarketId` | `int` | NOT NULL |  |  |
| 4 | `ReceiptTypeId` | `int` | NOT NULL |  |  |
| 5 | `CustomerId` | `int` | NOT NULL |  |  |
| 6 | `PropertyId` | `int` | NOT NULL |  |  |
| 7 | `EmployeeUserId` | `int` | NOT NULL |  |  |
| 8 | `IssueDate` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 9 | `FinancialYear` | `varchar(7)` | NOT NULL |  |  |
| 10 | `BaseAmount` | `decimal(12,2)` | NOT NULL |  |  |
| 11 | `BaseAmountOverrideReason` | `nvarchar(300)` | NULL |  |  |
| 12 | `CGSTAmount` | `decimal(12,2)` | NOT NULL |  |  |
| 13 | `SGSTAmount` | `decimal(12,2)` | NOT NULL |  |  |
| 14 | `ParvanaFeeAmount` | `decimal(12,2)` | NOT NULL |  |  |
| 15 | `TotalAmount` | `decimal(12,2)` | NOT NULL |  |  |
| 16 | `AmountInWords` | `nvarchar(300)` | NOT NULL |  |  |
| 17 | `PaymentMode` | `varchar(20)` | NOT NULL |  |  |
| 18 | `Status` | `varchar(20)` | NOT NULL |  | `('Pending')` |
| 19 | `VoidReason` | `nvarchar(300)` | NULL |  |  |
| 20 | `VoidedBy` | `int` | NULL |  |  |
| 21 | `CreditNoteRefId` | `bigint` | NULL |  |  |
| 22 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 23 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 24 | `FeriParvanaPermitId` | `bigint` | NULL |  |  |
| 25 | `DepartmentId` | `int` | NULL |  |  |
| 26 | `AccountHeadId` | `int` | NULL |  |  |
| 27 | `ApplicantAddress` | `nvarchar(500)` | NULL |  |  |
| 28 | `IdempotencyKey` | `varchar(64)` | NULL |  |  |
| 29 | `CustomerCreatedForPayment` | `bit` | NOT NULL |  | `((0))` |
| 30 | `PropertyCreatedForPayment` | `bit` | NOT NULL |  | `((0))` |
| 31 | `DeletedAt` | `datetime2(7)` | NULL |  |  |
| 32 | `IsDeleted` | `bit` | NOT NULL |  | `((0))` |
| 33 | `PethId` | `int` | NULL |  |  |
| 34 | `ZoneId` | `int` | NULL |  |  |

### dbo.ReceiptSequences
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `Id` | `int` | NOT NULL | IDENTITY |  |
| 2 | `MarketId` | `int` | NOT NULL |  |  |
| 3 | `FinancialYear` | `varchar(7)` | NOT NULL |  |  |
| 4 | `LastNumber` | `int` | NOT NULL |  | `((0))` |

### dbo.ReceiptSettlement
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 2 | `CustomerId` | `int` | NOT NULL |  |  |
| 3 | `PropertyId` | `int` | NOT NULL |  |  |
| 4 | `PethId` | `int` | NULL |  |  |
| 5 | `PethNameSnapshot` | `nvarchar(150)` | NULL |  |  |
| 6 | `PreviousPendingAmount` | `decimal(18,2)` | NOT NULL |  |  |
| 7 | `CurrentAmount` | `decimal(18,2)` | NOT NULL |  |  |
| 8 | `TotalPayableAmount` | `decimal(18,2)` | NOT NULL |  |  |
| 9 | `AmountReceived` | `decimal(18,2)` | NOT NULL |  |  |
| 10 | `RemainingPendingAmount` | `decimal(18,2)` | NOT NULL |  |  |
| 11 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 12 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.ReceiptSmsNotifications
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `NotificationId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `ReceiptId` | `bigint` | NOT NULL |  |  |
| 3 | `NotificationType` | `varchar(20)` | NOT NULL |  |  |
| 4 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 5 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 6 | `ProviderResponse` | `nvarchar(1000)` | NULL |  |  |
| 7 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 8 | `SentAt` | `datetime2(7)` | NULL |  |  |

### dbo.ReceiptTypes
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ReceiptTypeId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `TypeName` | `nvarchar(50)` | NOT NULL |  |  |
| 3 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 4 | `FixedBaseAmount` | `decimal(12,2)` | NULL |  |  |
| 5 | `FixedCGSTAmount` | `decimal(12,2)` | NULL |  |  |
| 6 | `FixedSGSTAmount` | `decimal(12,2)` | NULL |  |  |
| 7 | `FixedAccountHeadId` | `int` | NULL |  |  |

### dbo.RefreshTokens
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `RefreshTokenId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `Token` | `varchar(256)` | NOT NULL |  |  |
| 3 | `UserId` | `int` | NOT NULL |  |  |
| 4 | `IsRevoked` | `bit` | NOT NULL |  | `((0))` |
| 5 | `ExpiresAt` | `datetime2(7)` | NOT NULL |  |  |
| 6 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.RolePermissions
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `RoleId` | `int` | NOT NULL |  |  |
| 2 | `PermissionId` | `int` | NOT NULL |  |  |

### dbo.Roles
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `RoleId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `RoleName` | `nvarchar(50)` | NOT NULL |  |  |
| 3 | `PermissionsJson` | `nvarchar(max)` | NULL |  |  |
| 4 | `IsActive` | `bit` | NOT NULL |  | `((1))` |

### dbo.SmsLogs
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `SmsLogId` | `bigint` | NOT NULL | IDENTITY |  |
| 2 | `ReceiptId` | `bigint` | NULL |  |  |
| 3 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 4 | `TemplateId` | `int` | NOT NULL |  |  |
| 5 | `Content` | `nvarchar(500)` | NOT NULL |  |  |
| 6 | `Status` | `varchar(20)` | NOT NULL |  |  |
| 7 | `ProviderResponse` | `nvarchar(max)` | NULL |  |  |
| 8 | `SentAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

### dbo.SmsTemplates
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `TemplateId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `TemplateName` | `nvarchar(100)` | NOT NULL |  |  |
| 3 | `ContentEn` | `nvarchar(500)` | NOT NULL |  |  |
| 4 | `ContentMr` | `nvarchar(500)` | NULL |  |  |
| 5 | `DLTTemplateId` | `varchar(50)` | NOT NULL |  |  |

### dbo.Users
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `UserId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `MobileNumber` | `varchar(10)` | NOT NULL |  |  |
| 3 | `PasswordHash` | `varchar(200)` | NULL |  |  |
| 4 | `RoleId` | `int` | NOT NULL |  |  |
| 5 | `FullName` | `nvarchar(150)` | NOT NULL |  |  |
| 6 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 7 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 8 | `LastLoginAt` | `datetime2(7)` | NULL |  |  |
| 9 | `Email` | `varchar(150)` | NULL |  |  |
| 10 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 11 | `WindowsIdentity` | `varchar(256)` | NULL |  |  |
| 12 | `EmployeeSerialNo` | `int` | NOT NULL |  |  |
| 13 | `SMCEmployeeId` | `nvarchar(256)` | NULL |  |  |

### dbo.ZoneMaster
| Ordinal | Column | SQL type | Nullability | Identity / computed | Default |
|---:|---|---|---|---|---|
| 1 | `ZoneId` | `int` | NOT NULL | IDENTITY |  |
| 2 | `ZoneCode` | `varchar(30)` | NULL |  |  |
| 3 | `ZoneName` | `nvarchar(150)` | NOT NULL |  |  |
| 4 | `ZoneNameMr` | `nvarchar(150)` | NULL |  |  |
| 5 | `IsActive` | `bit` | NOT NULL |  | `((1))` |
| 6 | `CreatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |
| 7 | `UpdatedAt` | `datetime2(7)` | NOT NULL |  | `(sysutcdatetime())` |

## Per-table footprint
| Table | Rows | Reserved MB | Used MB |
|---|---:|---:|---:|
| `__EFMigrationsHistory` | 4 | 0.070 | 0.016 |
| `AccountHeads` | 1 | 0.211 | 0.047 |
| `AuditLogs` | 400 | 0.469 | 0.391 |
| `BusinessTypes` | 0 | 0.000 | 0.000 |
| `Customers` | 2 | 0.141 | 0.031 |
| `Departments` | 1 | 0.211 | 0.047 |
| `EducationTypes` | 0 | 0.000 | 0.000 |
| `EmployeeMarketAssignment` | 12 | 0.211 | 0.047 |
| `ExcelImportBatch` | 1 | 0.070 | 0.016 |
| `ExcelImportStaging` | 216 | 0.398 | 0.273 |
| `FeriParvanaPermits` | 6 | 0.422 | 0.094 |
| `GaleOtaCustomerMaster` | 216 | 0.281 | 0.109 |
| `GaleOtaRecords` | 0 | 0.000 | 0.000 |
| `GSTConfiguration` | 1 | 0.070 | 0.016 |
| `LicenseTypes` | 1 | 0.141 | 0.031 |
| `LoginHistory` | 218 | 0.070 | 0.070 |
| `MandaiCustomerIdentity` | 0 | 0.000 | 0.000 |
| `MandaiOtpRequests` | 0 | 0.000 | 0.000 |
| `MandaiSettings` | 1 | 0.070 | 0.016 |
| `Markets` | 11 | 0.141 | 0.031 |
| `MasterImportHistory` | 3 | 0.070 | 0.016 |
| `MenuItems` | 0 | 0.000 | 0.000 |
| `MobileApiIdempotencyRequests` | 21 | 0.070 | 0.016 |
| `MobileOtpRequests` | 1 | 0.211 | 0.047 |
| `MobileSessions` | 0 | 0.000 | 0.000 |
| `Orders` | 0 | 0.000 | 0.000 |
| `OtaGaleParvanaConfiguration` | 1 | 0.070 | 0.016 |
| `OtaGaleParvanaFeeHistory` | 0 | 0.000 | 0.000 |
| `OtpRequests` | 189 | 0.281 | 0.094 |
| `ParvanaAnnualPayment` | 0 | 0.000 | 0.000 |
| `PaymentAttempts` | 3 | 0.141 | 0.031 |
| `Payments` | 10 | 0.141 | 0.031 |
| `PaymentTransactions` | 0 | 0.000 | 0.000 |
| `PendingReceiptPayments` | 18 | 0.070 | 0.031 |
| `Permissions` | 16 | 0.141 | 0.031 |
| `PethMaster` | 56 | 0.141 | 0.031 |
| `PheriParvanaPhoto` | 0 | 0.000 | 0.000 |
| `PropertyDetails` | 20 | 0.141 | 0.031 |
| `RateCard` | 0 | 0.000 | 0.000 |
| `ReceiptDetails` | 4 | 0.211 | 0.047 |
| `ReceiptDownloadTokens` | 0 | 0.000 | 0.000 |
| `ReceiptNumberSequences` | 1 | 0.070 | 0.016 |
| `Receipts` | 22 | 0.633 | 0.141 |
| `ReceiptSequences` | 3 | 0.141 | 0.031 |
| `ReceiptSettlement` | 2 | 0.141 | 0.031 |
| `ReceiptSmsNotifications` | 0 | 0.000 | 0.000 |
| `ReceiptTypes` | 3 | 0.141 | 0.031 |
| `RefreshTokens` | 92 | 0.211 | 0.078 |
| `RolePermissions` | 28 | 0.070 | 0.016 |
| `Roles` | 6 | 0.141 | 0.031 |
| `SmsLogs` | 0 | 0.000 | 0.000 |
| `SmsTemplates` | 0 | 0.000 | 0.000 |
| `Users` | 9 | 0.352 | 0.078 |
| `ZoneMaster` | 0 | 0.000 | 0.000 |

## Direct SQL references in checked-out C# source
This scan detects table names in SQL `FROM`, `JOIN`, `UPDATE`, `INTO`, or `TABLE` clauses. A missing match is not proof of no external consumer.
| Table | SQL references | Source files |
|---|---:|---|
| `__EFMigrationsHistory` | 0 | None found |
| `AccountHeads` | 0 | None found |
| `AuditLogs` | 5 | AuditLogs.aspx.cs; AuditLogger.cs |
| `BusinessTypes` | 0 | None found |
| `Customers` | 16 | ReceiptSmsService.cs; Receipts.aspx.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs; Customers.aspx.cs; Dashboard.aspx.cs |
| `Departments` | 0 | None found |
| `EducationTypes` | 0 | None found |
| `EmployeeMarketAssignment` | 7 | Reports.aspx.cs; ReceiptSmsService.cs; Receipts.aspx.cs; ReceiptPdf.aspx.cs; NewReceipt.aspx.cs; Dashboard.aspx.cs |
| `ExcelImportBatch` | 0 | None found |
| `ExcelImportStaging` | 0 | None found |
| `FeriParvanaPermits` | 3 | ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs |
| `GaleOtaCustomerMaster` | 13 | NewReceipt.aspx.cs; MasterData.aspx.cs; ExcelMasterService.cs |
| `GaleOtaRecords` | 6 | NewReceipt.aspx.cs |
| `GSTConfiguration` | 4 | NewReceipt.aspx.cs; Masters.aspx.cs |
| `LicenseTypes` | 0 | None found |
| `LoginHistory` | 1 | Login.aspx.cs |
| `MandaiCustomerIdentity` | 4 | ReceiptVerificationService.cs; NewReceipt.aspx.cs |
| `MandaiOtpRequests` | 0 | None found |
| `MandaiSettings` | 0 | None found |
| `Markets` | 24 | Reports.aspx.cs; Receipts.aspx.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs; Masters.aspx.cs; Customers.aspx.cs; Dashboard.aspx.cs |
| `MasterImportHistory` | 2 | MasterData.aspx.cs |
| `MenuItems` | 0 | None found |
| `MobileApiIdempotencyRequests` | 0 | None found |
| `MobileOtpRequests` | 0 | None found |
| `MobileSessions` | 0 | None found |
| `Orders` | 0 | None found |
| `OtaGaleParvanaConfiguration` | 5 | NewReceipt.aspx.cs; Masters.aspx.cs |
| `OtaGaleParvanaFeeHistory` | 2 | Masters.aspx.cs |
| `OtpRequests` | 7 | Login.aspx.cs |
| `ParvanaAnnualPayment` | 0 | None found |
| `PaymentAttempts` | 0 | None found |
| `Payments` | 8 | ReceiptVerificationService.cs; NewReceipt.aspx.cs |
| `PaymentTransactions` | 2 | ReceiptVerificationService.cs; NewReceipt.aspx.cs |
| `PendingReceiptPayments` | 5 | NewReceipt.aspx.cs |
| `Permissions` | 1 | ReceiptSmsService.cs |
| `PethMaster` | 19 | Receipts.aspx.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs; MasterData.aspx.cs; ExcelMasterService.cs |
| `PheriParvanaPhoto` | 0 | None found |
| `PropertyDetails` | 13 | ReceiptVerificationService.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs; Customers.aspx.cs |
| `RateCard` | 1 | NewReceipt.aspx.cs |
| `ReceiptDetails` | 3 | ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs |
| `ReceiptDownloadTokens` | 3 | ReceiptSmsService.cs; ReceiptPdf.aspx.cs |
| `ReceiptNumberSequences` | 0 | None found |
| `Receipts` | 38 | Security.cs; Reports.aspx.cs; ReceiptVerificationService.cs; ReceiptSmsService.cs; Receipts.aspx.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs; Customers.aspx.cs; Dashboard.aspx.cs |
| `ReceiptSequences` | 6 | NewReceipt.aspx.cs |
| `ReceiptSettlement` | 5 | ReceiptVerificationService.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs |
| `ReceiptSmsNotifications` | 3 | ReceiptSmsService.cs |
| `ReceiptTypes` | 26 | Security.cs; ReceiptVerificationService.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs; Masters.aspx.cs |
| `RefreshTokens` | 0 | None found |
| `RolePermissions` | 1 | ReceiptSmsService.cs |
| `Roles` | 12 | ReceiptSmsService.cs; Masters.aspx.cs; Login.aspx.cs; AuditLogger.cs |
| `SmsLogs` | 0 | None found |
| `SmsTemplates` | 0 | None found |
| `Users` | 29 | Security.cs; Reports.aspx.cs; ReceiptSmsService.cs; Receipts.aspx.cs; ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; Masters.aspx.cs; Login.aspx.cs; AuditLogs.aspx.cs; Dashboard.aspx.cs; AuditLogger.cs |
| `ZoneMaster` | 14 | ReceiptPdf.aspx.cs; ReceiptDetail.aspx.cs; NewReceipt.aspx.cs; MasterData.aspx.cs |

## Index catalog
| Table | Index | Type | PK | Unique | Unique constraint | Filter | Key / included columns |
|---|---|---|---|---|---|---|---|
| `__EFMigrationsHistory` | `PK___EFMigrationsHistory` | CLUSTERED | True | True | False |  | [MigrationId] |
| `AccountHeads` | `PK__AccountH__0F830A99B8D36F4E` | CLUSTERED | True | True | False |  | [AccountHeadId] |
| `AccountHeads` | `UQ__AccountH__6E3E206F899D4677` | NONCLUSTERED | False | True | True |  | [AccountHeadName] |
| `AccountHeads` | `IX_AccountHeads_AccountHeadName` | NONCLUSTERED | False | True | False |  | [AccountHeadName] |
| `AuditLogs` | `PK__AuditLog__EB5F6CBD9942AC85` | CLUSTERED | True | True | False |  | [AuditLogId] |
| `AuditLogs` | `IX_AuditLogs_Entity` | NONCLUSTERED | False | False | False |  | [EntityType],[EntityId] |
| `AuditLogs` | `IX_AuditLogs_Timestamp_AuditLogId` | NONCLUSTERED | False | False | False |  | [UserId](include),[Action](include),[EntityType](include),[EntityId](include),[Timestamp],[AuditLogId] |
| `AuditLogs` | `IX_AuditLogs_Filter` | NONCLUSTERED | False | False | False |  | [Timestamp],[ModuleName],[Action],[Success] |
| `BusinessTypes` | `PK__Business__1D43DEC0C7FD23B3` | CLUSTERED | True | True | False |  | [BusinessTypeId] |
| `Customers` | `PK__Customer__A4AE64D825F279BA` | CLUSTERED | True | True | False |  | [CustomerId] |
| `Customers` | `UQ__Customer__250375B1B2CA57B1` | NONCLUSTERED | False | True | True |  | [MobileNumber] |
| `Departments` | `PK__Departme__B2079BED1CB82DBD` | CLUSTERED | True | True | False |  | [DepartmentId] |
| `Departments` | `UQ__Departme__D949CC3427C233E4` | NONCLUSTERED | False | True | True |  | [DepartmentName] |
| `Departments` | `IX_Departments_DepartmentName` | NONCLUSTERED | False | True | False |  | [DepartmentName] |
| `EducationTypes` | `PK__Educatio__D24CA013477E184A` | CLUSTERED | True | True | False |  | [EducationTypeId] |
| `EmployeeMarketAssignment` | `PK__Employee__3214EC0776F97E78` | CLUSTERED | True | True | False |  | [Id] |
| `EmployeeMarketAssignment` | `IX_EMA_User` | NONCLUSTERED | False | False | False |  | [UserId],[AssignedTo] |
| `EmployeeMarketAssignment` | `UX_EMA_User_Market_Active` | NONCLUSTERED | False | True | False | `([AssignedTo] IS NULL AND [IsActive]=(1))` | [UserId],[MarketId] |
| `ExcelImportBatch` | `PK__ExcelImp__5D55CE587840FA44` | CLUSTERED | True | True | False |  | [BatchId] |
| `ExcelImportStaging` | `PK__ExcelImp__8C0472A004416016` | CLUSTERED | True | True | False |  | [StagingId] |
| `ExcelImportStaging` | `UQ_ExcelImportStaging_BatchRow` | NONCLUSTERED | False | True | True |  | [BatchId],[WorksheetName],[WorksheetRow] |
| `ExcelImportStaging` | `IX_ExcelImportStaging_BatchValid` | NONCLUSTERED | False | False | False |  | [BatchId],[IsValid],[IsImported] |
| `FeriParvanaPermits` | `PK__FeriParv__0B0E6DD0312F7241` | CLUSTERED | True | True | False |  | [PermitId] |
| `FeriParvanaPermits` | `UQ__FeriParv__DA3C94EE99370C21` | NONCLUSTERED | False | True | True |  | [PermitNumber] |
| `FeriParvanaPermits` | `IX_FeriParvanaPermits_Market_Status` | NONCLUSTERED | False | False | False |  | [MarketId],[Status],[LicenseValidTo] |
| `FeriParvanaPermits` | `IX_FeriParvanaPermits_CustomerId` | NONCLUSTERED | False | False | False |  | [CustomerId] |
| `FeriParvanaPermits` | `IX_FeriParvanaPermits_DepartmentId` | NONCLUSTERED | False | False | False |  | [DepartmentId] |
| `FeriParvanaPermits` | `IX_FeriParvanaPermits_MarketId` | NONCLUSTERED | False | False | False |  | [MarketId] |
| `GaleOtaCustomerMaster` | `PK__GaleOtaC__5D1ED03E9A12487D` | CLUSTERED | True | True | False |  | [CustomerMasterId] |
| `GaleOtaCustomerMaster` | `IX_GaleOtaCustomerMaster_PTN` | NONCLUSTERED | False | False | False |  | [SourceType](include),[GaleOtaNumber](include),[PTNNumber] |
| `GaleOtaCustomerMaster` | `UX_GaleOtaCustomerMaster_OtaNumber` | NONCLUSTERED | False | True | False | `([SourceType]='Ota' AND [GaleOtaNumber] IS NOT NULL)` | [GaleOtaNumber] |
| `GaleOtaCustomerMaster` | `UX_GaleOtaCustomerMaster_GalePtn` | NONCLUSTERED | False | True | False | `([SourceType]='Gale' AND [PTNNumber] IS NOT NULL)` | [PTNNumber] |
| `GaleOtaRecords` | `PK__GaleOtaR__3FDCD97575A9E641` | CLUSTERED | True | True | False |  | [GaleOtaRecordId] |
| `GaleOtaRecords` | `UX_GaleOtaRecords_ExternalKey` | NONCLUSTERED | False | True | False |  | [ExternalKey] |
| `GaleOtaRecords` | `IX_GaleOtaRecords_Identity` | NONCLUSTERED | False | False | False |  | [IdentityId],[IsActive] |
| `GaleOtaRecords` | `IX_GaleOtaRecords_MarketPeth` | NONCLUSTERED | False | False | False |  | [MarketId],[PethId],[IsActive] |
| `GSTConfiguration` | `PK__GSTConfi__C3BC335CBF2F84C9` | CLUSTERED | True | True | False |  | [ConfigId] |
| `LicenseTypes` | `PK__LicenseT__48F794F8AD0E4562` | CLUSTERED | True | True | False |  | [LicenseTypeId] |
| `LicenseTypes` | `UQ__LicenseT__13C4CD905308F4EB` | NONCLUSTERED | False | True | True |  | [LicenseTypeName] |
| `LoginHistory` | `PK__LoginHis__2773EA9FC24D65AF` | CLUSTERED | True | True | False |  | [LoginHistoryId] |
| `MandaiCustomerIdentity` | `PK__MandaiCu__30667A455DAD9BC8` | CLUSTERED | True | True | False |  | [IdentityId] |
| `MandaiCustomerIdentity` | `UX_MandaiCustomerIdentity_PtnNumber` | NONCLUSTERED | False | True | False | `([PtnNumber] IS NOT NULL)` | [PtnNumber] |
| `MandaiOtpRequests` | `PK__MandaiOt__BA5178BEE540D669` | CLUSTERED | True | True | False |  | [OtpRequestId] |
| `MandaiOtpRequests` | `IX_MandaiOtpRequests_Mobile_CreatedAtUtc` | NONCLUSTERED | False | False | False |  | [MobileNumber],[CreatedAtUtc] |
| `MandaiOtpRequests` | `IX_MandaiOtpRequests_ClientIp_CreatedAtUtc` | NONCLUSTERED | False | False | False |  | [ClientIp],[CreatedAtUtc] |
| `MandaiSettings` | `PK_MandaiSettings` | CLUSTERED | True | True | False |  | [SettingKey] |
| `Markets` | `PK__Markets__74B186AF4A856815` | CLUSTERED | True | True | False |  | [MarketId] |
| `Markets` | `UQ__Markets__F5ED8420A1754B66` | NONCLUSTERED | False | True | True |  | [MarketCode] |
| `MasterImportHistory` | `PK__MasterIm__869767EA309DDE80` | CLUSTERED | True | True | False |  | [ImportId] |
| `MenuItems` | `PK__MenuItem__3213E83FCF5A59AC` | CLUSTERED | True | True | False |  | [id] |
| `MenuItems` | `UQ__MenuItem__72E12F1BE99DAA57` | NONCLUSTERED | False | True | True |  | [name] |
| `MobileApiIdempotencyRequests` | `PK_MobileApiIdempotencyRequests` | CLUSTERED | True | True | False |  | [UserId],[Operation],[IdempotencyKey] |
| `MobileOtpRequests` | `PK__MobileOt__3143C4A340687919` | CLUSTERED | True | True | False |  | [OtpId] |
| `MobileOtpRequests` | `IX_MobileOtp_Mobile_Created` | NONCLUSTERED | False | False | False |  | [MobileNumber],[CreatedAt] |
| `MobileOtpRequests` | `IX_MobileOtp_Ip_Created` | NONCLUSTERED | False | False | False | `([RequestIp] IS NOT NULL)` | [RequestIp],[CreatedAt] |
| `MobileSessions` | `PK__MobileSe__C9F4929083097B40` | CLUSTERED | True | True | False |  | [SessionId] |
| `MobileSessions` | `UX_MobileSessions_RefreshHash` | NONCLUSTERED | False | True | False |  | [RefreshTokenHash] |
| `MobileSessions` | `IX_MobileSessions_Previous` | NONCLUSTERED | False | False | False | `([PreviousRefreshTokenHash] IS NOT NULL)` | [PreviousRefreshTokenHash] |
| `MobileSessions` | `IX_MobileSessions_User` | NONCLUSTERED | False | False | False |  | [UserId],[RevokedAt] |
| `Orders` | `PK__Orders__3213E83FCE0D9A45` | CLUSTERED | True | True | False |  | [id] |
| `Orders` | `UQ__Orders__6296129F9BED9A18` | NONCLUSTERED | False | True | True |  | [orderNumber] |
| `OtaGaleParvanaConfiguration` | `PK__OtaGaleP__95AA53BB1FDCCCF0` | CLUSTERED | True | True | False |  | [ConfigurationId] |
| `OtaGaleParvanaFeeHistory` | `PK__OtaGaleP__4D7B4ABDE6458D66` | CLUSTERED | True | True | False |  | [HistoryId] |
| `OtaGaleParvanaFeeHistory` | `IX_OtaGaleParvanaFeeHistory_ChangedAt` | NONCLUSTERED | False | False | False |  | [ChangedAt],[HistoryId] |
| `OtpRequests` | `PK__OtpReque__3143C4A30A2D94CD` | CLUSTERED | True | True | False |  | [OtpId] |
| `OtpRequests` | `IX_Otp_Mobile` | NONCLUSTERED | False | False | False |  | [MobileNumber],[ExpiresAt] |
| `OtpRequests` | `IX_OtpRequests_Mobile_CreatedAt` | NONCLUSTERED | False | False | False |  | [MobileNumber],[CreatedAt] |
| `OtpRequests` | `IX_OtpRequests_Ip_CreatedAt` | NONCLUSTERED | False | False | False | `([RequestIp] IS NOT NULL)` | [RequestIp],[CreatedAt] |
| `ParvanaAnnualPayment` | `PK__ParvanaA__F949EB4FF62C6B85` | CLUSTERED | True | True | False |  | [ParvanaAnnualPaymentId] |
| `ParvanaAnnualPayment` | `UX_ParvanaAnnualPayment_CustomerYear` | NONCLUSTERED | False | True | False | `([PaymentStatus] IN ('Paid', 'Pending'))` | [CustomerId],[FinancialYear] |
| `ParvanaAnnualPayment` | `IX_ParvanaAnnualPayment_Permit` | NONCLUSTERED | False | False | False |  | [PermitId],[FinancialYear] |
| `PaymentAttempts` | `PK__PaymentA__1D02F9A7A77D855B` | CLUSTERED | True | True | False |  | [PaymentAttemptId] |
| `PaymentAttempts` | `UX_PaymentAttempts_OrderId` | NONCLUSTERED | False | True | False | `([GatewayOrderId] IS NOT NULL)` | [GatewayOrderId] |
| `PaymentAttempts` | `UX_PaymentAttempts_GatewayPayment` | NONCLUSTERED | False | True | False | `([GatewayPaymentId] IS NOT NULL)` | [Gateway],[GatewayPaymentId] |
| `Payments` | `PK__Payments__9B556A386C832459` | CLUSTERED | True | True | False |  | [PaymentId] |
| `Payments` | `UQ_Payments_ReceiptId` | NONCLUSTERED | False | True | True |  | [ReceiptId] |
| `PaymentTransactions` | `PK__PaymentT__C22AEFE015EE85FB` | CLUSTERED | True | True | False |  | [PaymentTransactionId] |
| `PaymentTransactions` | `UX_PaymentTransactions_Reference` | NONCLUSTERED | False | True | False |  | [TransactionReference] |
| `PaymentTransactions` | `IX_PaymentTransactions_PropertyStatus` | NONCLUSTERED | False | False | False |  | [PropertyId],[Status],[PaymentDate] |
| `PaymentTransactions` | `IX_PaymentTransactions_Receipt` | NONCLUSTERED | False | False | False |  | [ReceiptId],[PaymentDate] |
| `PendingReceiptPayments` | `PK__PendingR__C3905BCF63CC6E27` | CLUSTERED | True | True | False |  | [OrderId] |
| `Permissions` | `PK__Permissi__EFA6FB2FCB272D2A` | CLUSTERED | True | True | False |  | [PermissionId] |
| `Permissions` | `UQ__Permissi__91FE57500FCBB572` | NONCLUSTERED | False | True | True |  | [PermissionCode] |
| `PethMaster` | `PK__PethMast__077F026A9E77D6CD` | CLUSTERED | True | True | False |  | [PethId] |
| `PethMaster` | `UQ_PethMaster_ExternalId` | NONCLUSTERED | False | True | True |  | [ExternalPethId] |
| `PheriParvanaPhoto` | `PK__PheriPar__86CAE4025CEE9774` | CLUSTERED | True | True | False |  | [PheriParvanaPhotoId] |
| `PheriParvanaPhoto` | `IX_PheriParvanaPhoto_Permit` | NONCLUSTERED | False | False | False |  | [PermitId],[IsRemoved],[UploadedAt] |
| `PropertyDetails` | `PK__Property__70C9A73556DC3F4B` | CLUSTERED | True | True | False |  | [PropertyId] |
| `PropertyDetails` | `UX_Property_Market_OtaGale` | NONCLUSTERED | False | True | False |  | [MarketId],[OtaGaleNo] |
| `RateCard` | `PK__RateCard__00239DB3145F0734` | CLUSTERED | True | True | False |  | [RateCardId] |
| `ReceiptDetails` | `PK__ReceiptD__82FADEFBBEC96C89` | CLUSTERED | True | True | False |  | [ReceiptDetailId] |
| `ReceiptDetails` | `IX_ReceiptDetails_ReceiptId` | NONCLUSTERED | False | False | False |  | [ReceiptId] |
| `ReceiptDetails` | `IX_ReceiptDetails_AccountHeadId` | NONCLUSTERED | False | False | False |  | [AccountHeadId] |
| `ReceiptDownloadTokens` | `PK__ReceiptD__BCB33F93D1F38FE2` | CLUSTERED | True | True | False |  | [TokenHash] |
| `ReceiptDownloadTokens` | `IX_ReceiptDownloadTokens_Receipt` | NONCLUSTERED | False | False | False |  | [ReceiptId],[ExpiresAt] |
| `ReceiptNumberSequences` | `PK__ReceiptN__BAD6149161D43FB8` | CLUSTERED | True | True | False |  | [SequenceId] |
| `Receipts` | `PK__Receipts__CC08C420FC144B51` | CLUSTERED | True | True | False |  | [ReceiptId] |
| `Receipts` | `UQ__Receipts__C08AFDAB2238E102` | NONCLUSTERED | False | True | True |  | [ReceiptNumber] |
| `Receipts` | `IX_Receipts_Date_Market` | NONCLUSTERED | False | False | False |  | [IssueDate],[MarketId] |
| `Receipts` | `IX_Receipts_Employee_Date` | NONCLUSTERED | False | False | False |  | [EmployeeUserId],[IssueDate] |
| `Receipts` | `IX_Receipts_Status` | NONCLUSTERED | False | False | False |  | [Status] |
| `Receipts` | `IX_Receipts_CreditNoteRef` | NONCLUSTERED | False | False | False |  | [CreditNoteRefId] |
| `Receipts` | `UX_Receipts_IdempotencyKey` | NONCLUSTERED | False | True | False | `([IdempotencyKey] IS NOT NULL)` | [IdempotencyKey] |
| `Receipts` | `IX_Receipts_AccountHeadId` | NONCLUSTERED | False | False | False |  | [AccountHeadId] |
| `Receipts` | `IX_Receipts_DepartmentId` | NONCLUSTERED | False | False | False |  | [DepartmentId] |
| `Receipts` | `IX_Receipts_FeriParvanaPermitId` | NONCLUSTERED | False | False | False |  | [FeriParvanaPermitId] |
| `ReceiptSequences` | `PK__ReceiptS__3214EC073340D82D` | CLUSTERED | True | True | False |  | [Id] |
| `ReceiptSequences` | `UX_ReceiptSequences` | NONCLUSTERED | False | True | True |  | [MarketId],[FinancialYear] |
| `ReceiptSettlement` | `PK__ReceiptS__CC08C42048C2F6A8` | CLUSTERED | True | True | False |  | [ReceiptId] |
| `ReceiptSettlement` | `IX_ReceiptSettlement_PropertyBalance` | NONCLUSTERED | False | False | False |  | [PropertyId],[RemainingPendingAmount] |
| `ReceiptSmsNotifications` | `PK__ReceiptS__20CF2E12035193FA` | CLUSTERED | True | True | False |  | [NotificationId] |
| `ReceiptSmsNotifications` | `UX_ReceiptSmsNotifications_InitialPaid` | NONCLUSTERED | False | True | False | `([NotificationType]='Paid')` | [ReceiptId] |
| `ReceiptTypes` | `PK__ReceiptT__F7EA95E6E89EAC92` | CLUSTERED | True | True | False |  | [ReceiptTypeId] |
| `ReceiptTypes` | `UQ__ReceiptT__D4E7DFA81A9D85B1` | NONCLUSTERED | False | True | True |  | [TypeName] |
| `RefreshTokens` | `PK__RefreshT__F5845E3940FC7403` | CLUSTERED | True | True | False |  | [RefreshTokenId] |
| `RefreshTokens` | `UX_RefreshTokens_Token` | NONCLUSTERED | False | True | False |  | [Token] |
| `RefreshTokens` | `IX_RefreshTokens_ExpiresAt` | NONCLUSTERED | False | False | False |  | [ExpiresAt] |
| `RolePermissions` | `PK_RolePermissions` | CLUSTERED | True | True | False |  | [RoleId],[PermissionId] |
| `Roles` | `PK__Roles__8AFACE1A4FF35AA0` | CLUSTERED | True | True | False |  | [RoleId] |
| `Roles` | `UQ__Roles__8A2B616012501C40` | NONCLUSTERED | False | True | True |  | [RoleName] |
| `SmsLogs` | `PK__SmsLogs__7024EE35431A5012` | CLUSTERED | True | True | False |  | [SmsLogId] |
| `SmsTemplates` | `PK__SmsTempl__F87ADD27971EBC6E` | CLUSTERED | True | True | False |  | [TemplateId] |
| `Users` | `PK__Users__1788CC4CDB4201AC` | CLUSTERED | True | True | False |  | [UserId] |
| `Users` | `UQ__Users__250375B1242C91E8` | NONCLUSTERED | False | True | True |  | [MobileNumber] |
| `Users` | `UX_Users_WindowsIdentity` | NONCLUSTERED | False | True | False | `([WindowsIdentity] IS NOT NULL AND [WindowsIdentity]<>'')` | [WindowsIdentity] |
| `Users` | `UX_Users_Email` | NONCLUSTERED | False | True | False | `([Email] IS NOT NULL AND [Email]<>'')` | [Email] |
| `Users` | `UX_Users_EmployeeSerialNo` | NONCLUSTERED | False | True | False |  | [EmployeeSerialNo] |
| `Users` | `UX_Users_SMCEmployeeId` | NONCLUSTERED | False | True | False | `([SMCEmployeeId] IS NOT NULL AND [SMCEmployeeId]<>N'')` | [SMCEmployeeId] |
| `ZoneMaster` | `PK__ZoneMast__601667B5007D46F6` | CLUSTERED | True | True | False |  | [ZoneId] |
| `ZoneMaster` | `UQ_ZoneMaster_Name` | NONCLUSTERED | False | True | True |  | [ZoneName] |

## Foreign-key catalog
| Constraint | Parent | Referenced | On delete | On update | Disabled | Untrusted |
|---|---|---|---|---|---|---|
| `FK__AuditLogs__UserI__693CA210` | `AuditLogs.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_AuditLogs_Employee` | `AuditLogs.EmployeeId` | `Users.EmployeeSerialNo` | NO_ACTION | NO_ACTION | False | False |
| `FK__EmployeeM__Marke__31EC6D26` | `EmployeeMarketAssignment.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK__EmployeeM__UserI__30F848ED` | `EmployeeMarketAssignment.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ExcelImportBatch_Users` | `ExcelImportBatch.ImportedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ExcelImportStaging_Batch` | `ExcelImportStaging.BatchId` | `ExcelImportBatch.BatchId` | NO_ACTION | NO_ACTION | False | False |
| `FK__FeriParva__Custo__1EA48E88` | `FeriParvanaPermits.CustomerId` | `Customers.CustomerId` | NO_ACTION | NO_ACTION | False | False |
| `FK__FeriParva__Depar__208CD6FA` | `FeriParvanaPermits.DepartmentId` | `Departments.DepartmentId` | NO_ACTION | NO_ACTION | False | False |
| `FK__FeriParva__Marke__1F98B2C1` | `FeriParvanaPermits.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK_FeriParvanaPermits_Customers_CustomerId` | `FeriParvanaPermits.CustomerId` | `Customers.CustomerId` | CASCADE | NO_ACTION | False | False |
| `FK_FeriParvanaPermits_Departments_DepartmentId` | `FeriParvanaPermits.DepartmentId` | `Departments.DepartmentId` | NO_ACTION | NO_ACTION | False | False |
| `FK_FeriParvanaPermits_LicenseTypes` | `FeriParvanaPermits.LicenseTypeId` | `LicenseTypes.LicenseTypeId` | NO_ACTION | NO_ACTION | False | False |
| `FK_FeriParvanaPermits_Markets_MarketId` | `FeriParvanaPermits.MarketId` | `Markets.MarketId` | CASCADE | NO_ACTION | False | False |
| `FK_GaleOtaRecords_Identity` | `GaleOtaRecords.IdentityId` | `MandaiCustomerIdentity.IdentityId` | NO_ACTION | NO_ACTION | False | False |
| `FK_GaleOtaRecords_Markets` | `GaleOtaRecords.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK_GaleOtaRecords_PethMaster` | `GaleOtaRecords.PethId` | `PethMaster.PethId` | NO_ACTION | NO_ACTION | False | False |
| `FK__GSTConfig__Marke__4AB81AF0` | `GSTConfiguration.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK__LoginHist__UserI__6D0D32F4` | `LoginHistory.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_MandaiCustomerIdentity_Customers` | `MandaiCustomerIdentity.CustomerId` | `Customers.CustomerId` | NO_ACTION | NO_ACTION | False | False |
| `FK__MandaiOtp__UserI__1B9317B3` | `MandaiOtpRequests.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_MandaiSettings_Users` | `MandaiSettings.UpdatedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK__MasterImp__Impor__4707859D` | `MasterImportHistory.ImportedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_MobileApiIdempotencyRequests_Users` | `MobileApiIdempotencyRequests.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_MobileSessions_Users` | `MobileSessions.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK__OtaGalePa__Updat__55BFB948` | `OtaGaleParvanaConfiguration.UpdatedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK__OtaGalePa__Chang__68D28DBC` | `OtaGaleParvanaFeeHistory.ChangedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ParvanaAnnualPayment_Customer` | `ParvanaAnnualPayment.CustomerId` | `Customers.CustomerId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ParvanaAnnualPayment_Permit` | `ParvanaAnnualPayment.PermitId` | `FeriParvanaPermits.PermitId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ParvanaAnnualPayment_Receipt` | `ParvanaAnnualPayment.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ParvanaAnnualPayment_User` | `ParvanaAnnualPayment.CreatedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK__PaymentAt__Recei__7FEAFD3E` | `PaymentAttempts.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Payments_Receipts` | `Payments.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PaymentTransactions_Customers` | `PaymentTransactions.CustomerId` | `Customers.CustomerId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PaymentTransactions_Properties` | `PaymentTransactions.PropertyId` | `PropertyDetails.PropertyId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PaymentTransactions_Receipts` | `PaymentTransactions.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PaymentTransactions_Reversals` | `PaymentTransactions.ReversesPaymentTransactionId` | `PaymentTransactions.PaymentTransactionId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PaymentTransactions_Users` | `PaymentTransactions.CreatedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK__PendingRe__Recei__7CD98669` | `PendingReceiptPayments.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK__PendingRe__UserI__7AF13DF7` | `PendingReceiptPayments.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PethMaster_Markets` | `PethMaster.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PheriParvanaPhoto_Permit` | `PheriParvanaPhoto.PermitId` | `FeriParvanaPermits.PermitId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PheriParvanaPhoto_RemovedBy` | `PheriParvanaPhoto.RemovedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_PheriParvanaPhoto_User` | `PheriParvanaPhoto.UploadedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK__PropertyD__Busin__44FF419A` | `PropertyDetails.BusinessTypeId` | `BusinessTypes.BusinessTypeId` | NO_ACTION | NO_ACTION | False | False |
| `FK__PropertyD__Custo__4316F928` | `PropertyDetails.CustomerId` | `Customers.CustomerId` | NO_ACTION | NO_ACTION | False | False |
| `FK__PropertyD__Educa__45F365D3` | `PropertyDetails.EducationTypeId` | `EducationTypes.EducationTypeId` | NO_ACTION | NO_ACTION | False | False |
| `FK__PropertyD__Marke__440B1D61` | `PropertyDetails.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK__RateCard__Market__4D94879B` | `RateCard.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK__RateCard__Receip__4E88ABD4` | `RateCard.ReceiptTypeId` | `ReceiptTypes.ReceiptTypeId` | NO_ACTION | NO_ACTION | False | False |
| `FK__ReceiptDe__Accou__282DF8C2` | `ReceiptDetails.AccountHeadId` | `AccountHeads.AccountHeadId` | NO_ACTION | NO_ACTION | False | False |
| `FK__ReceiptDe__Recei__2739D489` | `ReceiptDetails.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ReceiptDetails_AccountHeads_AccountHeadId` | `ReceiptDetails.AccountHeadId` | `AccountHeads.AccountHeadId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ReceiptDetails_Receipts_ReceiptId` | `ReceiptDetails.ReceiptId` | `Receipts.ReceiptId` | CASCADE | NO_ACTION | False | False |
| `FK__ReceiptDo__Recei__3429BB53` | `ReceiptDownloadTokens.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK__Receipts__Custom__5441852A` | `Receipts.CustomerId` | `Customers.CustomerId` | NO_ACTION | NO_ACTION | False | False |
| `FK__Receipts__Employ__5629CD9C` | `Receipts.EmployeeUserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK__Receipts__Market__52593CB8` | `Receipts.MarketId` | `Markets.MarketId` | NO_ACTION | NO_ACTION | False | False |
| `FK__Receipts__Proper__5535A963` | `Receipts.PropertyId` | `PropertyDetails.PropertyId` | NO_ACTION | NO_ACTION | False | False |
| `FK__Receipts__Receip__534D60F1` | `Receipts.ReceiptTypeId` | `ReceiptTypes.ReceiptTypeId` | NO_ACTION | NO_ACTION | False | False |
| `FK__Receipts__Voided__59063A47` | `Receipts.VoidedBy` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_AccountHeads` | `Receipts.AccountHeadId` | `AccountHeads.AccountHeadId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_AccountHeads_AccountHeadId` | `Receipts.AccountHeadId` | `AccountHeads.AccountHeadId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_Departments` | `Receipts.DepartmentId` | `Departments.DepartmentId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_Departments_DepartmentId` | `Receipts.DepartmentId` | `Departments.DepartmentId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_FeriParvanaPermits` | `Receipts.FeriParvanaPermitId` | `FeriParvanaPermits.PermitId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_FeriParvanaPermits_FeriParvanaPermitId` | `Receipts.FeriParvanaPermitId` | `FeriParvanaPermits.PermitId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_PethMaster` | `Receipts.PethId` | `PethMaster.PethId` | NO_ACTION | NO_ACTION | False | False |
| `FK_Receipts_ZoneMaster` | `Receipts.ZoneId` | `ZoneMaster.ZoneId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ReceiptSettlement_Customers` | `ReceiptSettlement.CustomerId` | `Customers.CustomerId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ReceiptSettlement_PethMaster` | `ReceiptSettlement.PethId` | `PethMaster.PethId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ReceiptSettlement_Properties` | `ReceiptSettlement.PropertyId` | `PropertyDetails.PropertyId` | NO_ACTION | NO_ACTION | False | False |
| `FK_ReceiptSettlement_Receipts` | `ReceiptSettlement.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK__ReceiptSm__Recei__37FA4C37` | `ReceiptSmsNotifications.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK__RefreshTo__UserI__70DDC3D8` | `RefreshTokens.UserId` | `Users.UserId` | NO_ACTION | NO_ACTION | False | False |
| `FK_RolePermissions_Permissions` | `RolePermissions.PermissionId` | `Permissions.PermissionId` | NO_ACTION | NO_ACTION | False | False |
| `FK_RolePermissions_Roles` | `RolePermissions.RoleId` | `Roles.RoleId` | NO_ACTION | NO_ACTION | False | False |
| `FK__SmsLogs__Receipt__6477ECF3` | `SmsLogs.ReceiptId` | `Receipts.ReceiptId` | NO_ACTION | NO_ACTION | False | False |
| `FK__SmsLogs__Templat__656C112C` | `SmsLogs.TemplateId` | `SmsTemplates.TemplateId` | NO_ACTION | NO_ACTION | False | False |
| `FK__Users__RoleId__286302EC` | `Users.RoleId` | `Roles.RoleId` | NO_ACTION | NO_ACTION | False | False |

## Default and check constraints
| Type | Table | Column | Constraint | Definition |
|---|---|---|---|---|
|  | `AccountHeads` | IsActive | `DF__AccountHe__IsAct__1AD3FDA4` | `((1))` |
|  | `AuditLogs` | Timestamp | `DF__AuditLogs__Times__6A30C649` | `(sysutcdatetime())` |
|  | `AuditLogs` | ModuleName | `DF_AuditLogs_ModuleName` | `(N'Legacy')` |
|  | `AuditLogs` | PageName | `DF_AuditLogs_PageName` | `(N'')` |
|  | `AuditLogs` | Success | `DF_AuditLogs_Success` | `((1))` |
|  | `BusinessTypes` | IsActive | `DF__BusinessT__IsAct__3D5E1FD2` | `((1))` |
|  | `Customers` | CreatedAt | `DF__Customers__Creat__36B12243` | `(sysutcdatetime())` |
|  | `Departments` | IsActive | `DF__Departmen__IsAct__17036CC0` | `((1))` |
|  | `EducationTypes` | IsActive | `DF__Education__IsAct__403A8C7D` | `((1))` |
|  | `EmployeeMarketAssignment` | AssignedFrom | `DF__EmployeeM__Assig__32E0915F` | `(CONVERT([date],sysutcdatetime()))` |
|  | `EmployeeMarketAssignment` | CreatedAt | `DF_EMA_CreatedAt_Rbac` | `(sysutcdatetime())` |
|  | `EmployeeMarketAssignment` | IsActive | `DF_EMA_IsActive_Rbac` | `((1))` |
|  | `EmployeeMarketAssignment` | IsPrimary | `DF_EMA_IsPrimary_Rbac` | `((0))` |
|  | `EmployeeMarketAssignment` | UpdatedAt | `DF_EMA_UpdatedAt_Rbac` | `(sysutcdatetime())` |
|  | `ExcelImportBatch` |  | `CK_ExcelImportBatch_Status` | `([Status]='Failed' OR [Status]='Imported' OR [Status]='Previewed')` |
|  | `ExcelImportBatch` | CreatedAt | `DF_ExcelImportBatch_CreatedAt` | `(sysutcdatetime())` |
|  | `ExcelImportBatch` | ImportedRows | `DF_ExcelImportBatch_ImportedRows` | `((0))` |
|  | `ExcelImportStaging` | IsImported | `DF_ExcelImportStaging_IsImported` | `((0))` |
|  | `FeriParvanaPermits` | Status | `DF__FeriParva__Statu__2180FB33` | `('Active')` |
|  | `GaleOtaCustomerMaster` |  | `CK_GaleOtaCustomerMaster_Source` | `([SourceType]='Ota' OR [SourceType]='Gale')` |
|  | `GaleOtaCustomerMaster` | CreatedAt | `DF_GaleOtaCustomerMaster_CreatedAt` | `(sysutcdatetime())` |
|  | `GaleOtaCustomerMaster` | IsActive | `DF_GaleOtaCustomerMaster_IsActive` | `((1))` |
|  | `GaleOtaCustomerMaster` | UpdatedAt | `DF_GaleOtaCustomerMaster_UpdatedAt` | `(sysutcdatetime())` |
|  | `GaleOtaRecords` |  | `CK_GaleOtaRecords_Kind` | `([RecordKind]='Ota' OR [RecordKind]='Gale')` |
|  | `GaleOtaRecords` |  | `CK_GaleOtaRecords_PethMarket` | `([PethId] IS NULL OR [MarketId] IS NOT NULL)` |
|  | `GaleOtaRecords` | CreatedAt | `DF_GaleOtaRecords_CreatedAt` | `(sysutcdatetime())` |
|  | `GaleOtaRecords` | IsActive | `DF_GaleOtaRecords_IsActive` | `((1))` |
|  | `LicenseTypes` | CreatedAt | `DF_LicenseTypes_CreatedAt` | `(sysutcdatetime())` |
|  | `LicenseTypes` | IsActive | `DF_LicenseTypes_IsActive` | `((1))` |
|  | `LoginHistory` | Timestamp | `DF__LoginHist__Times__6E01572D` | `(sysutcdatetime())` |
|  | `MandaiCustomerIdentity` | CreatedAt | `DF_MandaiCustomerIdentity_CreatedAt` | `(sysutcdatetime())` |
|  | `MandaiCustomerIdentity` | IsActive | `DF_MandaiCustomerIdentity_IsActive` | `((1))` |
|  | `MandaiCustomerIdentity` | UpdatedAt | `DF_MandaiCustomerIdentity_UpdatedAt` | `(sysutcdatetime())` |
|  | `MandaiOtpRequests` |  | `CK_MandaiOtpRequests_CodePair` | `([CodeSalt] IS NULL AND [CodeHash] IS NULL OR [CodeSalt] IS NOT NULL AND [CodeHash] IS NOT NULL)` |
|  | `MandaiOtpRequests` |  | `CK_MandaiOtpRequests_SendStatus` | `([SendStatus]='Rejected' OR [SendStatus]='Failed' OR [SendStatus]='Sent' OR [SendStatus]='Pending')` |
|  | `MandaiOtpRequests` | AttemptCount | `DF_MandaiOtpRequests_AttemptCount` | `((0))` |
|  | `MandaiOtpRequests` | CreatedAtUtc | `DF_MandaiOtpRequests_CreatedAtUtc` | `(sysutcdatetime())` |
|  | `MandaiOtpRequests` | IsConsumed | `DF_MandaiOtpRequests_IsConsumed` | `((0))` |
|  | `MandaiSettings` | UpdatedAt | `DF_MandaiSettings_UpdatedAt` | `(sysutcdatetime())` |
|  | `Markets` | IsActive | `DF__Markets__IsActiv__2E1BDC42` | `((1))` |
|  | `MasterImportHistory` |  | `CK_MasterImportHistory_MasterType` | `([MasterType]='Zone' OR [MasterType]='Ota' OR [MasterType]='Gale' OR [MasterType]='Peth')` |
|  | `MasterImportHistory` |  | `CK_MasterImportHistory_Status` | `([Status]='Failed' OR [Status]='Cancelled' OR [Status]='Committed' OR [Status]='Preview')` |
|  | `MasterImportHistory` | ImportedAt | `DF_MasterImportHistory_ImportedAt` | `(sysutcdatetime())` |
|  | `MenuItems` | available | `DF__MenuItems__avail__65370702` | `((1))` |
|  | `MenuItems` | bestseller | `DF__MenuItems__bests__6442E2C9` | `((0))` |
|  | `MenuItems` | rating | `DF__MenuItems__ratin__634EBE90` | `((4.5))` |
|  | `MobileApiIdempotencyRequests` |  | `CK_MobileApiIdempotencyRequests_Operation` | `([Operation]='PaymentOrder' OR [Operation]='CashReceipt')` |
|  | `MobileApiIdempotencyRequests` |  | `CK_MobileApiIdempotencyRequests_Status` | `([Status]='Processing' AND [ResponseJson] IS NULL OR [Status]='Completed' AND [ResponseJson] IS NOT NULL)` |
|  | `MobileApiIdempotencyRequests` | CreatedAt | `DF_MobileApiIdempotencyRequests_CreatedAt` | `(sysutcdatetime())` |
|  | `MobileOtpRequests` | Attempts | `DF_MobileOtp_Attempts` | `((0))` |
|  | `MobileOtpRequests` | CreatedAt | `DF_MobileOtp_Created` | `(sysutcdatetime())` |
|  | `MobileSessions` | CreatedAt | `DF_MobileSessions_Created` | `(sysutcdatetime())` |
|  | `MobileSessions` | SessionId | `DF_MobileSessions_Id` | `(newid())` |
|  | `Orders` | deliveryCharge | `DF__Orders__delivery__69FBBC1F` | `((0))` |
|  | `Orders` | deliveryAddress | `DF__Orders__delivery__6BE40491` | `(N'{}')` |
|  | `Orders` | items | `DF__Orders__items__690797E6` | `(N'[]')` |
|  | `Orders` | paymentMethod | `DF__Orders__paymentM__6CD828CA` | `(N'COD')` |
|  | `Orders` | paymentStatus | `DF__Orders__paymentS__6EC0713C` | `(N'Pending')` |
|  | `Orders` | status | `DF__Orders__status__6DCC4D03` | `(N'Pending')` |
|  | `Orders` | taxAmount | `DF__Orders__taxAmoun__6AEFE058` | `((0))` |
|  | `OtaGaleParvanaConfiguration` |  | `CK_OtaGaleParvanaConfiguration_Fee` | `([ParvanaFeeAmount]>=(0))` |
|  | `OtaGaleParvanaConfiguration` |  | `CK_OtaGaleParvanaConfiguration_Singleton` | `([ConfigurationId]=(1))` |
|  | `OtaGaleParvanaConfiguration` | UpdatedAt | `DF_OtaGaleParvanaConfiguration_UpdatedAt` | `(sysutcdatetime())` |
|  | `OtaGaleParvanaFeeHistory` |  | `CK_OtaGaleParvanaFeeHistory_ChangedAmounts` | `([PreviousFeeAmount]>=(0) AND [NewFeeAmount]>=(0) AND [PreviousFeeAmount]<>[NewFeeAmount])` |
|  | `OtaGaleParvanaFeeHistory` | ChangedAt | `DF_OtaGaleParvanaFeeHistory_ChangedAt` | `(sysutcdatetime())` |
|  | `OtpRequests` | Attempts | `DF__OtpReques__Attem__75A278F5` | `((0))` |
|  | `OtpRequests` | CreatedAt | `DF_OtpRequests_CreatedAt` | `(sysutcdatetime())` |
|  | `ParvanaAnnualPayment` |  | `CK_ParvanaAnnualPayment_Amount` | `([FeeAmount]>=(0))` |
|  | `ParvanaAnnualPayment` |  | `CK_ParvanaAnnualPayment_Mode` | `([PaymentMode]='Razorpay' OR [PaymentMode]='Cash')` |
|  | `ParvanaAnnualPayment` |  | `CK_ParvanaAnnualPayment_Status` | `([PaymentStatus]='Reversed' OR [PaymentStatus]='Voided' OR [PaymentStatus]='Pending' OR [PaymentStatus]='Paid')` |
|  | `ParvanaAnnualPayment` |  | `CK_ParvanaAnnualPayment_Year` | `(len([FinancialYear])=(7) AND [FinancialYear] like '[0-9][0-9][0-9][0-9]-[0-9][0-9]')` |
|  | `ParvanaAnnualPayment` | CreatedAt | `DF_ParvanaAnnualPayment_CreatedAt` | `(sysutcdatetime())` |
|  | `ParvanaAnnualPayment` | PaymentDate | `DF_ParvanaAnnualPayment_PaymentDate` | `(sysutcdatetime())` |
|  | `PaymentAttempts` | InitiatedAt | `DF_PaymentAttempts_InitiatedAt` | `(sysutcdatetime())` |
|  | `Payments` | InitiatedAt | `DF__Payments__Initia__5EBF139D` | `(sysutcdatetime())` |
|  | `PaymentTransactions` |  | `CK_PaymentTransactions_Amount` | `([Amount]>(0))` |
|  | `PaymentTransactions` |  | `CK_PaymentTransactions_Mode` | `([PaymentMode]='Razorpay' OR [PaymentMode]='Cash')` |
|  | `PaymentTransactions` |  | `CK_PaymentTransactions_Status` | `([Status]='Reversal' OR [Status]='Success')` |
|  | `PaymentTransactions` | PaymentDate | `DF_PaymentTransactions_PaymentDate` | `(sysutcdatetime())` |
|  | `PendingReceiptPayments` | CreatedAt | `DF_PendingReceiptPayments_CreatedAt` | `(sysutcdatetime())` |
|  | `PendingReceiptPayments` | Status | `DF_PendingReceiptPayments_Status` | `('Pending')` |
|  | `Permissions` | IsActive | `DF__Permissio__IsAct__02FC7413` | `((1))` |
|  | `PethMaster` | CreatedAt | `DF_PethMaster_CreatedAt_Compat` | `(sysutcdatetime())` |
|  | `PethMaster` | IsActive | `DF_PethMaster_IsActive` | `((1))` |
|  | `PethMaster` | UpdatedAt | `DF_PethMaster_UpdatedAt_Compat` | `(sysutcdatetime())` |
|  | `PheriParvanaPhoto` |  | `CK_PheriParvanaPhoto_Size` | `([FileSize]>(0) AND [FileSize]<=(10485760))` |
|  | `PheriParvanaPhoto` |  | `CK_PheriParvanaPhoto_Type` | `([ContentType]='image/webp' OR [ContentType]='image/png' OR [ContentType]='image/jpeg')` |
|  | `PheriParvanaPhoto` | IsRemoved | `DF_PheriParvanaPhoto_IsRemoved` | `((0))` |
|  | `PheriParvanaPhoto` | UploadedAt | `DF_PheriParvanaPhoto_UploadedAt` | `(sysutcdatetime())` |
|  | `PropertyDetails` |  | `CK_PropertyDetails_PropertyType` | `([PropertyType] IS NULL OR ([PropertyType]='Gale' OR [PropertyType]='OTA'))` |
|  | `PropertyDetails` | CreatedAt | `DF__PropertyD__Creat__47DBAE45` | `(sysutcdatetime())` |
|  | `PropertyDetails` | IsHigherEducation | `DF__PropertyD__IsHig__46E78A0C` | `((0))` |
|  | `ReceiptDownloadTokens` | CreatedAt | `DF_ReceiptDownloadTokens_CreatedAt_MobileApi` | `(sysutcdatetime())` |
|  | `ReceiptNumberSequences` |  | `CK_ReceiptNumberSequences_LastNumber` | `([LastNumber]>=(0))` |
|  | `ReceiptNumberSequences` |  | `CK_ReceiptNumberSequences_Singleton` | `([SequenceId]=(1))` |
|  | `Receipts` | CreatedAt | `DF__Receipts__Create__59FA5E80` | `(sysutcdatetime())` |
|  | `Receipts` | IssueDate | `DF__Receipts__IssueD__571DF1D5` | `(sysutcdatetime())` |
|  | `Receipts` | Status | `DF__Receipts__Status__5812160E` | `('Pending')` |
|  | `Receipts` | UpdatedAt | `DF__Receipts__Update__5AEE82B9` | `(sysutcdatetime())` |
|  | `Receipts` | CustomerCreatedForPayment | `DF_Receipts_CustomerCreatedForPayment` | `((0))` |
|  | `Receipts` | IsDeleted | `DF_Receipts_IsDeleted` | `((0))` |
|  | `Receipts` | PropertyCreatedForPayment | `DF_Receipts_PropertyCreatedForPayment` | `((0))` |
|  | `ReceiptSequences` | LastNumber | `DF__ReceiptSe__LastN__797309D9` | `((0))` |
|  | `ReceiptSettlement` |  | `CK_ReceiptSettlement_Amounts` | `([PreviousPendingAmount]>=(0) AND [CurrentAmount]>=(0) AND [TotalPayableAmount]=([PreviousPendingAmount]+[CurrentAmount]) AND [AmountReceived]>=(0) AND [RemainingPendingAmount]>=(0) AND [TotalPayableAmount]=([AmountReceived]+[RemainingPendingAmount]))` |
|  | `ReceiptSettlement` | CreatedAt | `DF_ReceiptSettlement_CreatedAt` | `(sysutcdatetime())` |
|  | `ReceiptSettlement` | UpdatedAt | `DF_ReceiptSettlement_UpdatedAt` | `(sysutcdatetime())` |
|  | `ReceiptSmsNotifications` |  | `CK_ReceiptSmsNotifications_Status_MobileApi` | `([Status]='Failed' OR [Status]='Sent' OR [Status]='Sending')` |
|  | `ReceiptSmsNotifications` |  | `CK_ReceiptSmsNotifications_Type_MobileApi` | `([NotificationType]='Resend' OR [NotificationType]='Paid')` |
|  | `ReceiptSmsNotifications` | CreatedAt | `DF_ReceiptSmsNotifications_CreatedAt_MobileApi` | `(sysutcdatetime())` |
|  | `ReceiptTypes` | IsActive | `DF__ReceiptTy__IsAct__3A81B327` | `((1))` |
|  | `RefreshTokens` | CreatedAt | `DF__RefreshTo__Creat__72C60C4A` | `(sysutcdatetime())` |
|  | `RefreshTokens` | IsRevoked | `DF__RefreshTo__IsRev__71D1E811` | `((0))` |
|  | `Roles` | IsActive | `DF_Roles_IsActive_Rbac` | `((1))` |
|  | `SmsLogs` | SentAt | `DF__SmsLogs__SentAt__66603565` | `(sysutcdatetime())` |
|  | `Users` | CreatedAt | `DF__Users__CreatedAt__2A4B4B5E` | `(sysutcdatetime())` |
|  | `Users` | IsActive | `DF__Users__IsActive__29572725` | `((1))` |
|  | `Users` | UpdatedAt | `DF_Users_UpdatedAt_Rbac` | `(sysutcdatetime())` |
|  | `ZoneMaster` | CreatedAt | `DF_ZoneMaster_CreatedAt` | `(sysutcdatetime())` |
|  | `ZoneMaster` | IsActive | `DF_ZoneMaster_IsActive` | `((1))` |
|  | `ZoneMaster` | UpdatedAt | `DF_ZoneMaster_UpdatedAt` | `(sysutcdatetime())` |
