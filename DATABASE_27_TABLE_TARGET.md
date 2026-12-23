# MandaiSystemDb 27-Table Target Proposal

**Status:** Design proposal only. No database or application changes have been applied.
**Baseline:** 54 live tables on 2026-12-23. This proposal is not approval to run DDL.

## Target

This design maps the current 54 tables to 27 logical tables. It requires application changes and external-client review; it is not achievable safely by dropping empty tables alone. Two zero-row tables (`MenuItems`, `Orders`) are retire candidates, subject to owner confirmation. The other reductions require typed consolidation and key/relationship migration.

If the separate pending QR-token migration is applied, the live total becomes 55 and this target becomes 28 unless that token is deliberately modeled within an existing table after a separate security review.

## Proposed 27 logical tables

| # | Target table | Source tables / purpose |
|---:|---|---|
| 1 | `__EFMigrationsHistory` | Keep schema version history. |
| 2 | `AuditLogs` | Existing audit events plus imported `LoginHistory` events. |
| 3 | `Users` | Keep authentication and employee identity. |
| 4 | `Roles` | Keep role records. |
| 5 | `Permissions` | Keep permission records. |
| 6 | `RolePermissions` | Keep the normalized role-permission relationship. |
| 7 | `EmployeeMarketAssignment` | Keep user-to-market assignments. |
| 8 | `Markets` | Keep market master. |
| 9 | `MasterData` | `AccountHeads`, `BusinessTypes`, `Departments`, `EducationTypes`, `LicenseTypes`, `ZoneMaster`. Keep `PethMaster` separate. |
| 10 | `PethMaster` | Keep Peth records and receipt foreign keys intact. |
| 11 | `Customers` | `Customers`, `GaleOtaCustomerMaster`, `MandaiCustomerIdentity`. |
| 12 | `CustomerProperty` | `PropertyDetails`, `GaleOtaRecords`, using a record-kind discriminator. |
| 13 | `PermitRecords` | `FeriParvanaPermits` and `PheriParvanaPhoto`, using permit and photo row kinds. |
| 14 | `Receipts` | Existing receipt header plus the one-to-one `ReceiptSettlement` snapshot fields. |
| 15 | `ReceiptDetails` | Keep receipt line items separate from receipt headers. |
| 16 | `PaymentLedger` | `Payments`, `PaymentTransactions`, `PaymentAttempts`, `PendingReceiptPayments`, `ParvanaAnnualPayment`, with an explicit record kind. |
| 17 | `RateConfiguration` | `ReceiptTypes`, `RateCard`, `GSTConfiguration`, `OtaGaleParvanaConfiguration`, `OtaGaleParvanaFeeHistory`, with configuration kind and effective-date fields. |
| 18 | `ReceiptSequences` | Existing market/year sequence plus the legacy global sequence as a distinct scope. |
| 19 | `ImportRecords` | `ExcelImportBatch`, `ExcelImportStaging`, `MasterImportHistory`, using batch, row, and committed-summary kinds. |
| 20 | `OtpRequests` | `OtpRequests`, `MandaiOtpRequests`, `MobileOtpRequests`, with explicit client/purpose and hash-version fields. |
| 21 | `RefreshTokens` | Keep refresh-token records. |
| 22 | `MobileSessions` | Keep device session and rotation state. |
| 23 | `MobileApiIdempotencyRequests` | Keep API idempotency records. |
| 24 | `MandaiSettings` | Keep settings and updater relationship. |
| 25 | `ReceiptDownloadTokens` | Keep receipt download tokens. |
| 26 | `MessageDispatch` | `ReceiptSmsNotifications` and `SmsLogs`, with message kind and delivery state. |
| 27 | `SmsTemplates` | Keep message templates. |

`MenuItems` and `Orders` have no rows, but remain outside the target only after confirming that no external client, job, report, ETL process, or integration depends on them.

## Full source-to-target mapping

“Merge” means preserve source keys and rows in the destination with a discriminator or source-key mapping; it does not mean deduplicate records by name or amount. No rows are approved for deletion by this proposal.

