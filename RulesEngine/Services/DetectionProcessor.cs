using CctvPhase1.Data;
using CctvPhase1.Data.Repositories;
using Microsoft.Extensions.Logging;

namespace RulesEngine.Services;

public class DetectionProcessor : IDetectionProcessor
{
    private readonly IRuleEvaluator _evaluator;
    private readonly ILogger<DetectionProcessor> _logger;

    public DetectionProcessor(IRuleEvaluator evaluator, ILogger<DetectionProcessor> logger)
    {
        _evaluator = evaluator;
        _logger = logger;
    }

    public async Task<int> ProcessAsync(CctvPhase1DbContext context, CancellationToken ct)
    {
        var cameraRepo = new CameraRepository(context);
        var ruleRepo = new RuleRepository(context);
        var detectionRepo = new DetectionRepository(context);
        var eventService = new EventService(new EventRepository(context));
        var alertService = new AlertService(new AlertRepository(context), new AuditLogService(new AuditLogRepository(context)));

        var pending = await detectionRepo.GetPendingDetectionsAsync(ct);

        if (pending.Count == 0)
        {
            _logger.LogInformation("No pending detections to process");
            return 0;
        }

        var processedCount = 0;

        foreach (var detection in pending)
        {
            
            var zoneIds = await cameraRepo.GetZoneIdsForCameraAsync(detection.CameraId, ct);

            if (zoneIds.Count == 0)
            {
                _logger.LogWarning(
                    "Detection {DetectionId} on camera {CameraId} has no zone mapping — skipping. " +
                    "Camera mapping must be configured (seeder) before this detection can be evaluated.",
                    detection.DetectionId, detection.CameraId);
                continue;
            }

            foreach (var zoneId in zoneIds)
            {
                var zoneRules = await ruleRepo.GetRulesForZoneAsync(zoneId, ct);

                var matchedRule = _evaluator.FindMatchingRule(zoneRules, detection.DetectedAt);
                var outcome = _evaluator.DetermineOutcome(matchedRule);

                var evt = await eventService.RecordAsync(detection, zoneId, matchedRule, outcome, ct);

                _logger.LogInformation(
                    "Event {Outcome}: camera {CameraId}, zone {ZoneId}, {DetectionType} at {DetectedAt:u} (rule {RuleId})",
                    outcome, detection.CameraId, zoneId, detection.DetectionType, detection.DetectedAt, matchedRule?.RuleId.ToString() ?? "none");

                if (outcome == "anomaly")
                {
                    await alertService.RaiseForEventAsync(evt.EventId, ct);

                    _logger.LogWarning(
                        "Alert raised for event {EventId} (camera {CameraId}, zone {ZoneId})",
                        evt.EventId, detection.CameraId, zoneId);
                }

                processedCount++;
            }
        }

        return processedCount;
    }
}
