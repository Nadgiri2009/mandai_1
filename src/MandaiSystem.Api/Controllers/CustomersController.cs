using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MandaiSystem.Infrastructure.Data;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/customers")]
    [Authorize]
    public class CustomersController : ControllerBase
    {
        readonly AppDbContext _db;
        public CustomersController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Search(string? search, CancellationToken ct)
        {
            var q = _db.Customers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();

                // To avoid complex nested translations involving navigation
                // properties in the filter, resolve matching customer IDs from
                // property and receipt tables first and then filter customers.
                var propCustIds = await _db.PropertyDetails
                    .Where(p => p.OtaGaleNo.Contains(term) || p.Market.MarketName.Contains(term) || p.Market.MarketCode.Contains(term))
                    .Select(p => p.CustomerId)
                    .Distinct()
                    .ToListAsync(ct);

                var receiptCustIds = await _db.Receipts
                    .Where(r => r.ReceiptNumber.Contains(term))
                    .Select(r => r.CustomerId)
                    .Distinct()
                    .ToListAsync(ct);

                q = q.Where(c =>
                    c.FullName.Contains(term)
                    || c.MobileNumber.Contains(term)
                    || (c.Email ?? string.Empty).Contains(term)
                    || propCustIds.Contains(c.CustomerId)
                    || receiptCustIds.Contains(c.CustomerId)
                );
            }

            var customers = await q.OrderBy(c => c.FullName).Take(50)
                .Select(c => new { c.CustomerId, c.FullName, c.MobileNumber, c.Email })
                .ToListAsync(ct);

            var customerIds = customers.Select(c => c.CustomerId).ToList();

            var properties = await _db.PropertyDetails
                .Where(p => customerIds.Contains(p.CustomerId))
                .Select(p => new { p.CustomerId, p.PropertyId, p.OtaGaleNo, MarketName = p.Market.MarketName, p.ClosedAt })
                .ToListAsync(ct);

            var receipts = await _db.Receipts
                .Where(r => customerIds.Contains(r.CustomerId))
                .OrderByDescending(r => r.IssueDate)
                .Select(r => new { r.CustomerId, r.ReceiptNumber, r.IssueDate, r.TotalAmount, Status = r.Status.ToString() })
                .ToListAsync(ct);

            var results = customers.Select(c => new
            {
                c.CustomerId,
                c.FullName,
                c.MobileNumber,
                c.Email,
                properties = properties.Where(p => p.CustomerId == c.CustomerId)
                    .Select(p => new { p.PropertyId, p.OtaGaleNo, p.MarketName, p.ClosedAt }).ToList(),
                receipts = receipts.Where(r => r.CustomerId == c.CustomerId)
                    .Select(r => new { r.ReceiptNumber, r.IssueDate, r.TotalAmount, r.Status }).ToList()
            }).ToList();

            return Ok(results);
        }

        [HttpGet("{id:int}/history")]
        public async Task<IActionResult> History(int id, CancellationToken ct)
        {
            var customer = await _db.Customers.FindAsync(new object[] { id }, ct);
            if (customer == null) return NotFound();

            var properties = await _db.PropertyDetails.Where(p => p.CustomerId == id)
                .Select(p => new { p.PropertyId, p.OtaGaleNo, p.MarketId, p.ClosedAt }).ToListAsync(ct);

            var receipts = await _db.Receipts.Where(r => r.CustomerId == id)
                .OrderByDescending(r => r.IssueDate)
                .Select(r => new { r.ReceiptNumber, r.IssueDate, r.TotalAmount, Status = r.Status.ToString() })
                .ToListAsync(ct);

            return Ok(new { customer, properties, receipts });
        }
    }
}
