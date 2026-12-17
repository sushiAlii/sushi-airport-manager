using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Finance;
using SushiAirportManager.Core.Reputation;

namespace SushiAirportManager.Core.Building;

public static class BuildIssueText
{
    public const string Bankrupt = "The airport is bankrupt, so nothing can be changed.";

    public static string Describe(BuildIssue issue) => issue switch
    {
        SiteRefused refused => DescribeSite(refused.Issue),
        NeedsReputation needs =>
            $"Needs reputation {ReputationText.Points(needs.Required)}, the airport has {ReputationText.Points(needs.Current)}.",
        CannotAfford short_ =>
            $"Costs {MoneyText.Format(short_.Price)} but the airport has {MoneyText.Format(short_.Balance)}.",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown build issue."),
    };

    private static string DescribeSite(SiteIssue issue) => issue switch
    {
        UnknownSite => "That site is not on the master plan.",
        SiteAlreadyBuilt => "That site is already built.",
        SiteNotConnected => "That site is not connected yet.",
        GateSizeRequired => "Choose a gate size first.",
        LayoutBroken => "That would break the airfield layout.",
        _ => throw new ArgumentOutOfRangeException(nameof(issue), issue, "Unknown site issue."),
    };
}
