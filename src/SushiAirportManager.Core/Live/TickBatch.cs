using System.Runtime.InteropServices;

namespace SushiAirportManager.Core.Live;

[StructLayout(LayoutKind.Auto)]
public readonly record struct TickBatch(int Ticks, long Dropped, double EffectiveSpeed);
