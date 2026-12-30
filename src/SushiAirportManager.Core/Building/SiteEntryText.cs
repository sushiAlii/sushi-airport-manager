using SushiAirportManager.Core.Airfields;

namespace SushiAirportManager.Core.Building;

public static class SiteEntryText
{
    public static string RowLine(SiteEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return $"{KindName(entry.Site.Kind)} {entry.Site.Name}: {StatusOf(entry)}";
    }

    private static string KindName(SiteKind kind) => kind switch
    {
        SiteKind.Gate => "Gate",
        SiteKind.Taxiway => "Taxiway",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown site kind."),
    };

    private static string StatusOf(SiteEntry entry) => entry.State switch
    {
        SiteState.Available => "available",
        SiteState.Built => "built",
        SiteState.WaitingForTaxiway => entry.Note,
        _ => throw new ArgumentOutOfRangeException(nameof(entry), entry.State, "Unknown site state."),
    };
}
