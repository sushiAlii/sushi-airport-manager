using System.Globalization;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Live;

public static class LedgerEntryText
{
    public static string Describe(LedgerEntry entry, ScoringRules rules) =>
        $"{GameClockText.Describe(entry.At)}  {Body(entry, rules)}";

    private static string Body(LedgerEntry entry, ScoringRules rules) => entry switch
    {
        FlightLanded landed => string.Create(CultureInfo.InvariantCulture, $"Flight {landed.Flight.Value} landed"),
        FlightDeparted departed => string.Create(CultureInfo.InvariantCulture, $"Flight {departed.Flight.Value} took off"),
        ArrivedLate late => FlightProblemText.Describe(new LateArrival(late.Flight, late.Delay, late.Causes)),
        DepartedLate late => FlightProblemText.Describe(new LateDeparture(late.Flight, late.Delay, late.Causes)),
        FlightDiverted diverted => FlightProblemText.Describe(
            new Diverted(
                diverted.Flight,
                rules.Fees.LandingFeeFor(diverted.Size).Plus(rules.Fees.PassengerRevenueFor(diverted.Size)),
                diverted.Causes)),
        _ => throw new ArgumentOutOfRangeException(nameof(entry), entry, "Unknown ledger entry."),
    };
}
