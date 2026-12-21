# Mandai Peth, Gale/Ota, and Receipt Enhancement

Date: 2026-12-21

## Implementation summary

Added administrator-only Peth and Gale/Ota master management to the existing
ASP.NET Web Forms application. Imports require preview and confirmation. Peth
records are matched by the source ID; Gale records by PTN; Ota records by
Gala/Ote number. Updates do not delete missing records or reactivate inactive
records. The original amount calculation, receipt number, payment, and PDF
workflows remain in place.

The supplied workbooks remain in the application root. They are imported by an
administrator after the database migration; the migration does not seed
workbook data.

## Files created

- `ExcelMasterService.cs` — `.xlsx` parsing, validation, previews, and workbook
  export.
- `Login.aspx.cs`, `Login.aspx`, and `Login.aspx.designer.cs` — explicitly
  explain the existing OTP-skipping local development login when it is enabled;
  production login remains OTP-based.
- `MasterData.aspx`, `MasterData.aspx.cs`, and `MasterData.aspx.designer.cs` —
  administrator master screens, import workflows, edits, search, status changes,
  exports, and import/audit persistence.
- `database/peth_gale_ota_masters.sql` — transactional schema migration.
- `docs/2026-12-21-peth-gale-ota-receipt-enhancement.md` — this implementation
  log.

## Files updated

- `MandaiWebForms.csproj`, `Site.master` — project inclusion and administrator
  navigation.
- `NewReceipt.aspx`, `NewReceipt.aspx.cs`, `NewReceipt.aspx.designer.cs` —
  Market Name, Receipt Type, required searchable Peth, optional Zone, and
  Gale/Ota customer lookup. Peth and Zone IDs are persisted; both are rechecked
  as active inside the receipt transaction.
- `ReceiptDetail.aspx.cs`, `ReceiptPdf.aspx.cs`, `ReceiptPdfGenerator.cs`,
  `Receipts.aspx`, `Receipts.aspx.cs` — historical Peth/Zone display and Peth
  receipt-list search.
- `README.md`, `DEPLOYMENT.md` — migration and administrator import steps.

## Database changes

The migration adds or adapts `dbo.PethMaster`, creates `dbo.ZoneMaster` and
`dbo.GaleOtaCustomerMaster`, adds nullable `PethId` and `ZoneId` foreign keys to
`dbo.Receipts`, and creates `dbo.MasterImportHistory`. Nullable receipt
references preserve access to receipts created before this migration. Peth
rows have a unique source ID; customer source identifiers have filtered unique
indexes where applicable. Master edits, status changes, imports, previews,
cancellations, and exports are audited through the existing audit logger.
For installations with the earlier market-scoped Peth table, the migration
preserves existing MarketId values but makes the relationship optional for
workbook Peth rows, synchronizes the legacy `PethName` field to the English
name on new writes, and removes the old market/name uniqueness constraint so
duplicate names can remain associated with distinct stable IDs.
No Zone workbook or zone list was supplied, so the new Zone master starts empty
and must be populated with approved values by an administrator.

The configured `MandaiSystemDb` was migrated and populated from the supplied
workbooks in a one-time, user-approved bootstrap. The migration itself remains
schema-only; the data import is recorded separately in import history and the
audit log.

## Excel mappings and validation

### `Peth.xlsx` — `Sheet1`

| Workbook column | Database field |
| --- | --- |
| `ID` | `PethMaster.ExternalPethId` |
| `Peth_Marathi` | `PethMaster.PethNameMr` |
| `Peth_English` | `PethMaster.PethNameEn` |

Headers are checked, names are trimmed, IDs must be positive and unique, and
both names are required. Duplicate normalized names are flagged for review,
not merged or removed. The supplied duplicate Marathi name for source IDs 35
and 37 is retained. An updated upload uses the same source ID to update a
record; omitted records are left unchanged.

### `Mandai Ota & Gale Data.xlsx`

| Sheet and columns | Database fields |
| --- | --- |
| `Gale`: `PTN_No`, `First_Name_Marathi`, `Middle_Name_Marathi`, `Last_Name_Marathi`, `Business_Type` | Source `Gale`; PTN, names, and business type |
| `Ota`: `Gala_Ote_Number`, `PTN_No`, `First_Name_Marathi`, `Middle_Name_Marathi`, `Last_Name_Marathi`, `Business_Type` | Source `Ota`; Ota identifier, PTN, names, and business type |

