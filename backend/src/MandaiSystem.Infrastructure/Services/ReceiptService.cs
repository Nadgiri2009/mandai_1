using Microsoft.EntityFrameworkCore;
using MandaiSystem.Application.Interfaces;
using MandaiSystem.Domain.Entities;
using MandaiSystem.Infrastructure.Data;

namespace MandaiSystem.Infrastructure.Services
{
    public class ReceiptCalculation
    {
        public decimal BaseAmount { get; set; }
        public decimal CGSTAmount { get; set; }
        public decimal SGSTAmount { get; set; }
        public decimal ParvanaFeeAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    // Tax rates come from GSTConfiguration; Pheri Parvana uses fixed amounts,
    // while OTA/Gale receipts add the fixed Parvana fee.
    public class ReceiptService
    {
        const decimal DefaultPheriBaseAmount = 4100m;
        const decimal DefaultPheriSgstAmount = 450m;
        const decimal DefaultPheriCgstAmount = 450m;
        public const decimal OtaGaleParvanaFeeAmount = 10m;

        readonly AppDbContext _db;
        readonly IReceiptNumberGenerator _numberGen;
        readonly ISmsSender _sms;
        readonly IPaymentGateway _paymentGateway;

        public ReceiptService(AppDbContext db, IReceiptNumberGenerator numberGen, ISmsSender sms, IPaymentGateway paymentGateway)
        {
            _db = db; _numberGen = numberGen; _sms = sms; _paymentGateway = paymentGateway;
        }

        public static string FinancialYearFor(DateTime date)
        {
            // Indian FY: April - March. Confirm with the municipal body before
            // go-live per SRS assumption #9 - not all bodies use this cycle.
            int startYear = date.Month >= 4 ? date.Year : date.Year - 1;
            int endYearShort = (startYear + 1) % 100;
            return $"{startYear}-{endYearShort:D2}";
        }

        async Task<GSTConfiguration> GetActiveGstConfigAsync(int marketId, DateTime asOf, CancellationToken ct)
        {
            var marketSpecific = await _db.GSTConfigurations
                .Where(g => g.MarketId == marketId && g.EffectiveFrom <= asOf && (g.EffectiveTo == null || g.EffectiveTo >= asOf))
                .OrderByDescending(g => g.EffectiveFrom)
                .FirstOrDefaultAsync(ct);
            if (marketSpecific != null) return marketSpecific;

            var global = await _db.GSTConfigurations
                .Where(g => g.MarketId == null && g.EffectiveFrom <= asOf && (g.EffectiveTo == null || g.EffectiveTo >= asOf))
                .OrderByDescending(g => g.EffectiveFrom)
                .FirstOrDefaultAsync(ct);

            if (global == null)
                throw new InvalidOperationException(
                    "No active GST configuration found for this market or globally. " +
                    "An administrator must create one under Masters > GST Configuration before receipts can be issued.");
            return global;
        }

        public async Task<ReceiptCalculation> CalculateAsync(int marketId, decimal baseAmount, DateTime asOf, CancellationToken ct = default)
        {
            var cfg = await GetActiveGstConfigAsync(marketId, asOf, ct);
            var cgst = Math.Round(baseAmount * cfg.CGSTPercent / 100m, 2);
            var sgst = Math.Round(baseAmount * cfg.SGSTPercent / 100m, 2);
            var total = baseAmount + cgst + sgst + cfg.ParvanaFeeAmount;
            return new ReceiptCalculation
            {
                BaseAmount = baseAmount,
                CGSTAmount = cgst,
                SGSTAmount = sgst,
                ParvanaFeeAmount = cfg.ParvanaFeeAmount,
                TotalAmount = total
            };
        }

