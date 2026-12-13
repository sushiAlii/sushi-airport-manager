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
        type == typeof(string)
        || (type.IsValueType && type.GetProperties(BindingFlags.Instance | BindingFlags.Public).All(HasPlainType))
        || (IsRecord(type) && type.IsSealed && type.GetProperties(BindingFlags.Instance | BindingFlags.Public).All(HasPlainType));

    private static bool HasPlainType(PropertyInfo property) =>
        string.Equals(property.Name, "EqualityContract", StringComparison.Ordinal) || IsPlainData(property.PropertyType);

    public static TheoryData<string> EventNames => [.. _eventTypes.Select(type => type.Name)];

    [Fact]
    public void Every_kind_of_event_is_found()
    {
        string[] expected =
        [
            nameof(Operations.ApproachBegins),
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
            .Where(property => !HasPlainType(property))
            .Select(property => $"{property.Name}: {property.PropertyType.Name}")
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void The_guard_looks_inside_nested_records_and_rejects_delegates_and_collections()
    {
        Assert.True(IsPlainData(typeof(Runways.MovementRequest)));
        Assert.False(IsPlainData(typeof(Action)));
        Assert.False(IsPlainData(typeof(List<int>)));
        Assert.False(IsPlainData(typeof(Capturing)));
        Assert.False(IsPlainData(typeof(HoldsCapturing)));
    }

    private sealed record Capturing(Func<int> Compute);

    private sealed record HoldsCapturing(Capturing Inner);
}
