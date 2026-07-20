using System.Runtime.CompilerServices;
using CctvSimulator.Models;
using Microsoft.Extensions.Logging;

namespace CctvSimulator.Services;

public class ScenarioDetectionSource : IDetectionSource
{
    private readonly ScenarioConfig _scenario;
    private readonly ISimulationClockFactory _clockFactory;
    private readonly ILogger<ScenarioDetectionSource> _logger;

    public ScenarioDetectionSource(ScenarioConfig scenario, ISimulationClockFactory clockFactory, ILogger<ScenarioDetectionSource> logger)
    {
        _scenario = scenario;
        _clockFactory = clockFactory;
        _logger = logger;
    }

    public async IAsyncEnumerable<DetectionSourceEvent> StreamAsync([EnumeratorCancellation] CancellationToken ct)
    {
        _logger.LogInformation("Starting scenario '{ScenarioName}': {Description}", _scenario.Name, _scenario.Description);
        _logger.LogInformation("Simulated start time {StartTime:u}, speed {Speed}x", _scenario.StartTime, _scenario.SpeedMultiplier);

        var timeline = ScenarioTimelineBuilder.BuildTimeline(_scenario);

        if (timeline.Count == 0)
        {
            _logger.LogWarning("Scenario has no events — nothing to simulate");
            yield break;
        }

        var clock = _clockFactory.Create(_scenario.StartTime, _scenario.SpeedMultiplier);

        foreach (var item in timeline)
        {
            await clock.WaitUntilOffsetAsync(item.OffsetSeconds, ct);

            var simulatedTime = _scenario.StartTime.AddSeconds(item.OffsetSeconds);

            yield return new DetectionSourceEvent(
                item.Kind == TimelineItemKind.Detection ? DetectionSourceEventKind.Detection : DetectionSourceEventKind.Health,
                item.CameraId,
                simulatedTime,
                item.Value!,
                item.ConfidenceScore);
        }

        _logger.LogInformation("Scenario '{ScenarioName}' complete", _scenario.Name);
    }
}
