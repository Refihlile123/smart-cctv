namespace CctvVideoProcessor.Services;

// A single continuous span where a given detection type (motion, person,
// vehicle, face, ...) was present, closed once it's been absent longer than
// the configured grace period. One segment = one `detections` row with a
// start, end, and duration — not one row per frame/trigger.
public record DetectionSegment(string DetectionType, DateTime StartedAt, DateTime EndedAt)
{
    public TimeSpan Duration => EndedAt - StartedAt;
}
