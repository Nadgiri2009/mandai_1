# Mandai Receipt & Audit Management System

Traditional ASP.NET Web Forms (.NET Framework 4.8) application for municipal
mandai receipt and audit operations.

## Technology

- ASP.NET Web Forms `.aspx` pages and C# code-behind
- .NET Framework 4.8
- SQL Server
- ADO.NET with `SqlConnection`, `SqlCommand`, `SqlDataAdapter`, and `SqlDataReader`
- Forms Authentication
- Standard server-side postbacks

The application does not use ASP.NET Core, Entity Framework, stored procedures,
AJAX, Web API controllers, or partial-page updates.

## Main pages

- `Login.aspx` - registered-mobile OTP sign-in
- `Dashboard.aspx` - live daily, monthly, cash, online, and pending totals
- `NewReceipt.aspx` - receipt creation and amount calculation
- `Receipts.aspx` - receipt search, pagination, view, and SuperAdmin soft delete
- `ReceiptDetail.aspx` - printable receipt and SuperAdmin void workflow
- `Customers.aspx` - customer, property, and receipt history search
- `Reports.aspx` - collection and GST summaries
- `AuditLogs.aspx` - audit event history
- `Masters.aspx` - markets, receipt types, GST configuration, employees, and roles

## Receipt type access

Standard logins can create and view only Ota and Gale receipts. Pheri Parvana
creation, processing, detail access, and logged-in PDF downloads are restricted
to the single active account whose database identity matches the designated
name and mobile checked by `Security.cs`. Receipt lists, dashboard totals, and
reports use the same receipt-type visibility rule. Customer PDF links continue
to use their existing expiring download token.

## Database setup

Create the SQL Server database, then execute `database/schema.sql` followed by
`database/peth_gale_ota_masters.sql`:

```text
CREATE DATABASE MandaiSystemDb
```

Create the first administrator separately with
`database/bootstrap_admin.sql`, passing the administrator's Mobile Number as a
SQLCMD variable. Account details are intentionally not seeded in source control.

```powershell
sqlcmd -S <sql-server> -d MandaiSystemDb -E -v AdminMobile=<your-10-digit-mobile> -i database/bootstrap_admin.sql
```

Set the SQL Server connection string in `Web.config`:

```xml
<add name="MandaiDb"
     connectionString="Server=localhost;Database=MandaiSystemDb;Integrated Security=True;TrustServerCertificate=True"
     providerName="System.Data.SqlClient" />
```

For existing installations, run `database/peth_gale_ota_masters.sql` after the
base schema migration. It adds Peth and Gale/Ota masters, the Zone master where
none exists, optional receipt Peth/Zone references, and import history. It does
not seed records; an administrator previews and confirms the included workbooks
from Master Management.

For deployments, use IIS environment-specific `Web.config` transformations or
replace the connection string with the deployment server settings. Keep actual
database, SMS, and payment credentials in protected deployment configuration,
never in source control.

## IIS deployment

1. Build with Visual Studio or `dotnet msbuild MandaiWebForms.csproj`.
2. Publish or copy the project to an IIS application folder.
3. Install the .NET Framework 4.8 IIS features and an application pool with
   the integrated pipeline.
4. Execute `database/schema.sql` against the target SQL Server database.
5. Configure `MandaiDb` for the target SQL Server.
6. Grant the IIS application pool identity SQL Server access.

Receipt and master data are read and written directly through parameterized
ADO.NET SQL statements. No mock or fixture receipts are inserted by the application.
