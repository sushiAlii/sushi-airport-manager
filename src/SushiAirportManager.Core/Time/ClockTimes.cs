using System.Globalization;

namespace SushiAirportManager.Core.Time;

public static class ClockTimes
{
    private const long MillisecondsPerSecond = 1_000;
    private const long SecondsPerMinute = 60;
    private const long SecondsPerHour = 3_600;

    public static string Format(SimulationTime time)
    {
        var seconds = WholeSecondsOf(time);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{seconds / SecondsPerHour:D2}:{seconds % SecondsPerHour / SecondsPerMinute:D2}");
    }

    public static string FormatWithSeconds(SimulationTime time)
    {
        var seconds = WholeSecondsOf(time);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{seconds / SecondsPerHour:D2}:{seconds % SecondsPerHour / SecondsPerMinute:D2}:{seconds % SecondsPerMinute:D2}");
    }

    private static long WholeSecondsOf(SimulationTime time)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(time.Milliseconds, nameof(time));

        return time.Milliseconds / MillisecondsPerSecond;
    }
}
