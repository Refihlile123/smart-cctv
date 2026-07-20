using CctvPhase1.Data.Entities;
using CctvPhase1.Data.Repositories;

namespace RulesEngine.Services;

public class EventService : IEventService
{
    private readonly IEventRepository _repository;

    public EventService(IEventRepository repository)
    {
        _repository = repository;
    }

    public Task<Event> RecordAsync(Detection detection, int zoneId, Rule? matchedRule, string outcome, CancellationToken ct)
    {
        var evt = new Event
        {
            DetectionId = detection.DetectionId,
            CameraId = detection.CameraId,
            ZoneId = zoneId,
            RuleId = matchedRule?.RuleId,
            OccurredAt = detection.DetectedAt,
            Outcome = outcome,
            CreatedAt = DateTime.UtcNow,
        };

        return _repository.AddAsync(evt, ct);
    }
}
