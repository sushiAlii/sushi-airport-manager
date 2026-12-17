using System.Globalization;

namespace SushiAirportManager.Core.Reputation;

public static class ReputationText
{
    private const decimal HundredthsPerPoint = 100m;
    private const string SignedOneDecimal = "+0.0;-0.0;0.0";

    public static string Points(int hundredths) =>
        (hundredths / HundredthsPerPoint).ToString("0.#", CultureInfo.InvariantCulture);

    public static string ScoreLine(ReputationPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);

        var score = (position.Score / HundredthsPerPoint).ToString("0.0", CultureInfo.InvariantCulture);
        var best = (ReputationRules.Max / HundredthsPerPoint).ToString("0", CultureInfo.InvariantCulture);

        return $"Reputation: {score} / {best}";
    }

    public static string FeeLine(ReputationPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);

        return position.FeeBasisPoints == 0
            ? "Fees: no change"
            : $"Fees: {(position.FeeBasisPoints / HundredthsPerPoint).ToString(SignedOneDecimal, CultureInfo.InvariantCulture)}%";
    }

    public static IReadOnlyList<string> ReasonLines(ReputationSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        var lines = new List<string>(3);

        AddLine(lines, "On time", summary.OnTime);
        AddLine(lines, "Late", summary.Late);
        AddLine(lines, "Diverted", summary.Diverted);

        return lines.Count == 0 ? ["Nothing has moved it lately"] : lines;
    }

    private static void AddLine(List<string> lines, string label, int hundredths)
    {
        if (hundredths != 0)
        {
            lines.Add($"{label}: {(hundredths / HundredthsPerPoint).ToString(SignedOneDecimal, CultureInfo.InvariantCulture)}");
        }
    }
}
