using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Knowledge;

/// <summary>What the owner of a thing that launches missiles can tell a side knows of it: who, how that was learned, when, and how much (WM5).</summary>
public readonly record struct ToldOfArms(Faction Faction, PhobosWayOfLearningDef Way, int Tick, ArmsWord Word);

/// <summary>
/// What each side knows of the things that launch missiles, a boat's tubes and a silo alike (Framework 0.970.0; WM1 to WM7 in docs/development/strategic-submarine-world.md):
/// that one exists, which lasts until it is gone, and where it is, which each way of learning keeps for its own time. Both are facts of the knowledge kit, so nothing
/// new is saved. A thing counts by what its bays can take, loaded or not. Nothing here asks whose it is: another faction's boat at sea is known to the colony by the same
/// calls.
/// <para>It only learns: nothing here aims, sizes, times, adds or cancels a raid (src/AGENTS.md, the storyteller rule).</para>
/// <para>Cost: nothing between events. An event reads the facts held of one thing; a satellite's pass reads one map's launchers.</para>
/// </summary>
public static class KnownArms
{
    static GameComponent_PhobosKnowledge? Kit => GameComponent_PhobosKnowledge.Current;

    // ---- What counts ----

    /// <summary>Every kind of strike load. A cache, not saved: Defs do not change once the game is up.</summary>
    static List<ThingDef>? strikeLoads;

    /// <summary>Whether a launch point was made for strike loads, loaded or not, and sealed or not.</summary>
    public static bool TakesStrike(IPhobosLaunchPoint point)
    {
        strikeLoads ??= PhobosLaunchLoadExtension.AllOfKind(LaunchLoadKind.Strike).ToList();
        foreach (ThingDef load in strikeLoads)
            if (point.MadeFor(load)) return true;
        return false;
    }

    /// <summary>The bays of a thing made for strike loads: a boat's tubes, a silo's one. None for anything else.</summary>
    public static IEnumerable<IPhobosLaunchPoint> StrikeBays(Thing? thing)
    {
        if (thing is not ThingWithComps { Destroyed: false } holder) yield break;
        if (LaunchPoints.HullOf(holder) is { } hull)
        {
            foreach (IPhobosLaunchPoint tube in hull.LaunchPoints)
                if (TakesStrike(tube)) yield return tube;
            yield break;
        }
        foreach (ThingComp comp in holder.AllComps)
            if (comp is IPhobosLaunchPoint bay && TakesStrike(bay)) yield return bay;
    }

    /// <summary>How many bays of a thing were made for strike loads, sealed ones too: whether it is a thing of this kind at all.</summary>
    public static int Launchers(Thing? thing) => StrikeBays(thing).Count();

    /// <summary>How many of them count as launchers now (Framework 0.981.0; WM16 and WM19 in docs/development/strategic-submarine-world.md): loaded or not, but not a sealed one.
    /// It is what anyone who looks a thing over sees.</summary>
    public static int Counted(Thing? thing) => StrikeBays(thing).Count(static bay => bay.Bay is BayState.Open or BayState.Sealing);

    /// <summary>The longest reach of any missile a design's bays were made for. A cache, not saved: kept by design, for Defs do not change once the game is up.</summary>
    static readonly Dictionary<ThingDef, float> longestReach = new();

    /// <summary>The longest reach of any missile its bays were made for, in km, loaded or not and sealed or not (Framework 0.981.0); a decoy strikes nobody. 0 for a thing with none.</summary>
    public static float LongestReachKm(Thing thing)
    {
        if (longestReach.TryGetValue(thing.def, out float known)) return known;
        float most = 0f;
        foreach (IPhobosLaunchPoint bay in StrikeBays(thing))
            foreach (ThingDef item in PhobosLaunchLoadExtension.AllOfKind(LaunchLoadKind.Strike))
                if (PhobosLaunchLoadExtension.Of(item) is { } load && load.warhead != WarheadKind.Decoy && load.reachKm > most && bay.MadeFor(item)) most = load.reachKm;
        // One whose bays are not there yet is asked again.
        if (most > 0f) longestReach[thing.def] = most;
        return most;
    }

