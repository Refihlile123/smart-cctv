using CctvPhase1.Data.Entities;

namespace CctvPhase1.Data.Repositories;

public interface IEventRepository
{
    Task<Event> AddAsync(Event evt, CancellationToken ct);
}
