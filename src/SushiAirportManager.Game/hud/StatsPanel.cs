using System.Globalization;
using Godot;
using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Game.Hud;

public partial class StatsPanel : VBoxContainer
{
    private Label _arrivals = null!;
    private Label _departures = null!;
    private Label _revenue = null!;
    private Label _diverted = null!;

    public override void _Ready()
    {
        AddChild(new Label { Text = "Last 24 hours" });
        _arrivals = AddRow();
        _departures = AddRow();
        _revenue = AddRow();
        _diverted = AddRow();
    }

    public void Display(ActivitySummary summary)
    {
        _arrivals.Text = $"  Arrivals on time: {Percent(summary.ArrivalOnTimeRate)}";
        _departures.Text = $"  Departures on time: {Percent(summary.DepartureOnTimeRate)}";
        _revenue.Text = $"  Revenue: ${(summary.Revenue.Cents / 100).ToString("N0", CultureInfo.InvariantCulture)}";
        _diverted.Text = $"  Diverted flights: {summary.Diverted.ToString(CultureInfo.InvariantCulture)}";
    }

    private static string Percent(double rate) => $"{(rate * 100).ToString("F0", CultureInfo.InvariantCulture)}%";

    private Label AddRow()
    {
        var label = new Label();
        AddChild(label);
        return label;
    }
}
