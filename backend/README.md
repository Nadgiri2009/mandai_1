# Mandai (Market) Receipt & Audit Management System — Full Stack

A working, runnable implementation of the core system from the SRS:
authentication (OTP), receipt generation with server-computed
GST/Parvana calculation and race-condition-safe numbering, a live dashboard,
customer/property records, master data CRUD, and audit reports.

Operational master data is not hardcoded: markets, users, and GST configuration
come from the database, and there is no default admin password or fixture
receipts. Pheri Parvana has a default fixed breakdown for an unconfigured
receipt type; administrators can override it through Master Management.

## What's real vs. what's a stub

| Area | Status |
|---|---|
| Auth (mobile OTP), JWT, RBAC | Fully implemented, backed by real DB tables |
| Receipt creation, GST/Parvana calculation, amount-in-words, sequential numbering | Fully implemented — reads live `GSTConfiguration`/`RateCard` rows, uses configurable Pheri Parvana fixed amounts, and generates numbers via a locked DB counter (no app-side max()+1 race condition) |
| Void / Credit Note workflow | Fully implemented |
| Dashboard, Reports (collection/GST/void summaries) | Fully implemented, computed live from `Receipts` |
| Masters (Markets, Business/Education Types, GST Config, Rate Card, SMS Templates) | Fully implemented CRUD, all empty until you add real rows |
| Customer search & history | Fully implemented |
| **SMS sending** | ACL gateway integration is implemented through `ISmsSender`; credentials and the DLT template ID are supplied through user-secrets/environment variables. |
| **Payment gateway** | Real interface (`IPaymentGateway`), wired to a **logging-only stub** (`StubPaymentGateway`) by default, same reason. Swap for Razorpay/PayU the same way. Webhook signature verification is stubbed to always fail — a real implementation must actually verify it. |

This is a deliberate line, not laziness: wiring a fake SMS/payment response
that *looks* real would be worse than an honest stub, because it would pass
a demo and then silently fail in production. Everything else is real.

## Project layout

```
backend/                  .NET 8 Web API (Clean-ish layering)
  src/MandaiSystem.Domain/          entities, enums — no framework dependencies
  src/MandaiSystem.Application/     interfaces (ISmsSender, IPaymentGateway, IJwtTokenService, IReceiptNumberGenerator)
  src/MandaiSystem.Infrastructure/  EF Core DbContext, services (Auth, Receipt, Dashboard, Report), stub integrations
  src/MandaiSystem.Api/             controllers, DTOs, Program.cs, appsettings.json
frontend/                 Next.js 14 (App Router), TypeScript, Tailwind
  app/                     dashboard entry, receipts (new/list), customers, reports, masters/*
  lib/                     api.ts (bearer-token fetch wrapper), auth.tsx (host-token display context)
  components/              AppShell.tsx (role-aware nav)
database/
  schema.sql                       complete DDL, RBAC, SuperAdmin, and officer setup
```

## Getting it running

Build and validate the backend and frontend with the commands below before
deployment. The frontend build also runs its lint and TypeScript checks.

### 1. Database
```bash
# Against a SQL Server instance you control:
sqlcmd -S <server> -d master -Q "CREATE DATABASE MandaiSystemDb"
sqlcmd -S <server> -d MandaiSystemDb -i database/schema.sql
```
The single script registers the full-access SuperAdmin mobile number
`9588629955`, the supplied market officers, their assignments, roles, and
permissions. Accounts sign in through OTP; password login is disabled.

The RBAC patch uses the existing `EmployeeMarketAssignment` table for
user-to-market scope. It adds the `Market Officer` role, permissions, and
assignment lifecycle fields. Keep the foreign keys in place: they protect
users, markets, receipts, payments, and assignments from invalid references.

### 2. Backend
```bash
cd backend
dotnet restore
# Local dev secrets (never commit real values):
dotnet user-secrets init --project src/MandaiSystem.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=...;Database=MandaiSystemDb;..." --project src/MandaiSystem.Api
dotnet user-secrets set "Jwt:SigningKey" "<32+ char random string>" --project src/MandaiSystem.Api
dotnet run --project src/MandaiSystem.Api
```
Swagger UI is available at `/swagger` in Development. Health check at `/health`.

In production, set `ConnectionStrings__Default` and `Jwt__SigningKey` as
real environment variables — `appsettings.json` ships with empty strings on
purpose so the app fails loudly on startup if you forget, instead of running
against nothing.

### 3. Frontend
```bash
cd frontend
npm install
cp .env.example .env.local   # set NEXT_PUBLIC_API_URL to your backend URL
npm run dev
```

The frontend intentionally has no login page, session guard, or local logout
flow. The main Department Panel must authenticate users and enforce access to
this module. Before rendering it, the host must make the current API access
token available as `localStorage.accessToken`; after changing that value in
the same tab, dispatch an `authTokensUpdated` event so the role-aware
navigation and receipt employee-name prefill stay current. This module sends
that token as a bearer credential and surfaces API errors, including `401`,
without redirecting or changing the host session. Backend JWT validation,
authorization policies, and market-scope checks remain enabled.

