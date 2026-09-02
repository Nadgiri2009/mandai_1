using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MandaiSystem.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using MandaiSystem.Infrastructure.Data;
using MandaiSystem.Domain.Entities;
using MandaiSystem.Api.Helpers;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/payments")]
    [Authorize]
    public class PaymentsController : ControllerBase
    {
        readonly IPaymentGateway _gateway;
        readonly IConfiguration _config;
        readonly AppDbContext _db;
        readonly MandaiSystem.Infrastructure.Services.ReceiptService _receipts;

        public PaymentsController(IPaymentGateway gateway, IConfiguration config, AppDbContext db, MandaiSystem.Infrastructure.Services.ReceiptService receipts)
        {
            _gateway = gateway;
            _config = config;
            _db = db;
            _receipts = receipts;
        }

        [HttpPost("create-order")]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest req, CancellationToken ct)
        {
            if (req == null || req.Amount <= 0) return BadRequest("invalid_request");

            var receipt = await _db.Receipts.AsNoTracking()
                .FirstOrDefaultAsync(r => r.ReceiptId == req.ReceiptId, ct);
            if (receipt == null) return NotFound(new { error = "Receipt not found" });
            if (!User.HasMarketAccess(receipt.MarketId)) return Forbid();
            if (receipt.Status != ReceiptStatus.Pending || req.Amount != receipt.TotalAmount)
                return BadRequest(new { error = "Receipt amount or payment state is invalid" });

            var (paymentUrl, gatewayRef) = await _gateway.CreatePaymentAsync(req.ReceiptId, req.Amount, req.CustomerMobile ?? string.Empty, ct);
            var keyId = _config["Integrations:Payments:Razorpay:KeyId"] ?? string.Empty;

            // Persist a payment row if one does not exist for this receipt/gateway order
            if (_db != null && !string.IsNullOrEmpty(gatewayRef))
            {
                var existing = await _db.Payments.FirstOrDefaultAsync(p => p.ReceiptId == req.ReceiptId && p.TransactionId == gatewayRef, ct);
                if (existing == null)
                {
                    _db.Payments.Add(new Domain.Entities.Payment
                    {
                        ReceiptId = req.ReceiptId,
                        Gateway = _gateway.GatewayName,
                        TransactionId = gatewayRef,
                        Amount = req.Amount,
                        Status = "Initiated"
                    });
                    await _db.SaveChangesAsync(ct);
                }
            }

            return Ok(new { gateway = _gateway.GatewayName, orderId = gatewayRef, keyId, paymentUrl });
        }

        [HttpPost("verify-payment")]
        public async Task<IActionResult> VerifyPayment([FromBody] VerifyPaymentRequest req, CancellationToken ct)
        {
            if (req == null || string.IsNullOrEmpty(req.OrderId) || string.IsNullOrEmpty(req.PaymentId) || string.IsNullOrEmpty(req.Signature))
                return BadRequest("invalid_request");

            var ok = await _gateway.VerifyPaymentSignatureAsync(req.OrderId, req.PaymentId, req.Signature, ct);
            if (!ok) return BadRequest(new { verified = false });

            // update payment record and mark receipt paid
            var payment = await _db.Payments.Include(p => p.Receipt)
                .FirstOrDefaultAsync(p => p.TransactionId == req.OrderId, ct);
            if (payment != null)
            {
                if (!User.HasMarketAccess(payment.Receipt.MarketId)) return Forbid();
                if (payment.Amount <= 0 || payment.Receipt.Status != ReceiptStatus.Pending)
                    return BadRequest(new { verified = false, error = "Payment is not pending" });
                payment.GatewayResponseJson = $"{{\"paymentId\":\"{req.PaymentId}\",\"signature\":\"{req.Signature}\"}}";
                payment.Status = "Success";
                payment.ConfirmedAt = DateTime.UtcNow;

                var receipt = await _db.Receipts.Include(r => r.FeriParvanaPermit).FirstOrDefaultAsync(r => r.ReceiptId == payment.ReceiptId, ct);
                string? finalReceiptNumber = null;
                if (receipt != null)
                {
                    var finalized = await _receipts.FinalizeReceiptAsync(receipt.ReceiptId, ct);
                    finalReceiptNumber = finalized.ReceiptNumber;
                    if (finalized.FeriParvanaPermit != null) finalized.FeriParvanaPermit.Status = "Paid";
                    _db.AuditLogs.Add(new AuditLog
                    {
                        UserId = User.GetCurrentUserId(),
                        Action = "Payment",
                        EntityType = "Receipt",
                        EntityId = finalized.ReceiptId.ToString(),
                        AfterJson = System.Text.Json.JsonSerializer.Serialize(new { finalized.ReceiptNumber, finalized.MarketId, finalized.TotalAmount, finalized.PaymentMode, finalized.Status }),
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                }

                await _db.SaveChangesAsync(ct);
                return Ok(new { verified = true, receiptNumber = finalReceiptNumber });
            }

            return Ok(new { verified = true });
        }

        [HttpGet("status")]
        public async Task<IActionResult> Status([FromQuery] string orderId, CancellationToken ct)
        {
            if (string.IsNullOrEmpty(orderId)) return BadRequest("invalid_request");

            var payment = await _db.Payments.Include(p => p.Receipt)
                .FirstOrDefaultAsync(p => p.TransactionId == orderId, ct);
            if (payment == null) return NotFound(new { error = "Payment not found" });
            if (!User.HasMarketAccess(payment.Receipt.MarketId)) return Forbid();

            var receipt = await _db.Receipts.FirstOrDefaultAsync(r => r.ReceiptId == payment.ReceiptId, ct);
            return Ok(new
            {
                paymentStatus = payment.Status,
                receiptNumber = receipt?.ReceiptNumber,
                receiptStatus = receipt?.Status.ToString()
            });
        }
    }

    public record CreateOrderRequest(long ReceiptId, decimal Amount, string? CustomerMobile);
    public record VerifyPaymentRequest(string OrderId, string PaymentId, string Signature);
}
