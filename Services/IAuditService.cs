namespace HospitalSystem.Services;

// TEMPORARY: Member 5 owns this. Delete this file when their version is merged.
public interface IAuditService
{
    Task LogAsync(int? userId, string action, string entity, int entityId, string? details = null);
}

public class TemporaryAuditService(ILogger<TemporaryAuditService> logger) : IAuditService
{
    public Task LogAsync(int? userId, string action, string entity, int entityId, string? details = null)
    {
        logger.LogInformation("Audit: user {UserId} {Action} {Entity} {EntityId} {Details}",
            userId, action, entity, entityId, details);
        return Task.CompletedTask;
    }
}
