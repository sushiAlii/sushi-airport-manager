using Godot;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Game.Hud;

public partial class ProblemFeedPanel : VBoxContainer
{
    private const int EntryCount = 20;
    private const float ListHeight = 140;

    private readonly List<(Button Button, Action Handler)> _entries = [];

    private ScoringRules _rules = null!;
    private VBoxContainer _list = null!;
    private Label _notice = null!;
    private LedgerEntry? _newest;
    private int _shown = -1;

    public event Action<FlightId>? FlightChosen;

    public void Initialize(ScoringRules rules) => _rules = rules;

    public override void _Ready()
    {
        AddChild(new Label { Text = "Problems (click to find the aircraft)" });
        _notice = new Label();
        AddChild(_notice);

        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, ListHeight) };
        scroll.AddChild(_list);
        AddChild(scroll);
    }

    public override void _ExitTree() => Clear();

    public void Display(IReadOnlyList<LedgerEntry> ledger)
    {
        var feed = ProblemFeed.Latest(ledger, EntryCount);
        var newest = feed.Count == 0 ? null : feed[0];

        if (ReferenceEquals(newest, _newest) && feed.Count == _shown)
        {
            return;
        }

        _newest = newest;
        _shown = feed.Count;
        Rebuild(feed);
    }

    public void ShowNotice(string text) => _notice.Text = text;

    private void Rebuild(IReadOnlyList<LedgerEntry> feed)
    {
        Clear();

        if (feed.Count == 0)
        {
            _list.AddChild(new Label { Text = "  None so far." });
            return;
        }

        foreach (var entry in feed)
        {
            var flight = entry.Flight;
            var button = new Button { Text = LedgerEntryText.Describe(entry, _rules), Alignment = HorizontalAlignment.Left };
            Action handler = () => FlightChosen?.Invoke(flight);
            button.Pressed += handler;
            _entries.Add((button, handler));
            _list.AddChild(button);
        }
    }

    private void Clear()
    {
        foreach (var (button, handler) in _entries)
        {
            button.Pressed -= handler;
        }

        _entries.Clear();

        foreach (var child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }
    }
}
