using SushiAirportManager.Core.Simulation;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class EventSchedulerTests
{
    private readonly List<string> _ran = [];
    private readonly EventScheduler _scheduler;

    public EventSchedulerTests() =>
        _scheduler = new EventScheduler((simulationEvent, _) => _ran.Add(((Probe)simulationEvent).Name));

    private static SimulationTime Seconds(int seconds) => SimulationTime.FromSeconds(seconds);

    [Fact]
    public void Events_run_in_time_order()
    {
        _scheduler.Schedule(Seconds(30), new Probe("late"));
        _scheduler.Schedule(Seconds(10), new Probe("early"));

        _scheduler.RunDueEvents(Seconds(60));

        Assert.Equal(["early", "late"], _ran);
    }

    [Fact]
    public void Events_at_the_same_time_run_in_scheduling_order()
    {
        _scheduler.Schedule(Seconds(5), new Probe("first"));
        _scheduler.Schedule(Seconds(5), new Probe("second"));

        _scheduler.RunDueEvents(Seconds(5));

        Assert.Equal(["first", "second"], _ran);
    }

    [Fact]
    public void A_lower_priority_number_runs_first_at_the_same_time()
    {
        _scheduler.Schedule(Seconds(5), new Probe("routine"), priority: 1);
        _scheduler.Schedule(Seconds(5), new Probe("urgent"), priority: 0);

        _scheduler.RunDueEvents(Seconds(5));

        Assert.Equal(["urgent", "routine"], _ran);
    }

    [Fact]
    public void Priority_never_overrides_time()
    {
        _scheduler.Schedule(Seconds(10), new Probe("urgent but late"), priority: 0);
        _scheduler.Schedule(Seconds(5), new Probe("routine but early"), priority: 9);

        _scheduler.RunDueEvents(Seconds(10));

        Assert.Equal(["routine but early", "urgent but late"], _ran);
    }

    [Fact]
    public void Events_with_equal_time_and_priority_keep_scheduling_order()
    {
        foreach (var name in new[] { "a", "b", "c", "d" })
        {
            _scheduler.Schedule(Seconds(5), new Probe(name), priority: 2);
        }

        _scheduler.RunDueEvents(Seconds(5));

        Assert.Equal(["a", "b", "c", "d"], _ran);
    }

    [Fact]
    public void Events_in_the_future_stay_pending()
    {
        _scheduler.Schedule(Seconds(100), new Probe("later"));

        var executed = _scheduler.RunDueEvents(Seconds(99));

        Assert.Equal(0, executed);
        Assert.Equal(1, _scheduler.PendingCount);
    }

    [Fact]
    public void The_handler_receives_the_time_the_event_was_due()
    {
        SimulationTime? seen = null;
        var scheduler = new EventScheduler((_, at) => seen = at);
        scheduler.Schedule(Seconds(7), new Probe("x"));

        scheduler.RunDueEvents(Seconds(60));

        Assert.Equal(Seconds(7), seen);
    }

    [Fact]
    public void An_event_scheduled_by_a_handler_for_the_same_moment_runs_in_the_same_pass()
    {
        EventScheduler? scheduler = null;
        scheduler = new EventScheduler((simulationEvent, at) =>
        {
            var name = ((Probe)simulationEvent).Name;
            _ran.Add(name);

            if (string.Equals(name, "parent", StringComparison.Ordinal))
            {
                scheduler!.Schedule(at, new Probe("child"));
            }
        });
        scheduler.Schedule(Seconds(5), new Probe("parent"));

        var executed = scheduler.RunDueEvents(Seconds(5));

        Assert.Equal(["parent", "child"], _ran);
        Assert.Equal(2, executed);
    }

    [Fact]
    public void A_cancelled_event_never_runs()
    {
        var doomed = _scheduler.Schedule(Seconds(5), new Probe("doomed"));
        _scheduler.Schedule(Seconds(6), new Probe("survivor"));

        _scheduler.Cancel(doomed);
        _scheduler.RunDueEvents(Seconds(60));

        Assert.Equal(["survivor"], _ran);
    }

    [Fact]
    public void Cancelling_reports_whether_the_event_was_still_pending()
    {
        var id = _scheduler.Schedule(Seconds(5), new Probe("x"));

        Assert.True(_scheduler.Cancel(id));
        Assert.False(_scheduler.Cancel(id));
    }

    [Fact]
    public void Cancelling_an_event_that_already_ran_changes_nothing()
    {
        var id = _scheduler.Schedule(Seconds(5), new Probe("x"));
        _scheduler.RunDueEvents(Seconds(5));

        Assert.False(_scheduler.Cancel(id));
        Assert.Equal(["x"], _ran);
    }

    [Fact]
    public void An_unset_event_id_cancels_nothing()
    {
        _scheduler.Schedule(Seconds(5), new Probe("first"));

        Assert.False(_scheduler.Cancel(default));

        _scheduler.RunDueEvents(Seconds(5));
        Assert.Equal(["first"], _ran);
    }

    [Fact]
    public void A_scheduler_needs_a_dispatcher() =>
        Assert.Throws<ArgumentNullException>(() => new EventScheduler(null!));

    [Fact]
    public void Pending_count_excludes_cancelled_events()
    {
        var first = _scheduler.Schedule(Seconds(5), new Probe("a"));
        _scheduler.Schedule(Seconds(6), new Probe("b"));
        _scheduler.Schedule(Seconds(7), new Probe("c"));

        _scheduler.Cancel(first);

        Assert.Equal(2, _scheduler.PendingCount);
    }

    [Fact]
    public void A_cancelled_event_stays_as_a_tombstone_until_they_outnumber_live_events()
    {
        var first = _scheduler.Schedule(Seconds(5), new Probe("a"));
        var second = _scheduler.Schedule(Seconds(6), new Probe("b"));
        _scheduler.Schedule(Seconds(7), new Probe("c"));

        _scheduler.Cancel(first);
        Assert.Equal(1, _scheduler.TombstoneCount);

        _scheduler.Cancel(second);
        Assert.Equal(0, _scheduler.TombstoneCount);
    }

    [Fact]
    public void Compaction_keeps_the_order_of_the_events_that_remain()
    {
        var ids = Enumerable.Range(0, 10)
            .Select(index => _scheduler.Schedule(Seconds(10 - (index % 5)), new Probe($"e{index}"), priority: index % 2))
            .ToList();
        var expected = ids
            .Select((_, index) => (Name: $"e{index}", At: 10 - (index % 5), Priority: index % 2, Index: index))
            .Where(entry => entry.Index is 1 or 4 or 7)
            .OrderBy(entry => entry.At)
            .ThenBy(entry => entry.Priority)
            .ThenBy(entry => entry.Index)
            .Select(entry => entry.Name)
            .ToList();

        foreach (var index in new[] { 0, 2, 3, 5, 6, 8, 9 })
        {
            _scheduler.Cancel(ids[index]);
        }

        _scheduler.RunDueEvents(Seconds(60));

        Assert.Equal(expected, _ran);
        Assert.Equal(0, _scheduler.TombstoneCount);
    }

    private sealed record Probe(string Name) : SimulationEvent;
}
