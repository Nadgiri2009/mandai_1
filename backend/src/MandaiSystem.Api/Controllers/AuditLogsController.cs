using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MandaiSystem.Api.Helpers;
using MandaiSystem.Infrastructure.Data;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/audit-logs")]
    [Authorize(Roles = "SuperAdmin,Admin,Market Officer")]
    public class AuditLogsController : ControllerBase
    {
        readonly AppDbContext _db;
        public AuditLogsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(string? action, string? entityType, DateTime? from, DateTime? to, int page = 1, int pageSize = 12, CancellationToken ct = default)
        {
            page = Math.Max(1, page);
            pageSize = 12;
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (allowedMarkets is { Count: 0 }) return Ok(new { total = 0, page, pageSize, items = Array.Empty<object>() });

            var q = _db.AuditLogs.Include(x => x.User).AsQueryable();
            if (allowedMarkets != null)
            {
                var marketIds = allowedMarkets.Select(id => id.ToString()).ToArray();
                q = q.Where(x => x.EntityType != "Receipt" || marketIds.Any(m => (x.AfterJson ?? "").Contains($"\"MarketId\":{m}")));
            }
            if (!string.IsNullOrWhiteSpace(action)) q = q.Where(x => x.Action == action);
            if (!string.IsNullOrWhiteSpace(entityType)) q = q.Where(x => x.EntityType == entityType);
            if (from.HasValue) q = q.Where(x => x.Timestamp >= from.Value);
            if (to.HasValue) q = q.Where(x => x.Timestamp < to.Value.Date.AddDays(1));
            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(x => x.Timestamp).Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new { x.AuditLogId, x.Timestamp, x.Action, x.EntityType, x.EntityId, UserName = x.User.FullName, x.IPAddress, x.BeforeJson, x.AfterJson })
                .ToListAsync(ct);
            return Ok(new { total, page, pageSize, items });
        }
    }
}