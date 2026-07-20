using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CctvPhase1.Data.Repositories;

public class RuleRepository : IRuleRepository
{
    private readonly CctvPhase1DbContext _context;

    public RuleRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public Task<List<Rule>> GetRulesForZoneAsync(int zoneId, CancellationToken ct) =>
        _context.Rules.Where(r => r.ZoneId == zoneId).ToListAsync(ct);
}
