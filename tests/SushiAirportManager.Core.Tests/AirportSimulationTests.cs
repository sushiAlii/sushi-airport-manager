using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Live;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class AirportSimulationTests
{
    private const ulong Seed = 5;

    private static SimulationTime Hours(double hours) => SimulationTime.FromSeconds(hours * 3_600);

    private static AirportSimulation Airport(bool calm = true, SimulationTime? startAt = null) =>
        new(SampleTimetables.MorningRush(), calm ? DayRules.Calm : DayRules.Default, ScoringRules.Default, TestAirports.Sandbox, Seed, startAt ?? SimulationTime.Zero);

    private static void RunFor(AirportSimulation airport, int frames, double frameSeconds = 1.0)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            airport.Advance(frameSeconds);
        }
    }

    private static void RunDays(AirportSimulation airport, double days) => RunFor(airport, (int)(days * 24 * 60));

    [Fact]
    public void A_new_airport_starts_at_the_chosen_time_with_no_ticks_run()
    {
        var airport = Airport(startAt: Hours(5));

        Assert.Equal(Hours(5), airport.Now);
        Assert.Equal(0, airport.Tick);
    }

    [Fact]
    public void A_new_airport_runs_at_normal_speed()
    {
        Assert.Equal(GameSpeed.Normal, Airport().Speed);
    }

    [Fact]
    public void A_real_second_at_normal_speed_is_a_game_minute()
    {
        var airport = Airport();

        var batch = airport.Advance(1.0);

        Assert.Equal(60, batch.Ticks);
        Assert.Equal(60, airport.Tick);
        Assert.Equal(SimulationTime.FromSeconds(60), airport.Now);
    }

    [Fact]
    public void Time_starts_from_the_chosen_time()
    {
        var airport = Airport(startAt: Hours(5));

        airport.Advance(1.0);

        Assert.Equal(Hours(5).Plus(SimulationTime.FromSeconds(60)), airport.Now);
    }

    [Fact]
    public void A_paused_airport_does_not_move()
    {
        var airport = Airport();
        airport.Speed = GameSpeed.Paused;

        airport.Advance(5.0);

        Assert.Equal(SimulationTime.Zero, airport.Now);
        Assert.Equal(0, airport.Tick);
    }

    [Theory]
    [InlineData(GameSpeed.Fast, 120)]
    [InlineData(GameSpeed.Fastest, 240)]
    public void A_faster_speed_runs_more_game_time_per_real_second(GameSpeed speed, int expectedSeconds)
    {
        var airport = Airport();
        airport.Speed = speed;

        airport.Advance(1.0);

        Assert.Equal(SimulationTime.FromSeconds(expectedSeconds), airport.Now);
    }

    [Fact]
    public void A_long_hitch_moves_the_clock_only_by_the_capped_ticks()
    {
        var airport = Airport();
        airport.Speed = GameSpeed.Fastest;

        var batch = airport.Advance(10.0);

        Assert.Equal(SimulationPace.MaxTicksPerFrame, batch.Ticks);
        Assert.True(batch.Dropped > 0);
        Assert.Equal(SimulationTime.FromSeconds(SimulationPace.MaxTicksPerFrame), airport.Now);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_first_day_unfolds_exactly_as_the_batch_day_does(bool calm)
    {
        var rules = calm ? DayRules.Calm : DayRules.Default;
        var batch = new DaySimulation(SampleSchedules.MorningRush(), rules, Seed);
        var airport = Airport(calm);

        batch.RunToEnd();
        RunFor(airport, 14 * 60);

        Assert.Equal(batch.Milestones, airport.Milestones.Where(milestone => milestone.Flight.Value < 1_000).ToList());
        Assert.Equal(batch.RunwayMovements, airport.RunwayMovements.Where(movement => movement.Request.Flight.Value < 1_000).ToList());
    }

    [Fact]
    public void Later_days_keep_flying_with_no_gap()
    {
        var airport = Airport();

        RunDays(airport, 3.5);

        var finishedPerDay = airport.Milestones
            .Where(milestone => milestone.Kind is MilestoneKind.TookOff or MilestoneKind.Diverted)
            .GroupBy(milestone => FlightNumbering.DayOf(milestone.Flight).Value)
            .ToDictionary(day => day.Key, day => day.Count());

        Assert.Equal(12, finishedPerDay[0]);
        Assert.Equal(12, finishedPerDay[1]);
        Assert.Equal(12, finishedPerDay[2]);
    }

    [Fact]
    public void Each_later_day_flies_the_same_pattern_a_day_on()
    {
        var airport = Airport();

        RunDays(airport, 2.5);

        var firstLanding = airport.Milestones.First(milestone => milestone.Flight == new FlightId(1) && milestone.Kind == MilestoneKind.Landed);
        var nextDayLanding = airport.Milestones.First(milestone => milestone.Flight == new FlightId(1_001) && milestone.Kind == MilestoneKind.Landed);

        Assert.Equal(firstLanding.At.Plus(SimulationDay.Length), nextDayLanding.At);
    }

    [Fact]
    public void Starting_mid_morning_skips_flights_whose_approach_has_already_begun()
    {
        var airport = Airport(startAt: Hours(7.5));

        RunFor(airport, 26 * 60);

        var firstDayFlights = airport.Milestones
            .Where(milestone => milestone.Flight.Value < 1_000)
            .Select(milestone => milestone.Flight.Value)
            .Distinct()
            .Order()
            .ToList();
        Assert.Equal([5, 6, 7, 8, 9, 10, 11, 12], firstDayFlights);
    }

    [Fact]
    public void Starting_mid_morning_records_nothing_before_the_start()
    {
        var airport = Airport(startAt: Hours(7.5));

        RunFor(airport, 12 * 60);

        Assert.All(airport.Milestones, milestone => Assert.True(milestone.At >= Hours(7.5)));
    }

    [Fact]
    public void The_airport_holds_a_bounded_number_of_flights_over_a_week()
    {
        var airport = Airport(calm: false);

        RunDays(airport, 7);

        Assert.InRange(airport.FlightCount, 0, 40);
    }

    [Fact]
    public void Slicing_the_frames_differently_does_not_change_what_happens()
    {
        var whole = Airport(calm: false);
        var halves = Airport(calm: false);

        RunFor(whole, 14 * 60, frameSeconds: 1.0);
        RunFor(halves, 14 * 60 * 2, frameSeconds: 0.5);

        Assert.Equal(whole.Milestones, halves.Milestones);
        Assert.Equal(whole.Tick, halves.Tick);
    }

    [Fact]
    public void The_same_seed_and_frames_give_the_same_day()
    {
        var first = Airport(calm: false);
        var second = Airport(calm: false);

        RunFor(first, 14 * 60);
        RunFor(second, 14 * 60);

        Assert.Equal(first.Milestones, second.Milestones);
        Assert.Equal(first.RunwayMovements, second.RunwayMovements);
    }

    [Fact]
    public void A_different_seed_gives_a_different_day()
    {
        var first = Airport(calm: false);
        var second = new AirportSimulation(SampleTimetables.MorningRush(), DayRules.Default, ScoringRules.Default, TestAirports.Sandbox, Seed + 1, SimulationTime.Zero);

        RunFor(first, 14 * 60);
        RunFor(second, 14 * 60);

        Assert.NotEqual(first.Milestones, second.Milestones);
    }

    [Fact]
    public void Changing_speed_mid_run_does_not_change_what_happens_only_how_fast_it_gets_there()
    {
        var steady = Airport(calm: false);
        var varied = Airport(calm: false);

        RunFor(steady, 14 * 60);
        varied.Speed = GameSpeed.Fastest;
        RunFor(varied, 3 * 60);
        varied.Speed = GameSpeed.Normal;
        RunFor(varied, 14 * 60 - (3 * 60 * 4));

        Assert.Equal(steady.Tick, varied.Tick);
        Assert.Equal(steady.Milestones, varied.Milestones);
    }
}
