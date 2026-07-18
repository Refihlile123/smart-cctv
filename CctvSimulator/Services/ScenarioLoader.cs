using System.Text.Json;
using CctvSimulator.Models;
using Microsoft.Extensions.Logging;

namespace CctvSimulator.Services;

public class ScenarioLoader : IScenarioLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly ILogger<ScenarioLoader> _logger;

    public ScenarioLoader(ILogger<ScenarioLoader> logger)
    {
        _logger = logger;
    }

    public ScenarioConfig LoadFromFile(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Scenario file not found: {path}");

        var json = File.ReadAllText(path);
        var scenario = JsonSerializer.Deserialize<ScenarioConfig>(json, JsonOptions)
                        ?? throw new InvalidOperationException($"Failed to parse scenario file: {path}");
        scenario.StartTime = DateTime.SpecifyKind(
            scenario.StartTime,
            DateTimeKind.Utc
);
        Validate(scenario);

        _logger.LogInformation(
            "Loaded scenario {ScenarioName} with {DetectionCount} detection event(s) and {HealthCount} health event(s)",
            scenario.Name, scenario.Events.Count, scenario.HealthEvents.Count);

        return scenario;
    }

    private static void Validate(ScenarioConfig scenario)
    {
        foreach (var e in scenario.Events)
        {
            if (e.DetectionType is not ("person" or "motion"))
                throw new InvalidOperationException(
                    $"Invalid detection type '{e.DetectionType}' for camera {e.CameraId}. " +
                    "Phase 1 only supports 'person' or 'motion'.");

            if (e.ConfidenceScore is < 0 or > 1)
                throw new InvalidOperationException(
                    $"confidence_score for camera {e.CameraId} must be between 0 and 1.");
        }

        foreach (var h in scenario.HealthEvents)
        {
            if (h.Status is not ("online" or "offline" or "tamper_suspected"))
                throw new InvalidOperationException(
                    $"Invalid health status '{h.Status}' for camera {h.CameraId}. " +
                    "Must be 'online', 'offline', or 'tamper_suspected'.");
        }

        if (scenario.SpeedMultiplier <= 0)
            throw new InvalidOperationException("speedMultiplier must be greater than 0.");
    }
}
