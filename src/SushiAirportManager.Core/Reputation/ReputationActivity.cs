using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Reputation;

public static class ReputationActivity
{
    public static ReputationSummary Over(IReadOnlyList<ReputationChange> changes, SimulationTime now, SimulationTime window)
    {
        ArgumentNullException.ThrowIfNull(changes);

        var start = now.Minus(window);
        var onTime = 0;
        var late = 0;
        var diverted = 0;

        for (var index = changes.Count - 1; index >= 0; index--)
        {
            var change = changes[index];

            if (change.At <= start)
            {
                break;
            }

            if (change.At > now)
            {
                continue;
            }

            switch (change.Reason)
            {
                case ReputationReason.ArrivedOnTime or ReputationReason.DepartedOnTime:
                    onTime += change.Delta;
                    break;
                case ReputationReason.ArrivedLate or ReputationReason.DepartedLate:
                    late += change.Delta;
                    break;
                case ReputationReason.Diverted:
                    diverted += change.Delta;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(changes), change.Reason, "Unknown reputation reason.");
            }
        }

        return new ReputationSummary(onTime, late, diverted);
    }
}
