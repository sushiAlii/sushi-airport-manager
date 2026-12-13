namespace SushiAirportManager.Core.Airfields;

public abstract record LayoutIssue;

public sealed record NoRunways : LayoutIssue;

public sealed record NoGates : LayoutIssue;

public sealed record DuplicateNode(TaxiNodeId Node) : LayoutIssue;

public sealed record DuplicateRunway(RunwayId Runway) : LayoutIssue;

public sealed record DuplicateGate(GateId Gate) : LayoutIssue;

public sealed record RunwayReferencesUnknownNode(RunwayId Runway, TaxiNodeId Node) : LayoutIssue;

public sealed record GateReferencesUnknownNode(GateId Gate, TaxiNodeId Node) : LayoutIssue;

public sealed record EdgeReferencesUnknownNode(TaxiEdge Edge, TaxiNodeId Node) : LayoutIssue;

public sealed record SelfLoopEdge(TaxiEdge Edge) : LayoutIssue;

public sealed record NonPositiveTravelTime(TaxiEdge Edge) : LayoutIssue;

public sealed record SharedStandNode(TaxiNodeId Node) : LayoutIssue;

public sealed record GateCannotReachRunway(GateId Gate) : LayoutIssue;

public sealed record RunwayCannotReachGate(RunwayId Runway, GateId Gate) : LayoutIssue;
