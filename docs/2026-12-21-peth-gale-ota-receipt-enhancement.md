# Mandai Peth, Gale/Ota, and Receipt Enhancement

Date: 2026-12-21

## Implementation summary

Added administrator-only Peth and Gale/Ota master management to the existing
ASP.NET Web Forms application. Imports require preview and confirmation. Peth
records are matched by the source ID; Gale records by PTN; Ota records by
Gala/Ote number. Updates do not delete missing records or reactivate inactive
records. The configured current-charge calculations, receipt numbering, payment,
and PDF workflows remain in place; previous outstanding is added to the total
payable amount as requested.

The supplied workbooks remain in the application root. They are imported by an
administrator after the database migration; the migration does not seed
workbook data.

## Files created

- `ExcelMasterService.cs` — `.xlsx` parsing, validation, previews, and workbook
  export.
- `MasterData.aspx`, `MasterData.aspx.cs`, and `MasterData.aspx.designer.cs` —
  administrator master screens, import workflows, edits, search, status changes,
  exports, and import/audit persistence.
- `database/peth_gale_ota_masters.sql` — transactional schema migration.
- `database/receipt_settlement.sql` — idempotent receipt-settlement schema
  migration.
- `docs/2026-12-21-peth-gale-ota-receipt-enhancement.md` — this implementation
  log.

## Files updated

- `MandaiWebForms.csproj`, `Site.master` — project inclusion and administrator
  navigation, including links for the existing and imported master screens.
- `Login.aspx`, `Login.aspx.cs`, `Login.aspx.designer.cs` — local development
  OTP display and session expiry handling; OTP verification remains mandatory.
- `Masters.aspx`, `Masters.aspx.cs`, `Masters.aspx.designer.cs` — searchable
  10-row master tables, page summaries, and icon-based status/edit actions.
- `MasterData.aspx`, `MasterData.aspx.cs`, `MasterData.aspx.designer.cs` —
  searchable, paginated Peth, Gale, Ota, and Zone management.
- `NewReceipt.aspx`, `NewReceipt.aspx.cs`, `NewReceipt.aspx.designer.cs` —
  Market Name, Receipt Type, required searchable Peth, optional Zone, and
  PTN-first automatic customer lookup, Marathi-name auto-fill, Gale/Ota
  mapping, and previous-balance summary. Peth and Zone IDs are persisted;
  both are rechecked as active inside the receipt transaction.
- `ReceiptDetail.aspx.cs`, `ReceiptPdf.aspx.cs`, `ReceiptPdfGenerator.cs`,
  `Receipts.aspx`, `Receipts.aspx.cs` — historical Peth/Zone display and Peth
  receipt-list search, with prior outstanding/current amount shown on receipt
  details and PDFs.
- `Styles/site.css` — responsive financial-summary layout.
- `DEPLOYMENT.md` — migration, local development OTP, and administrator import
  steps.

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

The follow-up `database/receipt_settlement.sql` migration creates
`dbo.ReceiptSettlement` only when absent and adds the property/outstanding
balance index when needed. The table references the existing receipt, customer,
property, and Peth masters and checks the total/received/pending amount
relationships. New receipts retain the configured current amount separately
from previous outstanding, and preserve a Peth-name snapshot for historical
display. The configured database already had this schema; the migration was
applied and verified without duplicating it.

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
Existing Market, Receipt Type, GST, Employee, Peth, Gale, Ota, and Zone
management links are grouped under the administrator Master menu. Their lists
use a 10-record default page, search, page/total summaries, and icon actions.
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

### Follow-up verification (2026-12-21)

- `dotnet build MandaiWebForms.csproj --configuration Debug`: passed with zero
  warnings and zero errors.
- ASP.NET 4.8 Web Forms precompilation: passed after the follow-up changes.
- Local development login: on an isolated local HTTP test copy (with only its
  secure-cookie flags relaxed for the smoke test; the application config was
  unchanged), confirmed that a generated OTP is displayed, an incorrect OTP
  is rejected, and the correct OTP signs in and redirects an active SuperAdmin
  to the dashboard. The OTP remains hash-stored and is not hardcoded; the local
  path does not call SMS. Use HTTPS locally with the normal secure-cookie
  configuration.
