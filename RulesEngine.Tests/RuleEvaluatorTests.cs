using CctvPhase1.Data.Entities;
using RulesEngine.Services;
using Xunit;

namespace RulesEngine.Tests;

public class RuleEvaluatorTests
{
    private readonly RuleEvaluator _evaluator = new();

    [Fact]
    public void DetermineOutcome_ReturnsAnomaly_WhenNoRuleMatched()
    {
        Assert.Equal("anomaly", _evaluator.DetermineOutcome(null));
    }

    [Fact]
    public void DetermineOutcome_ReturnsExpected_ForActivityExpectedRule()
    {
        var rule = new Rule { RuleId = 1, ExpectedActivity = "activity_expected" };
        Assert.Equal("expected", _evaluator.DetermineOutcome(rule));
    }

    [Fact]
    public void DetermineOutcome_ReturnsAnomaly_ForNoActivityExpectedRule()
    {
        var rule = new Rule { RuleId = 1, ExpectedActivity = "no_activity_expected" };
        Assert.Equal("anomaly", _evaluator.DetermineOutcome(rule));
    }

    [Fact]
    public void FindMatchingRule_ReturnsNull_WhenNoRuleCoversTheTime()
    {
        var rules = new List<Rule>
        {
            new() { RuleId = 1, StartTime = new TimeOnly(7, 0), EndTime = new TimeOnly(19, 0), IsActive = true },
        };

        
        var result = _evaluator.FindMatchingRule(rules, new DateTime(2026, 7, 19, 4, 0, 0));

        Assert.Null(result);
    }

    [Fact]
    public void FindMatchingRule_IgnoresInactiveRules()
    {
        var rules = new List<Rule>
        {
            new() { RuleId = 1, StartTime = new TimeOnly(0, 0), EndTime = new TimeOnly(23, 59, 59), IsActive = false },
        };

        var result = _evaluator.FindMatchingRule(rules, new DateTime(2026, 7, 19, 12, 0, 0));

        Assert.Null(result);
    }

    [Fact]
    public void FindMatchingRule_RespectsDayOfWeek_WhenSpecified()
    {
        var rules = new List<Rule>
        {
            new() { RuleId = 1, DayOfWeek = "Monday", StartTime = new TimeOnly(0, 0), EndTime = new TimeOnly(23, 59, 59), IsActive = true },
        };

        
        var result = _evaluator.FindMatchingRule(rules, new DateTime(2026, 7, 19, 12, 0, 0));

        Assert.Null(result);
    }

    
    [Fact]
    public void WorkedExample_EntranceAt9AM_IsExpected_ServerRoomAt2AM_IsAnomaly()
    {
        var entranceRule = new Rule
        {
            RuleId = 1,
            ZoneId = 1,
            DayOfWeek = null,
            StartTime = new TimeOnly(7, 0),
            EndTime = new TimeOnly(19, 0),
            ExpectedActivity = "activity_expected",
            IsActive = true,
        };

        var serverRoomRule = new Rule
        {
            RuleId = 2,
            ZoneId = 3,
            DayOfWeek = null,
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59, 59),
            ExpectedActivity = "no_activity_expected",
            IsActive = true,
        };

        var entranceMatch = _evaluator.FindMatchingRule([entranceRule], new DateTime(2026, 7, 19, 9, 0, 0));
        var serverRoomMatch = _evaluator.FindMatchingRule([serverRoomRule], new DateTime(2026, 7, 19, 2, 0, 0));

        Assert.Equal("expected", _evaluator.DetermineOutcome(entranceMatch));
        Assert.Equal("anomaly", _evaluator.DetermineOutcome(serverRoomMatch));
    }
}
