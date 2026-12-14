using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Core.Live;

public sealed record LoanRefused(LoanIssue Reason) : CommandIssue;
