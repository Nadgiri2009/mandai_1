using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MandaiSystem.Api.Helpers;
using MandaiSystem.Infrastructure.Services;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/dashboard")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        readonly DashboardService _dashboard;
        public DashboardController(DashboardService dashboard) => _dashboard = dashboard;

        [HttpGet("summary")]
        public async Task<IActionResult> Summary(int? marketId, int? employeeId, CancellationToken ct)
        {
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (allowedMarkets != null && marketId.HasValue && !allowedMarkets.Contains(marketId.Value))
                return Forbid();
            if (allowedMarkets != null && allowedMarkets.Count == 0) return Forbid();

            var summary = await _dashboard.GetSummaryAsync(allowedMarkets, marketId, employeeId, ct);
            return Ok(summary);
        }
    }

    [ApiController]
    [Route("api/v1/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        readonly ReportService _reports;
        public ReportsController(ReportService reports) => _reports = reports;

        [HttpGet("collection-summary")]
        public async Task<IActionResult> CollectionSummary(DateTime from, DateTime to, int? marketId, int? employeeId, string? groupBy, string? paymentMode, CancellationToken ct)
        {
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (allowedMarkets != null && marketId.HasValue && !allowedMarkets.Contains(marketId.Value))
                return Forbid();
            if (allowedMarkets != null && allowedMarkets.Count == 0) return Forbid();

            return Ok(await _reports.CollectionSummaryAsync(allowedMarkets, from, to, marketId, employeeId, groupBy, paymentMode, ct));
        }

        [HttpGet("gst-summary")]
        public async Task<IActionResult> GstSummary(DateTime from, DateTime to, int? marketId, CancellationToken ct)
        {
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (allowedMarkets != null && marketId.HasValue && !allowedMarkets.Contains(marketId.Value))
                return Forbid();
            if (allowedMarkets != null && allowedMarkets.Count == 0) return Forbid();

            return Ok(await _reports.GstSummaryAsync(allowedMarkets, from, to, marketId, ct));
        }

        [HttpGet("void-summary")]
        [Authorize(Roles = "Admin,SuperAdmin,Auditor")]
        public async Task<IActionResult> VoidSummary(DateTime from, DateTime to, int? marketId, CancellationToken ct)
        {
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (allowedMarkets != null && marketId.HasValue && !allowedMarkets.Contains(marketId.Value))
                return Forbid();
            if (allowedMarkets != null && allowedMarkets.Count == 0) return Forbid();

            return Ok(await _reports.VoidSummaryAsync(allowedMarkets, from, to, marketId, ct));
        }
    }
}
