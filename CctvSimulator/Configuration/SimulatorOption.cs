namespace CctvSimulator.Configuration;

public class SimulatorOptions
{
    public const string SectionName = "Simulator";

    public string ConnectionString { get; set; } = string.Empty;
    public string ScenarioDirectory { get; set; } = "scenarios";

    public int MaxDbRetryAttempts { get; set; } = 3;
}
