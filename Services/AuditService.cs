using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public sealed class AuditService(AppDbContext db) : IAuditService
{
    public async Task<PagedResult<AuditLog>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.AuditLogs.AsNoTracking().Include(x => x.User).OrderByDescending(x => x.CreatedAt);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedResult<AuditLog>(rows, page, pageSize, total);
    }

    public async Task RecordAsync(int? userId, string action, string entity, int? entityId, string? details = null, CancellationToken cancellationToken = default)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action.Trim(),
            Entity = entity.Trim(),
            EntityId = entityId,
            Details = details,
            CreatedAt = DateTime.Now
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
