namespace RulesEngine.Services;

public interface IAuditLogService
{
    Task LogAsync(string eventType, string? message, DateTime occurredAt, CancellationToken ct,
        int? cameraId = null, int? zoneId = null, int? eventId = null, int? alertId = null);
}
