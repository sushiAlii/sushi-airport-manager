using Godot;
using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Game.Construction;

public partial class SitePanel : VBoxContainer
{
    private static readonly Color _warning = new(0.95f, 0.45f, 0.45f);
    private static readonly int _optionSlots = Enum.GetValues<AircraftSizeClass>().Length;

    private readonly List<SiteRow> _rows = [];
    private readonly List<OptionSlot> _options = [];

    private AirportSimulation _airport = null!;
    private IReadOnlyList<SiteEntry> _menu = [];
    private Label _notice = null!;

    public SiteId? Selected { get; private set; }

    public void Initialize(AirportSimulation airport) => _airport = airport;

    public override void _Ready()
    {
        AddChild(new Label { Text = "Build sites (click one here or on the map)" });

        foreach (var site in _airport.Timetable.Airfield.Sites)
        {
            AddSiteRow(site.Id);
        }

        AddChild(new HSeparator());

        for (var slot = 0; slot < _optionSlots; slot++)
        {
            AddOptionSlot(slot);
        }

        _notice = AddWarningLabel();
    }

    public override void _ExitTree()
    {
        foreach (var row in _rows)
        {
            row.Button.Pressed -= row.Handler;
        }

        foreach (var option in _options)
        {
            option.Button.Pressed -= option.Handler;
        }
    }

    public void Choose(SiteId site)
    {
        Selected = site;
        _notice.Text = string.Empty;
    }

    public void Display(IReadOnlyList<SiteEntry> menu)
    {
        _menu = menu;

        foreach (var row in _rows)
        {
            row.Button.Text = SiteEntryText.RowLine(menu.First(entry => entry.Site.Id == row.Site));
            row.Button.SetPressedNoSignal(row.Site == Selected);
        }

        var options = SelectedOptions();

        for (var slot = 0; slot < _options.Count; slot++)
        {
            Show(_options[slot], slot < options.Count ? options[slot] : null);
        }
    }

    private static void Show(OptionSlot slot, BuildOption? option)
    {
        slot.Button.Visible = option is not null;
        slot.Reason.Visible = option is { CanBuild: false };
        slot.Button.Text = option?.Label ?? string.Empty;
        slot.Button.Disabled = option is not { CanBuild: true };
        slot.Reason.Text = option?.Reason ?? string.Empty;
    }

    private IReadOnlyList<BuildOption> SelectedOptions() =>
        _menu.FirstOrDefault(entry => entry.Site.Id == Selected)?.Options ?? [];

    private void AddSiteRow(SiteId site)
    {
        var button = new Button { Alignment = HorizontalAlignment.Left, ToggleMode = true };
        Action handler = () => Choose(site);
        button.Pressed += handler;
        _rows.Add(new SiteRow(site, button, handler));
        AddChild(button);
    }

    private void AddOptionSlot(int slot)
    {
        var button = new Button { Alignment = HorizontalAlignment.Left, Visible = false };
        AddChild(button);
        var reason = AddWarningLabel();
        reason.Visible = false;
        Action handler = () => OnOptionPressed(slot);
        button.Pressed += handler;
        _options.Add(new OptionSlot(button, reason, handler));
    }

    private Label AddWarningLabel()
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeColorOverride("font_color", _warning);
        AddChild(label);
        return label;
    }

    private void OnOptionPressed(int slot)
    {
        var options = SelectedOptions();

        if (Selected is not { } site || slot >= options.Count)
        {
            return;
        }

        var receipt = _airport.Submit(new BuildFacility(site, options[slot].Size));
        _notice.Text = receipt.IsSuccess ? string.Empty : CommandIssueText.Describe(receipt.Error);
    }

    private sealed record SiteRow(SiteId Site, Button Button, Action Handler);

    private sealed record OptionSlot(Button Button, Label Reason, Action Handler);
}