    /// <summary>
    /// What strike loads are aboard a thing that launches missiles, for whoever goes through it from end to end (Framework 0.974.0): in its bays, and in a boat's hold. A decoy
    /// carries nothing, so it is none; a warhead that bursts high is a nuclear one.
    /// </summary>
    public static LoadsKnown LoadsOf(Thing? thing)
    {
        if (thing is not ThingWithComps holder) return LoadsKnown.Unknown;
        LoadsKnown most = LoadsKnown.None;
        if (LaunchPoints.HullOf(holder) is { } hull)
            foreach (IPhobosLaunchPoint tube in hull.LaunchPoints) most = More(most, tube.Held);
        foreach (ThingComp comp in holder.AllComps)
            if (comp is IPhobosLaunchPoint bay) most = More(most, bay.Held);
        if (holder is Pawn { inventory: { } hold })
            foreach (Thing cargo in hold.innerContainer) most = More(most, cargo.def);
        return most;
    }

    static LoadsKnown More(LoadsKnown most, ThingDef? load) => load == null || PhobosLaunchLoadExtension.Of(load) is not { kind: LaunchLoadKind.Strike, warhead: not WarheadKind.Decoy } figures ? most
        : figures.warhead is WarheadKind.Nuclear or WarheadKind.HighBurst ? LoadsKnown.Nuclear
        : most == LoadsKnown.Nuclear ? most : LoadsKnown.Plain;

