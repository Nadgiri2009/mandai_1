# Mandai System - Production Deployment Guide

This guide deploys the Mandai Receipt & Audit System with:

- SQL Server for the database
- ASP.NET Core 8 Web API for the backend
- Next.js 14 for the frontend
- ACL Gateway for OTP and receipt SMS
- Razorpay for online payments
- HTTPS and a public frontend URL for receipt QR codes

Use a staging environment first. Do not expose the application publicly until the security and payment checks in this document are complete.

## 1. Production Decisions

Before deployment, confirm these values with the system owner:

- Production domain, for example `https://mandai.example.gov.in`
- API domain, for example `https://api-mandai.example.gov.in`
- SQL Server host, database name, and backup location
- ACL SMS credentials, sender ID, and approved DLT template ID
- Razorpay live key ID, secret, and webhook secret
- Initial SuperAdmin mobile number
- Markets, users, GST configuration, rate cards, and receipt types
- Who is responsible for database backups, monitoring, and incident response

The frontend must be reachable by the device scanning a receipt QR code. A QR code containing `localhost` or `127.0.0.1` will not work on a mobile phone.

## 2. Security First

The repository has configuration files and local development files. Before going live:

1. Do not copy `appsettings.Development.json` to production.
2. Do not use `.env.local` as a server-side secret store.
3. Supply secrets through environment variables, a secret manager, or Windows protected configuration.
4. Rotate any database, JWT, ACL, or Razorpay credentials that have ever been committed to source control or shared in chat.
5. Use a long random JWT signing key of at least 32 characters. Prefer 64 or more random characters.
6. Use a dedicated SQL login with only the permissions required by this application. Do not use `sa`.
7. Restrict SQL Server, API, and frontend firewall access to the required networks.
8. Use HTTPS everywhere. Do not run production with HTTP-only login or payment pages.
9. Enable Razorpay webhook signature verification before accepting live payments. The current webhook verification path is documented as a stub and must not be treated as production-ready until implemented and tested.
10. Remove temporary debug scripts and generated build folders from the deployment package where they are not required.

## 3. Prepare the Production Machine

A Windows Server deployment should have:

- .NET 8 ASP.NET Core Runtime or Hosting Bundle
- Node.js LTS, if running Next.js directly
- SQL Server and `sqlcmd`, or access to a separate SQL Server
- IIS with the ASP.NET Core Hosting Bundle, or a reverse proxy such as IIS/Nginx
- A TLS certificate for the frontend and API domains
- Firewall rules for HTTPS (normally TCP 443)
- A process manager or Windows service for both applications

Recommended topology:

```text
Internet
   |
 HTTPS reverse proxy / IIS
   |----------------------|
 frontend.example.gov.in  api.example.gov.in
   |                      |
 Next.js                  ASP.NET Core API
                              |
                           SQL Server
```

Keep SQL Server private. It should not be reachable directly from the internet.

## 4. Create the Production Database

Run the schema once against the production database. The script creates the tables and required initial role/setup data described in the repository documentation.

From a machine with SQL Server tools:

```powershell
sqlcmd -S <sql-server> -E -Q "IF DB_ID(N'MandaiSystemDb') IS NULL CREATE DATABASE MandaiSystemDb"
sqlcmd -S <sql-server> -d MandaiSystemDb -E -i "database\schema.sql"
```

For SQL authentication, use the SQL Server authentication options approved by your administrator instead of `-E`.

Before using the system, verify:

```sql
SELECT DB_NAME() AS DatabaseName;
SELECT COUNT(*) AS RoleCount FROM Roles;
SELECT COUNT(*) AS UserCount FROM Users;
SELECT COUNT(*) AS MarketCount FROM Markets;
```

Do not run `schema.sql` repeatedly against an existing database because it creates tables and constraints. Take a backup before applying any later schema change.

## 5. Configure Backend Secrets

The API project is `backend/src/MandaiSystem.Api`. Set these values in the production environment. ASP.NET Core maps double underscores in environment variables to configuration colons.

Required values:

