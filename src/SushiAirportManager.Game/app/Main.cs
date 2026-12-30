using Godot;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Reputation;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;
using SushiAirportManager.Game.Construction;
using SushiAirportManager.Game.Editing;
using SushiAirportManager.Game.Hud;
using SushiAirportManager.Game.Map;
using SushiAirportManager.Game.Playback;

namespace SushiAirportManager.Game.App;

public partial class Main : Node2D
{
    private const ulong StartingSeed = 4;
    private const float PanelLeft = 1180;
    private const float PanelTop = 16;
    private const float PanelWidth = 700;
    private const float ReputationLeft = 20;
    private const float ReputationTop = 16;
    private const float CashLeft = 320;
    private const float CashTop = 16;
    private const float BannerLeft = 300;
    private const float BannerTop = 250;
    private const int StartHour = 5;
    private const int StartMinute = 30;
    private const string OpenBuildMode = "Build";
    private const string CloseBuildMode = "Back to timetable";

    private static readonly Color _background = new(0.09f, 0.10f, 0.13f);

    private readonly ScoringRules _scoring = ScoringRules.Default;
    private readonly FinanceRules _finance = FinanceRules.NewCeo;

    private AirportSimulation _airport = null!;
    private LiveSnapshot _snapshot = null!;
    private TickBatch _lastFrame;
    private AirfieldView _view = null!;
    private TimeControls _controls = null!;
    private QueuePanel _queues = null!;
    private StatsPanel _stats = null!;
    private ProblemFeedPanel _feed = null!;
    private TimetableEditor _editor = null!;
    private CashPanel _cash = null!;
    private ReputationPanel _reputation = null!;
    private BankruptBanner _banner = null!;
    private SitePanel _sites = null!;
    private Button _buildToggle = null!;

    public AirportSimulation Airport => _airport;

    public override void _Ready()
    {
        RenderingServer.SetDefaultClearColor(_background);

        _airport = new AirportSimulation(
            SampleTimetables.MorningRush(),
            DayRules.Default,
            _scoring,
            _finance,
            StartingSeed,
            SimulationTime.FromSeconds((StartHour * 3_600) + (StartMinute * 60)));
        _snapshot = _airport.View();

        _view = new AirfieldView();
        AddChild(_view);
        BuildPanel();

        _feed.FlightChosen += OnFlightChosen;
        _view.SiteChosen += OnSiteChosen;
        _buildToggle.Pressed += OnBuildToggled;
    }

    public override void _ExitTree()
    {
        _feed.FlightChosen -= OnFlightChosen;
        _view.SiteChosen -= OnSiteChosen;
        _buildToggle.Pressed -= OnBuildToggled;
    }

    public override void _Process(double delta)
    {
        _lastFrame = _airport.Advance(delta);
        _snapshot = _airport.View();

        var position = _airport.Cash();

        _view.Display(_airport.Timetable.Airfield, _snapshot);
        _queues.Display(_snapshot.Queues);
        _controls.Refresh(_lastFrame, position.IsBankrupt);
        _stats.Display(RecentActivity.Over(_airport.Ledger, _airport.Now, SimulationDay.Length, _scoring));
        _cash.Display(position, CashFlow.Over(_airport.Transactions, _airport.Now, SimulationDay.Length));
        _reputation.Display(_airport.Reputation(), ReputationActivity.Over(_airport.ReputationChanges, _airport.Now, SimulationDay.Length));
        _banner.Display(position.IsBankrupt);
        _feed.Display(_airport.Ledger);
        _editor.Follow(_airport.Timetable.Airfield);
        DisplayBuildMode();
    }

    private void BuildPanel()
    {
        var layer = new CanvasLayer();
        var panel = new VBoxContainer
        {
            Position = new Vector2(PanelLeft, PanelTop),
            CustomMinimumSize = new Vector2(PanelWidth, 0),
        };

        _controls = new TimeControls();
        _controls.Initialize(_airport);
        _queues = new QueuePanel();
        _stats = new StatsPanel();
        _feed = new ProblemFeedPanel();
        _feed.Initialize(_scoring);
        _editor = new TimetableEditor();
        _editor.Initialize(_airport);
        _buildToggle = new Button { Text = OpenBuildMode };
        _sites = new SitePanel { Visible = false };
        _sites.Initialize(_airport);

        panel.AddChild(_controls);
        panel.AddChild(new HSeparator());
        panel.AddChild(_queues);
        panel.AddChild(new HSeparator());
        panel.AddChild(_stats);
        panel.AddChild(new HSeparator());
        panel.AddChild(_feed);
        panel.AddChild(new HSeparator());
        panel.AddChild(_buildToggle);
        panel.AddChild(_editor);
        panel.AddChild(_sites);
        layer.AddChild(panel);

        _cash = new CashPanel { Position = new Vector2(CashLeft, CashTop) };
        _cash.Initialize(_airport, _finance);
        layer.AddChild(_cash);

        _reputation = new ReputationPanel { Position = new Vector2(ReputationLeft, ReputationTop) };
        layer.AddChild(_reputation);

        _banner = new BankruptBanner { Position = new Vector2(BannerLeft, BannerTop) };
        layer.AddChild(_banner);

        AddChild(layer);
    }

    private void DisplayBuildMode()
    {
        if (!_sites.Visible)
        {
            _view.ShowSites([], null);
            return;
        }

        var menu = BuildMenu.For(_airport.Timetable.Airfield, _airport.Cash(), _airport.Reputation(), _finance);

        _sites.Display(menu);
        _view.ShowSites(menu, _sites.Selected);
    }

    private void OnBuildToggled()
    {
        _sites.Visible = !_sites.Visible;
        _editor.Visible = !_sites.Visible;
        _buildToggle.Text = _sites.Visible ? CloseBuildMode : OpenBuildMode;
    }

    private void OnSiteChosen(SiteId site) => _sites.Choose(site);

    private void OnFlightChosen(FlightId flight)
    {
        if (_snapshot.MarkerOf(flight) is null)
        {
            _feed.ShowNotice($"Flight {flight.Value} has already left.");
            return;
        }

        _feed.ShowNotice(string.Empty);
        _view.Highlight(flight);
    }
}
