namespace SushiAirportManager.Core.Time;

public readonly record struct SimulationTime(long Milliseconds) : IComparable<SimulationTime>
{
    public static SimulationTime Zero => new(0);

    public static SimulationTime FromSeconds(double seconds) => new((long)Math.Round(seconds * 1000));

    public double TotalSeconds => Milliseconds / 1000.0;

    public int CompareTo(SimulationTime other) => Milliseconds.CompareTo(other.Milliseconds);

    public static SimulationTime Max(SimulationTime first, SimulationTime second) => first >= second ? first : second;

    public SimulationTime Plus(SimulationTime duration) => new(Milliseconds + duration.Milliseconds);

    public SimulationTime Minus(SimulationTime duration) => new(Milliseconds - duration.Milliseconds);

    public static bool operator <(SimulationTime left, SimulationTime right) => left.CompareTo(right) < 0;

    public static bool operator >(SimulationTime left, SimulationTime right) => left.CompareTo(right) > 0;

    public static bool operator <=(SimulationTime left, SimulationTime right) => left.CompareTo(right) <= 0;

    public static bool operator >=(SimulationTime left, SimulationTime right) => left.CompareTo(right) >= 0;
}
