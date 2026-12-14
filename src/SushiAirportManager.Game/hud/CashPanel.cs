using Godot;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Game.Hud;

public partial class CashPanel : HBoxContainer
{
    private const float CashColumnWidth = 340;
    private const float LoanColumnWidth = 520;
    private const float ColumnGap = 24;
    private const int FlowLineCount = 4;

    private static readonly Color _warningColour = new(1f, 0.45f, 0.35f);

    private readonly List<LoanButton> _loanButtons = [];
    private readonly List<Label> _flow = [];

    private AirportSimulation _airport = null!;
    private FinanceRules _rules = null!;
    private Label _balance = null!;
    private Label _warning = null!;
    private Label _notice = null!;

    public void Initialize(AirportSimulation airport, FinanceRules rules)
    {
        _airport = airport;
        _rules = rules;
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", (int)ColumnGap);

        var cash = new VBoxContainer { CustomMinimumSize = new Vector2(CashColumnWidth, 0) };
        AddChild(cash);
        _balance = AddLabel(cash);

        for (var line = 0; line < FlowLineCount; line++)
        {
            _flow.Add(AddLabel(cash));
        }

        _warning = AddLabel(cash);
        _warning.AddThemeColorOverride("font_color", _warningColour);

        var loans = new VBoxContainer { CustomMinimumSize = new Vector2(LoanColumnWidth, 0) };
        AddChild(loans);
        loans.AddChild(new Label { Text = "Loans" });

        foreach (var option in LoanMenu.For(_airport.Cash(), _rules))
        {
            AddLoanButton(loans, option.Tier);
        }

        _notice = AddLabel(loans);
        _notice.AddThemeColorOverride("font_color", _warningColour);
    }

    public override void _ExitTree()
    {
        foreach (var loan in _loanButtons)
        {
            loan.Button.Pressed -= loan.Handler;
        }
    }

    public void Display(CashPosition position, CashFlowSummary last24Hours)
    {
        _balance.Text = CashText.BalanceLine(position);

        var lines = CashText.FlowLines(last24Hours);

        for (var line = 0; line < _flow.Count; line++)
        {
            _flow[line].Text = $"  {lines[line]}";
        }

        _warning.Text = CashText.DeficitWarning(position);

        foreach (var option in LoanMenu.For(position, _rules))
        {
            var button = _loanButtons.First(loan => loan.Tier == option.Tier).Button;

            button.Text = option.Label;
            button.Disabled = !option.CanTake;
            button.Visible = option.Visible;
        }
    }

    private static Label AddLabel(Container parent)
    {
        var label = new Label();
        parent.AddChild(label);
        return label;
    }

    private void AddLoanButton(Container parent, LoanTier tier)
    {
        var button = new Button { Alignment = HorizontalAlignment.Left };
        Action handler = () => OnLoanPressed(tier);
        button.Pressed += handler;
        _loanButtons.Add(new LoanButton(tier, button, handler));
        parent.AddChild(button);
    }

    private void OnLoanPressed(LoanTier tier)
    {
        var receipt = _airport.Submit(new TakeLoan(tier));
        _notice.Text = receipt.IsSuccess ? string.Empty : CommandIssueText.Describe(receipt.Error);
    }

    private sealed record LoanButton(LoanTier Tier, Button Button, Action Handler);
}
