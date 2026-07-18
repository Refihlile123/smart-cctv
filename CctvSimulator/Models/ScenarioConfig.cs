namespace CctvSimulator.Models;

public class ScenarioConfig
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public double SpeedMultiplier { get; set; } = 1.0;

    public DateTime StartTime { get; set; }

    public List<DetectionEventDef> Events { get; set; } = new();
    public List<HealthEventDef> HealthEvents { get; set; } = new();
}

public class DetectionEventDef
{
    public int CameraId { get; set; }

    public string DetectionType { get; set; } = "person"; 

    public int OffsetSeconds { get; set; }
    public double? ConfidenceScore { get; set; }
}

public class HealthEventDef
{
    public int CameraId { get; set; }

    public string Status { get; set; } = "online"; 

    public int OffsetSeconds { get; set; }
}
