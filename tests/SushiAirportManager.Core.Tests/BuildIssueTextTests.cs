using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Reputation;

namespace SushiAirportManager.Core.Tests;

public sealed class BuildIssueTextTests
{
    private static readonly SiteId _site = new(1);

    public static TheoryData<BuildIssue, string> Described => new()
    {
        { new SiteRefused(new UnknownSite(_site)), "That site is not on the master plan." },
        { new SiteRefused(new SiteAlreadyBuilt(_site)), "That site is already built." },
        { new SiteRefused(new SiteNotConnected(_site, new TaxiNodeId(10))), "That site is not connected yet." },
        { new SiteRefused(new GateSizeRequired(_site)), "Choose a gate size first." },
        { new SiteRefused(new LayoutBroken([])), "That would break the airfield layout." },
        { new NeedsReputation(5_500, 5_240), "Needs reputation 55, the airport has 52.4." },
        { new CannotAfford(Money.FromUnits(300_000), Money.FromUnits(12_345)), "Costs $300,000 but the airport has $12,345." },
        { new CannotAfford(Money.FromUnits(40_000), Money.FromUnits(-500)), "Costs $40,000 but the airport has -$500." },
    };

    [Theory]
    [MemberData(nameof(Described))]
    public void Every_refusal_says_why_in_plain_words(BuildIssue issue, string expected) =>
        Assert.Equal(expected, BuildIssueText.Describe(issue));

    [Fact]
    public void An_unknown_refusal_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BuildIssueText.Describe(new UnlistedIssue()));

    [Fact]
    public void The_bankrupt_text_matches_the_command_closed_text() =>
        Assert.Equal("The airport is bankrupt, so nothing can be changed.", BuildIssueText.Bankrupt);

    [Theory]
    [InlineData(0, "0")]
    [InlineData(5_500, "55")]
    [InlineData(5_240, "52.4")]
    [InlineData(10_000, "100")]
    [InlineData(1_000, "10")]
    public void Reputation_points_show_at_most_one_decimal(int hundredths, string expected) =>
        Assert.Equal(expected, ReputationText.Points(hundredths));

    private sealed record UnlistedIssue : BuildIssue;
}
