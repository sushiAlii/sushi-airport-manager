using SushiAirportManager.Core.Building;
using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Core.Live;

public static class CommandIssueText
{
    public static string Describe(CommandIssue issue) => issue switch
    {
        AirfieldMismatch => "That timetable belongs to a different airfield.",
        AirportClosed => "The airport is bankrupt, so nothing can be changed.",
        LoanRefused refused => LoanIssueText.Describe(refused.Reason),
        BuildRefused refused => BuildIssueText.Describe(refused.Reason),
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown command issue."),
    };
}
