using CctvPhase1.Data.Entities;

namespace RulesEngine.Rules;

public class TimeWindowRule : IRule
{
    private readonly Rule _source;

    public TimeWindowRule(Rule source)
    {
        _source = source;
    }

    public int RuleId => _source.RuleId;

   
    public Rule Source => _source;

    public RuleResult Evaluate(RuleEvaluationContext context)
    {
        if (!_source.IsActive)
            return new RuleResult(false, null);

        var dayName = context.OccurredAt.DayOfWeek.ToString();
        var timeOfDay = TimeOnly.FromDateTime(context.OccurredAt);

        var dayMatches = _source.DayOfWeek == null || _source.DayOfWeek == dayName;
        var timeMatches = timeOfDay >= _source.StartTime && timeOfDay <= _source.EndTime;

        if (!dayMatches || !timeMatches)
            return new RuleResult(false, null);

        return new RuleResult(true, RuleOutcomeMapper.Map(_source));
    }
}