Sheets are previewed/imported separately. No Gale number is generated. Missing
PTNs and shared Ota PTNs are review warnings; duplicate Gale PTNs and duplicate
Ota identification numbers are validation errors. The source Ota row with a
blank PTN remains importable and its Ota identifier is retained. Incomplete
names and business types remain blank rather than being fabricated.

## UI and integration

Master management is available to existing `Admin` and `SuperAdmin` roles.
Ordinary receipt creators do not receive master editing or export controls.
Peth selection on new receipts is required and limited to active Peth records;
Zone is optional and limited to active Zones when selected. Existing receipts
can still show their historical Peth/Zone references after deactivation.

This application has no separate HTTP API layer. The changes use existing Web
Forms postbacks and ADO.NET database access. Receipt creation revalidates the
selected Market, Receipt Type, Peth, and optional Zone on the server. Peth and
Zone do not enter the amount calculation.

## Verification

- Project build: `dotnet msbuild MandaiWebForms.csproj /t:Build /p:Configuration=Debug /nologo` succeeded.
- ASP.NET page precompilation with .NET Framework 4.8 `aspnet_compiler.exe` succeeded.
- Live local run: IIS Express served `Login.aspx` with HTTP 200; an
  unauthenticated request to `NewReceipt.aspx` returned the expected 302 to
  `Login.aspx`. In an isolated local copy with the existing development-only
  login flag enabled, signed in as an active user and loaded `NewReceipt.aspx`.
- Live receipt-page check: Market Name, Receipt Type, Peth, optional Zone, and
  Amount render in the requested order; 56 Peth entries load with Marathi and
  English names; Peth search filters the list; Peth is required; Zone is
  optional; selecting Ota reveals the Ota customer lookup. The first run exposed
  a missing `txtEmployee` server control and a resulting `NullReferenceException`;
  adding the read-only Employee field fixed it. Reloaded page rendered without
  server errors. No receipt was submitted.
- Workbook inspection: verified 56 Peth rows and unique IDs; IDs 35 and 37
  share the normalized Marathi name. Verified 113 Gale rows with no missing or
  duplicate PTNs; verified 103 Ota rows with one blank PTN and no duplicate
  Ota identification numbers or PTNs.
- Database migration: applied successfully. Verified `PethMaster.MarketId` is
  optional for global imported records, the old market/name uniqueness
  constraint is removed, and the Market foreign key remains. Re-running the
  migration preserved all imported rows and verified idempotency.
- Database import: verified 56 active Peth, 113 active Gale, and 103 active Ota
  records; Peth IDs 35 and 37 remain present with the duplicate Marathi name,
  the single Ota row without PTN is retained, and no Gale number was derived.
  Three committed import-history rows and 275 associated audit rows are
  attributed to active SuperAdmin UserId 1.
- `git diff --check`: passed.
- No automated test project was found. Receipt form changes passed build and
  ASP.NET precompilation; a real receipt was not created in the configured
  database. The configured database currently has no active `RateCard` rows,
  and Ota/Gale have no fixed base amounts; therefore the base amount remained
  blank in the live test. No amount was invented or changed. Configure approved
  amount data through the existing amount configuration before receipt creators
  can complete those receipt types. End-to-end receipt, authorization, print,
  and PDF scenarios still need application-level testing before production
  rollout.

## Deployment

1. Back up the target database and build/publish the application.
2. The configured `MandaiSystemDb` has already been migrated and seeded as
   recorded above. For another database, apply
   `database/peth_gale_ota_masters.sql` after the existing base schema.
   Resolve any migration stop caused by incompatible pre-existing Peth data
   manually; do not insert placeholder names or IDs.
3. Deploy the application and confirm the supplied workbooks are available in
   the application root if using the built-in initial-import buttons.
4. On another database, sign in as an Admin or SuperAdmin. Preview and confirm
   the Peth workbook, then preview and confirm the Gale and Ota sheets
   separately.
5. Test receipt creation with Peth and with/without Zone, review an older
   receipt and its PDF, and confirm the migrated database's configured amount
   calculations and permissions before production rollout.