        public async Task<ReceiptCalculation> CalculateAsync(int marketId, int receiptTypeId, decimal requestedBaseAmount, DateTime asOf, CancellationToken ct = default)
        {
            var receiptType = await _db.ReceiptTypes.FindAsync(new object[] { receiptTypeId }, ct);
            if (receiptType is not null && IsPheriParvanaType(receiptType.TypeName))
            {
                if (receiptType.FixedBaseAmount is null && receiptType.FixedSGSTAmount is null && receiptType.FixedCGSTAmount is null)
                {
                    if (requestedBaseAmount != DefaultPheriBaseAmount)
                        throw new InvalidOperationException($"Base amount for {receiptType.TypeName} must be {DefaultPheriBaseAmount:0.00}.");
                    return new ReceiptCalculation
                    {
                        BaseAmount = DefaultPheriBaseAmount,
                        SGSTAmount = DefaultPheriSgstAmount,
                        CGSTAmount = DefaultPheriCgstAmount,
                        TotalAmount = DefaultPheriBaseAmount + DefaultPheriSgstAmount + DefaultPheriCgstAmount
                    };
                }

                if (receiptType.FixedBaseAmount is not decimal configuredBase
                    || receiptType.FixedSGSTAmount is not decimal configuredSgst
                    || receiptType.FixedCGSTAmount is not decimal configuredCgst)
                    throw new InvalidOperationException("Pheri Parvana pricing is incomplete. Configure the base amount, SGST, and CGST in Master Management.");

                if (requestedBaseAmount != configuredBase)
                    throw new InvalidOperationException($"Base amount for {receiptType.TypeName} must be {configuredBase:0.00}.");
                return new ReceiptCalculation
                {
                    BaseAmount = configuredBase,
                    SGSTAmount = configuredSgst,
                    CGSTAmount = configuredCgst,
                    TotalAmount = configuredBase + configuredSgst + configuredCgst
                };
            }

            if (IsOtaGaleType(receiptType?.TypeName))
            {
                ReceiptCalculation calculation;
                if (receiptType!.FixedBaseAmount is decimal otaGaleFixedBase
                    && receiptType.FixedCGSTAmount is decimal otaGaleFixedCgst
                    && receiptType.FixedSGSTAmount is decimal otaGaleFixedSgst)
                {
                    if (requestedBaseAmount != otaGaleFixedBase)
                        throw new InvalidOperationException($"Base amount for {receiptType.TypeName} must be {otaGaleFixedBase:0.00}.");
                    calculation = new ReceiptCalculation
                    {
                        BaseAmount = otaGaleFixedBase,
                        CGSTAmount = otaGaleFixedCgst,
                        SGSTAmount = otaGaleFixedSgst,
                        TotalAmount = otaGaleFixedBase + otaGaleFixedCgst + otaGaleFixedSgst
                    };
                }
                else
                {
                    calculation = await CalculateAsync(marketId, requestedBaseAmount, asOf, ct);
                }

                calculation.TotalAmount += OtaGaleParvanaFeeAmount - calculation.ParvanaFeeAmount;
                calculation.ParvanaFeeAmount = OtaGaleParvanaFeeAmount;
                return calculation;
            }

            if (receiptType?.FixedBaseAmount is decimal fixedBase && receiptType.FixedCGSTAmount is decimal fixedCgst && receiptType.FixedSGSTAmount is decimal fixedSgst)
            {
                if (requestedBaseAmount != fixedBase)
                    throw new InvalidOperationException($"Base amount for {receiptType.TypeName} must be {fixedBase:0.00}.");
                return new ReceiptCalculation
                {
                    BaseAmount = fixedBase,
                    CGSTAmount = fixedCgst,
                    SGSTAmount = fixedSgst,
                    ParvanaFeeAmount = 0,
                    TotalAmount = fixedBase + fixedCgst + fixedSgst
                };
            }
            return await CalculateAsync(marketId, requestedBaseAmount, asOf, ct);
        }

        public async Task<decimal?> SuggestBaseAmountAsync(int marketId, int receiptTypeId, decimal? unitSevakar, DateTime asOf, CancellationToken ct = default)
        {
            var receiptType = await _db.ReceiptTypes.FindAsync(new object[] { receiptTypeId }, ct);
            if (receiptType?.FixedBaseAmount != null) return receiptType.FixedBaseAmount;
            if (IsPheriParvanaType(receiptType?.TypeName)) return DefaultPheriBaseAmount;
            var rc = await _db.RateCards
                .Where(r => r.MarketId == marketId && r.ReceiptTypeId == receiptTypeId
                    && r.EffectiveFrom <= asOf && (r.EffectiveTo == null || r.EffectiveTo >= asOf))
                .OrderByDescending(r => r.EffectiveFrom)
                .FirstOrDefaultAsync(ct);
            if (rc == null) return null;
            if (rc.UnitType == "PerSqFt" && unitSevakar.HasValue) return Math.Round(rc.Rate * unitSevakar.Value, 2);
            return rc.Rate; // Fixed
        }

