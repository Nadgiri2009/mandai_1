using Microsoft.EntityFrameworkCore;
using MandaiSystem.Domain.Entities;
using MandaiSystem.Infrastructure.Data;

namespace MandaiSystem.Infrastructure.Services
{
    // All numbers below are computed live from Receipts - nothing is
    // pre-aggregated into a hardcoded/cached fixture.
    public class DashboardService
    {
        readonly AppDbContext _db;
        public DashboardService(AppDbContext db) => _db = db;

        public async Task<DashboardSummary> GetSummaryAsync(IEnumerable<int>? allowedMarketIds, int? marketId, int? employeeUserId, CancellationToken ct = default)
        {
            var today = DateTime.UtcNow.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            IQueryable<Receipt> scoped = _db.Receipts.Where(r => r.Status != ReceiptStatus.Void);
            if (allowedMarketIds != null)
                scoped = scoped.Where(r => allowedMarketIds.Contains(r.MarketId));
            if (marketId.HasValue) scoped = scoped.Where(r => r.MarketId == marketId);
            if (employeeUserId.HasValue) scoped = scoped.Where(r => r.EmployeeUserId == employeeUserId);

            var paidScoped = scoped.Where(r => r.Status == ReceiptStatus.Paid);
            var todays = await paidScoped.Where(r => r.IssueDate >= today).SumAsync(r => (decimal?)r.TotalAmount, ct) ?? 0;
            var monthly = await paidScoped.Where(r => r.IssueDate >= monthStart).SumAsync(r => (decimal?)r.TotalAmount, ct) ?? 0;
            var cash = await paidScoped.Where(r => r.IssueDate >= monthStart && r.PaymentMode == PaymentMode.Cash).SumAsync(r => (decimal?)r.TotalAmount, ct) ?? 0;
            var online = await paidScoped.Where(r => r.IssueDate >= monthStart && r.PaymentMode != PaymentMode.Cash).SumAsync(r => (decimal?)r.TotalAmount, ct) ?? 0;
            var totalReceipts = await paidScoped.Where(r => r.IssueDate >= monthStart).CountAsync(ct);
            var pending = await scoped.Where(r => r.Status == ReceiptStatus.Pending).CountAsync(ct);

            // Group by EmployeeUserId (translatable) then fetch names
            var employeeGroups = await paidScoped.Where(r => r.IssueDate >= monthStart)
                .GroupBy(r => r.EmployeeUserId)
                .Select(g => new { EmployeeUserId = g.Key, Total = g.Sum(x => x.TotalAmount) })
                .OrderByDescending(x => x.Total).Take(10).ToListAsync(ct);

            var employeeIds = employeeGroups.Select(x => x.EmployeeUserId).ToList();
            var employeeNames = await _db.Users.Where(u => employeeIds.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
            var employeeWise = employeeGroups.Select(g => new EmployeeCollection(employeeNames.TryGetValue(g.EmployeeUserId, out var n) ? n : "(unknown)", g.Total)).ToList();

            // Group by MarketId then fetch market names
            var marketGroups = await paidScoped.Where(r => r.IssueDate >= monthStart)
                .GroupBy(r => r.MarketId)
                .Select(g => new { MarketId = g.Key, Total = g.Sum(x => x.TotalAmount) })
                .OrderByDescending(x => x.Total).Take(10).ToListAsync(ct);
            var marketIds = marketGroups.Select(x => x.MarketId).ToList();
            var marketNames = await _db.Markets.Where(m => marketIds.Contains(m.MarketId)).ToDictionaryAsync(m => m.MarketId, m => m.MarketName, ct);
            var marketWise = marketGroups.Select(g => new MarketCollection(marketNames.TryGetValue(g.MarketId, out var mn) ? mn : "(unknown)", g.Total)).ToList();

            var recent = await paidScoped.OrderByDescending(r => r.IssueDate).Take(20)
                .Select(r => new RecentTransaction(r.ReceiptNumber, r.Customer.FullName, r.Market.MarketName,
                    r.TotalAmount, r.PaymentMode.ToString(), r.Status.ToString(), r.IssueDate))
                .ToListAsync(ct);

            return new DashboardSummary(todays, monthly, cash, online, totalReceipts, pending, employeeWise, marketWise, recent);
        }
    }

    public record DashboardSummary(
        decimal TodaysCollection,
        decimal MonthlyCollection,
        decimal CashCollection,
        decimal OnlineCollection,
        int TotalReceipts,
        int PendingPayments,
        List<EmployeeCollection> EmployeeWise,
        List<MarketCollection> MarketWise,
        List<RecentTransaction> RecentTransactions
    );

    public record EmployeeCollection(string EmployeeName, decimal Total);
    public record MarketCollection(string MarketName, decimal Total);
    public record RecentTransaction(string ReceiptNumber, string CustomerName, string MarketName, decimal Amount, string PaymentMode, string Status, DateTime IssueDate);

    public class ReportService
    {
        readonly AppDbContext _db;
        public ReportService(AppDbContext db) => _db = db;

