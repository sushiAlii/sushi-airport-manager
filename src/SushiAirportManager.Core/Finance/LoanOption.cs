namespace SushiAirportManager.Core.Finance;

public sealed record LoanOption(LoanTier Tier, string Label, bool CanTake, bool Visible);
