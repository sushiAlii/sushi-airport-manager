using Godot;
using SushiAirportManager.Core.Reputation;

namespace SushiAirportManager.Game.Hud;

public partial class ReputationPanel : VBoxContainer
{
    private const int ReasonRows = 3;

    private readonly List<Label> _reasons = [];
    private Label _score = null!;
    private Label _fees = null!;

    public override void _Ready()
    {
        _score = AddRow();
        _fees = AddRow();

        for (var row = 0; row < ReasonRows; row++)
        {
            _reasons.Add(AddRow());
        }
    }

    public void Display(ReputationPosition position, ReputationSummary lastDay)
    {
        var reasons = ReputationText.ReasonLines(lastDay);

        _score.Text = ReputationText.ScoreLine(position);
        _fees.Text = $"  {ReputationText.FeeLine(position)}";

        for (var row = 0; row < ReasonRows; row++)
        {
            _reasons[row].Text = row < reasons.Count ? $"  {reasons[row]}" : string.Empty;
        }
    }

    private Label AddRow()
    {
        var label = new Label();
        AddChild(label);
        return label;
    }
}
