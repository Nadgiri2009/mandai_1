using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Text.Json;
using System.IO;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using MandaiSystem.Application.Interfaces;
using MandaiSystem.Domain.Entities;
using MandaiSystem.Infrastructure.Data;

namespace MandaiSystem.Infrastructure.Services
{
    // ---------------------------------------------------------------
    // JWT: signing key, issuer, expiry all come from configuration
    // (appsettings / environment variables) - nothing is hardcoded.
    // ---------------------------------------------------------------
    public class JwtTokenService : IJwtTokenService
    {
        readonly IConfiguration _config;
        public JwtTokenService(IConfiguration config) => _config = config;

        public (string accessToken, DateTime expiresAt) CreateAccessToken(User user, IEnumerable<int> marketIds)
        {
            var jwtSection = _config.GetSection("Jwt");
            var key = jwtSection["SigningKey"]
                ?? throw new InvalidOperationException("Jwt:SigningKey is not configured. Set it via appsettings or the JWT__SigningKey environment variable.");
            var issuer = jwtSection["Issuer"] ?? "MandaiSystem";
            var audience = jwtSection["Audience"] ?? "MandaiSystem.Client";
            var minutes = int.TryParse(jwtSection["AccessTokenMinutes"], out var m) ? m : 15;

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new(ClaimTypes.MobilePhone, user.MobileNumber),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Role, user.Role?.RoleName ?? ""),
                new("markets", string.Join(",", marketIds))
            };

