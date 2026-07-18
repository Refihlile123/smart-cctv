namespace CctvSimulator.Services;

public interface ISimulationClock
{
    DateTime Now { get; }
    Task WaitUntilOffsetAsync(int offsetSeconds, CancellationToken ct);
}
