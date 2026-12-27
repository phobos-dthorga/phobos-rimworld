using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Interface;
using Phobos.Framework.WorldLines;
using Phobos.Radio.Physics;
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
/// where the colony talks from. Since Radio 0.558.0 (WL29; the owner's card of 27 Dec 2026: "Yes, a cable hut") it needs a cable hut that works as well (<see cref="CompPhobosCableHut"/>), unless its cable was
/// laid before there was one (<see cref="CableStretch"/>). A town's exchange is not on a map, and a far site has its own.
/// <para>Cost: with no cable a count is read. Otherwise which wire touches which, which the line keeps, asked for each town of one people, and a look at the home's huts. Nothing runs on its own or is saved.</para>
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
        MapParent { HasMap: true, Map.IsPlayerHome: true } home => SatelliteMail.HasStation(home.Map) && Trouble(home.Map) == CableTrouble.None,
        Settlement { Faction: { IsPlayer: false } faction } => FactionDoctors.Talks(faction),
        _ => false,
    };

    // ---- The hut at home ----

    static bool ComesIn(WorldLineNet net, Map home) => net.TouchingAll(home.Tile).Any(static stretch => stretch.Live);

    static bool LaidBefore(WorldLineNet net, Map home) => net.TouchingAll(home.Tile).Any(static stretch => stretch.Live && stretch is not CableStretch);

    /// <summary>What keeps this home from using a cable that comes in there: its hut, or that it has none.</summary>
    static CableTrouble Trouble(Map home) =>
        CableHutRule.Trouble(MapRegistry<CompPhobosCableHut>.On(home).Where(static hut => hut.parent.Faction == Faction.OfPlayer).Select(static hut => (hut.Wrecked, hut.Powered)), Net is { } net && LaidBefore(net, home));

    /// <summary>Whether a cable that came in at this home now could be used there, as far as its hut goes.</summary>
    internal static bool HutReady(Map home) => Trouble(home) == CableTrouble.None;

    /// <summary>Why no call and no data goes by the whole cable that comes in at this home, in the player's words; or null where none comes in, or nothing at home is in its way.</summary>
    public static string? WhyOut(Map home) => Net is not { } net || !ComesIn(net, home) ? null : Trouble(home) switch
    {
        CableTrouble.NoHut => "PhobosRadioCable_OutNoHut".Translate().Resolve(),
        CableTrouble.Wrecked => "PhobosRadioCable_OutWrecked".Translate().Resolve(),
        CableTrouble.Dark => "PhobosRadioCable_OutDark".Translate().Resolve(),
        _ => null,
    };

    /// <summary>The same, where that cable leads to a town of this people: what to put right to call them.</summary>
    public static string? WhyOut(Map home, Faction faction) => WhyOut(home) is { } why && FactionDoctors.Talks(faction) && NearestJoined(home, faction) != null ? why : null;

    /// <summary>What a radio station says of a cable it cannot use, or null.</summary>
    public static string? StationText(Map home) => WhyOut(home) is { } why ? "PhobosRadioCable_StationOut".Translate(why.Named("WHY")).Resolve() : null;

    /// <summary>What the hut itself says.</summary>
    public static string HutText(CompPhobosCableHut hut)
    {
        Map home = hut.parent.Map;
        if (hut.Wrecked) return "PhobosRadioCable_HutWrecked".Translate(hut.Props.worksFrom.ToStringPercent().Named("SHARE")).Resolve();
        if (Net is not { } net || !ComesIn(net, home)) return "PhobosRadioCable_HutNoCable".Translate().Resolve();
        if (LaidBefore(net, home)) return "PhobosRadioCable_HutLaidBefore".Translate().Resolve();
        if (!hut.Powered) return "PhobosRadioCable_HutDark".Translate().Resolve();
        return (SatelliteMail.HasStation(home) ? "PhobosRadioCable_HutWorks" : "PhobosRadioCable_HutNoStation").Translate().Resolve();
    }

    /// <summary>A hut has just been wrecked or destroyed: says what has stopped, where anything has.</summary>
    internal static void TellLost(Map home, Thing hut)
    {
        if (WhyOut(home) is not { } why) return;
        Messages.Message("PhobosRadioCable_HutLost".Translate(why.Named("WHY")).Resolve(), new TargetInfo(hut.PositionHeld, home), MessageTypeDefOf.NegativeEvent);
        bool stopped = !LeadsFrom(home);
        if (Seen.WantsResult("radio.cable-hut", stopped, null, "wrecked")) Seen.Result("radio.cable-hut", stopped, null, hut.LabelShort, "wrecked");
    }

    /// <summary>A hut's power has just gone or come back. For testing only: whether the cable did what it should, read back from what carries calls.</summary>
    internal static void NotePower(CompPhobosCableHut hut, bool on)
    {
        Map home = hut.parent.Map;
        // Only where this hut is what decides: whole cable, one hut, and a station at work.
        if (!Seen.On || hut.Wrecked || Net is not { } net || !ComesIn(net, home) || LaidBefore(net, home) || MapRegistry<CompPhobosCableHut>.On(home).Count != 1 || !SatelliteMail.HasStation(home)) return;
        bool held = LeadsFrom(home) == on;
        string variant = on ? "again" : "dark";
        if (Seen.WantsResult("radio.cable-hut", held, hut.parent, variant)) Seen.Result("radio.cable-hut", held, hut.parent, hut.parent.LabelShort, variant);
    }

    // ---- What goes by it ----

    /// <summary>How fast data crosses between two places by cable, in bits a second, or nought.</summary>
    public static double SpeedBetween(WorldObject a, WorldObject b) =>
        a != b && Net is { } net && net.Joined(a.Tile, b.Tile) && IsEnd(a) && IsEnd(b) ? RadioRulesDef.Current.cableDataBps : 0;

    /// <summary>Whether whole cable comes in at this home, which has a station: usable, or only waiting for its hut.</summary>
    public static bool Arrives(Map home) => Net is { } net && SatelliteMail.HasStation(home) && ComesIn(net, home);

    /// <summary>Whether whole cable leads away from this home and its station can use it.</summary>
    public static bool LeadsFrom(Map home) => Net is { } net && home.Parent is { } place && IsEnd(place) && net.All.Any(stretch => stretch.Live && stretch.Touches(home.Tile));

    /// <summary>A call to one of this people's towns by cable, the nearest that has one, or null.</summary>
    public static FactionDoctorLink? Reach(Map home, Faction faction)
    {
        if (!LeadsFrom(home) || !FactionDoctors.Talks(faction)) return null;
        if (NearestJoined(home, faction) is not { } town) return null;
        if (Seen.Wants("radio.cable-hut", null, "laid before") && MapRegistry<CompPhobosCableHut>.On(home).Count == 0) Seen.Note("radio.cable-hut", null, town.LabelCap, "laid before");
        return new FactionDoctorLink(faction, town, MarginDb) { ByCable = true };
    }

    static Settlement? NearestJoined(Map home, Faction faction) => Net is not { } net ? null
        : Find.WorldObjects.Settlements.Where(one => one.Faction == faction && net.Joined(home.Tile, one.Tile)).OrderBy(one => WorldDistance.Km(home.Tile, one.Tile)).FirstOrDefault();

    /// <summary>Whether a caller speaks into the cable at a desk, so that no part of what they say goes by radio. One with a hand-held talks to the station on the air first.</summary>
    public static bool Unheard(Pawn caller, FactionDoctorLink link)
    {
        if (!link.ByCable || RadioCallsOnTheGo.Of(caller) is { carrier: not null }) return false;
        if (Seen.Wants("radio.cable-call", null, "unheard")) Seen.Note("radio.cable-call", null, link.Settlement.LabelCap, "unheard");
        return true;
    }
}

