using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Repositories;

public interface IRuleRepository
{
    Task<List<Rule>> GetRulesForZoneAsync(int zoneId, CancellationToken ct);
}
