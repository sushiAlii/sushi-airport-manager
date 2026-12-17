using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Reputation;
using SushiAirportManager.Core.Runways;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public sealed class AirportSimulation
{
    private const long MillisecondsPerHour = 3_600_000;

    private readonly TickAccumulator _accumulator = new();
    private readonly DaySimulation _engine;
    private readonly List<AppliedCommand> _pending = [];
    private readonly List<AppliedCommand> _applied = [];
    private readonly List<LedgerEntry> _ledger = [];
    private readonly ScoringRules _scoring;
    private readonly FinanceRules _finance;
    private readonly Treasury _treasury;
    private readonly ReputationBook _reputation;
    private LiveViewBuilder _viewBuilder;
    private int _milestonesSeen;
    private Timetable _timetable;
    private GeneratorCursor _cursor;
    private SimulationTime _time;
    private long _nextCommandSequence = 1;

    public AirportSimulation(
        Timetable timetable,
        DayRules rules,
        ScoringRules scoring,
        FinanceRules finance,
        ulong seed,
        SimulationTime startAt)
    {
        ArgumentNullException.ThrowIfNull(timetable);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(scoring);
        ArgumentNullException.ThrowIfNull(finance);

        _scoring = scoring;
        _finance = finance;
        _treasury = new Treasury(finance);
        _reputation = new ReputationBook(finance.Reputation);
        _viewBuilder = new LiveViewBuilder(timetable.Airfield);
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

    public IReadOnlyList<Transaction> Transactions => _treasury.Transactions;

    public CashPosition Cash() => _treasury.Position();

    public IReadOnlyList<ReputationChange> ReputationChanges => _reputation.Changes;

    public ReputationPosition Reputation() => _reputation.Position();

    public LiveSnapshot View() => _viewBuilder.Build(_time, _engine.LiveFlights(), _engine.Waiting());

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
            var rejected = IssueWith(pending.Command);

            if (rejected is null)
            {
                Apply(pending.Command);
            }

            _applied.Add(pending with { Tick = Tick, Rejected = rejected });
        }

        _pending.Clear();
    }

    public TickBatch Advance(double realSeconds)
    {
        ApplyCommands();

        if (_treasury.IsBankrupt)
        {
            return new TickBatch(0, 0, 0);
        }

        var batch = _accumulator.Consume(realSeconds, Speed);
        var ran = 0;

        while (ran < batch.Ticks && !_treasury.IsBankrupt)
        {
            Step();
            ran++;
        }

        _engine.DiscardFinished();

        return batch with { Ticks = ran };
    }

    private CommandIssue? IssueWith(AirportCommand command)
    {
        if (_treasury.IsBankrupt)
        {
            return new AirportClosed();
        }

        return command switch
        {
            ReplaceTimetable replace => ReferenceEquals(replace.Timetable.Airfield, _timetable.Airfield) ? null : new AirfieldMismatch(),
            TakeLoan loan => _treasury.CanTake(loan.Tier) is { } reason ? new LoanRefused(reason) : null,
            BuildFacility build => CheckBuild(build) is { IsSuccess: false } refused ? new BuildRefused(refused.Error) : null,
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown command."),
        };
    }

    private Result<BuildQuote, BuildIssue> CheckBuild(BuildFacility build) =>
        BuildChecker.Check(
            _timetable.Airfield,
            build.Site,
            build.GateSize,
            _finance,
            _treasury.Balance,
            _reputation.Position().Score);

    private void ApplyBuild(BuildFacility build)
    {
        var quote = CheckBuild(build).Value;

        _treasury.Spend(TransactionKind.Construction, quote.Price, _time);
        _engine.GrowTo(quote.Airfield);
        _timetable = _timetable.WithAirfield(quote.Airfield).Value;
        _viewBuilder = new LiveViewBuilder(quote.Airfield);
    }

    private void Apply(AirportCommand command)
    {
        switch (command)
        {
            case ReplaceTimetable replace:
                ReplaceFutureFlightsWith(replace.Timetable);
                break;
            case TakeLoan loan:
                _treasury.TakeLoan(loan.Tier, _time);
                break;
            case BuildFacility build:
                ApplyBuild(build);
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

    private static long HourOf(SimulationTime time)
    {
        var (hours, remainder) = long.DivRem(time.Milliseconds, MillisecondsPerHour);

        return remainder < 0 ? hours - 1 : hours;
    }

    private void Step()
    {
        var before = _time;

        _time = _time.Plus(SimulationPace.TickLength);
        Tick++;
        PullFlights();
        _engine.RunUntil(_time);
        RecordLedger();
        ChargeClockCrossings(before);
    }

    private void ChargeClockCrossings(SimulationTime before)
    {
        if (HourOf(_time) > HourOf(before))
        {
            _treasury.Spend(TransactionKind.RunningCost, _finance.Costs.HourlyFor(_timetable.Airfield), _time);
        }

        if (SimulationDay.Of(_time).Value > SimulationDay.Of(before).Value)
        {
            _treasury.SettleDay(_time);
        }
    }

    private void Book(LedgerEntry entry)
    {
        switch (entry)
        {
            case FlightLanded landed:
                _treasury.Earn(TransactionKind.LandingFee, _reputation.Adjust(_scoring.Fees.LandingFeeFor(landed.Size)), landed.At, landed.Flight);
                _treasury.Spend(TransactionKind.MovementCost, _finance.Costs.PerMovementFor(landed.Size), landed.At, landed.Flight);
                break;
            case FlightDeparted departed:
                _treasury.Earn(TransactionKind.PassengerFees, _reputation.Adjust(_scoring.Fees.PassengerRevenueFor(departed.Size)), departed.At, departed.Flight);
                _treasury.Spend(TransactionKind.MovementCost, _finance.Costs.PerMovementFor(departed.Size), departed.At, departed.Flight);
                break;
            default:
                break;
        }
    }

    private void RecordLedger()
    {
        var milestones = _engine.Milestones;

        while (_milestonesSeen < milestones.Count)
        {
            var milestone = milestones[_milestonesSeen++];
            var outcome = _engine.OutcomeOf(milestone.Flight);
            var entry = LedgerWriter.EntryFor(milestone, _engine.FlightOf(milestone.Flight), outcome, _scoring);

            if (entry is not null)
            {
                _ledger.Add(entry);
                Book(entry);
            }

            if (ReputationEvents.For(milestone, outcome, _scoring) is { } reason)
            {
                _reputation.Record(reason, milestone.Flight, milestone.At);
            }
        }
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
