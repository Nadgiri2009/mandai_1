using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MandaiSystem.Infrastructure.Data;
using MandaiSystem.Api.Helpers;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/masters/ota-gale")]
    [Authorize]
    public class OtaGaleMastersController : ControllerBase
    {
        readonly AppDbContext _db;
        public OtaGaleMastersController(AppDbContext db) => _db = db;

        [HttpGet("ota")]
        public async Task<IActionResult> ListOta(int? marketId, CancellationToken ct)
        {
            if (marketId.HasValue && !User.HasMarketAccess(marketId.Value)) return Forbid();
            var q = _db.OtaMasters.AsQueryable().Where(o => o.IsActive);
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (allowedMarkets != null) q = q.Where(o => allowedMarkets.Contains(o.MarketId));
            if (marketId.HasValue) q = q.Where(o => o.MarketId == marketId.Value);
            var items = await q.OrderBy(o => o.OtaNo).ToListAsync(ct);
            return Ok(items.Select(o => new { o.OtaMasterId, o.MarketId, OtaNo = o.OtaNo }));
        }

        [HttpGet("gale")]
        public async Task<IActionResult> ListGale(int? marketId, CancellationToken ct)
        {
            if (marketId.HasValue && !User.HasMarketAccess(marketId.Value)) return Forbid();
            var q = _db.GaleMasters.AsQueryable().Where(g => g.IsActive);
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (allowedMarkets != null) q = q.Where(g => allowedMarkets.Contains(g.MarketId));
            if (marketId.HasValue) q = q.Where(g => g.MarketId == marketId.Value);
            var items = await q.OrderBy(g => g.GaleNo).ToListAsync(ct);
            return Ok(items.Select(g => new { g.GaleMasterId, g.MarketId, GaleNo = g.GaleNo }));
        }
    }
}
