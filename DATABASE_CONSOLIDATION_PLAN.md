# MandaiSystemDb Consolidation Plan — Superseded Initial Proposal

> **Current proposal:** The requested 27-table target is documented in [DATABASE_27_TABLE_TARGET.md](./DATABASE_27_TABLE_TARGET.md), including the exact 54-to-27 mapping and compatibility risks. This file records the earlier conservative 54-to-51 analysis only; do not treat its target as current.

**Status:** Proposal only. No database or application changes have been applied for this analysis.

## Decision summary

The live database contains 54 tables, but table count is not a useful proxy for physical size: the data file is 72 MB allocated and 10.125 MB used, while all user tables together use about 2.11 MB of pages. Consolidation is therefore proposed only where business grain and historical semantics remain intact.

### Conditional target

| Change | Tables removed from count | Gate |
|---|---:|---|
| Migrate `LoginHistory` events into `AuditLogs` | 1 | Approve the event mapping and handling of 35 correlated login records; update application writers and validate reports. |
| Retire empty `MenuItems` | 1 | Confirm no external application, mobile client, ETL, report, or integration uses it. |
| Retire empty `Orders` | 1 | Confirm no external application, mobile client, ETL, report, or integration uses it. |
| **Conditional total** | **3** | **54 → 51** only if every gate passes. |

The existing Hawker/QR SQL script would add `ReceiptVerificationTokens` (+1) if deployed first; in that order, the conditional comparison is 55 → 52. This plan does not apply that separate migration.

## Proposed mappings

### 1. `LoginHistory` → `AuditLogs` (one-table reduction)

`LoginHistory` has 218 rows (166 successful and 52 unsuccessful). Application code writes successful logins to `LoginHistory` and also writes login events to `AuditLogs`; failures are already written through the audit logger. The app does not query `LoginHistory`.

Proposed legacy mapping into append-only `AuditLogs`:

| `LoginHistory` | `AuditLogs` destination |
|---|---|
| `UserId` | `UserId` |
| `MobileNumber` | `AfterJson` structured field (or another approved non-lossy audit payload field) |
| `Success` | `Success` |
| `IPAddress` | `IPAddress` |
| `DeviceInfo` | `DeviceInfo` |
| `Timestamp` | `Timestamp` |
| `LoginHistoryId` | `EntityId` (source key for an idempotent legacy-import event) |
| n/a | `Action='LOGIN_HISTORY_IMPORT'`, `EntityType='Authentication'`, `ModuleName='Authentication'`, `PageName='Login'` |

Store `MobileNumber` in structured `AfterJson` alongside the source history key. Do not update or delete existing audit rows: `TR_AuditLogs_AppendOnly` rejects both. Import every source row once using `Action` plus `EntityId=LoginHistoryId` as an idempotency key; keep the original timestamp and success state. This preserves the 35 correlated events as explicitly identified legacy-history records rather than silently dropping the mobile-number evidence. Update the current login writer to write the mobile number in the audit payload and stop inserting to `LoginHistory` only after a staged validation.

### 2. `MenuItems` and `Orders` (two conditional removals)

Both tables have zero rows, no foreign keys, no SQL-module dependencies, and no direct SQL reference in the checked-out application. Their columns describe a generic catalog/cart workflow, not Mandai receipts. There is no destination table because there is no data to move.

Do not remove them until an owner confirms that no external client, mobile API, scheduled task, report, or integration uses them. This is especially important because external mobile/API source was not included in the repository.

## Structures explicitly retained

| Area | Retained structures | Reason not to merge now |
|---|---|---|
| Customers / properties | `Customers`, `GaleOtaCustomerMaster`, `MandaiCustomerIdentity`, `GaleOtaRecords`, `PropertyDetails` | Different identity/property grains; only the Gale/Ota master has 216 rows, while `Customers` has 2 and is referenced by existing receipts/properties/permits. No verified crosswalk exists, and `Customers.MobileNumber`/`FullName` are required while the imported master has no mobile number. The empty identity/record tables are queried by current receipt lookup/verification code. |
| Receipt transactions | `Receipts`, `ReceiptDetails`, `ReceiptSettlement`, `ReceiptTypes` | Header, line item, settlement snapshot, and type configuration are distinct. Historical receipt values must remain stable. |
| Payments | `Payments`, `PaymentTransactions`, `PaymentAttempts`, `PendingReceiptPayments`, `ParvanaAnnualPayment` | Gateway order/payment state, captured/reversed receipt payments, attempts, pending online intents, and annual permit payments have different grains. Current rows also do not demonstrate a one-to-one mapping. |
| Rates | `ReceiptTypes`, `RateCard`, `GSTConfiguration`, `OtaGaleParvanaConfiguration`, `OtaGaleParvanaFeeHistory` | Fixed type amount, unit/market rates, effective-dated GST, Ota/Gale fee, and fee history have different scopes. Two current fee values both equal 10.00, but their scopes/dates and code paths differ. |
| Imports | `ExcelImportBatch`, `ExcelImportStaging`, `MasterImportHistory` | Batch preview, per-row staging, and committed import summaries are different states/grains. The live preview batch has 216 staged rows and one invalid record; retaining it is necessary for reconciliation. |
| Authentication/mobile | `OtpRequests`, `MandaiOtpRequests`, `MobileOtpRequests`, `MobileSessions`, `RefreshTokens`, `MobileApiIdempotencyRequests` | Only `OtpRequests` is directly used by this Web Forms checkout. Other tables may serve external/mobile code and some contain data; preserve until those clients are inspected. |
| Audit / messaging | `AuditLogs`, `SmsLogs`, `SmsTemplates`, `ReceiptSmsNotifications`, `ReceiptDownloadTokens` | Keep SMS and receipt delivery state separate from general audit; do not change provider or delivery workflows. |
| Masters / access | `Markets`, `PethMaster`, `ZoneMaster`, `BusinessTypes`, `EducationTypes`, `Departments`, `AccountHeads`, `LicenseTypes`, `Users`, `Roles`, `Permissions`, `RolePermissions`, `EmployeeMarketAssignment` | Independent lookup, authorization, employee, and relationship grains; several empty masters are still referenced by foreign keys or application code. |
| Receipt numbering | `ReceiptSequences`, `ReceiptNumberSequences` | Active counter is keyed by market and financial year; the legacy counter has only a global sequence key. The matching current value of 6 is not proof of a stable key mapping. |

## Migration controls and rollback

1. Obtain an owner-approved, verified full backup and restore it to a disposable test database. The live database is in SIMPLE recovery; do not assume point-in-time recovery is available.
2. Obtain confirmation from owners of mobile/API clients, reporting, ETL, and integrations before retiring any unreferenced table.
3. On the restored copy, stage the `LoginHistory` mapping in a transaction, compare source/destination counts and field-level checksums, and validate login/audit reports. Keep the legacy table until the application version no longer writes to it and a retention period is accepted.
4. For `MenuItems` and `Orders`, verify zero rows immediately before any approved removal and record the catalog/dependency checks in the change record.
5. Commit only after count, row-level, and application regression checks pass. Before commit, rollback the transaction. After commit, recovery requires restoring the verified backup or applying a tested reverse migration; never treat recreating empty tables as a rollback.
6. Do not shrink database files as part of this table-consolidation migration.

## Not included in this proposal

No table drops, merges, data imports, rate changes, foreign-key cleanup, Hawker/QR deployment, SMS changes, or payment-gateway changes are authorized by this analysis.

