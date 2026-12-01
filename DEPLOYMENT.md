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
   For an existing installation, run `database/ota_gale_parvana_configuration.sql`
   to add the configurable OTA/Gale Parvana fee (initial value: ₹10).
4. Set `<connectionStrings><add name="MandaiDb"... /></connectionStrings>` in
   `Web.config` for the production SQL Server.
5. Grant the IIS application pool identity permission to execute queries against
   the database. Prefer a dedicated least-privilege SQL login for production.
6. Bind HTTPS on the IIS site and enable URL redirection from HTTP.
7. Create the first administrator using `database/bootstrap_admin.sql`; pass
   the administrator's mobile as the `AdminMobile` SQLCMD variable. The initial
   display name is generic and can be changed in Master Management.
8. Configure real markets, GST values, employees, and role assignments in the app.

## POS terminals and responsive use

The application is a browser-based Web Forms app, not a native POS executable.
For a shared installation, host IIS and SQL Server on a Windows machine reachable
on the trusted LAN, then open the HTTPS site from each POS terminal using a
current Edge or Chrome browser. For a single-terminal installation, that
Windows POS must also have IIS, .NET Framework 4.8, and access to SQL Server.
The layouts support portrait and landscape screens, touchscreen-sized controls,
and narrow phone/tablet widths. Receipt printing uses the browser's print dialog;
test the target thermal printer's paper width and scaling before rollout.

Before live use, override `Sms:Mode=LogOnly` with the live SMS provider mode in
protected deployment configuration: LogOnly is development-only and displays
the OTP on screen. Configure SMS and Razorpay credentials outside source control.

The application requires no separate frontend host, API service, Node.js process,
ASP.NET Core hosting bundle, or reverse proxy for application routing.
