using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Replay;

public sealed class ReplayClock
{
    public const double SimulatedSecondsPerRealSecond = 120;

    public ReplayClock(SimulationTime start, SimulationTime end)
    {
        if (end < start)
        {
            throw new ArgumentException("A replay cannot end before it starts.", nameof(end));
        }

        Start = start;
        End = end;
        Now = start;
    }

    public SimulationTime Start { get; }

    public SimulationTime End { get; }

    public SimulationTime Now { get; private set; }

    public ReplaySpeed Speed { get; private set; } = ReplaySpeed.X1;

    public bool Finished => Now >= End;

    public void SetSpeed(ReplaySpeed speed) => Speed = speed;

    public void Advance(double realSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(realSeconds, nameof(realSeconds));

        var elapsed = SimulationTime.FromSeconds(realSeconds * SimulatedSecondsPerRealSecond * MultiplierOf(Speed));
        Seek(Now.Plus(elapsed));
    }

    public void Seek(SimulationTime time) => Now = Clamp(time);

    public void Restart() => Now = Start;

    private SimulationTime Clamp(SimulationTime time) =>
        time < Start ? Start : time > End ? End : time;

    private static double MultiplierOf(ReplaySpeed speed) => speed switch
    {
        ReplaySpeed.Paused => 0,
        ReplaySpeed.X1 => 1,
        ReplaySpeed.X2 => 2,
        ReplaySpeed.X4 => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(speed), speed, "Unknown replay speed."),
    };
}
