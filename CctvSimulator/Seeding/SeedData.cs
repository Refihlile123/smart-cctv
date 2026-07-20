namespace CctvSimulator.Seeding;

public class SeedData
{
    public List<SeedZone> Zones { get; set; } = new();
    public List<SeedCamera> Cameras { get; set; } = new();
    public List<SeedCameraZoneMapping> CameraZoneMappings { get; set; } = new();
    public List<SeedRule> Rules { get; set; } = new();
}

public class SeedZone
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class SeedCamera
{
    public string Name { get; set; } = string.Empty;
    public string StreamUrl { get; set; } = string.Empty;
}

public class SeedCameraZoneMapping
{
    public string CameraName { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public string? FovNotes { get; set; }
}

public class SeedRule
{
    public string ZoneName { get; set; } = string.Empty;
    public string? DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string ExpectedActivity { get; set; } = string.Empty;
    public string? Description { get; set; }
}
