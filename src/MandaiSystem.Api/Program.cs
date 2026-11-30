using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MandaiSystem.Application.Interfaces;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using MandaiSystem.Infrastructure.Data;
using MandaiSystem.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Load local user secrets by id when available. This helps local dev start
// reliably even when ASPNETCORE_ENVIRONMENT is not explicitly set.
builder.Configuration.AddUserSecrets<Program>(optional: true);

// ---------------------------------------------------------------
// Configuration is entirely external: appsettings.json holds only
// non-secret defaults; secrets (connection string, JWT key, gateway
// keys) are expected via environment variables / appsettings.
// Production.json / a secrets manager - see README "Configuration".
// ---------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured. Set it via appsettings or the ConnectionStrings__Default environment variable.");

builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlServer(connectionString));
builder.Services.AddHttpClient();

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IReceiptNumberGenerator, ReceiptNumberGenerator>();
builder.Services.AddScoped<ISmsSender>(sp =>
{
    var provider = sp.GetRequiredService<IConfiguration>()["Integrations:Sms:Provider"]?.ToLowerInvariant();
    return provider == "acl"
        ? ActivatorUtilities.CreateInstance<AclSmsSender>(sp)
        : ActivatorUtilities.CreateInstance<LoggingSmsSender>(sp);
});
builder.Services.AddScoped<IPaymentGateway>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var provider = config["Integrations:Payments:Provider"]?.ToLowerInvariant();
    return provider == "razorpay"
        ? ActivatorUtilities.CreateInstance<RazorpayPaymentGateway>(sp)
        : ActivatorUtilities.CreateInstance<StubPaymentGateway>(sp);
});
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ReceiptService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<ReportService>();

var jwtKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Jwt:SigningKey is not configured or is empty. Set it via appsettings, appsettings.Development.json, user-secrets, or the JWT__SigningKey environment variable.");
}
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "MandaiSystem";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "MandaiSystem.Client";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:3000" };
builder.Services.AddCors(opt => opt.AddPolicy("Default", p => p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var configuredUrls = builder.Configuration["ASPNETCORE_URLS"];
if (string.IsNullOrWhiteSpace(configuredUrls))
{
    builder.WebHost.UseUrls("http://127.0.0.1:5124");
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// Global exception handler to return consistent JSON errors and log server issues
app.UseExceptionHandler(errApp =>
{
    errApp.Run(async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var ex = feature?.Error;
        var traceId = context.TraceIdentifier;
        app.Logger.LogError(ex, "Unhandled exception while processing request {TraceId}", traceId);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        var message = app.Environment.IsDevelopment()
            ? ex?.Message ?? "An unexpected server error occurred."
            : "An unexpected server error occurred. Check the API logs using the request ID.";
        var payload = new
        {
            error = new { code = "SERVER_ERROR", message },
            traceId
        };
        await context.Response.WriteAsJsonAsync(payload);
    });
});

// app.UseHttpsRedirection();
app.UseCors("Default");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok", timeUtc = DateTime.UtcNow }));

app.Run();
