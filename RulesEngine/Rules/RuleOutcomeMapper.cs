using CctvPhase1.Data.Entities;

namespace RulesEngine.Rules;

internal static class RuleOutcomeMapper
{
    
    public static string Map(Rule rule) => rule.ExpectedActivity switch
    {
        "activity_expected" => "expected",
        "no_activity_expected" => "anomaly",
        _ => throw new InvalidOperationException(
            $"Rule {rule.RuleId} has an unrecognized expectedActivity '{rule.ExpectedActivity}'."),
    };
}
