# IIS Deployment

This project uses one classic ASP.NET Web Forms application:

- IIS application pool: .NET Framework 4.8, Integrated mode
- Database: Microsoft SQL Server
- Authentication: ASP.NET Forms Authentication
- Data access: parameterized ADO.NET

## Steps

1. Build `MandaiWebForms.csproj`.
2. Publish or copy the application to the IIS site directory.
3. Create the `MandaiSystemDb` database and run `database/schema.sql`.
   After the base schema, run `database/peth_gale_ota_masters.sql` on both new
   and existing installations to add the Peth, Zone, Gale/Ota, receipt-reference,
   and import-history schema. Existing Peth rows with missing source IDs or names
   stop the migration for manual review rather than receiving placeholder data.
   On a database that still uses the original separate receipt/payment tables,
   run `database/receipt_settlement.sql`, `database/ota_gale_parvana_configuration.sql`,
   and `database/pending_online_receipts.sql` as documented by that schema.
   Do not run those separate-table scripts against the manually consolidated
   `MandaiSystemDb`. After taking a fresh backup of that database, run
   `database/merged_receipts_app_binding.sql` to add the receipt-token columns
   and copy existing receipt headers into `New_Receipts`. It retains the old
   `Receipts` rows and verifies the copied fields; it does not recreate payment,
   detail, or fee-configuration data that is absent from the current database.
   Enter the approved OTA/Gale Parvana fee in Master Management before issuing
   those receipt types. Run
   `database/otp_sms_rate_limit.sql` to add OTP request tracking to an existing
   database. Run
   `database/audit_log_enhancements.sql` to add audit metadata and enforce
   append-only audit entries. To enable the Market-2 source-data import and
   backend browsing/export, run `database/market2_master.sql` after
   `database/peth_gale_ota_masters.sql`. It adds import-hash/batch linkage to
   `MasterImportHistory` and reuses `ExcelImportBatch`/`ExcelImportStaging`;
   it does not create a Market-2-specific table. This migration is restricted
   to `MandaiSystemDb`.
4. Copy `ConnectionStrings.config.example` to `ConnectionStrings.config` beside
   `Web.config` and set the SQL Server connection string there.
   `ConnectionStrings.config` is excluded from source control; create it from
   the deployment secret store and restrict its Windows file permissions to
   the IIS app-pool identity and administrators.
   Copy `Secrets.config.example` to `Secrets.config` beside `Web.config` and
   enter provider values in that local file. `Secrets.config` is also excluded
   from source control.
5. Grant the IIS application pool identity permission to execute queries against
   the database. Prefer a dedicated least-privilege SQL login for production.
6. Bind HTTPS on the IIS site, require SSL in IIS site settings, and configure
   HTTP-to-HTTPS redirection at IIS or the trusted edge. `Web.config` marks
   authentication and HTTP cookies as secure.
   Revoke and replace any provider credentials that were previously placed in
   the tracked `Web.config`; do not reuse exposed values.
7. Create the first administrator using `database/bootstrap_admin.sql`; pass
   the administrator's mobile as the `AdminMobile` SQLCMD variable. The initial
   display name is generic and can be changed in Master Management.
8. Configure real markets, GST values, employees, and role assignments in the app.
9. Sign in as an Admin or SuperAdmin, open Master Management, preview the supplied
   `Peth.xlsx` import and commit after review. Import the Gale and Ota sheets
   separately from `Mandai Ota & Gale Data.xlsx`; each import has its own preview
   and confirmation. After applying `database/market2_master.sql`, select
   Market-2 Workbook Data and preview/confirm `Market-2-04-11-2025.xlsx`.
   Importing the workbooks is an administrator action and is not performed
   automatically by the migration. Market-2 financial values are stored as
   source data only and do not alter receipt calculations. Preview and browse
   views enrich Gale rows only on an exact PTN match and Ota rows only on an
   exact PTN plus Ota-number match against the imported Mandai customer master;
   missing or ambiguous matches are shown without guessing or merging records.
   Receipt PTN lookups also read the latest committed Market-2 batch directly
   from the existing import-staging tables for the selected Gale/Ota type; this
   does not copy rows into another table. If a PTN identifies multiple property
   numbers, the receipt form requests review instead of choosing one. Market-2
   financial columns remain source-only and never determine receipt amounts.

The configured `MandaiSystemDb` has already received the Peth/Gale/Ota schema
migration and the three approved initial workbook imports. For any other
database, follow the migration and Admin preview/confirmation steps above.

For local development only, `Login:DevelopmentMode=true` displays a generated
OTP for an active registered mobile when the request is local. The code is
stored as a hash in `OtpRequests` and must be verified before sign-in; the
existing expiry, attempt and rate-limit rules still apply. The local
development path does not call the SMS gateway. Never enable this setting on a
deployed or network-accessible site; production sign-in continues to use the
normal OTP flow. Open the local site over HTTPS because the application marks
authentication and session cookies as secure.

## POS terminals and responsive use

The application is a browser-based Web Forms app, not a native POS executable.
For a shared installation, host IIS and SQL Server on a Windows machine reachable
on the trusted LAN, then open the HTTPS site from each POS terminal using a
current Edge or Chrome browser. For a single-terminal installation, that
Windows POS must also have IIS, .NET Framework 4.8, and access to SQL Server.
The layouts support portrait and landscape screens, touchscreen-sized controls,
and narrow phone/tablet widths. Receipt printing uses the browser's print dialog;
test the target thermal printer's paper width and scaling before rollout.

For live OTP delivery, `Sms:Mode` is set to `Live`; provide fresh ACL app ID,
user ID, password, sender ID, and approved DLT template ID in `Secrets.config`.
OTP sends are limited to one per mobile number per minute, three per number per
15 minutes, and ten per source IP per hour. Production OTPs are never displayed
on screen.
SMS delivery is queued so the login response does not wait on the provider.
The approved DLT template must match the OTP SMS text, including its warning
never to share the code. `LogOnly` disables OTP delivery. For Razorpay, provide
the rotated Key ID and Key Secret in the same file. Set
`Receipts:PublicBaseUrl` to the public HTTPS site URL for receipt PDF links.
Never commit `Secrets.config`; use the deployment secret store where available.

The application requires no separate frontend host, API service, Node.js process,
ASP.NET Core hosting bundle, or reverse proxy for application routing.
