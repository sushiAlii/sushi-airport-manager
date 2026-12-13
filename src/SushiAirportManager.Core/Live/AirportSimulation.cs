using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public sealed class AirportSimulation
{
    private readonly TickAccumulator _accumulator = new();
    private readonly DaySimulation _engine;
    private readonly Timetable _timetable;
    private GeneratorCursor _cursor;
    private SimulationTime _time;

    public AirportSimulation(Timetable timetable, DayRules rules, ulong seed, SimulationTime startAt)
    {
        ArgumentNullException.ThrowIfNull(timetable);
        ArgumentNullException.ThrowIfNull(rules);

        _timetable = timetable;
        _engine = new DaySimulation(Schedule.Create([], timetable.Airfield).Value, rules, seed);
        _time = startAt;
        _cursor = new GeneratorCursor(new SimulationDay(Math.Max(0, SimulationDay.Of(startAt).Value - 1)));

        _engine.RunUntil(startAt);
        PullFlights();
    }

    public GameSpeed Speed { get; set; } = GameSpeed.Normal;

    public SimulationTime Now => _time;

    public long Tick { get; private set; }

    public int FlightCount => _engine.FlightCount;

    public IReadOnlyList<FlightMilestone> Milestones => _engine.Milestones;

    public IReadOnlyList<RunwayMovement> RunwayMovements => _engine.RunwayMovements;

    public TickBatch Advance(double realSeconds)
    {
        var batch = _accumulator.Consume(realSeconds, Speed);

        for (var step = 0; step < batch.Ticks; step++)
        {
            Step();
        }

        _engine.DiscardFinished();

        return batch;
    }

    private void Step()
    {
        _time = _time.Plus(SimulationPace.TickLength);
        Tick++;
        PullFlights();
        _engine.RunUntil(_time);
    }

    private void PullFlights()
    {
        var horizon = _time.Plus(SimulationDay.Length);

        if (_cursor.NextDay.Start > horizon)
        {
            return;
        }

        var generated = TimetableGenerator.Generate(_timetable, _cursor, horizon);

        _cursor = generated.Cursor;
        Admit(generated.Flights);
    }

    private void Admit(IEnumerable<Flight> flights)
    {
        foreach (var flight in flights)
        {
            if (!_engine.Contains(flight.Id) && _engine.ApproachTimeOf(flight) >= _engine.Now)
            {
                _engine.Add(flight);
            }
        }
    }
}
