using System.Diagnostics;

namespace CctvSimulator.Services;

public class SimulationClock : ISimulationClock
{
    private readonly DateTime _startTime;
    private readonly double _speedMultiplier;
    private readonly Stopwatch _stopwatch;

    public SimulationClock(DateTime startTime, double speedMultiplier)
    {
        _startTime = startTime;
        _speedMultiplier = speedMultiplier <= 0 ? 1.0 : speedMultiplier;
        _stopwatch = Stopwatch.StartNew();
    }

    public DateTime Now => _startTime.AddSeconds(_stopwatch.Elapsed.TotalSeconds * _speedMultiplier);

    public async Task WaitUntilOffsetAsync(int offsetSeconds, CancellationToken ct)
    {
        var targetRealElapsedSeconds = offsetSeconds / _speedMultiplier;
        var remaining = targetRealElapsedSeconds - _stopwatch.Elapsed.TotalSeconds;

        if (remaining > 0)
            await Task.Delay(TimeSpan.FromSeconds(remaining), ct);
    }
}

public interface ISimulationClockFactory
{
    ISimulationClock Create(DateTime startTime, double speedMultiplier);
}

public class SimulationClockFactory : ISimulationClockFactory
{
    public ISimulationClock Create(DateTime startTime, double speedMultiplier) =>
        new SimulationClock(startTime, speedMultiplier);
}
