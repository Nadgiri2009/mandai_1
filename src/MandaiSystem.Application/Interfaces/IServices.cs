using MandaiSystem.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace MandaiSystem.Application.Interfaces
{
    // Real, swappable gateway contracts. No vendor keys or fake responses
    // are hardcoded anywhere in this codebase; the concrete implementation
    // is chosen by config (see appsettings "Integrations" section).

    public interface ISmsSender
    {
        Task<(bool success, string providerResponse)> SendAsync(string mobileNumber, string message, CancellationToken ct = default);
    }

    public interface IPaymentGateway
    {
        string GatewayName { get; }
        Task<(string paymentUrl, string gatewayRef)> CreatePaymentAsync(long receiptId, decimal amount, string customerMobile, CancellationToken ct = default);
        Task<bool> VerifyWebhookSignatureAsync(HttpRequest request, CancellationToken ct = default);
        Task<bool> VerifyPaymentSignatureAsync(string orderId, string paymentId, string signature, CancellationToken ct = default);
    }

    public interface IJwtTokenService
    {
        (string accessToken, DateTime expiresAt) CreateAccessToken(User user, IEnumerable<int> marketIds);
        string CreateRefreshToken();
    }

    public interface IReceiptNumberGenerator
    {
        Task<string> NextAsync(int marketId, string marketCode, string financialYear, CancellationToken ct = default);
    }
}