```powershell
$env:ConnectionStrings__Default = "Server=<sql-server>;Database=MandaiSystemDb;User Id=<sql-user>;Password=<sql-password>;TrustServerCertificate=False;Encrypt=True;"
$env:Jwt__SigningKey = "<long-random-production-signing-key>"
$env:Jwt__Issuer = "MandaiSystem"
$env:Jwt__Audience = "MandaiSystem.Client"
$env:Integrations__Sms__Provider = "acl"
$env:Integrations__Sms__Acl__AppId = "<acl-app-id>"
$env:Integrations__Sms__Acl__UserId = "<acl-user-id>"
$env:Integrations__Sms__Acl__Password = "<acl-password>"
$env:Integrations__Sms__Acl__Sender = "MAHGOV"
$env:Integrations__Sms__Acl__DltTemplateId = "<approved-dlt-template-id>"
$env:Integrations__Payments__Provider = "razorpay"
$env:Integrations__Payments__Razorpay__KeyId = "<razorpay-live-key-id>"
$env:Integrations__Payments__Razorpay__KeySecret = "<razorpay-live-secret>"
$env:Integrations__Payments__Razorpay__WebhookSecret = "<razorpay-webhook-secret>"
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "http://127.0.0.1:5124"
```

For a permanent Windows service or IIS deployment, store these values in the selected service configuration or secret manager rather than only in a temporary PowerShell session. Never put real values in `appsettings.json` or commit them to Git.

The ACL DLT template must match the exact approved message template. If the provider rejects the text, update the approved template and the application message together.

## 6. Configure CORS

Set the production frontend origin in the API CORS configuration. The value must be the exact origin, including scheme and port when applicable:

```json
"Cors": {
  "AllowedOrigins": [
    "https://mandai.example.gov.in"
  ]
}
```

Do not use `*` with credentials. If staff also use a staging frontend, list its HTTPS origin separately and remove it before final production launch if it is not needed.

## 7. Build and Publish the Backend

From the repository root:

```powershell
cd backend
dotnet restore MandaiSystem.sln
dotnet build MandaiSystem.sln -c Release --no-restore
dotnet publish src/MandaiSystem.Api/MandaiSystem.Api.csproj -c Release -o C:\Apps\MandaiSystem\api --no-restore
```

Run the published API under a dedicated service account. Do not run it as a local administrator.

Start it for a staging smoke test:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "http://127.0.0.1:5124"
C:\Apps\MandaiSystem\api\MandaiSystem.Api.exe
```

The API health endpoint is:

```text
http://127.0.0.1:5124/health
```

The reverse proxy should expose the API externally as HTTPS, for example:

```text
https://api-mandai.example.gov.in/health
```

Swagger is enabled only in Development. Do not expose Development mode in production.

## 8. Configure the Frontend

Create the production environment file on the build machine or deployment host. Use the public API URL and public frontend URL:

```text
NEXT_PUBLIC_API_URL=https://api-mandai.example.gov.in/api/v1
NEXT_PUBLIC_APP_URL=https://mandai.example.gov.in
```

`NEXT_PUBLIC_APP_URL` is important for printed QR codes. It makes every QR code point to the public frontend rather than the operator's `localhost` address.

Build and publish:

```powershell
cd frontend
npm ci
npm run build
```

Start Next.js on an internal address behind IIS or another HTTPS reverse proxy:

```powershell
$env:PORT = "3000"
npm run start
```

The public URL should be HTTPS. The QR code should resolve to a URL such as:

```text
https://mandai.example.gov.in/receipts/26%2F27-0006
```

Do not print receipts until this public URL has been tested from a mobile device on a different network.

## 9. Configure IIS or a Reverse Proxy

Use IIS, a managed load balancer, or another approved reverse proxy to:

1. Terminate TLS for the frontend and API domains.
2. Forward `https://mandai.example.gov.in` to the Next.js process on `127.0.0.1:3000`.
3. Forward `https://api-mandai.example.gov.in` to the API on `127.0.0.1:5124`.
4. Preserve the `Host`, `X-Forwarded-For`, and `X-Forwarded-Proto` headers.
5. Redirect HTTP to HTTPS.
6. Set request size, timeout, and logging policies appropriate for the application.
7. Do not expose ports 3000 or 5124 directly to the internet.

Use a Windows service, IIS Node hosting arrangement, or an approved process manager so both processes restart after a machine reboot. Configure health monitoring and automatic restart for failed processes.

## 10. Configure ACL SMS

Before enabling live OTP:

1. Confirm the ACL account is active.
2. Confirm `MAHGOV` is approved as the sender ID.
3. Confirm DLT template ID `1307162038357069431` is the correct approved template, or replace it with the production-approved ID.
4. Confirm the exact message text is accepted by the DLT template.
5. Confirm the account permits the production destination numbers.
6. Test one authorized number and confirm the provider response in server logs.
7. Do not log OTP values, passwords, or full provider credentials in production.

A failed SMS call should be visible in structured server logs as an ACL status/response without exposing secrets.

