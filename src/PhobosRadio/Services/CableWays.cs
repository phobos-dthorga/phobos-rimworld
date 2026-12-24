using System.Linq;
using Phobos.Framework.WorldLines;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

[DefOf]
public static class CableDefOf
{
    public static PhobosWorldLineDef PhobosRadio_TelephoneCable = null!;

    static CableDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CableDefOf));
}

/// <summary>
/// Calls and data by telephone cable (Radio 0.555.0; docs/development/world-lines.md, WL16 and WL18; the owner's card of 22 Dec 2026: "Both, one cable each"): a cable across the world map, over land and under
/// the sea, joins a home of ours to a town that would talk by radio, to another home, or to a far site. Nothing on the air touches it, so nobody jams it and nobody listens. A home needs a radio station: its desk is
/// where the colony talks from.
/// <para>Cost: with no cable a count is read. Otherwise which wire touches which, which the line keeps, asked for each town of one people. Nothing runs on its own or is saved.</para>
/// </summary>
public static class CableWays
{
    /// <summary>What a call by cable has to spare, in decibels: as clear as a call can be [authored]. Repeaters on the way make up for the length.</summary>
    const double MarginDb = 40;

    static WorldLineNet? Net => WorldComponent_PhobosWorldLines.Of(CableDefOf.PhobosRadio_TelephoneCable) is { All.Count: > 0 } net ? net : null;

    static bool IsEnd(WorldObject place) => !place.Destroyed && place switch
    {
        WorldObject_PhobosRadarSite site => site.Finished,
        IMailboxSite site => site.Node() != null,
        MapParent { HasMap: true, Map.IsPlayerHome: true } home => SatelliteMail.HasStation(home.Map),
        Settlement { Faction: { IsPlayer: false } faction } => FactionDoctors.Talks(faction),
        _ => false,
    };

    /// <summary>How fast data crosses between two places by cable, in bits a second, or nought.</summary>
    public static double SpeedBetween(WorldObject a, WorldObject b) =>
        a != b && Net is { } net && net.Joined(a.Tile, b.Tile) && IsEnd(a) && IsEnd(b) ? RadioRulesDef.Current.cableDataBps : 0;

    /// <summary>Whether whole cable leads away from this home and its station can use it.</summary>
    public static bool LeadsFrom(Map home) => Net is { } net && home.Parent is { } place && IsEnd(place) && net.All.Any(stretch => stretch.Live && stretch.Touches(home.Tile));

    /// <summary>A call to one of this people's towns by cable, the nearest that has one, or null.</summary>
    public static FactionDoctorLink? Reach(Map home, Faction faction)
    {
        if (!LeadsFrom(home) || !FactionDoctors.Talks(faction)) return null;
        WorldLineNet net = Net!;
        Settlement? town = Find.WorldObjects.Settlements.Where(one => one.Faction == faction && net.Joined(home.Tile, one.Tile)).OrderBy(one => WorldDistance.Km(home.Tile, one.Tile)).FirstOrDefault();
        return town == null ? null : new FactionDoctorLink(faction, town, MarginDb) { ByCable = true };
    }

    /// <summary>Whether a caller speaks into the cable at a desk, so that no part of what they say goes by radio. One with a hand-held talks to the station on the air first.</summary>
    public static bool Unheard(Pawn caller, FactionDoctorLink link)
    {
        if (!link.ByCable || RadioCallsOnTheGo.Of(caller) is { carrier: not null }) return false;
        if (Seen.Wants("radio.cable-call", null, "unheard")) Seen.Note("radio.cable-call", null, link.Settlement.LabelCap, "unheard");
        return true;
    }
}

/// <summary>The telephone cable as the world map offers it: once a home has a radio station, and with who would answer at its far end.</summary>
public sealed class TelephoneCableWorker : WorldLineWorker
{
    public override bool Offered => Find.Maps.Exists(static map => map.IsPlayerHome && SatelliteMail.HasStation(map));

    public override System.Collections.Generic.IEnumerable<string> RouteNotes(WorldLineFigures figures)
    {
        if (figures.Way.Count == 0) yield break;
        foreach (Settlement town in figures.Way.SelectMany(static stretch => new[] { stretch.a, stretch.b }).Distinct().Select(static tile => Find.WorldObjects.SettlementAt(tile)).OfType<Settlement>())
        {
            if (town.Faction is not { IsPlayer: false } faction) continue;
            yield return (FactionDoctors.Talks(faction) ? "PhobosRadioCable_TownAnswers" : faction.HostileTo(Faction.OfPlayer) ? "PhobosRadioCable_TownHostile" : "PhobosRadioCable_TownMute")
                .Translate(town.LabelCap.Named("TOWN"), faction.Name.Named("FACTION")).Resolve();
        }
    }
}
