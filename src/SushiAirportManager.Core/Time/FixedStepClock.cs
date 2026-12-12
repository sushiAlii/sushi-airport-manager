namespace SushiAirportManager.Core.Time;

public sealed class FixedStepClock
{
    private readonly SimulationTime _step;
    private SimulationTime _pending = SimulationTime.Zero;

    public FixedStepClock(SimulationTime step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(step.Milliseconds, 0L, nameof(step));
        _step = step;
    }

    public SimulationTime Now { get; private set; } = SimulationTime.Zero;

    public double SpeedMultiplier { get; set; } = 1.0;

    public IEnumerable<SimulationTime> Advance(double realSeconds)
    {
        _pending = _pending.Plus(SimulationTime.FromSeconds(realSeconds * SpeedMultiplier));

        while (_pending >= _step)
        {
            _pending = new SimulationTime(_pending.Milliseconds - _step.Milliseconds);
            Now = Now.Plus(_step);
            yield return Now;
        }
    }
}
