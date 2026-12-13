using System.Globalization;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Time;

public static class ClockTimes
{
    private const long MillisecondsPerSecond = 1_000;
    private const long SecondsPerMinute = 60;
    private const long SecondsPerHour = 3_600;
    private const int MinutesPerHour = 60;
    private const int MaxHourDigits = 2;
    private const int MinuteDigits = 2;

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

    public static Result<SimulationTime, ClockTimeIssue> Parse(string text)
    {
        var parts = text.Trim().Split(':');

        return parts is [var hours, var minutes]
            && IsDigits(hours, minLength: 1, MaxHourDigits)
            && IsDigits(minutes, MinuteDigits, MinuteDigits)
            ? FromHoursAndMinutes(int.Parse(hours, CultureInfo.InvariantCulture), int.Parse(minutes, CultureInfo.InvariantCulture))
            : Result<SimulationTime, ClockTimeIssue>.Failure(ClockTimeIssue.NotHoursAndMinutes);
    }

    private static Result<SimulationTime, ClockTimeIssue> FromHoursAndMinutes(int hours, int minutes) =>
        minutes < MinutesPerHour
            ? Result<SimulationTime, ClockTimeIssue>.Success(
                SimulationTime.FromSeconds((hours * SecondsPerHour) + (minutes * SecondsPerMinute)))
            : Result<SimulationTime, ClockTimeIssue>.Failure(ClockTimeIssue.MinutesOutOfRange);

    private static bool IsDigits(string text, int minLength, int maxLength) =>
        text.Length >= minLength && text.Length <= maxLength && text.All(char.IsAsciiDigit);

    private static long WholeSecondsOf(SimulationTime time)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(time.Milliseconds, nameof(time));

        return time.Milliseconds / MillisecondsPerSecond;
    }
}