            var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
            var expires = DateTime.UtcNow.AddMinutes(minutes);
            var token = new JwtSecurityToken(issuer, audience, claims, expires: expires, signingCredentials: creds);
            return (new JwtSecurityTokenHandler().WriteToken(token), expires);
        }

        public string CreateRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(64);
            return Convert.ToBase64String(bytes);
        }
    }

    // ---------------------------------------------------------------
    // Receipt numbering: atomic per-market, per-financial-year counter.
    // Uses a row-level lock (UPDLOCK/HOLDLOCK) so two counters issuing
    // receipts in the same market at the same instant can never collide -
    // this is the piece that keeps the statutory sequential numbering intact.
    // ---------------------------------------------------------------
    public class ReceiptNumberGenerator : IReceiptNumberGenerator
    {
        readonly AppDbContext _db;
        public ReceiptNumberGenerator(AppDbContext db) => _db = db;

        public async Task<string> NextAsync(int marketId, string marketCode, string financialYear, CancellationToken ct = default)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);

            var seq = await _db.ReceiptSequences
                .FromSqlInterpolated($"SELECT * FROM ReceiptSequences WITH (UPDLOCK, HOLDLOCK) WHERE MarketId = {marketId} AND FinancialYear = {financialYear}")
                .FirstOrDefaultAsync(ct);

            if (seq == null)
            {
                seq = new ReceiptSequence { MarketId = marketId, FinancialYear = financialYear, LastNumber = 0 };
                _db.ReceiptSequences.Add(seq);
                await _db.SaveChangesAsync(ct);
            }

            seq.LastNumber += 1;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return $"26/27-{seq.LastNumber:D4}";
        }
    }

    // ---------------------------------------------------------------
    // SMS: logging-only stub wired by default. Swap for a real DLT-
    // registered provider (MSG91 / Kaleyra / Gupshup) by implementing
    // ISmsSender and changing the DI registration in Program.cs - no
    // template text or gateway keys are hardcoded here.
    // ---------------------------------------------------------------
    public class LoggingSmsSender : ISmsSender
    {
        readonly ILogger<LoggingSmsSender> _logger;
        public LoggingSmsSender(ILogger<LoggingSmsSender> logger) => _logger = logger;

        public Task<(bool success, string providerResponse)> SendAsync(string mobileNumber, string message, CancellationToken ct = default)
        {
            Console.WriteLine($"[OTP TEST MODE] Mobile: {mobileNumber} | Message: {message}");
            _logger.LogWarning("SMS_STUB: no live SMS gateway configured. Would send to {Mobile}: {Message}", mobileNumber, message);
            return Task.FromResult((true, "STUB_NOT_SENT_NO_GATEWAY_CONFIGURED"));
        }
    }

    // ---------------------------------------------------------------
    // ACL SMS sender. Credentials and the DLT template ID are read from
    // user-secrets/environment variables, never committed to source.
    // ---------------------------------------------------------------
    public class AclSmsSender : ISmsSender
    {
        readonly IHttpClientFactory _httpClientFactory;
        readonly IConfiguration _config;
        readonly ILogger<AclSmsSender> _logger;

        public AclSmsSender(IHttpClientFactory httpClientFactory, IConfiguration config, ILogger<AclSmsSender> logger)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
            _logger = logger;
        }

        public async Task<(bool success, string providerResponse)> SendAsync(string mobileNumber, string message, CancellationToken ct = default)
        {
            var appId = _config["Integrations:Sms:Acl:AppId"];
            var userId = _config["Integrations:Sms:Acl:UserId"];
            var password = _config["Integrations:Sms:Acl:Password"];
            var sender = _config["Integrations:Sms:Acl:Sender"];
            var dltTemplateId = _config["Integrations:Sms:Acl:DltTemplateId"];

            if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(userId)
                || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(sender)
                || string.IsNullOrWhiteSpace(dltTemplateId))
            {
                _logger.LogError("ACL SMS configuration is missing. Set Integrations:Sms:Acl:AppId/UserId/Password/Sender/DltTemplateId.");
                return (false, "ACL_CONFIG_MISSING");
            }

            if (appId.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase)
                || userId.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase)
                || password.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase)
                || sender.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase)
                || dltTemplateId.StartsWith("REPLACE_WITH_", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError("ACL SMS configuration still contains placeholders. Set real credentials and an approved DLT template ID.");
                return (false, "ACL_CONFIG_PLACEHOLDER");
            }

            var digits = new string((mobileNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length == 12 && digits.StartsWith("91")) digits = digits[2..];
            if (digits.Length != 10) return (false, "INVALID_MOBILE");

            var query = new Dictionary<string, string>
            {
                ["appid"] = appId,
                ["userId"] = userId,
                ["pass"] = password,
                ["contenttype"] = "1",
                ["from"] = sender,
                ["to"] = $"91{digits}",
                ["text"] = message,
                ["alert"] = "1",
                ["selfid"] = "true",
                ["dlrreq"] = "true",
                ["dtm"] = dltTemplateId
            };
            var queryString = string.Join("&", query.Select(pair =>
                $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://push3.aclgateway.com/servlet/com.aclwireless.pushconnectivity.listeners.TextListener?{queryString}");

            var client = _httpClientFactory.CreateClient();
            using var response = await client.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("ACL SMS send failed for {Mobile}. Status: {StatusCode}. Response: {Response}", digits, (int)response.StatusCode, body);
                return (false, body);
            }
            
            _logger.LogInformation("ACL SMS sent successfully to {Mobile}. Response: {Response}", digits, body);
            return (true, body);
        }
    }

    // ---------------------------------------------------------------
    // Payment gateway: logging-only stub. Swap for Razorpay/PayU by
    // implementing IPaymentGateway with real API keys read from
    // configuration/environment - never inline them in code.
    // ---------------------------------------------------------------
    public class StubPaymentGateway : IPaymentGateway
    {
        readonly ILogger<StubPaymentGateway> _logger;
        public StubPaymentGateway(ILogger<StubPaymentGateway> logger) => _logger = logger;
        public string GatewayName => "STUB";

        public Task<(string paymentUrl, string gatewayRef)> CreatePaymentAsync(long receiptId, decimal amount, string customerMobile, CancellationToken ct = default)
        {
            _logger.LogWarning("PAYMENT_STUB: no live payment gateway configured for receipt {ReceiptId}", receiptId);
            var reference = $"STUB-{receiptId}-{Guid.NewGuid():N}".Substring(0, 24);
            return Task.FromResult(($"https://stub-gateway.local/pay/{reference}", reference));
        }

        public Task<bool> VerifyWebhookSignatureAsync(Microsoft.AspNetCore.Http.HttpRequest request, CancellationToken ct = default)
            => Task.FromResult(false); // stub never verifies real webhooks; a real gateway implementation must.

        public Task<bool> VerifyPaymentSignatureAsync(string orderId, string paymentId, string signature, CancellationToken ct = default)
            => Task.FromResult(false);
    }

    // ---------------------------------------------------------------
    // Razorpay integration (server-side). Reads keys from
    // Integrations:Payments:Razorpay configuration (KeyId, KeySecret,
    // WebhookSecret).
    // ---------------------------------------------------------------
    public class RazorpayPaymentGateway : IPaymentGateway
    {
        readonly IHttpClientFactory _httpClientFactory;
        readonly IConfiguration _config;
        readonly ILogger<RazorpayPaymentGateway> _logger;

        public RazorpayPaymentGateway(IHttpClientFactory httpClientFactory, IConfiguration config, ILogger<RazorpayPaymentGateway> logger)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
            _logger = logger;
        }

        public string GatewayName => "RAZORPAY";

        public async Task<(string paymentUrl, string gatewayRef)> CreatePaymentAsync(long receiptId, decimal amount, string customerMobile, CancellationToken ct = default)
        {
            var keyId = _config["Integrations:Payments:Razorpay:KeyId"];
            var keySecret = _config["Integrations:Payments:Razorpay:KeySecret"];
            if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
            {
                _logger.LogError("Razorpay keys not configured");
                throw new InvalidOperationException("Razorpay is not configured");
            }

            var client = _httpClientFactory.CreateClient();
            var req = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders");
            var body = new Dictionary<string, object>
            {
                ["amount"] = (int)Math.Round(amount * 100), // paise
                ["currency"] = "INR",
                ["receipt"] = receiptId.ToString(),
                ["payment_capture"] = 1
            };
            req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{keyId}:{keySecret}"));
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);

            using var resp = await client.SendAsync(req, ct);
            var respBody = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogError("Razorpay order creation failed: {Status} {Body}", resp.StatusCode, respBody);
                throw new InvalidOperationException("Failed to create Razorpay order");
            }

            using var doc = JsonDocument.Parse(respBody);
            var orderId = doc.RootElement.GetProperty("id").GetString() ?? throw new InvalidOperationException("No order id in Razorpay response");

            // For Razorpay we return gatewayRef=orderId; frontend needs KeyId + orderId to open Checkout
            return (paymentUrl: string.Empty, gatewayRef: orderId);
        }

        public Task<bool> VerifyWebhookSignatureAsync(Microsoft.AspNetCore.Http.HttpRequest request, CancellationToken ct = default)
        {
            var secret = _config["Integrations:Payments:Razorpay:WebhookSecret"];
            if (string.IsNullOrEmpty(secret)) return Task.FromResult(false);

            using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
            var body = reader.ReadToEnd();

            if (!request.Headers.TryGetValue("X-Razorpay-Signature", out var sig)) return Task.FromResult(false);
            var signature = sig.FirstOrDefault() ?? string.Empty;

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
            var computedHex = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            // Razorpay may send signature in hex or base64 - accept both by comparing hex and base64 forms
            var computedBase64 = Convert.ToBase64String(hash);
            return Task.FromResult(signature == computedHex || signature == computedBase64);
        }

        public Task<bool> VerifyPaymentSignatureAsync(string orderId, string paymentId, string signature, CancellationToken ct = default)
        {
            var keySecret = _config["Integrations:Payments:Razorpay:KeySecret"];
            if (string.IsNullOrEmpty(keySecret)) return Task.FromResult(false);

            var data = $"{orderId}|{paymentId}";
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(keySecret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            var computed = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            return Task.FromResult(computed == signature);
        }
    }
}
