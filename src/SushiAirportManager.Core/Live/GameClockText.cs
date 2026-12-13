using System.Globalization;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public static class GameClockText
{
    public static string Describe(SimulationTime time) =>
        string.Create(CultureInfo.InvariantCulture, $"{DayLabel(time)} {ClockTimes.Format(SimulationDay.TimeOfDay(time))}");

    public static string DescribeWithSeconds(SimulationTime time) =>
        string.Create(CultureInfo.InvariantCulture, $"{DayLabel(time)} {ClockTimes.FormatWithSeconds(SimulationDay.TimeOfDay(time))}");

    private static string DayLabel(SimulationTime time) =>
        string.Create(CultureInfo.InvariantCulture, $"Day {SimulationDay.Of(time).Value + 1}");
}
