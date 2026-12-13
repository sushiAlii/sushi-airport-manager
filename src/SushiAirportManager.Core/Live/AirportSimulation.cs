using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public sealed class AirportSimulation
{
    private readonly TickAccumulator _accumulator = new();
    private readonly DaySimulation _engine;
    private readonly List<AppliedCommand> _pending = [];
    private readonly List<AppliedCommand> _applied = [];
    private readonly List<LedgerEntry> _ledger = [];
    private readonly List<LedgerEntry> _waiting = [];
    private readonly ScoringRules _scoring;
    private int _milestonesSeen;
    private Timetable _timetable;
    private GeneratorCursor _cursor;
    private SimulationTime _time;
    private long _nextCommandSequence = 1;

    public AirportSimulation(Timetable timetable, DayRules rules, ScoringRules scoring, ulong seed, SimulationTime startAt)
    {
        ArgumentNullException.ThrowIfNull(timetable);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(scoring);

        _scoring = scoring;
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

    public Timetable Timetable => _timetable;

    public int PendingCommandCount => _pending.Count;

    public IReadOnlyList<AppliedCommand> CommandLog => _applied;

    public IReadOnlyList<LedgerEntry> Ledger => _ledger;

    public IReadOnlyList<FlightMilestone> Milestones => _engine.Milestones;

    public IReadOnlyList<RunwayMovement> RunwayMovements => _engine.RunwayMovements;

    public Result<CommandReceipt, CommandIssue> Submit(AirportCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (IssueWith(command) is { } issue)
        {
            return Result<CommandReceipt, CommandIssue>.Failure(issue);
        }

        var receipt = new CommandReceipt(_nextCommandSequence++);

        _pending.Add(new AppliedCommand(receipt, Tick, command));

        return Result<CommandReceipt, CommandIssue>.Success(receipt);
    }

    public void ApplyCommands()
    {
        foreach (var pending in _pending)
        {
            Apply(pending.Command);
            _applied.Add(pending with { Tick = Tick });
        }

        _pending.Clear();
    }

    public TickBatch Advance(double realSeconds)
    {
        ApplyCommands();

        var batch = _accumulator.Consume(realSeconds, Speed);

        for (var step = 0; step < batch.Ticks; step++)
        {
            Step();
        }

        _engine.DiscardFinished();

        return batch;
    }

    private AirfieldMismatch? IssueWith(AirportCommand command) =>
        command switch
        {
            ReplaceTimetable replace => ReferenceEquals(replace.Timetable.Airfield, _timetable.Airfield) ? null : new AirfieldMismatch(),
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown command."),
        };

    private void Apply(AirportCommand command)
    {
        switch (command)
        {
            case ReplaceTimetable replace:
                ReplaceFutureFlightsWith(replace.Timetable);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown command.");
        }
    }

    private void ReplaceFutureFlightsWith(Timetable replacement)
    {
        foreach (var flight in _engine.ScheduledFlights)
        {
            _engine.RemoveScheduled(flight);
        }

        _timetable = replacement;

        for (var day = Math.Max(0, SimulationDay.Of(_time).Value - 1); day < _cursor.NextDay.Value; day++)
        {
            Admit(_timetable.FlightsOnDay(new SimulationDay(day)));
        }
    }

    private void Step()
    {
        _time = _time.Plus(SimulationPace.TickLength);
        Tick++;
        PullFlights();
        _engine.RunUntil(_time);
        CollectLedger();
        ReleaseLedger();
    }

    private void CollectLedger()
    {
        var milestones = _engine.Milestones;

        while (_milestonesSeen < milestones.Count)
        {
            var milestone = milestones[_milestonesSeen++];
            var entry = LedgerWriter.EntryFor(milestone, _engine.OutcomeOf(milestone.Flight), _scoring);

            if (entry is not null)
            {
                _waiting.Add(entry);
            }
        }
    }

    private void ReleaseLedger()
    {
        while (NextDue() is var next and >= 0)
        {
            _ledger.Add(_waiting[next]);
            _waiting.RemoveAt(next);
        }
    }

    private int NextDue()
    {
        var next = -1;

        for (var index = 0; index < _waiting.Count; index++)
        {
            if (_waiting[index].At <= _time && (next < 0 || _waiting[index].At < _waiting[next].At))
            {
                next = index;
            }
        }

        return next;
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
