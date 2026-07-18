using CctvSimulator.Models;
using Microsoft.Extensions.Logging;

namespace CctvSimulator.Services;

public class ScenarioRunner
{
    private readonly ISimulatorDbWriter _writer;
    private readonly ISimulationClockFactory _clockFactory;
    private readonly ILogger<ScenarioRunner> _logger;

    public ScenarioRunner(ISimulatorDbWriter writer, ISimulationClockFactory clockFactory, ILogger<ScenarioRunner> logger)
    {
        _writer = writer;
        _clockFactory = clockFactory;
        _logger = logger;
    }

    public static List<TimelineItem> BuildTimeline(ScenarioConfig scenario)
    {
        var timeline = new List<TimelineItem>();

        timeline.AddRange(scenario.Events.Select(e => new TimelineItem(
            e.OffsetSeconds,
            TimelineItemKind.Detection,
            e.CameraId,
            $"{e.DetectionType} (confidence {e.ConfidenceScore:0.00})",
            e.DetectionType,
            e.ConfidenceScore)));

        timeline.AddRange(scenario.HealthEvents.Select(h => new TimelineItem(
            h.OffsetSeconds,
            TimelineItemKind.Health,
            h.CameraId,
            h.Status,
            h.Status,
            null)));

        return timeline.OrderBy(t => t.OffsetSeconds).ToList();
    }

    public async Task RunAsync(ScenarioConfig scenario, CancellationToken ct)
    {
        _logger.LogInformation("Starting scenario '{ScenarioName}': {Description}", scenario.Name, scenario.Description);
        _logger.LogInformation("Simulated start time {StartTime:u}, speed {Speed}x", scenario.StartTime, scenario.SpeedMultiplier);

        var timeline = BuildTimeline(scenario);

        if (timeline.Count == 0)
        {
            _logger.LogWarning("Scenario has no events — nothing to simulate");
            return;
        }

        var clock = _clockFactory.Create(scenario.StartTime, scenario.SpeedMultiplier);

        foreach (var item in timeline)
        {
            await clock.WaitUntilOffsetAsync(item.OffsetSeconds, ct);

            var simulatedTime = scenario.StartTime.AddSeconds(item.OffsetSeconds);
            _logger.LogInformation("{SimulatedTime:u} [{Kind}] camera {CameraId}: {Description}",
                simulatedTime, item.Kind, item.CameraId, item.Description);

            if (item.Kind == TimelineItemKind.Detection)
                await _writer.InsertDetectionAsync(item.CameraId, item.Value!, simulatedTime, item.ConfidenceScore, ct);
            else
                await _writer.InsertHealthLogAsync(item.CameraId, item.Value!, simulatedTime, ct);
        }

        _logger.LogInformation("Scenario '{ScenarioName}' complete", scenario.Name);
    }
}

public enum TimelineItemKind
{
    Detection,
    Health,
}

public record TimelineItem(
    int OffsetSeconds,
    TimelineItemKind Kind,
    int CameraId,
    string Description,
    string? Value,
    double? ConfidenceScore);
