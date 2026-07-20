using CctvSimulator.Models;

namespace CctvSimulator.Services;

public static class ScenarioTimelineBuilder
{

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
