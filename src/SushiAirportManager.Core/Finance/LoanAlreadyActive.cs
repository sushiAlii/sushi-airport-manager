namespace SushiAirportManager.Core.Finance;

public sealed record LoanAlreadyActive(LoanTier Tier) : LoanIssue;
