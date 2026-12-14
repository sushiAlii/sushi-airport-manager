namespace SushiAirportManager.Core.Finance;

public sealed record LoanNotOffered(LoanTier Tier) : LoanIssue;
