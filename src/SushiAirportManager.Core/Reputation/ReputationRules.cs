namespace SushiAirportManager.Core.Reputation;

public sealed record ReputationRules(
    int Start,
    int Floor,
    int OnTimeGain,
    int LatePenalty,
    int DiversionPenalty,
    int FeeCutBasisPoints,
    int FeeBonusBasisPoints)
{
    public const int Max = 10_000;

    public const int Neutral = Max / 2;

    public static ReputationRules Default { get; } = new(
        Start: Neutral,
        Floor: 1_000,
        OnTimeGain: 20,
        LatePenalty: 60,
        DiversionPenalty: 600,
        FeeCutBasisPoints: 700,
        FeeBonusBasisPoints: 700);

    public int DeltaFor(ReputationReason reason) => reason switch
    {
        ReputationReason.ArrivedOnTime or ReputationReason.DepartedOnTime => OnTimeGain,
        ReputationReason.ArrivedLate or ReputationReason.DepartedLate => -LatePenalty,
        ReputationReason.Diverted => -DiversionPenalty,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown reputation reason."),
    };

    public int FeeBasisPointsAt(int score) =>
        score >= Neutral
            ? (score - Neutral) * FeeBonusBasisPoints / (Max - Neutral)
            : -((Neutral - score) * FeeCutBasisPoints / Neutral);
}
