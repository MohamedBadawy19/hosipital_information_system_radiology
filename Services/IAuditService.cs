namespace HospitalSystem.Services;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;

public interface IAuditService
{
    Task RecordAsync(int? userId, string action, string entity, int? entityId, string? details = null, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLog>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}
