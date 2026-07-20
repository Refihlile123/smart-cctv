using CctvPhase1.Data.Entities;
using CctvPhase1.Data.Repositories;

namespace RulesEngine.Services;

public class AlertService : IAlertService
{
    private readonly IAlertRepository _repository;
    private readonly IAuditLogService _auditLog;

    public AlertService(IAlertRepository repository, IAuditLogService auditLog)
    {
        _repository = repository;
        _auditLog = auditLog;
    }

    public async Task<Alert> RaiseForEventAsync(int eventId, CancellationToken ct)
    {
        var alert = await _repository.AddAsync(new Alert
        {
            EventId = eventId,
            Status = "open",
            CreatedAt = DateTime.UtcNow,
        }, ct);

        await _auditLog.LogAsync(
            AuditEventTypes.AlertCreated,
            $"Alert raised for event {eventId}.",
            DateTime.UtcNow, ct,
            eventId: eventId, alertId: alert.AlertId);

        return alert;
    }

    public async Task<Alert> RaiseForHealthLogAsync(int healthLogId, CancellationToken ct)
    {
        var alert = await _repository.AddAsync(new Alert
        {
            CameraHealthId = healthLogId,
            Status = "open",
            CreatedAt = DateTime.UtcNow,
        }, ct);

        await _auditLog.LogAsync(
            AuditEventTypes.AlertCreated,
            $"Alert raised for camera health log {healthLogId}.",
            DateTime.UtcNow, ct,
            alertId: alert.AlertId);

        return alert;
    }
}
