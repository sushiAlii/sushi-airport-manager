using System.Runtime.InteropServices;

namespace SushiAirportManager.Core.Airfields;

[StructLayout(LayoutKind.Auto)]
public readonly record struct RoutePoint(TaxiNodeId From, TaxiNodeId To, double Fraction);
