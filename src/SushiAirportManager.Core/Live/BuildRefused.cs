using SushiAirportManager.Core.Building;

namespace SushiAirportManager.Core.Live;

public sealed record BuildRefused(BuildIssue Reason) : CommandIssue;
