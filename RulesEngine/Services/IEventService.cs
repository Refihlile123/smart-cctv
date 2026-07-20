using CctvPhase1.Data.Entities;

namespace RulesEngine.Services;

public interface IEventService
{
    Task<Event> RecordAsync(Detection detection, int zoneId, Rule? matchedRule, string outcome, CancellationToken ct);
}