### 4. First-run sequence (order matters)
1. Sign in to the main Department Panel with the bootstrapped SuperAdmin
   account and verify that its API access token is available to this module.
2. Add at least one Market (`/masters/markets`).
3. Add a GST Configuration for it (`/masters/gst-configuration`) — **confirm
   the rate with your finance/GST officer first**, per SRS §1/§17. Receipts
   cannot be created until this exists; the API returns a clear error if you
   try.
4. Optionally add a Rate Card, Business Types, Education Types.
5. The single database script registers the supplied officers and their
  market assignments, or create/assign additional officers from the admin panel.
6. Issue a receipt or create a Receipt receipt.

## RBAC login flow

The application uses the registered mobile number as the login identity.
There is no hardcoded officer mobile number, email address, market name, or
frontend authorization decision.

### SuperAdmin setup

1. Log in with the SuperAdmin mobile number seeded by `schema.sql`.
2. Add real markets under `/masters/markets`.
3. Add a user under `/masters/employees` and assign the `Market Officer` role.
4. Assign one or more active markets to that user. The backend endpoint is:

```http
PUT /api/v1/masters/employees/{userId}/market-assignments
Content-Type: application/json
Authorization: Bearer <superadmin-access-token>

{"marketIds":[1,2]}
```

Only active markets can be assigned. Removing an assignment ends its active
period; it does not delete historical receipts or Receipt receipts.

### Officer login

```text
Enter registered mobile number
  |
POST /api/v1/auth/otp/request
  |
Enter OTP received from the configured SMS provider
  |
POST /api/v1/auth/otp/verify
  |
Receive accessToken and refreshToken
  |
Open /dashboard
```

Example requests:

```http
POST /api/v1/auth/otp/request
Content-Type: application/json

{"mobileNumber":"<registered-mobile>"}
```

```http
POST /api/v1/auth/otp/verify
Content-Type: application/json

{"mobileNumber":"<registered-mobile>","otp":"<six-digit-otp>"}
```

The backend normalizes the mobile number, checks that the user is active,
loads the role and active market assignments, and places the authorized
market IDs in the JWT. Unknown mobile numbers cannot self-register through
the OTP endpoint.

### Market scope rules

`SuperAdmin` and `Admin` can access all markets. A `Market Officer` can access
only active markets assigned to that user. With one assignment, the receipt
screen automatically uses that market. With multiple assignments, the user
can select only from those assigned markets.

The frontend market selector is only a convenience. Every receipt, receipt
history, dashboard, report, master lookup, and payment request is checked
again by the backend. Changing `marketId`, `userId`, or a receipt ID in a
browser request cannot grant access to another market and returns `403
Forbidden` when the resource is outside the user scope.

Payment receipts remain pending until the configured payment gateway verifies
the payment. A frontend success flag alone cannot mark a receipt as paid.

### SMS configuration

The ACL gateway sends OTP and receipt messages. Configure its credentials and
DLT template ID through user-secrets or environment variables; never place
credentials in `appsettings.json`:

```bash
dotnet user-secrets set "Integrations:Sms:Provider" "acl" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Sms:Acl:AppId" "<acl-app-id>" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Sms:Acl:UserId" "<acl-user-id>" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Sms:Acl:Password" "<acl-password>" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Sms:Acl:Sender" "MAHGOV" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Sms:Acl:DltTemplateId" "<dlt-template-id>" --project src/MandaiSystem.Api
```

### Razorpay payment configuration

The payment provider is configured as `razorpay`. Bind the live credentials
through user-secrets or environment variables; do not paste them into
`appsettings.json`:

```bash
dotnet user-secrets set "Integrations:Payments:Provider" "razorpay" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Payments:Razorpay:KeyId" "<razorpay-key-id>" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Payments:Razorpay:KeySecret" "<razorpay-key-secret>" --project src/MandaiSystem.Api
dotnet user-secrets set "Integrations:Payments:Razorpay:WebhookSecret" "<razorpay-webhook-secret>" --project src/MandaiSystem.Api
```

Equivalent environment variable names are
`Integrations__Sms__Acl__AppId`, `Integrations__Sms__Acl__UserId`,
`Integrations__Sms__Acl__Password`, `Integrations__Sms__Acl__DltTemplateId`,
`Integrations__Payments__Razorpay__KeyId`,
`Integrations__Payments__Razorpay__KeySecret`, and
`Integrations__Payments__Razorpay__WebhookSecret`.

## Honest gaps against the full SRS

This build covers the critical path end-to-end, not all 19 sections. Not
yet implemented: offline/PWA queueing (NFR-6), thermal-printer templates
(NFR-7), bilingual UI toggle (NFR-8), scheduled payment-reconciliation job,
CSV/PDF export beyond the CSV button on Reports, and refresh-token rotation
storage/revocation (a refresh token is issued but not yet persisted or
checked against a revocation list). These are listed, not hidden, so you
can sequence them deliberately instead of discovering the gap in production.
#
