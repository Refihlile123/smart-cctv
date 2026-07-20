using CctvPhase1.Data.Entities;
using RulesEngine.Rules;
using Xunit;

namespace RulesEngine.Tests;

public class TimeWindowRuleTests
{
    [Fact]
    public void Evaluate_DoesNotMatch_WhenRuleIsInactive()
    {
        var rule = new TimeWindowRule(new Rule
        {
            RuleId = 1,
            IsActive = false,
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59, 59),
        });

        var result = rule.Evaluate(new RuleEvaluationContext(new DateTime(2026, 7, 19, 12, 0, 0)));

        Assert.False(result.IsMatch);
        Assert.Null(result.Outcome);
    }

    [Fact]
    public void Evaluate_Matches_AndMapsOutcome_ForActivityExpectedRule()
    {
        var rule = new TimeWindowRule(new Rule
        {
            RuleId = 1,
            IsActive = true,
            StartTime = new TimeOnly(7, 0),
            EndTime = new TimeOnly(19, 0),
            ExpectedActivity = "activity_expected",
        });

        var result = rule.Evaluate(new RuleEvaluationContext(new DateTime(2026, 7, 19, 9, 0, 0)));

        Assert.True(result.IsMatch);
        Assert.Equal("expected", result.Outcome);
    }

    [Fact]
    public void Evaluate_DoesNotMatch_WhenDayOfWeekDiffers()
    {
        
        var rule = new TimeWindowRule(new Rule
        {
            RuleId = 1,
            IsActive = true,
            DayOfWeek = "Monday",
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59, 59),
            ExpectedActivity = "activity_expected",
        });

        var result = rule.Evaluate(new RuleEvaluationContext(new DateTime(2026, 7, 19, 12, 0, 0)));

        Assert.False(result.IsMatch);
    }

    [Fact]
    public void Evaluate_Throws_ForUnrecognizedExpectedActivity()
    {
        var rule = new TimeWindowRule(new Rule
        {
            RuleId = 1,
            IsActive = true,
            StartTime = new TimeOnly(0, 0),
            EndTime = new TimeOnly(23, 59, 59),
            ExpectedActivity = "not_a_real_value",
        });

        Assert.Throws<InvalidOperationException>(() =>
            rule.Evaluate(new RuleEvaluationContext(new DateTime(2026, 7, 19, 12, 0, 0))));
    }
}
