using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Tests;

internal static class TestLedger
{
    public static string Describe(LedgerEntry entry) =>
        entry switch
        {
            FlightLanded => $"{entry.At.Milliseconds} landed {entry.Flight.Value}",
            FlightDeparted => $"{entry.At.Milliseconds} departed {entry.Flight.Value}",
            FlightDiverted diverted => $"{entry.At.Milliseconds} diverted {entry.Flight.Value} {Causes(diverted.Causes)}",
            ArrivedLate late => $"{entry.At.Milliseconds} arrived-late {entry.Flight.Value} {late.Delay.Milliseconds} {Causes(late.Causes)}",
            DepartedLate late => $"{entry.At.Milliseconds} departed-late {entry.Flight.Value} {late.Delay.Milliseconds} {Causes(late.Causes)}",
            _ => throw new ArgumentOutOfRangeException(nameof(entry), entry, "Unknown ledger entry."),
        };

    public static List<string> Describe(IEnumerable<LedgerEntry> entries) => [.. entries.Select(Describe)];

    public static string Causes(IEnumerable<DelaySegment> causes) =>
        string.Join(",", causes.Select(segment => $"{segment.Cause}:{segment.Duration.Milliseconds}"));
}
