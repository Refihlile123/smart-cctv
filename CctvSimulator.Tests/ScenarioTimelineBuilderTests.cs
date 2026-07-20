using CctvSimulator.Models;
using CctvSimulator.Services;
using Xunit;

namespace CctvSimulator.Tests;

public class ScenarioTimelineBuilderTests
{
    [Fact]
    public void BuildTimeline_MergesAndSortsDetectionAndHealthEvents()
    {
        var scenario = new ScenarioConfig
        {
            Name = "test",
            StartTime = new DateTime(2026, 7, 19, 0, 0, 0),
            Events =
            [
                new DetectionEventDef { CameraId = 1, DetectionType = "person", OffsetSeconds = 300, ConfidenceScore = 0.9 },
            ],
            HealthEvents =
            [
                new HealthEventDef { CameraId = 1, Status = "offline", OffsetSeconds = 100 },
                new HealthEventDef { CameraId = 1, Status = "online", OffsetSeconds = 500 },
            ],
        };

        var timeline = ScenarioTimelineBuilder.BuildTimeline(scenario);

        Assert.Equal(3, timeline.Count);
        Assert.Equal([100, 300, 500], timeline.Select(t => t.OffsetSeconds));
        Assert.Equal(TimelineItemKind.Health, timeline[0].Kind);
        Assert.Equal(TimelineItemKind.Detection, timeline[1].Kind);
        Assert.Equal(TimelineItemKind.Health, timeline[2].Kind);
    }

    [Fact]
    public void BuildTimeline_ReturnsEmptyList_ForScenarioWithNoEvents()
    {
        var scenario = new ScenarioConfig { Name = "empty", StartTime = DateTime.UtcNow };

        var timeline = ScenarioTimelineBuilder.BuildTimeline(scenario);

        Assert.Empty(timeline);
    }
}
