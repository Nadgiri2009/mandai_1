using System.Linq;
using System.Security.Claims;

namespace MandaiSystem.Api.Helpers
{
    public static class ClaimsExtensions
    {
        public static int GetCurrentUserId(this ClaimsPrincipal user)
        {
            return int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub")!);
        }

        public static bool IsMarketAdmin(this ClaimsPrincipal user)
        {
            return user.IsInRole("Admin") || user.IsInRole("SuperAdmin");
        }

        public static IReadOnlyList<int> GetAllowedMarketIds(this ClaimsPrincipal user)
        {
            var claimValue = user.FindFirst("markets")?.Value ?? string.Empty;
            return claimValue.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => int.TryParse(x, out var id) ? id : (int?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();
        }

        public static bool HasMarketAccess(this ClaimsPrincipal user, int marketId)
        {
            return user.IsMarketAdmin() || user.GetAllowedMarketIds().Contains(marketId);
        }
    }
}