        static bool IsPheriParvanaType(string? typeName)
        {
            var normalizedName = typeName?.Trim();
            return string.Equals(normalizedName, "Receipt", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalizedName, "Pheri Parvana", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalizedName, "Feri Parvana", StringComparison.OrdinalIgnoreCase);
        }

        static bool IsOtaGaleType(string? typeName)
        {
            return string.Equals(typeName?.Trim(), "OTA", StringComparison.OrdinalIgnoreCase)
                || string.Equals(typeName?.Trim(), "Gale", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<(Receipt receipt, string? paymentUrl, string? paymentGateway, string? gatewayRef)> CreateReceiptAsync(
            int marketId, int receiptTypeId, int customerId, int propertyId, int employeeUserId,
            decimal baseAmount, string? overrideReason, Domain.Entities.PaymentMode mode, CancellationToken ct = default)
        {
            var market = await _db.Markets.FindAsync(new object[] { marketId }, ct)
                ?? throw new InvalidOperationException("Market not found.");

            var now = DateTime.UtcNow;
            var fy = FinancialYearFor(now);
            var calc = await CalculateAsync(marketId, receiptTypeId, baseAmount, now, ct);
            var receiptNumber = mode == Domain.Entities.PaymentMode.Cash
                ? await _numberGen.NextAsync(marketId, market.MarketCode, fy, ct)
                : CreatePendingReceiptNumber();

            var receipt = new Receipt
            {
                ReceiptNumber = receiptNumber,
                MarketId = marketId,
                ReceiptTypeId = receiptTypeId,
                CustomerId = customerId,
                PropertyId = propertyId,
                EmployeeUserId = employeeUserId,
                IssueDate = now,
                FinancialYear = fy,
                BaseAmount = calc.BaseAmount,
                BaseAmountOverrideReason = overrideReason,
                CGSTAmount = calc.CGSTAmount,
                SGSTAmount = calc.SGSTAmount,
                ParvanaFeeAmount = calc.ParvanaFeeAmount,
                TotalAmount = calc.TotalAmount,
                AmountInWords = AmountInWords.Convert(calc.TotalAmount),
                PaymentMode = mode,
                Status = mode == Domain.Entities.PaymentMode.Cash ? ReceiptStatus.Paid : ReceiptStatus.Pending
            };

            _db.Receipts.Add(receipt);
            await _db.SaveChangesAsync(ct);

            string? paymentUrl = null;
            string? paymentGateway = null;
            string? gatewayRef = null;
            if (mode != Domain.Entities.PaymentMode.Cash)
            {
                var customer = await _db.Customers.FindAsync(new object[] { customerId }, ct);

                var existingPayment = await _db.Payments.FirstOrDefaultAsync(p => p.ReceiptId == receipt.ReceiptId && p.Gateway == _paymentGateway.GatewayName, ct);
                if (existingPayment != null)
                {
                    if (!string.IsNullOrEmpty(existingPayment.TransactionId) && existingPayment.Status != "Failed")
                    {
                        paymentGateway = existingPayment.Gateway;
                        gatewayRef = existingPayment.TransactionId;
                        paymentUrl = existingPayment.GatewayResponseJson;
                    }
                    else
                    {
                        existingPayment.TransactionId = string.Empty;
                        existingPayment.Amount = calc.TotalAmount;
                        existingPayment.Status = "Initiated";
                        existingPayment.GatewayResponseJson = null;
                        await _db.SaveChangesAsync(ct);
                    }
                }

                if (paymentGateway == null)
                {
                    var (url, gatewayRefLocal) = await _paymentGateway.CreatePaymentAsync(receipt.ReceiptId, calc.TotalAmount, customer!.MobileNumber, ct);
                    if (existingPayment == null)
                    {
                        _db.Payments.Add(new Payment
                        {
                            ReceiptId = receipt.ReceiptId,
                            Gateway = _paymentGateway.GatewayName,
                            TransactionId = gatewayRefLocal,
                            Amount = calc.TotalAmount,
                            Status = "Initiated",
                            GatewayResponseJson = url
                        });
                    }
                    else
                    {
                        existingPayment.TransactionId = gatewayRefLocal;
                        existingPayment.Amount = calc.TotalAmount;
                        existingPayment.Status = "Initiated";
                        existingPayment.GatewayResponseJson = url;
                    }

                    paymentGateway = _paymentGateway.GatewayName;
                    gatewayRef = gatewayRefLocal;
                    await _db.SaveChangesAsync(ct);
                    paymentUrl = url ?? gatewayRefLocal;
                }
            }
            else
            {
                var customer = await _db.Customers.FindAsync(new object[] { customerId }, ct);
                await _sms.SendAsync(customer!.MobileNumber,
                    $"Receipt {receipt.ReceiptNumber} for Rs.{calc.TotalAmount} generated at {market.MarketName}.", ct);
            }

            return (receipt, paymentUrl, paymentGateway, gatewayRef);
        }

        private static string CreatePendingReceiptNumber()
        {
            return $"PENDING-{Guid.NewGuid():N}".Substring(0, 26);
        }

        public async Task<Receipt> FinalizeReceiptAsync(long receiptId, CancellationToken ct = default)
        {
            var receipt = await _db.Receipts.Include(r => r.Market).Include(r => r.Customer).FirstOrDefaultAsync(r => r.ReceiptId == receiptId, ct)
                ?? throw new InvalidOperationException("Receipt not found.");

            if (receipt.Status == ReceiptStatus.Paid && !receipt.ReceiptNumber.StartsWith("PENDING-"))
                return receipt;

            var now = DateTime.UtcNow;
            var fy = FinancialYearFor(now);
            receipt.ReceiptNumber = await _numberGen.NextAsync(receipt.MarketId, receipt.Market.MarketCode, fy, ct);
            receipt.IssueDate = now;
            receipt.FinancialYear = fy;
            receipt.Status = ReceiptStatus.Paid;
            receipt.UpdatedAt = now;

            await _db.SaveChangesAsync(ct);

            await _sms.SendAsync(receipt.Customer.MobileNumber,
                $"Receipt {receipt.ReceiptNumber} for Rs.{receipt.TotalAmount} generated at {receipt.Market.MarketName}.", ct);

            return receipt;
        }

        public async Task<Receipt> VoidReceiptAsync(long receiptId, int adminUserId, string reason, CancellationToken ct = default)
        {
            var original = await _db.Receipts.FirstOrDefaultAsync(r => r.ReceiptId == receiptId, ct)
                ?? throw new InvalidOperationException("Receipt not found.");
            if (original.Status == ReceiptStatus.Void)
                throw new InvalidOperationException("Receipt is already void.");

            var market = await _db.Markets.FindAsync(new object[] { original.MarketId }, ct);
            var fy = FinancialYearFor(DateTime.UtcNow);
            var creditNoteNumber = await _numberGen.NextAsync(original.MarketId, market!.MarketCode + "-CN", fy, ct);

            var creditNote = new Receipt
            {
                ReceiptNumber = creditNoteNumber,
                MarketId = original.MarketId,
                ReceiptTypeId = original.ReceiptTypeId,
                CustomerId = original.CustomerId,
                PropertyId = original.PropertyId,
                EmployeeUserId = adminUserId,
                IssueDate = DateTime.UtcNow,
                FinancialYear = fy,
                BaseAmount = -original.BaseAmount,
                CGSTAmount = -original.CGSTAmount,
                SGSTAmount = -original.SGSTAmount,
                ParvanaFeeAmount = -original.ParvanaFeeAmount,
                TotalAmount = -original.TotalAmount,
                AmountInWords = AmountInWords.Convert(Math.Abs(original.TotalAmount)) + " (Credit Note)",
                PaymentMode = original.PaymentMode,
                Status = ReceiptStatus.Paid
            };
            _db.Receipts.Add(creditNote);
            await _db.SaveChangesAsync(ct);

            original.Status = ReceiptStatus.Void;
            original.VoidReason = reason;
            original.VoidedBy = adminUserId;
            original.CreditNoteRefId = creditNote.ReceiptId;
            original.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            return original;
        }
    }
}
