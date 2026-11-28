using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Domain.Entities;
using CIBDataQuality.Infrastructure.Presistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Audit
{
    /// <summary>
    /// Writes audit rows through its own DbContext, so an audit write never saves
    /// (or is blocked by) unsaved changes of the calling service.
    /// </summary>
    public class AuditService(
        IDbContextFactory<AppDbContext> contextFactory,
        ICurrentUserService currentUser,
        ILogger<AuditService> logger) : IAuditService
    {
        public async Task LogAsync(
            string action,
            string? entityType = null,
            string? entityId = null,
            string? details = null,
            bool success = true,
            string? userName = null)
        {
            var user = userName ?? currentUser.UserName;

            logger.LogInformation("AUDIT {Action} {EntityType} {EntityId} by {User} success={Success}: {Details}",
                action, entityType, entityId, user, success, details);

            try
            {
                await using var context = await contextFactory.CreateDbContextAsync();
                context.AuditLogs.Add(new AuditLog
                {
                    TimestampUtc = DateTime.UtcNow,
                    UserName = user,
                    Action = action,
                    EntityType = entityType,
                    EntityId = entityId,
                    Details = details,
                    Success = success
                });
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to write audit log row for {Action} {EntityType} {EntityId}", action, entityType, entityId);
            }
        }
    }
}
