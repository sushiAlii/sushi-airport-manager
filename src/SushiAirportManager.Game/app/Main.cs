using Godot;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Game.App;

public partial class Main : Node2D
{
    private readonly FixedStepClock _clock = new(SimulationTime.FromSeconds(0.1));

    [Export]
    public Label TickLabel { get; set; } = null!;

    public override void _Process(double delta)
    {
        foreach (var _ in _clock.Advance(delta))
        {
        }

        TickLabel.Text = $"t = {_clock.Now.TotalSeconds:F1}s";
    }
}
