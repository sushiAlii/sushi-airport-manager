namespace SushiAirportManager.Core.Live;

public static class CommandIssueText
{
    public static string Describe(CommandIssue issue) => issue switch
    {
        AirfieldMismatch => "That timetable belongs to a different airfield.",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown command issue."),
    };
}
