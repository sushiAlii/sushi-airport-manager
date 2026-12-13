using System.Reflection;
using SushiAirportManager.Core.Simulation;

namespace SushiAirportManager.Core.Tests;

public sealed class SimulationEventShapeTests
{
    private static readonly Type[] _eventTypes =
    [
        .. typeof(SimulationEvent).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false } && type.IsAssignableTo(typeof(SimulationEvent)))
            .OrderBy(type => type.FullName, StringComparer.Ordinal),
    ];

    private static bool IsRecord(Type type) =>
        type.GetMethod("<Clone>$", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) is not null;

    private static bool IsPlainData(Type type) =>
        type.IsValueType || type == typeof(string) || (IsRecord(type) && type.IsSealed);

    public static TheoryData<string> EventNames => [.. _eventTypes.Select(type => type.Name)];

    [Fact]
    public void Every_kind_of_event_is_found()
    {
        string[] expected =
        [
            nameof(Operations.ArrivedAtGate),
            nameof(Operations.FuelLimitReached),
            nameof(Operations.GateReleased),
            nameof(Runways.MovementRequested),
            nameof(Operations.PushbackDue),
            nameof(Runways.RunwayDispatchDue),
            nameof(Operations.StandReached),
        ];

        Assert.Equal(expected, _eventTypes.Select(type => type.Name).Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    [Theory]
    [MemberData(nameof(EventNames))]
    public void An_event_is_a_sealed_record(string name)
    {
        var type = _eventTypes.Single(candidate => string.Equals(candidate.Name, name, StringComparison.Ordinal));

        Assert.True(type.IsSealed);
        Assert.True(IsRecord(type));
    }

    [Theory]
    [MemberData(nameof(EventNames))]
    public void An_event_holds_only_plain_data(string name)
    {
        var type = _eventTypes.Single(candidate => string.Equals(candidate.Name, name, StringComparison.Ordinal));

        var offenders = type
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => !string.Equals(property.Name, "EqualityContract", StringComparison.Ordinal) && !IsPlainData(property.PropertyType))
            .Select(property => $"{property.Name}: {property.PropertyType.Name}")
            .ToList();

        Assert.Empty(offenders);
    }
}
