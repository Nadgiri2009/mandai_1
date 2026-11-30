using System.Security.Claims;
using System.Text.Json;
using MandaiSystem.Domain.Entities;
using Microsoft.AspNetCore.Http;

namespace MandaiSystem.Api.Helpers
{
    public static class AuditLogRecorder
    {
        public static AuditLog Create(
            ClaimsPrincipal user,
            HttpContext httpContext,
            string action,
            string entityType,
            string entityId,
            object? before,
            object? after)
        {
            return new AuditLog
            {
                UserId = user.GetCurrentUserId(),
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                BeforeJson = before == null ? null : JsonSerializer.Serialize(before),
                AfterJson = after == null ? null : JsonSerializer.Serialize(after),
                IPAddress = httpContext.Connection.RemoteIpAddress?.ToString()
            };
        }
    }
}
