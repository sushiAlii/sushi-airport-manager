using Godot;
using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Game.Editing;

public partial class ScheduleEditor : VBoxContainer
{
    private const float ListHeight = 300;
    private const float SeedWidth = 96;
    private const double MaxSeed = 99_999;
    private const string NewFlightArrival = "12:00";
    private const string NewFlightDeparture = "13:00";

    private readonly List<FlightRow> _rows = [];

    private Airfield _airfield = null!;
    private IReadOnlyList<FlightDraft> _initial = [];
    private DraftReport? _report;
    private ulong _startingSeed;
    private int _nextId;
    private VBoxContainer _list = null!;
    private Button _add = null!;
    private Button _run = null!;
    private SpinBox _seed = null!;
    private CheckBox _calm = null!;
    private Label _status = null!;

    public event Action<DayRequest>? RunRequested;

    public void Initialize(Airfield airfield, IReadOnlyList<FlightDraft> initial, ulong startingSeed)
    {
        _airfield = airfield;
        _initial = initial;
        _startingSeed = startingSeed;
    }

    public override void _Ready()
    {
        AddChild(new Label { Text = "Schedule" });

        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, ListHeight) };
        scroll.AddChild(_list);
        AddChild(scroll);

        var controls = new HBoxContainer();
        AddChild(controls);
        _add = new Button { Text = "Add flight" };
        controls.AddChild(_add);
        controls.AddChild(new Label { Text = "Seed" });
        _seed = new SpinBox
        {
            MinValue = 0,
            MaxValue = Math.Max(MaxSeed, _startingSeed),
            Value = _startingSeed,
            CustomMinimumSize = new Vector2(SeedWidth, 0),
        };
        controls.AddChild(_seed);
        _calm = new CheckBox { Text = "Calm day" };
        controls.AddChild(_calm);
        _run = new Button { Text = "Run day" };
        controls.AddChild(_run);

        _status = new Label();
        AddChild(_status);

        _add.Pressed += OnAddPressed;
        _run.Pressed += OnRunPressed;

        foreach (var draft in _initial)
        {
            AddRow(draft);
        }

        _nextId = _initial.Count == 0 ? 1 : _initial.Max(draft => draft.Id.Value) + 1;
        Revalidate();
    }

    public override void _ExitTree()
    {
        _add.Pressed -= OnAddPressed;
        _run.Pressed -= OnRunPressed;

        foreach (var row in _rows)
        {
            row.Changed -= Revalidate;
            row.RemoveRequested -= OnRowRemoveRequested;
        }
    }

    private static string StatusOf(DraftReport report) =>
        report.HasMessages
            ? "Fix the flagged flights to run the day."
            : report.CanRun
                ? string.Empty
                : "Add a flight to run the day.";

    private void AddRow(FlightDraft draft)
    {
        var row = new FlightRow();
        row.Initialize(draft, _airfield.Gates);
        row.Changed += Revalidate;
        row.RemoveRequested += OnRowRemoveRequested;
        _rows.Add(row);
        _list.AddChild(row);
    }

    private void Revalidate()
    {
        _report = ScheduleDraftChecker.Check([.. _rows.Select(row => row.Draft)], _airfield);

        foreach (var row in _rows)
        {
            row.ShowMessages(_report.MessagesFor(row.Id));
        }

        _run.Disabled = !_report.CanRun;
        _status.Text = StatusOf(_report);
    }

    private void OnAddPressed()
    {
        AddRow(new FlightDraft(
            new FlightId(_nextId++),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            _airfield.Gates[0].Id,
            NewFlightArrival,
            NewFlightDeparture));
        Revalidate();
    }

    private void OnRowRemoveRequested(FlightRow row)
    {
        row.Changed -= Revalidate;
        row.RemoveRequested -= OnRowRemoveRequested;
        _rows.Remove(row);
        _list.RemoveChild(row);
        row.QueueFree();
        Revalidate();
    }

    private void OnRunPressed()
    {
        if (_report is { CanRun: true, Schedule: { } schedule })
        {
            RunRequested?.Invoke(new DayRequest(schedule, (ulong)_seed.Value, _calm.ButtonPressed));
        }
    }
}
