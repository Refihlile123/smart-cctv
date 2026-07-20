using CctvPhase1.Data.Entities;
using RulesEngine.Rules;

namespace RulesEngine.Services;

public interface IRuleEvaluator
{
    Rule? FindMatchingRule(IEnumerable<Rule> zoneRules, DateTime occurredAt);
    string DetermineOutcome(Rule? matchedRule);
}


public class RuleEvaluator : IRuleEvaluator
{
    public Rule? FindMatchingRule(IEnumerable<Rule> zoneRules, DateTime occurredAt)
    {
        var context = new RuleEvaluationContext(occurredAt);

        return zoneRules
            .Select(r => new TimeWindowRule(r))
            .Select(rule => (rule, result: rule.Evaluate(context)))
            .Where(x => x.result.IsMatch)
            .OrderBy(x => x.rule.RuleId) 
            .Select(x => x.rule.Source)
            .FirstOrDefault();
    }

   
    public string DetermineOutcome(Rule? matchedRule) =>
        matchedRule is null ? "anomaly" : RuleOutcomeMapper.Map(matchedRule);
}
