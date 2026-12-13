namespace SushiAirportManager.Core.Time;

public readonly record struct SimulationDay(int Value)
{
    public static SimulationTime Length => SimulationTime.FromSeconds(86_400);

    public SimulationTime Start => new(Value * Length.Milliseconds);

    public SimulationDay Next => new(Value + 1);

    public static SimulationDay Of(SimulationTime time) => new((int)(time.Milliseconds / Length.Milliseconds));

    public static SimulationTime TimeOfDay(SimulationTime time) => new(time.Milliseconds % Length.Milliseconds);

    public SimulationTime At(SimulationTime timeOfDay) => Start.Plus(timeOfDay);
}