- Local receipt route: an unauthenticated request redirects to sign-in.
- Configured database: applied and verified the settlement migration, table,
  foreign keys, amount check, and balance index. Verified there are 56 Peth,
  113 Gale, and 103 Ota master rows; no settlement rows were created during
  testing.
- Customer lookup: the PTN query executed against imported records and its
  result tables merged successfully. The financial-history aggregate query
  executed against existing receipt/payment tables.
- No master CRUD action, new receipt, live gateway payment, receipt print, or
  PDF transaction was submitted during this follow-up verification. Those
  workflows remain unverified end-to-end; the build and markup precompile do
  not substitute for those checks. No test project or solution file is present.

### Follow-up verification (2026-12-22)

- Used only the disposable `MandaiSystemDb_Verification_20261222` database and
  the isolated local app at `http://localhost:8767/`. Its SMS mode was
  `LogOnly`; no production receipt, master row, SMS, or payment was created.
- Master UI: confirmed the System Admin master links and 10-row paging. Earlier
  clone tests created, edited, and deactivated a test Peth; created a Zone and a
  Gale customer. In this pass, searched the test Gale PTN, loaded it for edit,
  changed its Marathi first name, saved it, and verified the updated row.
- Receipt without Zone: submitted a Cash receipt for test receipt
  `2026-27-0011`. Verified receipt ID 27 persisted with Peth ID 59, null
  ZoneId, Cash/Paid status, and a 128.00 total (100.00 base + 9.00 CGST +
  9.00 SGST + 10.00 configured fee). Its settlement row records 128.00
  received and 0.00 remaining.
- Receipt with Zone: submitted test receipt `2026-27-0012`. Verified receipt
  ID 28 persisted with Peth ID 59 and Zone ID 1, and its receipt detail shows
  the Marathi and English Zone names. The form showed previous amount 128.00,
  previous amount paid 128.00, previous outstanding 0.00, current amount
  128.00, and total payable 128.00; this confirms the prior payment was not
  subtracted twice.
- PDF: authenticated requests for both test receipts returned HTTP 200,
  `application/pdf`, and a `%PDF-` header (66,772 and 72,019 bytes).
- Printing: verified the receipt detail page in browser print media: the
  receipt paper remains visible while the sidebar and action controls are
  hidden. No physical printer or print dialog was invoked.
- Cash settlement is verified. No online payment was initiated, and partial
  payment was not exercised; the Cash form settles the full amount and testing
  the online path would require an actual gateway transaction. Excel
  import/export and non-admin authorization checks also remain unverified
  through the UI.
- The first isolated receipt attempt exposed a stale sequence counter in the
  clone: MarketId 1 was at 6 while the globally unique number `2026-27-0007`
  already existed for MarketId 23. The verification clone's counter alone was
  advanced to 10 before creating receipts 0011 and 0012; no application
  numbering code or production data was changed. A read-only connection to
  the configured production SQL Server could not be established in this
  session, so whether its sequence state has the same conflict is unknown.
  Check production receipt counters before relying on the next receipt number.
- Login follow-up: the source project's `ConnectionStrings.config` targets
  `localhost\SQLEXPRESS02` / `MandaiSystemDb`. That database contains active
  SuperAdmin UserId 1 for the supplied mobile; the earlier “not registered”
  message came from the temporary verification app, which used the disposable
  database. Switched the local listener to the source project and confirmed
  the development OTP was displayed for the active account.
- The first OTP verification was recorded as successful, but an HTTP local
  request returned to the sign-in page because the configured secure session
  cookie was not sent back over HTTP. `Login.aspx.cs` now relaxes the session
  and forms-auth cookie Secure flag only for localhost when development OTP is
  enabled, and restores the OTP mobile from session on reload. Production
  cookie settings and SMS behavior remain unchanged.
- Build and `git diff --check` passed after the local-login fix. Further OTP
  requests are currently blocked by the existing three-request/15-minute
  limit from verification; the limit was not bypassed. Retest the final
  dashboard redirect after that cooldown expires.
- ViewState MAC follow-up: changed the login page's ViewStateUserKey to the
  ASP.NET session ID instead of a random value stored in InProc session state.
  Rebuilt and restarted IIS Express, then submitted a login form that had been
  loaded before another IIS Express restart; ASP.NET accepted the postback and
  returned the expected mobile-format validation message instead of a ViewState
  MAC error. This avoids invalidating an open login form solely because an
  application restart cleared the in-memory session value.