/// <summary>
/// A stretch of telephone cable planned since there are cable huts (Radio 0.558.0, WL29). It keeps nothing more: an older one is loaded as the plain <see cref="WorldStretch"/> it was saved as, and by that is known
/// to ask for no hut, so that no save loses a cable it paid for.
/// </summary>
public sealed class CableStretch : WorldStretch
{
}

/// <summary>The telephone cable as the world map offers it: once a home has a radio station, and with who would answer at its far end.</summary>
public sealed class TelephoneCableWorker : WorldLineWorker
{
    public override bool Offered => Find.Maps.Exists(static map => map.IsPlayerHome && SatelliteMail.HasStation(map));

    public override IEnumerable<string> RouteNotes(WorldLineFigures figures)
    {
        if (figures.Way.Count == 0) yield break;
        List<PlanetTile> tiles = figures.Way.SelectMany(static stretch => new[] { stretch.a, stretch.b }).Distinct().ToList();
        foreach (Map home in Find.Maps.Where(map => map.IsPlayerHome && tiles.Contains(map.Tile)))
            if (!CableWays.HutReady(home)) yield return "PhobosRadioCable_HomeNeedsHut".Translate(home.Parent.LabelCap.Named("HOME")).Resolve();
        foreach (Settlement town in tiles.Select(static tile => Find.WorldObjects.SettlementAt(tile)).OfType<Settlement>())
        {
            if (town.Faction is not { IsPlayer: false } faction) continue;
            yield return (FactionDoctors.Talks(faction) ? "PhobosRadioCable_TownAnswers" : faction.HostileTo(Faction.OfPlayer) ? "PhobosRadioCable_TownHostile" : "PhobosRadioCable_TownMute")
                .Translate(town.LabelCap.Named("TOWN"), faction.Name.Named("FACTION")).Resolve();
        }
    }

    /// <summary>What at home keeps a line that stands from being used, on its card in the window.</summary>
    public override WorldLineTile? Tile(WorldLineRun<WorldStretch> run)
    {
        foreach (Map home in Find.Maps)
            if (home.IsPlayerHome && (run.From == home.Tile || run.To == home.Tile) && CableWays.WhyOut(home) is { } why)
                return new WorldLineTile("PhobosRadioCable_TileHut".Translate(home.Parent.LabelCap.Named("HOME")).Resolve(), "PhobosRadioCable_TileOut".Translate().Resolve(), why.CapitalizeFirst(), PhobosWidgets.Caution);
        return null;
    }
}
