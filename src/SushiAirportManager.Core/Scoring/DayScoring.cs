using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Scoring;

public static class DayScoring
{
    private static readonly DelayCause[] _arrivalCauses =
    [
        DelayCause.InboundLate,
        DelayCause.AirborneHolding,
        DelayCause.GateWait,
    ];

    private static readonly DelayCause[] _departureCauses =
    [
        DelayCause.Reactionary,
        DelayCause.TurnaroundOverrun,
    ];

    public static DayScore Score(Schedule schedule, IReadOnlyList<FlightOutcome> outcomes, ScoringRules rules)
    {
        var flights = schedule.Flights.ToDictionary(flight => flight.Id);
        var scored = outcomes.Select(outcome => ScoreFlight(flights[outcome.Flight], outcome, rules)).ToList();

        return new DayScore(
            FlightCount: scored.Count,
            ArrivalsOnTime: scored.Count(flight => flight.ArrivalOnTime),
            DeparturesOnTime: scored.Count(flight => flight.DepartureOnTime),
            LandingRevenue: Money.Sum(scored.Select(flight => flight.Landing)),
            PassengerRevenue: Money.Sum(scored.Select(flight => flight.PassengerRevenue)),
            Passengers: scored.Sum(flight => flight.Passengers),
            Problems: [.. scored.SelectMany(flight => flight.Problems)]);
    }

    private static FlightScore ScoreFlight(Flight flight, FlightOutcome outcome, ScoringRules rules)
    {
        RequireFinished(outcome);

        var fees = rules.Fees;
        var landingFee = fees.LandingFeeFor(flight.Size);
        var passengerRevenue = fees.PassengerRevenueFor(flight.Size);

        if (outcome.Status == FlightStatus.Diverted)
        {
            return new FlightScore(
                ArrivalOnTime: false,
                DepartureOnTime: false,
                Landing: Money.Zero,
                PassengerRevenue: Money.Zero,
                Passengers: 0,
                Problems: [new Diverted(outcome.Flight, landingFee.Plus(passengerRevenue), outcome.Delays)]);
        }

        return new FlightScore(
            ArrivalOnTime: IsOnTime(outcome.ArrivalDelay, rules),
            DepartureOnTime: IsOnTime(outcome.DepartureDelay, rules),
            Landing: landingFee,
            PassengerRevenue: passengerRevenue,
            Passengers: fees.PassengersFor(flight.Size),
            Problems: [.. LateProblems(outcome, rules)]);
    }

    private static IEnumerable<FlightProblem> LateProblems(FlightOutcome outcome, ScoringRules rules)
    {
        if (outcome.ArrivalDelay is { } arrivalDelay && !IsOnTime(arrivalDelay, rules))
        {
            yield return new LateArrival(outcome.Flight, arrivalDelay, CausesIn(outcome, _arrivalCauses));
        }

        if (outcome.DepartureDelay is { } departureDelay && !IsOnTime(departureDelay, rules))
        {
            yield return new LateDeparture(outcome.Flight, departureDelay, CausesIn(outcome, _departureCauses));
        }
    }

    private static IReadOnlyList<DelaySegment> CausesIn(FlightOutcome outcome, DelayCause[] causes) =>
        [.. outcome.Delays.Where(segment => causes.Contains(segment.Cause))];

    private static bool IsOnTime(SimulationTime? delay, ScoringRules rules) =>
        delay is { } late && late < rules.OnTimeThreshold;

    private static void RequireFinished(FlightOutcome outcome)
    {
        if (outcome.Status is not (FlightStatus.Departed or FlightStatus.Diverted))
        {
            throw new InvalidOperationException(
                $"Flight {outcome.Flight.Value} has not finished its day and is still {outcome.Status}.");
        }
    }

    private sealed record FlightScore(
        bool ArrivalOnTime,
        bool DepartureOnTime,
        Money Landing,
        Money PassengerRevenue,
        int Passengers,
        IReadOnlyList<FlightProblem> Problems);
}
