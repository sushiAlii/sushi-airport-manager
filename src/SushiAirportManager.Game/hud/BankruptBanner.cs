using Godot;
using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Game.Hud;

public partial class BankruptBanner : Label
{
    private const int FontSize = 40;
    private const int OutlineSize = 8;

    private static readonly Color _red = new(1f, 0.25f, 0.25f);

    public override void _Ready()
    {
        Text = CashText.BankruptBanner;
        Visible = false;
        AddThemeFontSizeOverride("font_size", FontSize);
        AddThemeColorOverride("font_color", _red);
        AddThemeColorOverride("font_outline_color", Colors.Black);
        AddThemeConstantOverride("outline_size", OutlineSize);
    }

    public void Display(bool bankrupt) => Visible = bankrupt;
}