        public async Task<object> CollectionSummaryAsync(IEnumerable<int>? allowedMarketIds, DateTime from, DateTime to, int? marketId, int? employeeUserId, string? groupBy, string? paymentMode = null, CancellationToken ct = default)
        {
            IQueryable<Receipt> q = _db.Receipts.Where(r => r.IssueDate >= from && r.IssueDate <= to && r.Status == ReceiptStatus.Paid);
            if (allowedMarketIds != null)
                q = q.Where(r => allowedMarketIds.Contains(r.MarketId));
            if (marketId.HasValue) q = q.Where(r => r.MarketId == marketId);
            if (employeeUserId.HasValue) q = q.Where(r => r.EmployeeUserId == employeeUserId);
            if (!string.IsNullOrEmpty(paymentMode) && Enum.TryParse<PaymentMode>(paymentMode, true, out var pm)) q = q.Where(r => r.PaymentMode == pm);

            if (groupBy == "employee-daily")
            {
                var groups = await q.GroupBy(r => new { r.EmployeeUserId, Date = r.IssueDate.Date })
                    .Select(g => new { g.Key.EmployeeUserId, g.Key.Date, Total = g.Sum(x => x.TotalAmount), Count = g.Count() })
                    .OrderBy(x => x.Date).ThenByDescending(x => x.Total).ToListAsync(ct);
                var ids = groups.Select(x => x.EmployeeUserId).Distinct().ToList();
                var names = await _db.Users.Where(u => ids.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
                return groups.Select(g => new {
                    Key = $"{g.Date:yyyy-MM-dd} - {(names.TryGetValue(g.EmployeeUserId, out var n) ? n : "(unknown)")}",
                    Date = g.Date.ToString("yyyy-MM-dd"),
                    EmployeeName = names.TryGetValue(g.EmployeeUserId, out var n2) ? n2 : "(unknown)",
                    g.Total, g.Count
                }).ToList();
            }

            if (groupBy == "employee")
            {
                var groups = await q.GroupBy(r => r.EmployeeUserId)
                    .Select(g => new { EmployeeUserId = g.Key, Total = g.Sum(x => x.TotalAmount), Count = g.Count() })
                    .OrderByDescending(x => x.Total).ToListAsync(ct);
                var ids = groups.Select(x => x.EmployeeUserId).ToList();
                var names = await _db.Users.Where(u => ids.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
                return groups.Select(g => new { Key = names.TryGetValue(g.EmployeeUserId, out var n) ? n : "(unknown)", g.Total, g.Count }).ToList();
            }

            if (groupBy == "market")
            {
                var groups = await q.GroupBy(r => r.MarketId)
                    .Select(g => new { MarketId = g.Key, Total = g.Sum(x => x.TotalAmount), Count = g.Count() })
                    .OrderByDescending(x => x.Total).ToListAsync(ct);
                var ids = groups.Select(x => x.MarketId).ToList();
                var names = await _db.Markets.Where(m => ids.Contains(m.MarketId)).ToDictionaryAsync(m => m.MarketId, m => m.MarketName, ct);
                return groups.Select(g => new { Key = names.TryGetValue(g.MarketId, out var mn) ? mn : "(unknown)", g.Total, g.Count }).ToList();
            }

            // default: group by date (use DateTime key in SQL, format to string in-memory)
            var dateGroups = await q.GroupBy(r => r.IssueDate.Date)
                .Select(g => new { Key = g.Key, Total = g.Sum(x => x.TotalAmount), Count = g.Count() })
                .OrderBy(x => x.Key).ToListAsync(ct);
            return dateGroups.Select(g => new { Key = g.Key.ToString("yyyy-MM-dd"), g.Total, g.Count }).ToList();
        }

        public async Task<object> GstSummaryAsync(IEnumerable<int>? allowedMarketIds, DateTime from, DateTime to, int? marketId, CancellationToken ct = default)
        {
            IQueryable<Receipt> q = _db.Receipts.Where(r => r.IssueDate >= from && r.IssueDate <= to && r.Status == ReceiptStatus.Paid);
            if (allowedMarketIds != null)
                q = q.Where(r => allowedMarketIds.Contains(r.MarketId));
            if (marketId.HasValue) q = q.Where(r => r.MarketId == marketId);
            return new
            {
                TotalCGST = await q.SumAsync(r => (decimal?)r.CGSTAmount, ct) ?? 0,
                TotalSGST = await q.SumAsync(r => (decimal?)r.SGSTAmount, ct) ?? 0,
                TotalParvana = await q.SumAsync(r => (decimal?)r.ParvanaFeeAmount, ct) ?? 0,
                TotalBase = await q.SumAsync(r => (decimal?)r.BaseAmount, ct) ?? 0
            };
        }

        public async Task<object> VoidSummaryAsync(IEnumerable<int>? allowedMarketIds, DateTime from, DateTime to, int? marketId, CancellationToken ct = default)
        {
            IQueryable<Receipt> q = _db.Receipts.Where(r => r.IssueDate >= from && r.IssueDate <= to && r.Status == ReceiptStatus.Void);
            if (allowedMarketIds != null)
                q = q.Where(r => allowedMarketIds.Contains(r.MarketId));
            if (marketId.HasValue) q = q.Where(r => r.MarketId == marketId);
            return await q.Select(r => new
            {
                r.ReceiptNumber, r.TotalAmount, r.VoidReason, r.VoidedBy, r.Market.MarketName, r.Employee.FullName
            }).ToListAsync(ct);
        }
    }
}
