# MandaiSystemDb Before / After Comparison — Superseded Initial Proposal

> **Current proposal:** See [DATABASE_27_TABLE_TARGET.md](./DATABASE_27_TABLE_TARGET.md) for the updated 54-to-27 mapping. This file records the prior conservative 54-to-51 comparison only; it is not the selected target.

**Baseline:** Read-only live catalog on 2026-12-23.  
**No migration has been applied.**

## Table-count comparison

| Scenario | Count | Change from live |
|---|---:|---:|
| Current live database | 54 | — |
| Proposed, if all gates pass | 51 | -3 |
| Proposed after applying the separate pending QR-token migration first | 52 | -3 from that 55-table state |

The three conditional reductions are one merge (`LoginHistory` into `AuditLogs`) and two removals (`MenuItems`, `Orders`). If any gate fails, retain that table and add it back to the target count. This is not a promise of a physical file-size reduction.

## Table-by-table mapping

The full table-to-target mapping is generated below from live catalog metadata. `Retain` means the table remains unchanged unless a separately approved migration is designed; `Merge candidate` and `Remove candidate` are conditional and not yet authorized.

| Existing table | Current rows | Proposed target | Action | Reason |

|---|---:|---|---|---|
| `__EFMigrationsHistory` | 4 | `__EFMigrationsHistory` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `AccountHeads` | 1 | `AccountHeads` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `AuditLogs` | 400 | `AuditLogs` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `BusinessTypes` | 0 | `BusinessTypes` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Customers` | 2 | `Customers` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Departments` | 1 | `Departments` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `EducationTypes` | 0 | `EducationTypes` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `EmployeeMarketAssignment` | 12 | `EmployeeMarketAssignment` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ExcelImportBatch` | 1 | `ExcelImportBatch` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ExcelImportStaging` | 216 | `ExcelImportStaging` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `FeriParvanaPermits` | 6 | `FeriParvanaPermits` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `GaleOtaCustomerMaster` | 216 | `GaleOtaCustomerMaster` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `GaleOtaRecords` | 0 | `GaleOtaRecords` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `GSTConfiguration` | 1 | `GSTConfiguration` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `LicenseTypes` | 1 | `LicenseTypes` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `LoginHistory` | 218 | `AuditLogs` | Merge candidate (-1) | Migrate legacy auth event fields into append-only audit events; preserve mobile and resolve 35 correlated entries. |
| `MandaiCustomerIdentity` | 0 | `MandaiCustomerIdentity` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `MandaiOtpRequests` | 0 | `MandaiOtpRequests` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `MandaiSettings` | 1 | `MandaiSettings` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Markets` | 11 | `Markets` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `MasterImportHistory` | 3 | `MasterImportHistory` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `MenuItems` | 0 | `—` | Remove candidate (-1) | Empty; no FK, SQL module, or direct C# SQL dependency; external consumer check required. |
| `MobileApiIdempotencyRequests` | 21 | `MobileApiIdempotencyRequests` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `MobileOtpRequests` | 1 | `MobileOtpRequests` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `MobileSessions` | 0 | `MobileSessions` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Orders` | 0 | `—` | Remove candidate (-1) | Empty; no FK, SQL module, or direct C# SQL dependency; external consumer check required. |
| `OtaGaleParvanaConfiguration` | 1 | `OtaGaleParvanaConfiguration` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `OtaGaleParvanaFeeHistory` | 0 | `OtaGaleParvanaFeeHistory` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `OtpRequests` | 189 | `OtpRequests` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ParvanaAnnualPayment` | 0 | `ParvanaAnnualPayment` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `PaymentAttempts` | 3 | `PaymentAttempts` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Payments` | 10 | `Payments` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `PaymentTransactions` | 0 | `PaymentTransactions` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `PendingReceiptPayments` | 18 | `PendingReceiptPayments` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Permissions` | 16 | `Permissions` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `PethMaster` | 56 | `PethMaster` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `PheriParvanaPhoto` | 0 | `PheriParvanaPhoto` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `PropertyDetails` | 20 | `PropertyDetails` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `RateCard` | 0 | `RateCard` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ReceiptDetails` | 4 | `ReceiptDetails` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ReceiptDownloadTokens` | 0 | `ReceiptDownloadTokens` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ReceiptNumberSequences` | 1 | `ReceiptNumberSequences` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Receipts` | 22 | `Receipts` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ReceiptSequences` | 3 | `ReceiptSequences` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ReceiptSettlement` | 2 | `ReceiptSettlement` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ReceiptSmsNotifications` | 0 | `ReceiptSmsNotifications` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ReceiptTypes` | 3 | `ReceiptTypes` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `RefreshTokens` | 92 | `RefreshTokens` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `RolePermissions` | 28 | `RolePermissions` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Roles` | 6 | `Roles` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `SmsLogs` | 0 | `SmsLogs` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `SmsTemplates` | 0 | `SmsTemplates` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `Users` | 9 | `Users` | Retain | Keep current semantics and relationships; see consolidation plan. |
| `ZoneMaster` | 0 | `ZoneMaster` | Retain | Keep current semantics and relationships; see consolidation plan. |
