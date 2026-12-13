using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Airlines;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Operations;
using SushiAirportManager.Core.Scoring;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class CampaignTests
{
    private static readonly DayRules _overloaded = DayRules.Default with { MaxHolding = SimulationTime.FromSeconds(60) };

    private static Schedule Busy => TestSchedules.Busy(seed: 5, flightCount: 70, airlines: 3);

    private static Schedule Rush() =>
        Schedule.Create(
            Enumerable.Range(1, 12).Select(number => new Flight(
                new FlightId(number),
                new AirlineId(1 + (number % 3)),
                AircraftSizeClass.Medium,
                new GateId(number),
                SimulationTime.FromSeconds(6 * 3_600),
                SimulationTime.FromSeconds(9 * 3_600))),
            TestAirfields.ManyGates(12)).Value;

    private static CampaignDay Play(Schedule schedule, DayRules rules, AirlineRelations relations, ulong seed) =>
        Campaign.PlayDay(schedule, rules, ScoringRules.Default, relations, seed);

    private static List<CampaignDay> PlayDays(Schedule schedule, DayRules rules, RelationRules relationRules, int days)
    {
        var relations = AirlineRelations.For(schedule, relationRules);
        var played = new List<CampaignDay>();

        foreach (var day in Enumerable.Range(1, days))
        {
            var next = Play(schedule, rules, relations, (ulong)day);
            played.Add(next);
            relations = next.Relations;
        }

        return played;
    }

    private static string Describe(CampaignDay day) =>
        string.Join(
            "|",
            day.Flown.Flights.Count,
            day.Result.Score.Revenue.Cents,
            day.Result.Score.Gridlocked,
            string.Join(",", day.Relations.Standings.Select(standing => $"{standing.Airline.Value}:{standing.Satisfaction}")));

    [Fact]
    public void A_rush_day_on_an_overloaded_runway_gridlocks_and_costs_every_airline_confidence()
    {
        var schedule = Rush();
        var relations = AirlineRelations.For(schedule, RelationRules.Default);

        var day = Play(schedule, _overloaded, relations, seed: 1);

        Assert.True(day.Result.Score.Gridlocked);
        Assert.Equal(3, day.Changes.Count);
        Assert.All(day.Changes, change =>
        {
            Assert.True(change.HitByGridlock);
            Assert.True(change.After < change.Before);
        });
    }

    [Fact]
    public void A_gridlocked_rush_can_empty_the_airport_and_the_next_day_is_empty()
    {
        var schedule = Rush();
        var first = Play(schedule, _overloaded, AirlineRelations.For(schedule, RelationRules.Default), seed: 1);

        var second = Play(schedule, _overloaded, first.Relations, seed: 2);

        Assert.True(first.Relations.Abandoned);
        Assert.Empty(second.Flown.Flights);
        Assert.Equal(0, second.Result.Score.FlightCount);
        Assert.Empty(second.Changes);
    }

    [Fact]
    public void The_same_seeds_play_out_the_same_campaign()
    {
        var first = PlayDays(Busy, _overloaded, RelationRules.Default, days: 6).Select(Describe);
        var second = PlayDays(Busy, _overloaded, RelationRules.Default, days: 6).Select(Describe);

        Assert.True(first.SequenceEqual(second, StringComparer.Ordinal));
    }

    [Fact]
    public void Each_day_starts_from_where_the_last_one_ended()
    {
        var days = PlayDays(Busy, _overloaded, RelationRules.Default, days: 6);

        foreach (var (previous, current) in days.Zip(days.Skip(1)))
        {
            Assert.All(current.Changes, change => Assert.Equal(previous.Relations.SatisfactionOf(change.Airline), change.Before));
            Assert.All(current.Changes, change => Assert.Equal(current.Relations.SatisfactionOf(change.Airline), change.After));
        }
    }

    [Fact]
    public void An_airline_that_left_never_flies_again_and_the_flown_schedule_never_grows()
    {
        var schedule = Busy;
        var days = PlayDays(schedule, _overloaded, RelationRules.Default with { Start = 40 }, days: 8);
        var relations = AirlineRelations.For(schedule, RelationRules.Default with { Start = 40 });

        var previousFlights = int.MaxValue;
        var previousActive = int.MaxValue;

        foreach (var day in days)
        {
            Assert.All(day.Flown.Flights, flight => Assert.False(relations.HasLeft(flight.Airline)));
            Assert.True(day.Flown.Flights.Count <= previousFlights);
            Assert.True(day.Relations.Active.Count <= previousActive);

            previousFlights = day.Flown.Flights.Count;
            previousActive = day.Relations.Active.Count;
            relations = day.Relations;
        }
    }

    [Fact]
    public void The_busy_campaign_really_loses_airlines_and_flights()
    {
        var days = PlayDays(Busy, _overloaded, RelationRules.Default with { Start = 40 }, days: 8);

        Assert.Contains(days, day => day.Changes.Any(change => change.Left));
        Assert.Contains(days, day => day.Flown.Flights.Count < Busy.Flights.Count);
    }
}
