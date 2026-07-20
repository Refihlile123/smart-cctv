using CctvPhase1.Data.Entities;


namespace CctvPhase1.Data.Repositories;
public interface IZoneRepository
{
    Task<Zone?> GetByIdAsync(int zoneId, CancellationToken ct);
    Task<List<Zone>> GetAllAsync(CancellationToken ct);
}
