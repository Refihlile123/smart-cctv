using CctvSimulator.Models;
using CctvSimulator.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CctvSimulator.Tests;

public class DetectionIngestionRunnerTests
{
    
    private class InstantClock : ISimulationClock
    {
        public DateTime Now => DateTime.UtcNow;
        public Task WaitUntilOffsetAsync(int offsetSeconds, CancellationToken ct) => Task.CompletedTask;
    }

    private class InstantClockFactory : ISimulationClockFactory
    {
        public ISimulationClock Create(DateTime startTime, double speedMultiplier) => new InstantClock();
    }

    private class RecordingWriter : ISimulatorDbWriter
    {
        public List<(int CameraId, string DetectionType, DateTime DetectedAt)> Detections { get; } = new();
        public List<(int CameraId, string Status, DateTime CheckedAt)> HealthLogs { get; } = new();

        public Task InsertDetectionAsync(int cameraId, string detectionType, DateTime detectedAt, double? confidenceScore, CancellationToken ct)
        {
            Detections.Add((cameraId, detectionType, detectedAt));
            return Task.CompletedTask;
        }

        public Task InsertHealthLogAsync(int cameraId, string status, DateTime checkedAt, CancellationToken ct)
        {
            HealthLogs.Add((cameraId, status, checkedAt));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task RunAsync_WritesEveryTimelineItem_ThroughTheDetectionSourceSeam()
    {
        var scenario = new ScenarioConfig
        {
            Name = "smoke-test",
            StartTime = new DateTime(2026, 7, 19, 0, 0, 0),
            Events = [new DetectionEventDef { CameraId = 1, DetectionType = "person", OffsetSeconds = 10, ConfidenceScore = 0.8 }],
            HealthEvents = [new HealthEventDef { CameraId = 1, Status = "offline", OffsetSeconds = 5 }],
        };

        var source = new ScenarioDetectionSource(scenario, new InstantClockFactory(), NullLogger<ScenarioDetectionSource>.Instance);
        var writer = new RecordingWriter();
        var runner = new DetectionIngestionRunner(writer, NullLogger<DetectionIngestionRunner>.Instance);

        var count = await runner.RunAsync(source, CancellationToken.None);

        Assert.Equal(2, count);
        Assert.Single(writer.HealthLogs);
        Assert.Single(writer.Detections);
        Assert.Equal("offline", writer.HealthLogs[0].Status);
        Assert.Equal("person", writer.Detections[0].DetectionType);
    }
}
