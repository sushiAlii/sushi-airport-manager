using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Reputation;

public sealed class ReputationBook
{
    private const int BasisPointsPerWhole = 10_000;

    private readonly ReputationRules _rules;
    private readonly List<ReputationChange> _changes = [];

    public ReputationBook(ReputationRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        Validate(rules);

        _rules = rules;
        Score = rules.Start;
    }

    public int Score { get; private set; }

    public IReadOnlyList<ReputationChange> Changes => _changes;

    public ReputationPosition Position() => new(Score, _rules.FeeBasisPointsAt(Score));

    public void Record(ReputationReason reason, FlightId flight, SimulationTime at)
    {
        var next = Math.Clamp(Score + _rules.DeltaFor(reason), _rules.Floor, ReputationRules.Max);
        var applied = next - Score;

        Score = next;

        if (applied != 0)
        {
            _changes.Add(new ReputationChange(at, flight, reason, applied));
        }
    }

    public Money Adjust(Money fee) => fee.Plus(fee.Share(_rules.FeeBasisPointsAt(Score)));

    private static void Validate(ReputationRules rules)
    {
        var usable = rules.Floor is >= 0 and < ReputationRules.Max
            && rules.Start >= rules.Floor
            && rules.Start <= ReputationRules.Max
            && rules.OnTimeGain >= 0
            && rules.LatePenalty >= 0
            && rules.DiversionPenalty >= 0
            && rules.FeeCutBasisPoints is >= 0 and <= BasisPointsPerWhole
            && rules.FeeBonusBasisPoints is >= 0 and <= BasisPointsPerWhole;

        if (!usable)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rules),
                rules,
                "Reputation rules need a floor below the maximum, a start between them, and non-negative steps and fee limits.");
        }
    }
}
