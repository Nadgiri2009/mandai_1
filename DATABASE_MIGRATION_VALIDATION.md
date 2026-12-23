# MandaiSystemDb Migration Validation

**Status:** Baseline inspection completed; consolidation migration not executed.

The selected design target is now 27 logical tables; see [DATABASE_27_TABLE_TARGET.md](./DATABASE_27_TABLE_TARGET.md). That is a proposal only. No migration has been approved or applied.

## Read-only baseline results

- Database: `MandaiSystemDb` on `LENOVO\SQLEXPRESS02` (connection configured through `localhost\SQLEXPRESS02`).
- 54 tables, 1,599 total rows, 445 columns, 130 indexes, 79 foreign keys.
- No disabled or untrusted foreign keys. `DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS` returned no violations.
- 22 receipts: 12 have `Paid` status and 10 have `Pending` status. `ReceiptSettlement` has 2 rows; `PaymentTransactions` has 0; `Payments` has 10; `PaymentAttempts` has 3; `PendingReceiptPayments` has 18.
- `Payments` includes `Initiated`, `Pending`, and `Success` records. Its amount sum is not equivalent to money received; do not use it as a financial-reconciliation total without verified status semantics.
- `GaleOtaCustomerMaster`: 216 active records (113 Gale, 103 Ota); one Ota row lacks PTN; no duplicate PTN groups or duplicate Ota identifier groups.
- `ExcelImportBatch`: one `Previewed` batch, 216 staged rows, 215 valid, one invalid, none imported. `MasterImportHistory`: three committed summaries (Peth 56, Gale 113, Ota 103).
- Database files: data 72 MB allocated / 10.125 MB used; log 8 MB allocated / about 1.977 MB used.

## Consolidation test status

| Validation | Status | Result / required next step |
|---|---|---|
| Schema inventory, columns, PK/UQ, FK, indexes, defaults, checks | Complete, read-only | Catalog appendix is in `DATABASE_CURRENT_ANALYSIS.md`. |
| Views, triggers, stored procedures, functions, synonyms | Complete, read-only | 0 views, 1 append-only audit trigger, 0 procedures/functions/synonyms. |
| Application SQL reference scan | Complete for this checkout | A mobile API project and external database clients were not available; no table can be called externally unused from this evidence alone. |
| Foreign-key integrity | Complete, read-only | 79 enabled/trusted; no `DBCC CHECKCONSTRAINTS` violations. |
| LoginHistory-to-AuditLogs field mapping | Not migrated | 218 source rows; 35 correlate with an audit `LOGIN` for the same user within two seconds. Define duplicate and mobile-number handling before migration. |
| MenuItems / Orders removal | Not migrated | Both are empty and have no catalog/app-SQL dependencies found; external consumer confirmation is still required. |
| Customer/key reconciliation | Not migrated | No proven crosswalk between 216 Gale/Ota master rows and 2 `Customers` rows. |
| Financial totals / payment history reconciliation | Not migrated | Payment tables have distinct statuses/grains; establish verified payment semantics before comparing sums. |
| Application compatibility / role matrix | Not run | Requires a restored test database, updated code, and all authorized roles/clients. |
| Full backup and restore rehearsal | Not run | Required before any approved DDL. |
| 27-table schema and source-key mapping | Proposed only | Typed consolidations are not implemented or validated; external mobile/API consumers remain unavailable for inspection. |

## Required post-migration checks

1. Compare source and destination row counts and stable keys for every moved record.
2. Compare `LoginHistory` field totals by success, user, timestamp, IP, device, and mobile number; confirm audit append-only behavior and ensure no event is silently lost.
3. Confirm `MenuItems` and `Orders` remain unused by all external clients before any removal.
4. Run `DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS`; verify all foreign keys are enabled and trusted.
5. Reconcile receipts, payments, reversals, pending gateway orders, settlements, annual permit payments, and receipt numbering separately. Do not equate attempted/pending payment amounts with collections.
6. Run targeted application tests for login/audit, customer lookup, Peth/Zone masters, receipt creation and printing/PDF, Ota/Gale and Pheri Parvana calculations, partial/full payments, SMS, payment gateway callbacks, reports, and any mobile APIs.
7. Verify current Hawker/QR code against its separate migration before deployment; `ReceiptVerificationTokens` is not in the live database yet.
8. For the proposed typed tables, validate row-kind constraints, source-key uniqueness, OTP hash-version behavior, payment-kind totals, and effective-date selection separately; do not treat merged-table row counts as financial totals.

No test in this report authorizes production changes. No production data was modified.

