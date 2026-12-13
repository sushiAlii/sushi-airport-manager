namespace SushiAirportManager.Core.Live;

public static class ProblemFeed
{
    public static IReadOnlyList<LedgerEntry> Latest(IReadOnlyList<LedgerEntry> ledger, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        var problems = new List<LedgerEntry>(Math.Min(count, ledger.Count));

        for (var index = ledger.Count - 1; index >= 0 && problems.Count < count; index--)
        {
            if (ledger[index] is ArrivedLate or DepartedLate or FlightDiverted)
            {
                problems.Add(ledger[index]);
            }
        }

        return problems;
    }
}
