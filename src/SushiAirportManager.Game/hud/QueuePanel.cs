using System.Globalization;
using Godot;
using SushiAirportManager.Core.Replay;

namespace SushiAirportManager.Game.Hud;

public partial class QueuePanel : VBoxContainer
{
    private Label _airborne = null!;
    private Label _waitingForGate = null!;
    private Label _queuedForTakeoff = null!;
    private Label _atGates = null!;

    public override void _Ready()
    {
        AddChild(new Label { Text = "On the airfield now" });
        _airborne = AddRow();
        _waitingForGate = AddRow();
        _queuedForTakeoff = AddRow();
        _atGates = AddRow();
    }

    public void Display(QueueCounts counts)
    {
        _airborne.Text = Row("Waiting to land", counts.Airborne);
        _waitingForGate.Text = Row("Waiting for a gate", counts.WaitingForGate);
        _queuedForTakeoff.Text = Row("Queued for takeoff", counts.QueuedForTakeoff);
        _atGates.Text = Row("At gates", counts.AtGates);
    }

    private static string Row(string name, int count) => $"  {name}: {count.ToString(CultureInfo.InvariantCulture)}";

    private Label AddRow()
    {
        var label = new Label();
        AddChild(label);
        return label;
    }
}
