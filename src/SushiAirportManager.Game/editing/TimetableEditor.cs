using Godot;
using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Game.Editing;

public partial class TimetableEditor : VBoxContainer
{
    private const float ListHeight = 280;
    private const string NewSlotArrival = "12:00";
    private const string NewSlotDeparture = "13:00";
    private const string Sent = "Sent. Flights not yet inbound follow the new timetable.";

    private readonly List<SlotRow> _rows = [];

    private AirportSimulation _airport = null!;
    private Airfield _airfield = null!;
    private TimetableDraftReport? _report;
    private VBoxContainer _list = null!;
    private Button _add = null!;
    private Button _apply = null!;
    private Label _status = null!;

    public void Initialize(AirportSimulation airport)
    {
        _airport = airport;
        _airfield = airport.Timetable.Airfield;
    }

    public void Follow(Airfield airfield)
    {
        if (ReferenceEquals(airfield, _airfield))
        {
            return;
        }

        _airfield = airfield;

        foreach (var row in _rows)
        {
            row.ShowGates(airfield.Gates);
        }

        Revalidate();
    }

    public override void _Ready()
    {
        AddChild(new Label { Text = "Timetable (repeats every day)" });

        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, ListHeight) };
        scroll.AddChild(_list);
        AddChild(scroll);

        var controls = new HBoxContainer();
        AddChild(controls);
        _add = new Button { Text = "Add slot" };
        controls.AddChild(_add);
        _apply = new Button { Text = "Apply" };
        controls.AddChild(_apply);

        _status = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        AddChild(_status);

        _add.Pressed += OnAddPressed;
        _apply.Pressed += OnApplyPressed;

        foreach (var slot in _airport.Timetable.Slots)
        {
            AddRow(SlotDraft.Of(slot));
        }

        Revalidate();
    }

    public override void _ExitTree()
    {
        _add.Pressed -= OnAddPressed;
        _apply.Pressed -= OnApplyPressed;

        foreach (var row in _rows)
        {
            row.Changed -= Revalidate;
            row.RemoveRequested -= OnRowRemoveRequested;
        }
    }

    private static string StatusOf(TimetableDraftReport report) =>
        report.HasMessages ? "Fix the flagged slots to apply." : string.Empty;

    private int FirstFreeSlot()
    {
        var used = _rows.Select(row => row.Id.Value).ToHashSet();

        return Enumerable.Range(1, FlightNumbering.LastSlot).FirstOrDefault(number => !used.Contains(number));
    }

    private void AddRow(SlotDraft draft)
    {
        var row = new SlotRow();
        row.Initialize(draft, _airfield.Gates);
        row.Changed += Revalidate;
        row.RemoveRequested += OnRowRemoveRequested;
        _rows.Add(row);
        _list.AddChild(row);
    }

    private void Revalidate()
    {
        _report = TimetableDraftChecker.Check([.. _rows.Select(row => row.Draft)], _airfield);

        foreach (var row in _rows)
        {
            row.ShowMessages(_report.MessagesFor(row.Id));
        }

        _apply.Disabled = !_report.CanApply;
        _add.Disabled = FirstFreeSlot() == 0;
        _status.Text = StatusOf(_report);
    }

    private void OnAddPressed()
    {
        AddRow(new SlotDraft(
            new SlotId(FirstFreeSlot()),
            new AirlineId(1),
            AircraftSizeClass.Medium,
            _airfield.Gates[0].Id,
            NewSlotArrival,
            NewSlotDeparture));
        Revalidate();
    }

    private void OnRowRemoveRequested(SlotRow row)
    {
        row.Changed -= Revalidate;
        row.RemoveRequested -= OnRowRemoveRequested;
        _rows.Remove(row);
        _list.RemoveChild(row);
        row.QueueFree();
        Revalidate();
    }

    private void OnApplyPressed()
    {
        if (_report is not { CanApply: true, Timetable: { } timetable })
        {
            return;
        }

        var receipt = _airport.Submit(new ReplaceTimetable(timetable));
        _status.Text = receipt.IsSuccess ? Sent : CommandIssueText.Describe(receipt.Error);
    }
}
