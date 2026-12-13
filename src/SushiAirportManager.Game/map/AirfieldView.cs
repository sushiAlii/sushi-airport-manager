using System.Globalization;
using Godot;
using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Replay;

namespace SushiAirportManager.Game.Map;

public partial class AirfieldView : Node2D
{
    private const float RunwayWidth = 40;
    private const float TaxiwayWidth = 12;
    private const float GateHalfSize = 16;
    private const float MarkerOutline = 2;
    private const int LabelSize = 15;
    private const double HighlightSeconds = 3;
    private const float HighlightGap = 10;
    private const float HighlightWidth = 3;
    private const int HighlightSegments = 48;

    private static readonly Color _runway = new(0.20f, 0.22f, 0.26f);
    private static readonly Color _runwayMarking = new(0.45f, 0.47f, 0.52f);
    private static readonly Color _taxiway = new(0.16f, 0.18f, 0.22f);
    private static readonly Color _terminal = new(0.13f, 0.15f, 0.19f);
    private static readonly Color _gate = new(0.28f, 0.31f, 0.38f);
    private static readonly Color _label = new(0.72f, 0.75f, 0.80f);
    private static readonly Color _outline = new(0.04f, 0.05f, 0.07f);
    private static readonly Color _highlight = new(1f, 1f, 1f);

    private Airfield? _airfield;
    private LiveSnapshot? _snapshot;
    private FlightId _highlighted;
    private double _highlightLeft;

    public void Highlight(FlightId flight)
    {
        _highlighted = flight;
        _highlightLeft = HighlightSeconds;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_highlightLeft > 0)
        {
            _highlightLeft = Math.Max(0, _highlightLeft - delta);
            QueueRedraw();
        }
    }

    public void Display(Airfield airfield, LiveSnapshot snapshot)
    {
        _airfield = airfield;
        _snapshot = snapshot;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_airfield is null)
        {
            return;
        }

        DrawRunway(_airfield);
        DrawTaxiways(_airfield);
        DrawTerminal();
        DrawGates(_airfield);

        if (_snapshot is not null)
        {
            DrawMarkers(_snapshot);
        }
    }

    private static float RadiusOf(AircraftSizeClass size) =>
        size switch
        {
            AircraftSizeClass.Light => 6,
            AircraftSizeClass.Medium => 9,
            AircraftSizeClass.Heavy => 12,
            AircraftSizeClass.Super => 15,
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Unknown aircraft size."),
        };

    private void DrawRunway(Airfield airfield)
    {
        DrawLine(PrototypeLayout.RunwayTop, PrototypeLayout.RunwayBottom, _runway, RunwayWidth);
        DrawDashedCentreLine();

        foreach (var runway in airfield.Runways)
        {
            DrawText(runway.Designator, PrototypeLayout.RunwayTop + new Vector2((RunwayWidth / 2) + 8, 14), _runwayMarking);
        }
    }

    private void DrawDashedCentreLine()
    {
        for (var y = PrototypeLayout.RunwayTop.Y + 12; y < PrototypeLayout.RunwayBottom.Y - 12; y += 40)
        {
            DrawLine(new Vector2(PrototypeLayout.RunwayTop.X, y), new Vector2(PrototypeLayout.RunwayTop.X, y + 20), _runwayMarking, 3);
        }
    }

    private void DrawTaxiways(Airfield airfield)
    {
        foreach (var taxiway in airfield.Taxiways)
        {
            DrawLine(PrototypeLayout.PositionOf(taxiway.From), PrototypeLayout.PositionOf(taxiway.To), _taxiway, TaxiwayWidth);
        }
    }

    private void DrawTerminal()
    {
        DrawRect(PrototypeLayout.Terminal, _terminal);
        DrawText("TERMINAL", PrototypeLayout.Terminal.Position + new Vector2(8, -10), _label);
    }

    private void DrawGates(Airfield airfield)
    {
        foreach (var gate in airfield.Gates)
        {
            var stand = PrototypeLayout.PositionOf(gate.StandNode);
            DrawRect(new Rect2(stand - new Vector2(GateHalfSize, GateHalfSize), new Vector2(GateHalfSize * 2, GateHalfSize * 2)), _gate);
            DrawText(gate.Name, stand + new Vector2(-GateHalfSize + 4, GateHalfSize + 18), _label);
        }
    }

    private void DrawMarkers(LiveSnapshot snapshot)
    {
        foreach (var marker in snapshot.Markers)
        {
            var position = PrototypeLayout.PositionOf(marker);
            var radius = RadiusOf(marker.Size);

            DrawCircle(position, radius + MarkerOutline, _outline);
            DrawCircle(position, radius, DelayColours.For(marker.Behind));
            DrawText(marker.Flight.Value.ToString(CultureInfo.InvariantCulture), position + new Vector2(radius + 6, 5), _label);

            if (_highlightLeft > 0 && marker.Flight == _highlighted)
            {
                DrawArc(position, radius + HighlightGap, 0, Mathf.Tau, HighlightSegments, _highlight, HighlightWidth);
            }
        }
    }

    private void DrawText(string text, Vector2 position, Color colour) =>
        DrawString(ThemeDB.FallbackFont, position, text, HorizontalAlignment.Left, -1, LabelSize, colour);
}
