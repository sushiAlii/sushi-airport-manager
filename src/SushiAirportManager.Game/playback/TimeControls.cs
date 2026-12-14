using Godot;
using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Game.Playback;

public partial class TimeControls : VBoxContainer
{
    private readonly List<(Button Button, Action Handler)> _buttons = [];
    private AirportSimulation _airport = null!;
    private Label _clockLabel = null!;

    public void Initialize(AirportSimulation airport) => _airport = airport;

    public override void _Ready()
    {
        _clockLabel = new Label();
        AddChild(_clockLabel);

        var row = new HBoxContainer();
        AddChild(row);
        AddButton(row, "Pause", GameSpeed.Paused);
        AddButton(row, "1x", GameSpeed.Normal);
        AddButton(row, "2x", GameSpeed.Fast);
        AddButton(row, "4x", GameSpeed.Fastest);
    }

    public override void _ExitTree()
    {
        foreach (var (button, handler) in _buttons)
        {
            button.Pressed -= handler;
        }
    }

    public void Refresh(TickBatch lastFrame, bool bankrupt)
    {
        _clockLabel.Text = $"{GameClockText.DescribeWithSeconds(_airport.Now)}   {SpeedText.Describe(_airport.Speed, lastFrame, bankrupt)}";

        foreach (var (button, _) in _buttons)
        {
            button.Disabled = bankrupt;
        }
    }

    private void AddButton(HBoxContainer row, string text, GameSpeed speed)
    {
        var button = new Button { Text = text };
        Action handler = () => _airport.Speed = speed;
        button.Pressed += handler;
        _buttons.Add((button, handler));
        row.AddChild(button);
    }
}
