using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MandaiSystem.Api.DTOs;
using MandaiSystem.Api.Helpers;
using MandaiSystem.Domain.Entities;
using MandaiSystem.Infrastructure.Data;
using MandaiSystem.Infrastructure.Services;
using System.Security.Claims;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/receipts")]
    [Authorize]
    public class ReceiptsController : ControllerBase
    {
        readonly AppDbContext _db;
        readonly ReceiptService _receipts;

        public ReceiptsController(AppDbContext db, ReceiptService receipts)
        {
            _db = db; _receipts = receipts;
        }

        int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

        static DateTime IndiaToday()
        {
            TimeZoneInfo zone;
            try { zone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time"); }
            catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"); }
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
        }

        [HttpPost]
        [Authorize(Roles = "Employee,Market Officer,Admin,SuperAdmin")]
        public async Task<IActionResult> Create(CreateReceiptRequest req, CancellationToken ct)
        {
            if (!User.HasMarketAccess(req.MarketId))
                return Forbid();

            if (!await _db.Markets.AnyAsync(m => m.MarketId == req.MarketId && m.IsActive, ct))
                return BadRequest(new { error = new { code = "INVALID_MARKET", message = "Market is not active." } });

            if (!Enum.TryParse<PaymentMode>(req.PaymentMode, true, out var mode))
                return BadRequest(new { error = new { code = "INVALID_PAYMENT_MODE", message = "PaymentMode must be Cash, UPI, Card, or Bank." } });

            // upsert customer by mobile number (dedupe key, BR-7)
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.MobileNumber == req.Customer.MobileNumber, ct);
            if (customer == null)
            {
                customer = new Domain.Entities.Customer { MobileNumber = req.Customer.MobileNumber, FullName = req.Customer.FullName, Email = req.Customer.Email };
                _db.Customers.Add(customer);
                await _db.SaveChangesAsync(ct);
            }

            var receiptType = await _db.ReceiptTypes.FindAsync(new object[] { req.ReceiptTypeId }, ct);
            var isFeriReceipt = string.Equals(receiptType?.TypeName, "Pheri Parvana", StringComparison.OrdinalIgnoreCase);
            var propertyNumber = req.Property.OtaGaleNo?.Trim();
            var property = !string.IsNullOrWhiteSpace(propertyNumber)
                ? await _db.PropertyDetails.FirstOrDefaultAsync(p => p.MarketId == req.MarketId && p.OtaGaleNo == propertyNumber, ct)
                : null;
            if (property == null)
            {
                property = new Domain.Entities.PropertyDetail
                {
                    CustomerId = customer.CustomerId,
                    MarketId = req.MarketId,
                    OtaGaleNo = propertyNumber ?? (isFeriReceipt ? $"FERI-{customer.CustomerId}-{DateTime.UtcNow:yyyyMMddHHmmssfff}" : string.Empty)
                };
                if (!isFeriReceipt && string.IsNullOrWhiteSpace(propertyNumber))
                    return BadRequest(new { error = new { code = "PROPERTY_REQUIRED", message = "OTA or GALE number is required." } });
                _db.PropertyDetails.Add(property);
                await _db.SaveChangesAsync(ct);
            }

            FeriParvanaPermit? permit = null;
            int? feriAccountHeadId = null;
            if (isFeriReceipt)
            {
                if (req.FeriParvana == null || req.FeriParvana.Details.Count == 0)
                    return BadRequest(new { error = new { code = "FERI_DETAILS_REQUIRED", message = "Feri Parvana details are required." } });
                var dateFrom = req.FeriParvana.DateFrom.Date;
                if (string.IsNullOrWhiteSpace(req.FeriParvana.BusinessType) || string.IsNullOrWhiteSpace(req.FeriParvana.ApplicantAddress))
                    return BadRequest(new { error = new { code = "FERI_REQUIRED_FIELD", message = "Business type and applicant address are required." } });
                if (dateFrom < IndiaToday())
                    return BadRequest(new { error = new { code = "INVALID_DATE_FROM", message = "Date From cannot be earlier than the current date." } });
                permit = new FeriParvanaPermit
                {
                    CustomerId = customer.CustomerId,
                    MarketId = req.MarketId,
                    BusinessType = req.FeriParvana.BusinessType.Trim(),
                    DateFrom = dateFrom,
                    DateTo = dateFrom.AddYears(1)
                };
                _db.FeriParvanaPermits.Add(permit);
                var accountHead = receiptType?.FixedAccountHeadId is int fixedAccountHeadId
                    ? await _db.AccountHeads.FirstOrDefaultAsync(a => a.AccountHeadId == fixedAccountHeadId && a.IsActive, ct)
                    : null;
                if (accountHead == null)
                    return BadRequest(new { error = new { code = "INVALID_ACCOUNT_HEAD", message = "The fixed Feri Parvana account head is not configured." } });
                feriAccountHeadId = accountHead.AccountHeadId;
                var fixedBaseAmount = receiptType?.FixedBaseAmount;
                if (fixedBaseAmount == null || receiptType.FixedCGSTAmount == null || receiptType.FixedSGSTAmount == null)
                    return BadRequest(new { error = new { code = "INVALID_FERI_CONFIGURATION", message = "The fixed Feri Parvana amount configuration is not complete." } });
                if (req.BaseAmount != fixedBaseAmount)
                    return BadRequest(new { error = new { code = "INVALID_BASE_AMOUNT", message = $"Base amount for Pheri Parvana must be {fixedBaseAmount:0.00}." } });
                if (req.FeriParvana.Details.Any(d => d.Amount <= 0 || string.IsNullOrWhiteSpace(d.Particulars))
                    || req.FeriParvana.Details.Sum(d => d.Amount) != fixedBaseAmount)
                    return BadRequest(new { error = new { code = "INVALID_RECEIPT_DETAILS", message = "Receipt details must total the base amount." } });
            }

            try
            {
                var (receipt, paymentUrl, paymentGateway, gatewayRef) = await _receipts.CreateReceiptAsync(
                    req.MarketId, req.ReceiptTypeId, customer.CustomerId, property.PropertyId, CurrentUserId,
                    req.BaseAmount, req.BaseAmountOverrideReason, mode, ct);

                var response = new ReceiptResponse(receipt.ReceiptId, receipt.ReceiptNumber, receipt.Status.ToString(),
                    receipt.BaseAmount, receipt.CGSTAmount, receipt.SGSTAmount, receipt.ParvanaFeeAmount,
                    receipt.TotalAmount, receipt.AmountInWords, paymentUrl);

                if (req.FeriParvana != null && permit != null)
                {
                    receipt.FeriParvanaPermitId = permit.PermitId;
                    receipt.AccountHeadId = feriAccountHeadId;
                    receipt.ApplicantAddress = req.FeriParvana.ApplicantAddress;
                    foreach (var detail in req.FeriParvana.Details)
                        receipt.Details.Add(new ReceiptDetail { AccountHeadId = feriAccountHeadId!.Value, Particulars = detail.Particulars, Amount = detail.Amount });
                    if (receipt.Status == ReceiptStatus.Paid) permit.Status = "Paid";
                    await _db.SaveChangesAsync(ct);
                }

                if (receipt.Status != ReceiptStatus.Pending)
                {
                    _db.AuditLogs.Add(new AuditLog
                    {
                        UserId = CurrentUserId,
                        Action = "Create",
                        EntityType = "Receipt",
                        EntityId = receipt.ReceiptId.ToString(),
                        AfterJson = System.Text.Json.JsonSerializer.Serialize(new { receipt.ReceiptNumber, receipt.MarketId, receipt.ReceiptTypeId, receipt.TotalAmount, receipt.PaymentMode, receipt.Status }),
                        IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                    });
                    await _db.SaveChangesAsync(ct);
                }

                // If Razorpay was used, include the public KeyId for client-side Checkout
                if (!string.IsNullOrEmpty(paymentGateway))
                {
                    var keyId = string.Empty;
                    if (paymentGateway.Equals("RAZORPAY", StringComparison.OrdinalIgnoreCase))
                    {
                        keyId = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Integrations:Payments:Razorpay:KeyId"] ?? string.Empty;
                    }

                    return Ok(new { receiptId = receipt.ReceiptId, paymentGateway, paymentUrl, gatewayRef, keyId });
                }

                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = new { code = "RECEIPT_CREATE_FAILED", message = ex.Message } });
            }
        }

        [HttpGet("suggest-base-amount")]
        public async Task<IActionResult> SuggestBaseAmount(int marketId, int receiptTypeId, decimal? unitSevakar, CancellationToken ct)
        {
            if (!User.HasMarketAccess(marketId))
                return Forbid();

            var suggestion = await _receipts.SuggestBaseAmountAsync(marketId, receiptTypeId, unitSevakar, DateTime.UtcNow, ct);
            var receiptType = await _db.ReceiptTypes.FindAsync(new object[] { receiptTypeId }, ct);
            return Ok(new
            {
                suggestedBaseAmount = suggestion,
                fixedCgstAmount = receiptType?.FixedCGSTAmount,
                fixedSgstAmount = receiptType?.FixedSGSTAmount,
                fixedTotalAmount = receiptType?.FixedBaseAmount + receiptType?.FixedCGSTAmount + receiptType?.FixedSGSTAmount
            });
        }

        [HttpGet("ota-gale-options")]
        public async Task<IActionResult> OtaGaleOptions(int? marketId, CancellationToken ct)
        {
            var q = _db.PropertyDetails.AsQueryable();
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();

            if (marketId.HasValue)
            {
                if (allowedMarkets != null && !allowedMarkets.Contains(marketId.Value))
                    return Forbid();
                q = q.Where(p => p.MarketId == marketId.Value);
            }
            else if (allowedMarkets != null)
            {
                q = q.Where(p => allowedMarkets.Contains(p.MarketId));
            }

            var options = await q.Where(p => !string.IsNullOrWhiteSpace(p.OtaGaleNo))
                .Select(p => p.OtaGaleNo)
                .Distinct()
                .OrderBy(p => p)
                .ToListAsync(ct);

            return Ok(options);
        }

        [HttpGet("{*receiptNumber}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByNumber(string receiptNumber, CancellationToken ct)
        {
            return await GetByNumberInternal(receiptNumber, ct);
        }

        [HttpGet("by-number")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByNumberQuery([FromQuery] string receiptNumber, CancellationToken ct)
        {
            return await GetByNumberInternal(receiptNumber, ct);
        }

        private async Task<IActionResult> GetByNumberInternal(string receiptNumber, CancellationToken ct)
        {
            var isAuthenticated = User?.Identity?.IsAuthenticated ?? false;
            var allowedMarkets = !isAuthenticated ? null : User!.IsMarketAdmin() ? null : User!.GetAllowedMarketIds();
            var r = await _db.Receipts
                .Include(x => x.Customer)
                .Include(x => x.Market)
                .Include(x => x.ReceiptType)
                .Include(x => x.Employee)
                .Include(x => x.Property)
                .Include(x => x.Details).ThenInclude(x => x.AccountHead)
                .Include(x => x.FeriParvanaPermit)
                .Include(x => x.Department)
                .Include(x => x.AccountHead)
                .FirstOrDefaultAsync(x => x.ReceiptNumber == receiptNumber, ct);
            if (r == null) return NotFound();
            if (allowedMarkets != null && !allowedMarkets.Contains(r.MarketId))
                return Forbid();
            return Ok(r);
        }

        [HttpGet]
        public async Task<IActionResult> List(int? marketId, int? employeeId, DateTime? from, DateTime? to, string? status, string? paymentMode, int page = 1, int pageSize = 10, CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = 10;
            IQueryable<Receipt> q = _db.Receipts.Where(x => x.Status != ReceiptStatus.Pending).Include(x => x.Customer).Include(x => x.Market).Include(x => x.Employee);
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();

            if (marketId.HasValue)
            {
                if (allowedMarkets != null && !allowedMarkets.Contains(marketId.Value))
                    return Forbid();
                q = q.Where(r => r.MarketId == marketId);
            }
            else if (allowedMarkets != null)
            {
                q = q.Where(r => allowedMarkets.Contains(r.MarketId));
            }

            if (employeeId.HasValue) q = q.Where(r => r.EmployeeUserId == employeeId);
            if (from.HasValue) q = q.Where(r => r.IssueDate >= from);
            if (to.HasValue) q = q.Where(r => r.IssueDate <= to);
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ReceiptStatus>(status, true, out var st) && st != ReceiptStatus.Pending) q = q.Where(r => r.Status == st);
            if (!string.IsNullOrEmpty(paymentMode) && Enum.TryParse<PaymentMode>(paymentMode, true, out var pm)) q = q.Where(r => r.PaymentMode == pm);

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(r => r.IssueDate).Skip((page - 1) * pageSize).Take(pageSize)
                .Select(r => new { r.ReceiptNumber, r.IssueDate, CustomerName = r.Customer.FullName, MarketName = r.Market.MarketName, EmployeeName = r.Employee.FullName, r.TotalAmount, PaymentMode = r.PaymentMode.ToString(), Status = r.Status.ToString() })
                .ToListAsync(ct);

            return Ok(new { total, page, pageSize, items });
        }

        [HttpPost("{id:long}/void")]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Void(long id, VoidReceiptRequest req, CancellationToken ct)
        {
            try
            {
                var receipt = await _receipts.VoidReceiptAsync(id, CurrentUserId, req.Reason, ct);
                return Ok(new { message = "Receipt voided", creditNoteReceiptId = receipt.CreditNoteRefId });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = new { code = "VOID_FAILED", message = ex.Message } });
            }
        }
    }
}