## 11. Configure Razorpay

Before accepting live payments:

1. Activate the Razorpay live account and verify the allowed domains.
2. Set the live key ID, secret, and webhook secret through the production secret store.
3. Configure the Razorpay webhook URL to the public API endpoint used by this project.
4. Use HTTPS for the webhook URL.
5. Implement and test webhook signature verification. The repository currently identifies this area as a stub; do not mark payments live until this is complete.
6. Test successful, failed, cancelled, and delayed payment states.
7. Confirm a receipt remains `Pending` until server-side payment verification succeeds.
8. Confirm duplicate webhook delivery is harmless and audited.
9. Confirm refunds, chargebacks, and reconciliation ownership with finance.

Use Razorpay test mode in staging and live mode only after the complete payment test is signed off.

## 12. First Production Login and Master Data

After deployment:

1. Open the frontend over HTTPS.
2. Request an OTP for the approved SuperAdmin mobile number.
3. Verify the OTP and confirm the dashboard opens.
4. Add or verify active markets.
5. Add GST configuration for every market that will issue receipts.
6. Add receipt types and approved fixed amounts where required.
7. Add rate cards, business types, and education types as applicable.
8. Create employees and assign their correct roles.
9. Assign each Market Officer only to the markets they are authorized to use.
10. Deactivate test users and remove test data before launch.
11. Issue one controlled cash receipt and verify its number, calculations, and audit record.

Receipts cannot be created safely until markets and GST configuration are populated with approved production values.

## 13. Smoke Test Checklist

Run these checks after every production deployment:

### API and frontend

```powershell
Invoke-WebRequest https://api-mandai.example.gov.in/health
Invoke-WebRequest https://mandai.example.gov.in/dashboard
```

Expected results: API `200`, frontend `200`, valid TLS certificate, and no mixed-content browser errors.

### Authentication

- Request OTP for an approved user.
- Confirm the SMS arrives.
- Verify the OTP.
- Confirm an access token is issued.
- Confirm an unregistered mobile number is rejected.
- Confirm an inactive user is rejected.

### RBAC

- SuperAdmin can manage all masters.
- Market Officer sees only assigned markets.
- Market Officer cannot read another market's receipt by changing an ID or query value.
- Auditor can view the permitted reports but cannot create or void receipts.

### Receipt and QR

- Create a cash receipt.
- Confirm GST and total values against the approved rate configuration.
- Confirm the receipt is visible in receipt history.
- Confirm the SMS is delivered if enabled for that workflow.
- Scan the printed QR code using a phone not running the application.
- Confirm the public URL opens without login.
- Confirm all receipt details are displayed.
- Confirm a non-existent receipt returns a controlled not-found state.

### Payment

- Use Razorpay test mode in staging.
- Confirm pending status before verification.
- Confirm paid status only after server verification.
- Confirm webhook signature rejection for an invalid signature.
- Confirm payment and receipt audit entries exist.

## 14. Backups, Monitoring, and Operations

Set up before launch:

- Daily full SQL Server backups and tested restore procedures
- Transaction log backups if the recovery model requires them
- Retention policy appropriate for municipal records
- API, reverse proxy, and Windows event logs forwarded or retained centrally
- Alerts for API downtime, database connectivity failures, SMS failures, payment failures, and disk space
- TLS certificate expiry monitoring
- A documented rollback procedure for the previous application package
- A deployment record containing release version, database changes, and operator

Never delete or alter issued receipts to correct a mistake. Use the application's void or credit-note workflow so the audit trail remains intact.

## 15. Release Procedure

For each release:

1. Back up the production database.
2. Deploy to staging.
3. Run the smoke checklist in staging.
4. Confirm database changes are compatible and reversible.
5. Build the exact release artifacts.
6. Stop or drain the old application processes if required.
7. Deploy the backend and frontend.
8. Start the services and check `/health`.
9. Run the production smoke checklist with a controlled account.
10. Monitor logs and SMS/payment status.
11. Keep the previous release available for rollback until the release is accepted.

## 16. Go-Live Acceptance Criteria

Go live only when all of the following are true:

- HTTPS works for frontend, API, and payment webhook.
- Production secrets are outside source control.
- Any exposed credentials have been rotated.
- Database backup and restore have been tested.
- ACL OTP delivery works with the approved DLT template.
- QR links use the public HTTPS frontend URL.
- QR scanning works from a separate mobile device.
- RBAC and market isolation tests pass.
- Razorpay webhook signature verification is implemented and tested.
- Production monitoring and rollback ownership are documented.
