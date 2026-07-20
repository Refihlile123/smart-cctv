using CctvPhase1.Data;
using CctvPhase1.Data.Repositories;
using Microsoft.Extensions.Logging;

namespace RulesEngine.Services;

public class HealthLogProcessor : IHealthLogProcessor
{
    private readonly ILogger<HealthLogProcessor> _logger;

    public HealthLogProcessor(ILogger<HealthLogProcessor> logger)
    {
        _logger = logger;
    }

    public async Task<int> ProcessAsync(CctvPhase1DbContext context, CancellationToken ct)
    {
        var healthRepo = new CameraHealthLogRepository(context);
        var alertService = new AlertService(new AlertRepository(context), new AuditLogService(new AuditLogRepository(context)));

        var pending = await healthRepo.GetPendingAlertableLogsAsync(ct);

        if (pending.Count == 0)
        {
            _logger.LogInformation("No pending health events to process");
            return 0;
        }

        foreach (var log in pending)
        {
            await alertService.RaiseForHealthLogAsync(log.HealthLogId, ct);

            _logger.LogWarning(
                "Alert raised for camera {CameraId} health event: {Status} at {CheckedAt:u}",
                log.CameraId, log.Status, log.CheckedAt);
        }

        return pending.Count;
    }
}
