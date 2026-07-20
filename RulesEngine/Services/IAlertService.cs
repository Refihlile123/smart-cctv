using CctvPhase1.Data.Entities;

namespace RulesEngine.Services;

public interface IAlertService
{
    Task<Alert> RaiseForEventAsync(int eventId, CancellationToken ct);
    Task<Alert> RaiseForHealthLogAsync(int healthLogId, CancellationToken ct);
}
