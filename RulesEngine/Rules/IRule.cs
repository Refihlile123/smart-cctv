namespace RulesEngine.Rules;


public record RuleEvaluationContext(DateTime OccurredAt);

public record RuleResult(bool IsMatch, string? Outcome);


public interface IRule
{
    int RuleId { get; }
    RuleResult Evaluate(RuleEvaluationContext context);
}
