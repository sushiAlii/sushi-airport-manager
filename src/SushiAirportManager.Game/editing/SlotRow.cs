using Godot;
using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;

namespace SushiAirportManager.Game.Editing;

public partial class SlotRow : VBoxContainer
{
    private const float IdWidth = 40;
    private const int MaxAirline = 9;
    private const float AirlineWidth = 72;
    private const float TimeWidth = 72;
    private const int TimeLength = 5;

    private static readonly Color _warning = new(0.95f, 0.45f, 0.45f);
    private static readonly AircraftSizeClass[] _sizes = Enum.GetValues<AircraftSizeClass>();

    private SlotDraft _initial = null!;
    private IReadOnlyList<Gate> _gates = [];
    private SpinBox _airline = null!;
    private OptionButton _size = null!;
    private OptionButton _gate = null!;
    private LineEdit _arrival = null!;
    private LineEdit _departure = null!;
    private Button _remove = null!;
    private Label _messages = null!;

    public event Action? Changed;

    public event Action<SlotRow>? RemoveRequested;

    public SlotId Id { get; private set; }

    public SlotDraft Draft => new(
        Id,
        new AirlineId((int)_airline.Value),
        _sizes[_size.Selected],
        _gates[_gate.Selected].Id,
        _arrival.Text,
        _departure.Text);

    public void Initialize(SlotDraft draft, IReadOnlyList<Gate> gates)
    {
        _initial = draft;
        _gates = gates;
        Id = draft.Id;
    }

    public override void _Ready()
    {
        var line = new HBoxContainer();
        AddChild(line);

        line.AddChild(new Label { Text = $"#{Id.Value}", CustomMinimumSize = new Vector2(IdWidth, 0) });

        _airline = new SpinBox
        {
            MinValue = 1,
            MaxValue = Math.Max(MaxAirline, _initial.Airline.Value),
            Value = _initial.Airline.Value,
            CustomMinimumSize = new Vector2(AirlineWidth, 0),
        };
        line.AddChild(_airline);

        _size = new OptionButton();
        foreach (var size in _sizes)
        {
            _size.AddItem(size.ToString());
        }

        _size.Select(Array.IndexOf(_sizes, _initial.Size));
        line.AddChild(_size);

        _gate = new OptionButton();
        FillGates(_initial.Gate);
        line.AddChild(_gate);

        _arrival = NewTimeField(_initial.Arrival);
        line.AddChild(_arrival);
        _departure = NewTimeField(_initial.Departure);
        line.AddChild(_departure);

        _remove = new Button { Text = "Remove" };
        line.AddChild(_remove);

        _messages = new Label { Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _messages.AddThemeColorOverride("font_color", _warning);
        AddChild(_messages);

        _airline.ValueChanged += OnValueChanged;
        _size.ItemSelected += OnItemSelected;
        _gate.ItemSelected += OnItemSelected;
        _arrival.TextChanged += OnTextChanged;
        _departure.TextChanged += OnTextChanged;
        _remove.Pressed += OnRemovePressed;
    }

    public override void _ExitTree()
    {
        _airline.ValueChanged -= OnValueChanged;
        _size.ItemSelected -= OnItemSelected;
        _gate.ItemSelected -= OnItemSelected;
        _arrival.TextChanged -= OnTextChanged;
        _departure.TextChanged -= OnTextChanged;
        _remove.Pressed -= OnRemovePressed;
    }

    public void ShowGates(IReadOnlyList<Gate> gates)
    {
        var chosen = _gates[_gate.Selected].Id;

        _gates = gates;
        _gate.Clear();
        FillGates(chosen);
    }

    public void ShowMessages(IReadOnlyList<string> messages)
    {
        _messages.Visible = messages.Count > 0;
        _messages.Text = string.Join('\n', messages);
    }

    private static LineEdit NewTimeField(string text) => new()
    {
        Text = text,
        MaxLength = TimeLength,
        CustomMinimumSize = new Vector2(TimeWidth, 0),
    };

    private void FillGates(GateId chosen)
    {
        foreach (var gate in _gates)
        {
            _gate.AddItem(gate.Name);
        }

        _gate.Select(_gates.ToList().FindIndex(gate => gate.Id == chosen));
    }

    private void OnValueChanged(double value) => Changed?.Invoke();

    private void OnItemSelected(long index) => Changed?.Invoke();

    private void OnTextChanged(string text) => Changed?.Invoke();

    private void OnRemovePressed() => RemoveRequested?.Invoke(this);
}
