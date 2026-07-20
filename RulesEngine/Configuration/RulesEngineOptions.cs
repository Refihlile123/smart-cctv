namespace RulesEngine.Configuration;

public class RulesEngineOptions
{
    public const string SectionName = "RulesEngine";

    public string ConnectionString { get; set; } = string.Empty;
    public int MaxDbRetryAttempts { get; set; } = 3;
}
