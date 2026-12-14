using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Finance;

public sealed record Transaction(SimulationTime At, TransactionKind Kind, Money Amount, FlightId? Flight);
