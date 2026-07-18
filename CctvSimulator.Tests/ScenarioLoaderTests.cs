using CctvSimulator.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CctvSimulator.Tests;

public class ScenarioLoaderTests
{
    private readonly ScenarioLoader _loader = new(NullLogger<ScenarioLoader>.Instance);

    [Fact]
    public void LoadFromFile_ThrowsFileNotFoundException_WhenPathDoesNotExist()
    {
        Assert.Throws<FileNotFoundException>(() => _loader.LoadFromFile("does-not-exist.json"));
    }

    [Fact]
    public void LoadFromFile_ThrowsInvalidOperationException_ForUnsupportedDetectionType()
    {
        var path = WriteTempScenario("""
            {
              "name": "bad scenario",
              "startTime": "2026-07-19T00:00:00",
              "events": [
                { "cameraId": 1, "detectionType": "weapon", "offsetSeconds": 0, "confidenceScore": 0.9 }
              ]
            }
            """);

        var ex = Assert.Throws<InvalidOperationException>(() => _loader.LoadFromFile(path));
        Assert.Contains("Phase 1 only supports", ex.Message);
    }

    [Fact]
    public void LoadFromFile_ThrowsInvalidOperationException_ForUnsupportedHealthStatus()
    {
        var path = WriteTempScenario("""
            {
              "name": "bad scenario",
              "startTime": "2026-07-19T00:00:00",
              "healthEvents": [
                { "cameraId": 1, "status": "rebooting", "offsetSeconds": 0 }
              ]
            }
            """);

        var ex = Assert.Throws<InvalidOperationException>(() => _loader.LoadFromFile(path));
        Assert.Contains("Must be 'online', 'offline', or 'tamper_suspected'", ex.Message);
    }

    [Fact]
    public void LoadFromFile_ThrowsInvalidOperationException_ForOutOfRangeConfidence()
    {
        var path = WriteTempScenario("""
            {
              "name": "bad scenario",
              "startTime": "2026-07-19T00:00:00",
              "events": [
                { "cameraId": 1, "detectionType": "person", "offsetSeconds": 0, "confidenceScore": 1.5 }
              ]
            }
            """);

        Assert.Throws<InvalidOperationException>(() => _loader.LoadFromFile(path));
    }

    [Fact]
    public void LoadFromFile_ReturnsScenario_ForValidFile()
    {
        var path = WriteTempScenario("""
            {
              "name": "valid scenario",
              "description": "test",
              "speedMultiplier": 60,
              "startTime": "2026-07-19T00:00:00",
              "events": [
                { "cameraId": 1, "detectionType": "person", "offsetSeconds": 30, "confidenceScore": 0.9 }
              ],
              "healthEvents": [
                { "cameraId": 1, "status": "online", "offsetSeconds": 0 }
              ]
            }
            """);

        var scenario = _loader.LoadFromFile(path);

        Assert.Equal("valid scenario", scenario.Name);
        Assert.Single(scenario.Events);
        Assert.Single(scenario.HealthEvents);
    }

    private static string WriteTempScenario(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        File.WriteAllText(path, json);
        return path;
    }
}
