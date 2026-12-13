using SushiAirportManager.Core.Aircraft;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Tests;

public sealed class TurnaroundTests
{
    [Fact]
    public void Larger_aircraft_need_longer_turnarounds()
    {
        var times = Enum.GetValues<AircraftSizeClass>().Select(Turnaround.MinimumFor).ToList();

        Assert.Equal(times.OrderBy(time => time).ToList(), times);
        Assert.Equal(times.Count, times.Distinct().Count());
    }

    [Theory]
    [InlineData(AircraftSizeClass.Medium, 45)]
    [InlineData(AircraftSizeClass.Heavy, 90)]
    public void Medium_and_heavy_turnarounds_follow_the_scheduled_medians(AircraftSizeClass size, double minutes) =>
        Assert.Equal(SimulationTime.FromSeconds(minutes * 60), Turnaround.MinimumFor(size));

    [Fact]
    public void An_unknown_size_class_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Turnaround.MinimumFor((AircraftSizeClass)99));
}
