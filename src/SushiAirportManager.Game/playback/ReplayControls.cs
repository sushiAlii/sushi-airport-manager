using Godot;
using SushiAirportManager.Core.Replay;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Game.Playback;

public partial class ReplayControls : VBoxContainer
{
    private readonly List<(Button Button, Action Handler)> _buttons = [];
    private Label _clockLabel = null!;
    private HSlider _scrubber = null!;
    private ReplayClock? _clock;

    public override void _Ready()
    {
        _clockLabel = new Label();
        AddChild(_clockLabel);

        var row = new HBoxContainer();
        AddChild(row);
        AddButton(row, "Pause", () => _clock?.SetSpeed(ReplaySpeed.Paused));
        AddButton(row, "1x", () => _clock?.SetSpeed(ReplaySpeed.X1));
        AddButton(row, "2x", () => _clock?.SetSpeed(ReplaySpeed.X2));
        AddButton(row, "4x", () => _clock?.SetSpeed(ReplaySpeed.X4));
        AddButton(row, "Restart", () => _clock?.Restart());

        _scrubber = new HSlider { Step = 1, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _scrubber.ValueChanged += OnScrubbed;
        AddChild(_scrubber);
    }

    public override void _ExitTree()
    {
        foreach (var (button, handler) in _buttons)
        {
            button.Pressed -= handler;
        }

        _scrubber.ValueChanged -= OnScrubbed;
    }

    public void Bind(ReplayClock clock)
    {
        _clock = clock;
        _scrubber.MinValue = clock.Start.TotalSeconds;
        _scrubber.MaxValue = clock.End.TotalSeconds;
    }

    public void Refresh()
    {
        if (_clock is null)
        {
            return;
        }

        _clockLabel.Text = $"{ClockTimes.FormatWithSeconds(_clock.Now)}   {SpeedNameOf(_clock)}";
        _scrubber.SetValueNoSignal(_clock.Now.TotalSeconds);
    }

    private static string SpeedNameOf(ReplayClock clock) =>
        clock.Finished
            ? "end of day"
            : clock.Speed switch
            {
                ReplaySpeed.Paused => "paused",
                ReplaySpeed.X1 => "1x",
                ReplaySpeed.X2 => "2x",
                ReplaySpeed.X4 => "4x",
                _ => throw new ArgumentOutOfRangeException(nameof(clock), clock.Speed, "Unknown replay speed."),
            };

    private void AddButton(HBoxContainer row, string text, Action onPressed)
    {
        var button = new Button { Text = text };
        button.Pressed += onPressed;
        _buttons.Add((button, onPressed));
        row.AddChild(button);
    }

    private void OnScrubbed(double seconds) => _clock?.Seek(SimulationTime.FromSeconds(seconds));
}
