using Godot;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Game.Map;

public static class DelayColours
{
    private const double AmberAtMinutes = 15;
    private const double RedAtMinutes = 45;

    private static readonly Color _onTime = new(0.30f, 0.80f, 0.45f);
    private static readonly Color _late = new(0.98f, 0.75f, 0.20f);
    private static readonly Color _veryLate = new(0.90f, 0.25f, 0.25f);

    public static Color For(SimulationTime behind)
    {
        var minutes = behind.TotalSeconds / 60;

        return minutes <= AmberAtMinutes
            ? _onTime.Lerp(_late, (float)Math.Max(0, minutes / AmberAtMinutes))
            : _late.Lerp(_veryLate, (float)Math.Min(1, (minutes - AmberAtMinutes) / (RedAtMinutes - AmberAtMinutes)));
    }
}
