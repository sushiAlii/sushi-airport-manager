namespace SushiAirportManager.Core.Time;

public readonly record struct SimulationDay(int Value)
{
    public static SimulationTime Length => SimulationTime.FromSeconds(86_400);

    public SimulationTime Start => new(Value * Length.Milliseconds);

    public SimulationDay Next => new(Value + 1);

    public static SimulationDay Of(SimulationTime time) => new((int)Split(time).Days);

    public static SimulationTime TimeOfDay(SimulationTime time) => new(Split(time).Remainder);

    public SimulationTime At(SimulationTime timeOfDay) => Start.Plus(timeOfDay);

    private static (long Days, long Remainder) Split(SimulationTime time)
    {
        var (days, remainder) = long.DivRem(time.Milliseconds, Length.Milliseconds);

        return remainder < 0 ? (days - 1, remainder + Length.Milliseconds) : (days, remainder);
    }
}
