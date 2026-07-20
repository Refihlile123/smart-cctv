using CctvPhase1.Data.Entities;
using CctvPhase1.Data.Repositories;

namespace RulesEngine.Services;

public class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _repository;

    public AuditLogService(IAuditLogRepository repository)
    {
        _repository = repository;
    }

    public Task LogAsync(string eventType, string? message, DateTime occurredAt, CancellationToken ct,
        int? cameraId = null, int? zoneId = null, int? eventId = null, int? alertId = null) =>
        _repository.AddAsync(new AuditLog
        {
            EventType = eventType,
            CameraId = cameraId,
            ZoneId = zoneId,
            EventId = eventId,
            AlertId = alertId,
            Message = message,
            OccurredAt = occurredAt,
            CreatedAt = DateTime.UtcNow,
        }, ct);
}
