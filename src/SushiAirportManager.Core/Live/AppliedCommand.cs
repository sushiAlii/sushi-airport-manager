namespace SushiAirportManager.Core.Live;

public sealed record AppliedCommand(CommandReceipt Receipt, long Tick, AirportCommand Command, CommandIssue? Rejected = null);
