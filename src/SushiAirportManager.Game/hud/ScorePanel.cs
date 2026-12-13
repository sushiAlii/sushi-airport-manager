using System.Globalization;
using Godot;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Game.Hud;

public partial class ScorePanel : VBoxContainer
{
    private static readonly Color _warning = new(0.95f, 0.35f, 0.35f);

    private Label _arrivals = null!;
    private Label _departures = null!;
    private Label _revenue = null!;
    private Label _diverted = null!;
    private Label _gridlock = null!;

    public override void _Ready()
    {
        AddChild(new Label { Text = "Day score" });
        _arrivals = AddRow();
        _departures = AddRow();
        _revenue = AddRow();
        _diverted = AddRow();
        _gridlock = AddRow();
        _gridlock.AddThemeColorOverride("font_color", _warning);
    }

    public void Display(DayScore score)
    {
        _arrivals.Text = $"  Arrivals on time: {Percent(score.ArrivalOnTimeRate)}";
        _departures.Text = $"  Departures on time: {Percent(score.DepartureOnTimeRate)}";
        _revenue.Text = $"  Revenue: ${(score.Revenue.Cents / 100).ToString("N0", CultureInfo.InvariantCulture)}";
        _diverted.Text = $"  Diverted flights: {score.DivertedFlights.ToString(CultureInfo.InvariantCulture)}";
        _gridlock.Text = score.Gridlocked ? "  GRIDLOCK: this day failed" : string.Empty;
    }

    private static string Percent(double rate) => $"{(rate * 100).ToString("F0", CultureInfo.InvariantCulture)}%";

    private Label AddRow()
    {
        var label = new Label();
        AddChild(label);
        return label;
    }
}
