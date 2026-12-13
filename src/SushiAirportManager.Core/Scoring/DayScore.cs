using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Scoring;

public sealed record DayScore(
    int FlightCount,
    int ArrivalsOnTime,
    int DeparturesOnTime,
    int DivertedFlights,
    bool Gridlocked,
    Money LandingRevenue,
    Money PassengerRevenue,
    int Passengers,
    IReadOnlyList<FlightProblem> Problems)
{
    public double ArrivalOnTimeRate => RateOf(ArrivalsOnTime);

    public double DepartureOnTimeRate => RateOf(DeparturesOnTime);

    public Money Revenue => LandingRevenue.Plus(PassengerRevenue);

    private double RateOf(int onTime) => FlightCount == 0 ? 1.0 : onTime / (double)FlightCount;
}
