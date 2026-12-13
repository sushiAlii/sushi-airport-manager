using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Live;

public static class RecentActivity
{
    public static ActivitySummary Over(IReadOnlyList<LedgerEntry> ledger, SimulationTime now, SimulationTime window, ScoringRules rules)
    {
        var start = now.Minus(window);
        var tally = new Tally();

        for (var index = ledger.Count - 1; index >= 0; index--)
        {
            var entry = ledger[index];

            if (entry.At <= start)
            {
                break;
            }

            if (entry.At <= now)
            {
                tally.Add(entry, rules.Fees);
            }
        }

        return tally.Summary();
    }

    private sealed class Tally
    {
        private int _landed;
        private int _departed;
        private int _diverted;
        private int _arrivedLate;
        private int _departedLate;
        private Money _landing = Money.Zero;
        private Money _passengers = Money.Zero;

        public void Add(LedgerEntry entry, FeeTable fees)
        {
            switch (entry)
            {
                case FlightLanded landed:
                    _landed++;
                    _landing = _landing.Plus(fees.LandingFeeFor(landed.Size));
                    break;
                case FlightDeparted departed:
                    _departed++;
                    _passengers = _passengers.Plus(fees.PassengerRevenueFor(departed.Size));
                    break;
                case FlightDiverted:
                    _diverted++;
                    break;
                case ArrivedLate:
                    _arrivedLate++;
                    break;
                case DepartedLate:
                    _departedLate++;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(entry), entry, "Unknown ledger entry.");
            }
        }

        public ActivitySummary Summary() => new(
            Arrivals: _landed + _diverted,
            ArrivalsOnTime: Math.Max(0, _landed - _arrivedLate),
            Departures: _departed + _diverted,
            DeparturesOnTime: Math.Max(0, _departed - _departedLate),
            Diverted: _diverted,
            LandingRevenue: _landing,
            PassengerRevenue: _passengers);
    }
}
