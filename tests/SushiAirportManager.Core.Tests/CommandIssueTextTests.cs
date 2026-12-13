using SushiAirportManager.Core.Live;

namespace SushiAirportManager.Core.Tests;

public sealed class CommandIssueTextTests
{
    private sealed record UnknownIssue : CommandIssue;

    [Fact]
    public void A_timetable_for_another_airfield_says_so()
    {
        Assert.Equal("That timetable belongs to a different airfield.", CommandIssueText.Describe(new AirfieldMismatch()));
    }

    [Fact]
    public void An_issue_with_no_text_is_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CommandIssueText.Describe(new UnknownIssue()));
    }
}
