using SushiAirportManager.Core.Airfields;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Operations;

internal sealed class GateBoard(IEnumerable<Gate> gates)
{
    private readonly List<Gate> _gates = [.. gates.OrderBy(gate => gate.Id.Value)];
    private readonly Dictionary<GateId, Occupancy> _occupancies = [];
    private readonly List<FlightProgress> _holders = [];

    public void Add(Gate gate)
    {
        _gates.Add(gate);
        _gates.Sort(static (left, right) => left.Id.Value.CompareTo(right.Id.Value));
    }

    public Gate? ChooseFor(Flight flight, SimulationTime time) =>
        _gates.FirstOrDefault(gate => gate.Id == flight.Gate && IsFree(gate, time))
        ?? _gates
            .Where(gate => IsFree(gate, time) && gate.MaxSize >= flight.Size)
            .OrderBy(gate => gate.MaxSize)
            .FirstOrDefault();

    public void Reserve(GateId gate, FlightId flight) => _occupancies[gate] = new Occupancy(flight, null);

    public void OccupyUntil(GateId gate, FlightId flight, SimulationTime until) =>
        _occupancies[gate] = new Occupancy(flight, until);

    public bool Vacate(GateId gate, FlightId flight) =>
        _occupancies.TryGetValue(gate, out var occupancy) && occupancy.Flight == flight && _occupancies.Remove(gate);

    public IReadOnlyList<FlightId> HoldOrder => [.. _holders.Select(holder => holder.Flight.Id)];

    public void Hold(FlightProgress progress) => _holders.Add(progress);

    public FlightProgress? TakeHolderFor(Gate gate)
    {
        var holder = _holders.FirstOrDefault(candidate => candidate.Flight.Gate == gate.Id)
            ?? _holders.FirstOrDefault(candidate => gate.MaxSize >= candidate.Flight.Size);

        if (holder is not null)
        {
            _holders.Remove(holder);
        }

        return holder;
    }

    private bool IsFree(Gate gate, SimulationTime time) =>
        !_occupancies.TryGetValue(gate.Id, out var occupancy) || (occupancy.Until is { } until && until <= time);

    private sealed record Occupancy(FlightId Flight, SimulationTime? Until);
}
