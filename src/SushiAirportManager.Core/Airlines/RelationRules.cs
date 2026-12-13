namespace SushiAirportManager.Core.Airlines;

public sealed record RelationRules(
    int Start,
    int Max,
    int LeaveBelow,
    double GoodPunctuality,
    int PointsPerPunctuality,
    int DiversionPenalty,
    int GridlockPenalty)
{
    public static RelationRules Default { get; } = new(
        Start: 70,
        Max: 100,
        LeaveBelow: 30,
        GoodPunctuality: 0.80,
        PointsPerPunctuality: 50,
        DiversionPenalty: 10,
        GridlockPenalty: 25);
}
