namespace CctvVideoProcessor.Services;

public record DetectionSegment(string DetectionType, DateTime StartedAt, DateTime EndedAt)
{
    public TimeSpan Duration => EndedAt - StartedAt;
}