| Existing table | Rows | Target | Proposed action |
|---|---:|---|---|
| `__EFMigrationsHistory` | 4 | `__EFMigrationsHistory` | Retain |
| `AccountHeads` | 1 | `MasterData` | Merge as `AccountHead` kind |
| `AuditLogs` | 400 | `AuditLogs` | Retain |
| `BusinessTypes` | 0 | `MasterData` | Merge as `BusinessType` kind |
| `Customers` | 2 | `Customers` | Retain as existing customer rows |
| `Departments` | 1 | `MasterData` | Merge as `Department` kind |
| `EducationTypes` | 0 | `MasterData` | Merge as `EducationType` kind |
| `EmployeeMarketAssignment` | 12 | `EmployeeMarketAssignment` | Retain |
| `ExcelImportBatch` | 1 | `ImportRecords` | Merge as batch rows |
| `ExcelImportStaging` | 216 | `ImportRecords` | Merge as staged-row children |
| `FeriParvanaPermits` | 6 | `PermitRecords` | Merge as permit rows |
| `GaleOtaCustomerMaster` | 216 | `Customers` | Merge without guessing customer matches |
| `GaleOtaRecords` | 0 | `CustomerProperty` | Merge as Gale/Ota identifier rows |
| `GSTConfiguration` | 1 | `RateConfiguration` | Merge as GST configuration |
| `LicenseTypes` | 1 | `MasterData` | Merge as `LicenseType` kind |
| `LoginHistory` | 218 | `AuditLogs` | Append as source-identified legacy login events |
| `MandaiCustomerIdentity` | 0 | `Customers` | Merge with preserved source IDs and nullable customer link |
| `MandaiOtpRequests` | 0 | `OtpRequests` | Merge as a distinct client/purpose |
| `MandaiSettings` | 1 | `MandaiSettings` | Retain |
| `Markets` | 11 | `Markets` | Retain |
| `MasterImportHistory` | 3 | `ImportRecords` | Merge as committed-summary rows |
| `MenuItems` | 0 | — | Retire candidate; external dependency confirmation required |
| `MobileApiIdempotencyRequests` | 21 | `MobileApiIdempotencyRequests` | Retain |
| `MobileOtpRequests` | 1 | `OtpRequests` | Merge as a distinct client/purpose |
| `MobileSessions` | 0 | `MobileSessions` | Retain |
| `Orders` | 0 | — | Retire candidate; external dependency confirmation required |
| `OtaGaleParvanaConfiguration` | 1 | `RateConfiguration` | Merge as Ota/Gale fee configuration |
| `OtaGaleParvanaFeeHistory` | 0 | `RateConfiguration` | Merge as immutable fee-history rows |
| `OtpRequests` | 189 | `OtpRequests` | Retain as Web Forms OTP row kind |
| `ParvanaAnnualPayment` | 0 | `PaymentLedger` | Merge as annual-permit payment kind |
| `PaymentAttempts` | 3 | `PaymentLedger` | Merge as gateway-attempt kind |
| `Payments` | 10 | `PaymentLedger` | Merge as gateway-payment kind |
| `PaymentTransactions` | 0 | `PaymentLedger` | Merge as receipt transaction/reversal kind |
| `PendingReceiptPayments` | 18 | `PaymentLedger` | Merge as pending-intent kind |
| `Permissions` | 16 | `Permissions` | Retain |
| `PethMaster` | 56 | `PethMaster` | Retain as a dedicated master |
| `PheriParvanaPhoto` | 0 | `PermitRecords` | Merge as photo child rows |
| `PropertyDetails` | 20 | `CustomerProperty` | Merge as property rows |
| `RateCard` | 0 | `RateConfiguration` | Merge as market/unit rate rows |
| `ReceiptDetails` | 4 | `ReceiptDetails` | Retain |
| `ReceiptDownloadTokens` | 0 | `ReceiptDownloadTokens` | Retain |
| `ReceiptNumberSequences` | 1 | `ReceiptSequences` | Merge as legacy global scope; do not assume same key as market/year |
| `Receipts` | 22 | `Receipts` | Retain |
| `ReceiptSequences` | 3 | `ReceiptSequences` | Retain as market/year sequence rows |
| `ReceiptSettlement` | 2 | `Receipts` | Merge one-to-one settlement snapshots; preserve receipt totals |
| `ReceiptSmsNotifications` | 0 | `MessageDispatch` | Merge as receipt-notification kind |
| `ReceiptTypes` | 3 | `RateConfiguration` | Merge as receipt-type configuration rows |
| `RefreshTokens` | 92 | `RefreshTokens` | Retain |
| `RolePermissions` | 28 | `RolePermissions` | Retain |
| `Roles` | 6 | `Roles` | Retain |
| `SmsLogs` | 0 | `MessageDispatch` | Merge as SMS delivery-log kind |
| `SmsTemplates` | 0 | `SmsTemplates` | Retain |
| `Users` | 9 | `Users` | Retain |
| `ZoneMaster` | 0 | `MasterData` | Merge as `Zone` kind |

## Required target-table rules

