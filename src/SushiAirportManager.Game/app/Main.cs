using Godot;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Game.Hud;
using SushiAirportManager.Game.Map;
using SushiAirportManager.Game.Playback;

namespace SushiAirportManager.Game.App;

public partial class Main : Node2D
{
    private const ulong StartingDaySeed = 4;
    private const float PanelLeft = 1180;
    private const float PanelTop = 24;
    private const float PanelWidth = 700;

    private static readonly Color _background = new(0.09f, 0.10f, 0.13f);

    private Schedule _schedule = null!;
    private ReplayPlayer _player = null!;
    private AirfieldView _view = null!;
    private ReplayControls _controls = null!;
    private QueuePanel _queues = null!;

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(_background);

        _schedule = SampleSchedules.MorningRush();
        _player = new ReplayPlayer(Day.Play(_schedule, DayRules.Default, ScoringRules.Default, StartingDaySeed));

        _view = new AirfieldView();
        AddChild(_view);
        BuildPanel();
        _controls.Bind(_player.Clock);
    }

    public override void _Process(double delta)
    {
        _player.Clock.Advance(delta);

        var snapshot = _player.Snapshot();
        _view.Display(_schedule.Airfield, snapshot);
        _queues.Display(snapshot.Queues);
        _controls.Refresh();
    }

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
        var score = new ScorePanel();

        panel.AddChild(_controls);
        panel.AddChild(new HSeparator());
        panel.AddChild(_queues);
        panel.AddChild(new HSeparator());
        panel.AddChild(score);
        layer.AddChild(panel);
        AddChild(layer);

        score.Display(_player.Result.Score);
    }
}
