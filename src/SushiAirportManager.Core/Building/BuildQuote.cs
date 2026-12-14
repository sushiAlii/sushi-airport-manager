using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Building;

public sealed record BuildQuote(BuildSite Site, Money Price, Money HourlyUpkeep, int ReputationNeeded, Airfield Airfield);
