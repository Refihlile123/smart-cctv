using CctvPhase1.Data.Entities;


namespace CctvPhase1.Data.Repositories;

public class EventRepository : IEventRepository
{
    private readonly CctvPhase1DbContext _context;

    public EventRepository(CctvPhase1DbContext context)
    {
        _context = context;
    }

    public async Task<Event> AddAsync(Event evt, CancellationToken ct)
    {
        _context.Events.Add(evt);
        await _context.SaveChangesAsync(ct);
        return evt;
    }
}
