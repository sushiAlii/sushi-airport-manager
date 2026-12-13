using Godot;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;
using SushiAirportManager.Game.Editing;
using SushiAirportManager.Game.Hud;
using SushiAirportManager.Game.Map;
using SushiAirportManager.Game.Playback;

namespace SushiAirportManager.Game.App;

public partial class Main : Node2D
{
    private const ulong StartingDaySeed = 4;
    private const float PanelLeft = 1180;
    private const float PanelTop = 16;
    private const float PanelWidth = 700;

    private static readonly Color _background = new(0.09f, 0.10f, 0.13f);

    private Schedule _schedule = null!;
    private ReplayPlayer _player = null!;
    private AirfieldView _view = null!;
    private ReplayControls _controls = null!;
    private QueuePanel _queues = null!;
    private ScorePanel _score = null!;
    private ScheduleEditor _editor = null!;

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(_background);

        _schedule = SampleSchedules.MorningRush();
        _player = new ReplayPlayer(Day.Play(_schedule, DayRules.Default, ScoringRules.Default, StartingDaySeed));

        _view = new AirfieldView();
        AddChild(_view);
        BuildPanel();

        _controls.Bind(_player.Clock);
        _score.Display(_player.Result.Score);
        _editor.RunRequested += OnRunRequested;
    }

    public override void _ExitTree()
    {
        _editor.RunRequested -= OnRunRequested;
    }

    public override void _Process(double delta)
    {
        _player.Clock.Advance(delta);

        var snapshot = _player.Snapshot();
        _view.Display(_schedule.Airfield, snapshot);
        _queues.Display(snapshot.Queues);
        _controls.Refresh();
    }

    private static IReadOnlyList<FlightDraft> DraftsOf(Schedule schedule) =>
    [
        .. schedule.Flights.Select(flight => new FlightDraft(
            flight.Id,
            flight.Airline,
            flight.Size,
            flight.Gate,
            ClockTimes.Format(flight.Arrival),
            ClockTimes.Format(flight.Departure))),
    ];

    private void BuildPanel()
    {
        var layer = new CanvasLayer();
        var panel = new VBoxContainer
        {
            Position = new Vector2(PanelLeft, PanelTop),
            CustomMinimumSize = new Vector2(PanelWidth, 0),
        };

        _controls = new ReplayControls();
        _queues = new QueuePanel();
        _score = new ScorePanel();
        _editor = new ScheduleEditor();
        _editor.Initialize(_schedule.Airfield, DraftsOf(_schedule), StartingDaySeed);

        panel.AddChild(_controls);
        panel.AddChild(new HSeparator());
        panel.AddChild(_queues);
        panel.AddChild(new HSeparator());
        panel.AddChild(_score);
        panel.AddChild(new HSeparator());
        panel.AddChild(_editor);
        layer.AddChild(panel);
        AddChild(layer);
    }

    private void OnRunRequested(DayRequest request)
    {
        var rules = request.Calm ? DayRules.Calm : DayRules.Default;
        var result = Day.Play(request.Schedule, rules, ScoringRules.Default, request.Seed);

        _schedule = request.Schedule;
        _player = new ReplayPlayer(result);
        _controls.Bind(_player.Clock);
        _score.Display(result.Score);
    }
}
