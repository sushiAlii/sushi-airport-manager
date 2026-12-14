using SushiAirportManager.Core.Finance;

namespace SushiAirportManager.Core.Live;

public sealed record TakeLoan(LoanTier Tier) : AirportCommand;
