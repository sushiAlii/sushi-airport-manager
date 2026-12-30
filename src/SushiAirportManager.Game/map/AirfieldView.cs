using System.Globalization;
using Godot;
using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;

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
    private const float SiteHalfSize = 20;
    private const float SiteOutlineWidth = 2;
    private const float SiteDash = 10;
    private const float SiteSelectionGap = 6;

    private static readonly Color _runway = new(0.20f, 0.22f, 0.26f);
    private static readonly Color _runwayMarking = new(0.45f, 0.47f, 0.52f);
    private static readonly Color _taxiway = new(0.16f, 0.18f, 0.22f);
    private static readonly Color _terminal = new(0.13f, 0.15f, 0.19f);
    private static readonly Color _gate = new(0.28f, 0.31f, 0.38f);
    private static readonly Color _label = new(0.72f, 0.75f, 0.80f);
    private static readonly Color _outline = new(0.04f, 0.05f, 0.07f);
    private static readonly Color _highlight = new(1f, 1f, 1f);
    private static readonly Color _siteAvailable = new(0.35f, 0.70f, 1f);
    private static readonly Color _siteWaiting = new(0.42f, 0.45f, 0.52f);
    private static readonly Color _siteFill = new(0.09f, 0.10f, 0.13f);

    private Airfield? _airfield;
    private LiveSnapshot? _snapshot;
    private FlightId _highlighted;
    private double _highlightLeft;
    private IReadOnlyList<SiteEntry> _sites = [];
    private SiteId? _selectedSite;

    public event Action<SiteId>? SiteChosen;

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

    public void ShowSites(IReadOnlyList<SiteEntry> sites, SiteId? selected)
    {
        _sites = sites;
        _selectedSite = selected;
        QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (MakeInputLocal(@event) is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click
            && SiteAt(click.Position) is { } site)
        {
            SiteChosen?.Invoke(site);
            GetViewport().SetInputAsHandled();
        }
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
        DrawSites();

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

    private static Rect2 SiteBox(BuildSite site) =>
        new(PrototypeLayout.PositionOf(site.Node) - new Vector2(SiteHalfSize, SiteHalfSize), new Vector2(SiteHalfSize * 2, SiteHalfSize * 2));

    private SiteId? SiteAt(Vector2 point) =>
        _sites.FirstOrDefault(entry => entry.State != SiteState.Built && SiteBox(entry.Site).HasPoint(point))?.Site.Id;

    private void DrawSites()
    {
        foreach (var entry in _sites)
        {
            if (entry.State != SiteState.Built)
            {
                DrawSite(entry);
            }
        }
    }

    private void DrawSite(SiteEntry entry)
    {
        var centre = PrototypeLayout.PositionOf(entry.Site.Node);
        var colour = entry.State == SiteState.Available ? _siteAvailable : _siteWaiting;

        DrawDashedLine(PrototypeLayout.PositionOf(entry.Site.ConnectedTo), centre, colour, SiteOutlineWidth, SiteDash);
        DrawRect(SiteBox(entry.Site), _siteFill);
        DrawRect(SiteBox(entry.Site), colour, false, SiteOutlineWidth);
        DrawText(entry.Site.Name, centre + new Vector2(-SiteHalfSize + 8, -SiteHalfSize - 10), colour);

        if (entry.Site.Id == _selectedSite)
        {
            DrawRect(SiteBox(entry.Site).Grow(SiteSelectionGap), _highlight, false, HighlightWidth);
        }
    }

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