- **Stable source identity:** Every merged row must retain `(SourceTable, SourcePrimaryKey)` or an equivalent unique source key. The typed tables also need a new surrogate key for application foreign keys. Never match customers or masters by similar names.
- **Master data:** `MasterData` needs `MasterKind`, legacy key, names/language fields, code, active status, and kind-scoped uniqueness. Existing foreign keys and C# queries must be rewritten to use the new key. Keep `PethMaster` separate to protect its Marathi names, stable IDs, and receipt references.
- **Customers and properties:** Make imported customer fields nullable where the source omits them; do not invent mobile numbers or names. Store source classification, PTN, Ota/Gale identifier, Marathi name parts, and source IDs. For `CustomerProperty`, preserve the distinction between an actual property and a Gale/Ota identifier row; no join or deduplication is inferred.
- **Permits:** A single `PermitRecords` table needs typed permit and photo rows with a self-reference to the parent permit row. Preserve photo storage references and removal metadata. Enforce row-kind-specific required fields and parent-kind checks.
- **Receipts and settlement:** Move the 1:1 settlement snapshot columns onto the receipt row without recalculating or overwriting historical totals. Preserve all receipt values and soft-delete state.
- **Payment ledger:** Store `RecordKind`, source ID, receipt/customer/property/permit/user links, gateway identifiers, amount, status, payment mode, financial year, reversal link, JSON payload, and timestamps as applicable. Preserve each current state as its own row. Never calculate collected money by summing all ledger rows; filter by kind and verified status. Keep receipts separate.
- **Rates:** Use typed, effective-dated configuration rows; preserve configuration type and historical values. Keep receipt amount/GST snapshots on receipts. Never infer rates from customer import data or coalesce equal values from distinct scopes.
- **Imports:** Store batches, staged rows, and committed summaries as separate typed rows linked by a batch/parent key. Preserve the current preview with 216 staged rows (215 valid, one invalid, zero imported) and the three committed import summaries.
- **OTP:** Preserve each source's hash/salt representation, expiry, attempt count, consumed state, IP/device data, and status. Add an explicit origin/purpose and hash-version so verification logic never interprets one source's hash using another source's rules.
- **Audit:** Import all 218 login-history rows with an idempotency key based on the source table and `LoginHistoryId`; preserve mobile number and event fields. The 35 correlated login rows must be flagged as correlated, not silently removed or rewritten in the append-only audit table.

## Risk and compatibility assessment

This is a high-impact redesign, not a table cleanup. The direct SQL scan shows substantial use of `Receipts` (38 references), `ReceiptTypes` (26), `Users` (29), `Markets` (24), `PethMaster` (19), `Customers` (16), `PropertyDetails` (13), and `GaleOtaCustomerMaster` (13) in this checkout. `NewReceipt.aspx.cs`, `ReceiptDetail.aspx.cs`, `ReceiptPdf.aspx.cs`, `ReceiptVerificationService.cs`, `MasterData.aspx.cs`, `ExcelMasterService.cs`, `Login.aspx.cs`, and SMS code need targeted query and model changes. The mobile/API code was not available, so compatibility cannot yet be certified.

Typed consolidation reduces the count but adds nullable/type-specific columns, row-kind checks, source-key mappings, and more complex queries. In particular, OTP security formats, payment idempotency and reconciliation, customer crosswalks, and effective-dated rates must be proven on a restored copy before this target can be called easier or safer to operate.

## Migration gates (not yet satisfied)

1. Inventory all mobile/API, reporting, ETL, scheduled-job, and integration consumers; obtain owner sign-off for `MenuItems` and `Orders`.
2. Approve the target mapping and row-kind schema; define the legacy-key and foreign-key remapping for each merged table.
3. Agree the schema migration source of truth. This checkout has EF migration history but no matching migration classes; the checked-in `DATABASE_MIGRATION.sql` is read-only and must not be used to change schema history.
4. Take a verified full backup and rehearse restore to an isolated database. Live recovery model is SIMPLE.
5. Build additive target tables and migration code on the restored copy; keep all source tables until application and data validation passes.
6. Update application reads/writes, deploy behind a compatibility boundary if necessary, and run role, receipt, payment, OTP, import, PDF, audit, and mobile/API regression tests.
7. Reconcile every source row, key, FK, status, financial total, receipt number, and historical snapshot. Validate constraints and audit immutability.
8. Obtain explicit approval for each source-table retirement. Drops are a later, separate change; this proposal contains no executable destructive SQL.

No backup, database write, table merge, drop, or application change has been performed for this proposal.
