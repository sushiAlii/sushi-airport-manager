namespace SushiAirportManager.Core.Finance;

public static class LoanIssueText
{
    public static string Describe(LoanIssue issue) => issue switch
    {
        LoanAlreadyActive active => $"The {active.Tier} loan is already active.",
        RescueNotAvailable => "The rescue loan is only for an airport below zero, and only once.",
        AirportBankrupt => "The airport is bankrupt.",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown loan issue."),
    };
}
