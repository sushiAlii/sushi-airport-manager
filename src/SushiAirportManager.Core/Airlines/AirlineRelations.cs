using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Scoring;

namespace SushiAirportManager.Core.Airlines;

public sealed class AirlineRelations
{
    private readonly RelationRules _rules;
    private readonly Dictionary<AirlineId, int> _satisfaction;

    private AirlineRelations(IEnumerable<AirlineStanding> standings, RelationRules rules)
    {
        _rules = rules;
        Standings = [.. standings];
        _satisfaction = Standings.ToDictionary(standing => standing.Airline, standing => standing.Satisfaction);
    }

    public IReadOnlyList<AirlineStanding> Standings { get; }

    public IReadOnlyList<AirlineId> Active =>
        [.. Standings.Where(standing => !HasLeft(standing.Airline)).Select(standing => standing.Airline)];

    public bool Abandoned => Standings.Count > 0 && Active.Count == 0;

    public static AirlineRelations Start(IEnumerable<AirlineId> airlines, RelationRules rules) =>
        new(
            airlines.Distinct().OrderBy(airline => airline.Value).Select(airline => new AirlineStanding(airline, rules.Start)),
            rules);

    public static AirlineRelations For(Schedule schedule, RelationRules rules) =>
        Start(schedule.Flights.Select(flight => flight.Airline), rules);

    public int SatisfactionOf(AirlineId airline) =>
        _satisfaction.TryGetValue(airline, out var satisfaction)
            ? satisfaction
            : throw new InvalidOperationException($"Airline {airline.Value} has no relationship with this airport.");

    public bool HasLeft(AirlineId airline) => SatisfactionOf(airline) < _rules.LeaveBelow;

    public Schedule Operating(Schedule schedule)
    {
        RequireKnownAirlines(schedule);

        return schedule.Flights
            .Where(flight => HasLeft(flight.Airline))
            .Aggregate(schedule, (remaining, flight) => remaining.WithoutFlight(flight.Id));
    }

    public DayAftermath AfterDay(Schedule schedule, DayScore score)
    {
        RequireKnownAirlines(schedule);

        var changes = Active
            .Select(airline => ChangeFor(airline, schedule, score))
            .OfType<StandingChange>()
            .ToList();

        var after = changes.ToDictionary(change => change.Airline, change => change.After);

        return new DayAftermath(
            new AirlineRelations(
                Standings.Select(standing => after.TryGetValue(standing.Airline, out var next) ? standing with { Satisfaction = next } : standing),
                _rules),
            changes);
    }

    private StandingChange? ChangeFor(AirlineId airline, Schedule schedule, DayScore score)
    {
        var flights = schedule.Flights.Where(flight => flight.Airline == airline).Select(flight => flight.Id).ToHashSet();

        if (flights.Count == 0)
        {
            return null;
        }

        var problems = score.Problems.Where(problem => flights.Contains(problem.Flight)).ToList();
        var diversions = problems.OfType<Diverted>().Count();
        var lateEvents = problems.Sum(LateEventsIn);
        var punctuality = 1 - (lateEvents / (2.0 * flights.Count));
        var before = SatisfactionOf(airline);
        var change = (int)Math.Round((punctuality - _rules.GoodPunctuality) * _rules.PointsPerPunctuality, MidpointRounding.AwayFromZero)
            - (_rules.DiversionPenalty * diversions)
            - (score.Gridlocked ? _rules.GridlockPenalty : 0);
        var after = Math.Clamp(before + change, 0, _rules.Max);

        return new StandingChange(airline, before, after, punctuality, diversions, score.Gridlocked, after < _rules.LeaveBelow);
    }

    private static int LateEventsIn(FlightProblem problem) =>
        problem switch
        {
            LateArrival => 1,
            LateDeparture => 1,
            Diverted => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(problem), problem, null),
        };

    private void RequireKnownAirlines(Schedule schedule)
    {
        var unknown = schedule.Flights.Select(flight => flight.Airline).Where(airline => !_satisfaction.ContainsKey(airline)).Distinct().ToList();

        if (unknown.Count > 0)
        {
            throw new InvalidOperationException(
                $"The schedule has flights for airlines with no relationship with this airport: {string.Join(", ", unknown.Select(airline => airline.Value))}.");
        }
    }
}
