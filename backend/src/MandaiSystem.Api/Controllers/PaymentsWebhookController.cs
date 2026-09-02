using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MandaiSystem.Infrastructure.Data;
using MandaiSystem.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/payments/webhook")]
    // Webhooks are public endpoints called by payment providers.
    public class PaymentsWebhookController : ControllerBase
    {
        readonly IPaymentGateway _gateway;
        readonly AppDbContext _db;
        readonly ILogger<PaymentsWebhookController> _logger;
        readonly MandaiSystem.Infrastructure.Services.ReceiptService _receipts;

        public PaymentsWebhookController(IPaymentGateway gateway, AppDbContext db, ILogger<PaymentsWebhookController> logger, MandaiSystem.Infrastructure.Services.ReceiptService receipts)
        {
            _gateway = gateway; _db = db; _logger = logger; _receipts = receipts;
        }

        [HttpPost]
        public async Task<IActionResult> Receive(CancellationToken ct)
        {
            // Verify signature using configured gateway implementation
            var valid = await _gateway.VerifyWebhookSignatureAsync(Request, ct);
            if (!valid)
            {
                _logger.LogWarning("Payment webhook signature invalid");
                return BadRequest();
            }

            // Read body
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();

            try
            {
                using var doc = JsonDocument.Parse(body);
                var ev = doc.RootElement.GetProperty("event").GetString();
                // Razorpay nests payment entity at payload.payment.entity
                var orderId = string.Empty;
                if (doc.RootElement.TryGetProperty("payload", out var payload) && payload.TryGetProperty("payment", out var paymentNode) && paymentNode.TryGetProperty("entity", out var entity))
                {
                    if (entity.TryGetProperty("order_id", out var orderElem)) orderId = orderElem.GetString() ?? string.Empty;
                }

                if (string.IsNullOrEmpty(orderId))
                {
                    _logger.LogWarning("Webhook received but order_id not found");
                    return Ok();
                }

                var payment = await _db.Payments.FirstOrDefaultAsync(p => p.TransactionId == orderId, ct);
                if (payment == null)
                {
                    _logger.LogInformation("Webhook for unknown order {OrderId}", orderId);
                    return Ok();
                }

                if (ev == "payment.captured")
                {
                    payment.Status = "Success";
                    payment.ConfirmedAt = DateTime.UtcNow;

                    var receipt = await _db.Receipts.Include(r => r.FeriParvanaPermit).FirstOrDefaultAsync(r => r.ReceiptId == payment.ReceiptId, ct);
                    if (receipt != null)
                    {
                        await _receipts.FinalizeReceiptAsync(receipt.ReceiptId, ct);
                        if (receipt.FeriParvanaPermit != null) receipt.FeriParvanaPermit.Status = "Paid";
                    }
                }
                else if (ev == "payment.failed")
                {
                    payment.Status = "Failed";
                }

                    payment.GatewayResponseJson = body;
                await _db.SaveChangesAsync(ct);
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process payment webhook");
                return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }
    }
}
