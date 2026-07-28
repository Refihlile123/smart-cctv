namespace CctvVideoProcessor.Services;

public class SegmentTracker
{
    private readonly string _detectionType;
    private readonly double _graceSeconds;

    private bool _active;
    private DateTime? _startedAt;
    private DateTime? _lastSeenAt;

    public List<DetectionSegment> Segments { get; } = new();
    public bool EverDetected => Segments.Count > 0 || _active;

    public SegmentTracker(string detectionType, double graceSeconds)
    {
        _detectionType = detectionType;
        _graceSeconds = graceSeconds;
    }

    public void Update(bool present, DateTime occurredAt)
    {
        if (present)
        {
            if (!_active)
            {
                _active = true;
                _startedAt = occurredAt;
            }
            _lastSeenAt = occurredAt;
            return;
        }

        if (_active && _lastSeenAt is not null && (occurredAt - _lastSeenAt.Value).TotalSeconds > _graceSeconds)
        {
            Segments.Add(new DetectionSegment(_detectionType, _startedAt!.Value, _lastSeenAt.Value));
            _active = false;
            _startedAt = null;
        }
    }

   
    public void Close()
    {
        if (_active && _startedAt is not null && _lastSeenAt is not null)
        {
            Segments.Add(new DetectionSegment(_detectionType, _startedAt.Value, _lastSeenAt.Value));
            _active = false;
        }
    }
}
