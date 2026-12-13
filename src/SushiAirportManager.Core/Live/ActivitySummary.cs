using System.Runtime.InteropServices;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Live;

[StructLayout(LayoutKind.Auto)]
public readonly record struct ActivitySummary(
    int Arrivals,
    int ArrivalsOnTime,
    int Departures,
    int DeparturesOnTime,
    int Diverted,
    Money LandingRevenue,
    Money PassengerRevenue)
{
    public double ArrivalOnTimeRate => RateOf(ArrivalsOnTime, Arrivals);

    public double DepartureOnTimeRate => RateOf(DeparturesOnTime, Departures);

    public Money Revenue => LandingRevenue.Plus(PassengerRevenue);

    private static double RateOf(int onTime, int total) => total == 0 ? 1.0 : onTime / (double)total;
}
