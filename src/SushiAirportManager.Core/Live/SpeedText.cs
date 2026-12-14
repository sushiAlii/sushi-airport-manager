using System.Globalization;

namespace SushiAirportManager.Core.Live;

public static class SpeedText
{
    public static string Describe(GameSpeed speed, TickBatch lastFrame) => Describe(speed, lastFrame, isBankrupt: false);

    public static string Describe(GameSpeed speed, TickBatch lastFrame, bool isBankrupt) =>
        isBankrupt
            ? "stopped (bankrupt)"
            : speed switch
            {
                GameSpeed.Paused => "paused",
                GameSpeed.Normal or GameSpeed.Fast or GameSpeed.Fastest => RunningAt(speed, lastFrame),
                _ => throw new ArgumentOutOfRangeException(nameof(speed), speed, "Unknown game speed."),
            };

    private static string RunningAt(GameSpeed speed, TickBatch lastFrame) =>
        lastFrame.Dropped > 0
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"{(int)speed}x (running at {lastFrame.EffectiveSpeed:F1}x)")
            : string.Create(CultureInfo.InvariantCulture, $"{(int)speed}x");
}
