using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class EventSchedulerTests
{
    [Fact]
    public void Events_run_in_time_order()
    {
        var scheduler = new EventScheduler();
        var order = new List<string>();

        scheduler.Schedule(SimulationTime.FromSeconds(30), () => order.Add("late"));
        scheduler.Schedule(SimulationTime.FromSeconds(10), () => order.Add("early"));

        scheduler.RunDueEvents(SimulationTime.FromSeconds(60));

        Assert.Equal(["early", "late"], order);
    }

    [Fact]
    public void Events_at_the_same_time_run_in_scheduling_order()
    {
        var scheduler = new EventScheduler();
        var order = new List<string>();
        var moment = SimulationTime.FromSeconds(5);

        scheduler.Schedule(moment, () => order.Add("first"));
        scheduler.Schedule(moment, () => order.Add("second"));

        scheduler.RunDueEvents(moment);

        Assert.Equal(["first", "second"], order);
    }

    [Fact]
    public void Events_in_the_future_stay_pending()
    {
        var scheduler = new EventScheduler();

        scheduler.Schedule(SimulationTime.FromSeconds(100), () => { });

        var executed = scheduler.RunDueEvents(SimulationTime.FromSeconds(99));

        Assert.Equal(0, executed);
        Assert.Equal(1, scheduler.PendingCount);
    }
}