- Further reproduction through the full OTP postback sequence showed the
  session ID itself changes when OTP data is first stored. That made the
  following OTP-verification postback fail ViewState validation even without
  another app restart. Login ViewState is now bound to a separate random,
  HttpOnly browser cookie instead of the rotating session ID. After rebuilding
  and restarting, two consecutive login postbacks both returned normal
  validation results with no ViewState MAC error, and the ViewState cookie
  remained stable. A new OTP request could not be completed during this check
  because the existing three-per-15-minute OTP rate limit was active; it was
  not bypassed.
- Full-flow diagnosis found two additional causes of remaining on the login
  page: the development OTP submit handler relied on a panel visibility value
  that Web Forms restores from the prior ViewState, and the local cookie
  callback could create a blank session cookie when the response did not
  contain that cookie. The handler now decides whether to verify from the
  active session OTP, verifies against that exact OTP request ID, and reads
  the posted code even if the panel visibility was restored. Cookie security
  is changed only for cookies actually present in the response.
- Verified the complete OTP request → displayed code → OTP verification →
  Dashboard HTTP 200 flow using the latest build against the disposable
  verification database, with `Sms:Mode=LogOnly`. The session cookie remained
  stable, verification returned HTTP 302 to Dashboard, and the dashboard
  returned HTTP 200. No production OTP rate limits were bypassed and no OTP or
  receipt data was added to the configured production database during this
  test.
- Source-database testing isolated the remaining sign-in failure to transport
  configuration: `Web.config` requires SSL for Forms Authentication, but the
  source app was being served at `http://localhost:8767`. OTP verification
  succeeded, but the Forms Authentication module rejected the cookie on the
  subsequent HTTP dashboard request. Kept the tracked SSL requirements
  unchanged and started the source app on a separate local HTTPS IIS Express
  binding at `https://localhost:44377`.
- Verified the active System Administrator's development OTP end to end on
  that HTTPS binding against the configured `MandaiSystemDb`: OTP request
  returned HTTP 200, verification redirected to Dashboard with HTTP 302, and
  Dashboard returned HTTP 200 with the `SuperAdmin` role. This test updated
  normal login audit/last-login fields only; it did not create or alter any
  receipt or payment records. The development OTP remains enabled.
- Correction to the earlier rate-limit note: the loopback development OTP
  branch calls the existing OTP persistence helper with rate-limit enforcement
  disabled; the shared IP limit was not the cause of this HTTP login failure.

### Receipt UI simplification follow-up (2026-12-22)

- PTN is the first editable field and remains at the top of the receipt form.
  The Customer Identification heading and Search Existing Customers panel have
  been removed. PTN lookup is an exact-match server TextChanged lookup, so it
  runs after the operator leaves the field rather than for every keystroke.
- Gale/Ota and other customer fields are filled from the existing customer
  master and relationship tables. Marathi customer name is built from
  nonblank First, Middle, and Last name components in order; no English name
  or fabricated component is used. Missing mobile, property, or Marathi data
  remains blank and is identified in a concise status message.
- The financial summary is below Payment Mode and immediately before Make
  Payment. Existing previous-receipt, outstanding, GST, CGST, SGST, fee,
  partial-payment, and receipt-saving logic is unchanged.
- Live verification loaded Gale PTN 500100001 and Ota PTN 4300100631, filled
  Marathi name and available mapping fields, and showed the existing
  246.00/246.00/0.00 previous-balance values for mapped PTN 4310101223.
  Entering 100.00 base amount updated the existing Ota calculation to 128.00
  current and total payable. No receipt or gateway transaction was submitted.
- At 390px width, the page has no horizontal overflow and keeps PTN above
  Market/Receipt details, Payment Mode before the summary, and the summary
  before submission. Build, ASP.NET precompilation, and `git diff --check`
  passed after the simplification.

## Deployment

1. Back up the target database and build/publish the application.
2. The configured `MandaiSystemDb` has already been migrated and seeded as
   recorded above. For another database, apply
   `database/peth_gale_ota_masters.sql` after the existing base schema, then
   apply `database/receipt_settlement.sql`.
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
