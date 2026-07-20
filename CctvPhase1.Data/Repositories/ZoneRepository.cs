using CctvPhase1.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CctvPhase1.Data.Repositories;

public class ZoneRepository : IZoneRepository
{
    private readonly CctvPhase1DbContext _context;

    public ZoneRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public Task<Zone?> GetByIdAsync(int zoneId, CancellationToken ct) =>
        _context.Zones.FirstOrDefaultAsync(z => z.ZoneId == zoneId, ct);

    public Task<List<Zone>> GetAllAsync(CancellationToken ct) =>
        _context.Zones.OrderBy(z => z.Name).ToListAsync(ct);
}