    /// <summary>The colony's things on a map that launch missiles, each with the bays that count: none for one whose bays are all sealed.</summary>
    public static List<(Thing Holder, int Launchers)> On(Map map)
    {
        var all = new List<(Thing, int)>();
        foreach (Thing silo in LaunchPoints.On(map).Select(static point => point.Owner).Distinct())
            if (silo.Faction == Faction.OfPlayer && Launchers(silo) > 0) all.Add((silo, Counted(silo)));
        foreach (Pawn hull in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            if (Launchers(hull) > 0) all.Add((hull, Counted(hull)));
        return all;
    }

    /// <summary>A power's boats with tubes that can take a strike missile, on a map or in a caravan.</summary>
    public static IEnumerable<Pawn> BoatsOf(Faction power)
    {
        foreach (Map map in Find.Maps)
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(power))
                if (LaunchPoints.HullOf(pawn) != null && Launchers(pawn) > 0) yield return pawn;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != power) continue;
            foreach (Pawn pawn in caravan.PawnsListForReading)
                if (LaunchPoints.HullOf(pawn) != null && Launchers(pawn) > 0) yield return pawn;
        }
    }

    /// <summary>Everything of a power's that launches missiles: its silos on every map, and its boats (Framework 0.973.0).</summary>
    public static IEnumerable<Thing> HeldBy(Faction power)
    {
        foreach (Map map in Find.Maps)
            foreach (Thing silo in LaunchPoints.On(map).Select(static point => point.Owner).Distinct())
                if (silo is Building && silo.Faction == power && Launchers(silo) > 0) yield return silo;
        foreach (Pawn boat in BoatsOf(power)) yield return boat;
    }

    // ---- Where it is ----

    /// <summary>Whether it is at sea (WM8): in a caravan on a tile of water, or on a map of open water that is nobody's home. Never at a berth, in a dock or at a port.</summary>
    public static bool AtSea(Thing thing)
    {
        if (thing.MapHeld is { } map) return !LiesAtHome(thing) && Water(map.Tile);
        return thing is Pawn pawn && pawn.GetCaravan() is { } caravan && Water(caravan.Tile);
    }

    static bool Water(PlanetTile tile) => tile.Valid && Find.WorldGrid[tile].WaterCovered;

    /// <summary>Whether it lies at a home of its owner's, where whoever knows of it finds it (WM4): a boat at her berth or in her dock, and any silo.</summary>
    public static bool LiesAtHome(Thing thing) =>
        thing.MapHeld is { } map && (thing is Building || HomeOf(thing.Faction, map));

    /// <summary>Whether a map is a home of this side's.</summary>
    public static bool HomeOf(Faction? side, Map map) => side == Faction.OfPlayer && map.IsPlayerHome || side != null && map.ParentFaction == side;

    // ---- What a side knows ----

    /// <summary>Whether a side knows that it exists now, by any way that tells so.</summary>
    public static bool Knows(Faction faction, Thing thing) => Any(faction, thing, static way => way.tellsOf || way.tellsWhere);

    /// <summary>Whether a side holds a fact now of where it is.</summary>
    public static bool KnowsWhere(Faction faction, Thing thing) => Any(faction, thing, static way => way.tellsWhere);

    static bool Any(Faction faction, Thing thing, System.Predicate<PhobosWayOfLearningDef> tells)
    {
        if (Kit is not { } kit) return false;
        Knower knower = Known.Of(faction);
        foreach (PhobosKnownFact fact in kit.About(Known.Of(thing)))
            if (fact.Knower == knower && PhobosWayOfLearningDef.Named(fact.way) is { } way && tells(way)) return true;
        return false;
    }

    /// <summary>Whether a side has found it (WM4): it knows where it is, or knows of it while it lies at home.</summary>
    public static bool Found(Faction faction, Thing thing) => ArmsKnowledgeRule.Found(Knows(faction, thing), KnowsWhere(faction, thing), LiesAtHome(thing));

    /// <summary>All a side knows of its launchers and loads; nothing but that it may exist where it has no lasting word of it. What they learned of its loads holds until a boat
    /// has lain at her own home again, where they may have been changed (Framework 0.974.0).</summary>
    public static ArmsWord WordOf(Faction faction, Thing thing) =>
        Kit?.Known(Known.Of(faction), Known.Of(thing), KnowledgeDefOf.PhobosFramework_WayArmsKnown) is { } fact ? AsOfNow(ArmsKnowledgeRule.Read(fact.detail), thing) : ArmsWord.Bare;

    static ArmsWord AsOfNow(ArmsWord word, Thing thing) =>
        word.LoadsTick == ArmsWord.NotKnown || LaunchPoints.HullOf(thing) is not { } hull ? word : ArmsKnowledgeRule.AsOf(word, hull.LastAtHome);

    /// <summary>
    /// Whom its owner can tell know of it, the latest first (WM5): each side once, by the newest way that showed itself. Never one that only listened or looked in
    /// silence.
    /// </summary>
    public static List<ToldOfArms> Told(Thing thing)
    {
        var told = new List<ToldOfArms>();
        if (Kit is not { } kit) return told;
        foreach (PhobosKnownFact fact in kit.About(Known.Of(thing)))
        {
            if (Known.FactionOf(fact) is not { defeated: false } faction || faction == thing.Faction) continue;
            ToldOfArms one;
            if (fact.way == KnowledgeDefOf.PhobosFramework_WayArmsKnown.defName)
            {
                ArmsWord word = AsOfNow(ArmsKnowledgeRule.Read(fact.detail), thing);
                if (!word.Told || PhobosWayOfLearningDef.Named(fact.from) is not { } by) continue;
                one = new ToldOfArms(faction, by, word.ToldTick, word);
            }
            // What was seen of her while she was built is known of her still (YD29).
            else if (PhobosWayOfLearningDef.Named(fact.way) is { tellsOf: true, tellsWhere: false } way && NoticedWorks.Told(fact)) one = new ToldOfArms(faction, way, fact.learned, ArmsWord.Bare);
            else continue;
            int at = told.FindIndex(each => each.Faction == faction);
            if (at < 0) told.Add(one);
            else if (one.Tick > told[at].Tick) told[at] = one;
        }
        told.Sort(static (a, b) => b.Tick.CompareTo(a.Tick));
        return told;
    }

    // ---- Learning ----

    /// <summary>Whether a faction is one that learns of such things at all: people with a memory of their own, not a passing band or beasts.</summary>
    static bool Learns(Faction faction) => !faction.temporary && !faction.Hidden && !faction.defeated && faction.def.humanlikeFaction;

    /// <summary>
    /// A side learns that it exists, for good, with what it learned of its bays and its loads. <paramref name="told"/>: the owner can tell. True when that is news to
    /// the owner: it could not tell before. Nothing happens for a thing that launches no missiles, or for its own side.
    /// </summary>
    public static bool Learn(Faction? faction, Thing? thing, PhobosWayOfLearningDef way, bool told, int launchers = ArmsWord.NotKnown, LoadsKnown loads = LoadsKnown.Unknown)
    {
        if (faction == null || thing?.Faction == null || faction == thing.Faction || !Learns(faction) || Kit is not { } kit || Launchers(thing) == 0) return false;
        Knower knower = Known.Of(faction);
        Subject subject = Known.Of(thing);
        PhobosWayOfLearningDef lasting = KnowledgeDefOf.PhobosFramework_WayArmsKnown;
        PhobosKnownFact? held = kit.Fact(knower, subject, lasting);
        ArmsWord before = held == null ? ArmsWord.Bare : ArmsKnowledgeRule.Read(held.detail);
        ArmsWord after = ArmsKnowledgeRule.Learn(before, Find.TickManager.TicksGame, launchers, loads, told);
        if (launchers >= 0) WorldMap.LauncherLimits.Counted(faction, thing, launchers);
        // Heard again by the hour: nothing new, nothing written.
        if (held != null && after == before) return false;
        kit.Note(knower, subject, lasting, Find.TickManager.TicksGame, KnowledgeRule.Never, ArmsKnowledgeRule.Detail(after), from: told ? way.defName : held?.from ?? "");
        if (Seen.Wants("framework.arms-known", thing, way.defName))
            Seen.Note("framework.arms-known", thing, faction.Name + (told ? ", told" : ", in silence"), way.defName,
                new[] { new KeyValuePair<string, double>("launchers", after.Launchers), new KeyValuePair<string, double>("told", told ? 1 : 0) });
        WorldMap.LauncherLimits.Learned(faction, thing);
        return told && !before.Told;
    }

    /// <summary>A side finds where it is by this way, for as long as the way lasts or until <paramref name="until"/>, and so that it exists. True as <see cref="Learn"/>.</summary>
    public static bool Locate(Faction? faction, Thing? thing, PhobosWayOfLearningDef way, bool told, int launchers = ArmsWord.NotKnown, int? until = null)
    {
        if (faction == null || thing?.Faction == null || faction == thing.Faction || !Learns(faction) || Kit is not { } kit || Launchers(thing) == 0) return false;
        kit.Note(Known.Of(faction), Known.Of(thing), way, Find.TickManager.TicksGame, until, new[] { thing.Tile.tileId });
        return Learn(faction, thing, way, told, launchers);
    }

    /// <summary>A listener at sea heard a vessel (<see cref="Sea.SeaFinding"/>): if she launches missiles, its side knows of her from then on. Silent, so never told.</summary>
    internal static void HeardAtSea(Sea.SeaHearing hearing, bool news)
    {
        if (news && hearing.Vessel.Thing is { } boat) Learn(hearing.Listener.Faction, boat, Sea.FrameworkSeaDefOf.PhobosFramework_WayHeardAtSea, told: false);
    }

    /// <summary>
    /// Raiders who got away from a map tell of what they saw there (WM2; <see cref="Operations.CarriedHome"/>): each launcher of the colony's that stood on it, unless it
    /// was a boat under water. The colony saw them go.
    /// </summary>
    internal static void CarriedHome(Faction faction, Map map)
    {
        foreach ((Thing thing, int bays) in On(map))
            if (LaunchPoints.HullOf(thing) is not { HiddenFromAbove: true }) Learn(faction, thing, KnowledgeDefOf.PhobosFramework_WayCarriedHome, told: true, bays);
    }

    /// <summary>It is gone for good: what anyone knew of it goes too.</summary>
    public static void Gone(Thing thing) => Kit?.ForgetAll(Known.Of(thing));

    // ---- A satellite's picture ----

    /// <summary>
    /// A camera above pictured a map (WM2, WM3): its owners learn of every launcher of the colony's it could make out, with its bays, and of where each boat among them
    /// lies, for <paramref name="lastsTicks"/>. A boat pictured there before and not in this picture is no longer known to be there: her berth is empty, or a roof is over
    /// it. <paramref name="told"/>: the colony knows of the satellite. The things that is news of to the colony.
    /// </summary>
    public static List<Thing> Pictured(Faction faction, Map map, int lastsTicks, bool told)
    {
        var news = new List<Thing>();
        if (Kit is not { } kit || !Learns(faction)) return news;
        PhobosWayOfLearningDef way = KnowledgeDefOf.PhobosFramework_WayPicturedAtHome;
        int now = Find.TickManager.TicksGame, seen = 0, hidden = 0;
        var boats = new HashSet<int>();
        foreach ((Thing thing, int bays) in On(map))
        {
            if (LaunchPoints.HullOf(thing) is { HiddenFromAbove: true } || !NoticedWorks.SeenFromAbove(thing))
            {
                hidden++;
                continue;
            }
            seen++;
            bool fresh = thing is Building ? Learn(faction, thing, way, told, bays) : Locate(faction, thing, way, told, bays, now + lastsTicks);
            if (thing is not Building) boats.Add(thing.thingIDNumber);
            if (fresh) news.Add(thing);
        }
        Knower knower = Known.Of(faction);
        int empty = kit.ForgetWhere(way, fact => fact.Knower == knower && fact.detail.Count > 0 && fact.detail[0] == map.Tile.tileId && !boats.Contains(fact.subject));
        string how = empty > 0 ? "empty berth" : seen > 0 ? "seen" : hidden > 0 ? "hidden" : "none";
        if (how != "none" && Seen.Wants("framework.arms-pictured", null, how))
            Seen.Note("framework.arms-pictured", null, faction.Name, how,
                new[] { new KeyValuePair<string, double>("seen", seen), new KeyValuePair<string, double>("hidden", hidden), new KeyValuePair<string, double>("emptied", empty) });
        WorldMap.LauncherLimits.Pictured(faction, map);
        return news;
    }
}
