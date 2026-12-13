using System.Globalization;
using SushiAirportManager.Core.Operations;

namespace SushiAirportManager.Core.Scoring;

public static class FlightProblemText
{
    private const double SecondsPerMinute = 60;
    private const long CentsPerUnit = 100;

    public static string NameOf(DelayCause cause) => cause switch
    {
        DelayCause.InboundLate => "inbound flight late",
        DelayCause.AirborneHolding => "airborne holding",
        DelayCause.GateWait => "waiting for a gate",
        DelayCause.Reactionary => "late aircraft from an earlier flight",
        DelayCause.TurnaroundOverrun => "slow turnaround",
        DelayCause.RunwayQueue => "runway queue",
        _ => throw new ArgumentOutOfRangeException(nameof(cause), cause, "Unknown delay cause."),
    };

    public static string Describe(FlightProblem problem) => problem switch
    {
        LateArrival late => Summary($"Flight {late.Flight.Value} arrived {WholeMinutes(late.Delay.TotalSeconds)} min late", problem),
        LateDeparture late => Summary($"Flight {late.Flight.Value} left {WholeMinutes(late.Delay.TotalSeconds)} min late", problem),
        Diverted diverted => Summary(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Flight {diverted.Flight.Value} diverted, ${diverted.LostRevenue.Cents / CentsPerUnit:N0} lost"),
            problem),
        _ => throw new ArgumentOutOfRangeException(nameof(problem), problem, "Unknown flight problem."),
    };

    private static string Summary(string headline, FlightProblem problem) =>
        problem.MainCause is { } cause ? $"{headline}: {NameOf(cause)}" : headline;

    private static string WholeMinutes(double seconds) =>
        Math.Round(seconds / SecondsPerMinute).ToString("0", CultureInfo.InvariantCulture);
}
