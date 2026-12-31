using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// Who sees that a works is running at one of the colony's homes, by its smoke or its light (Framework 0.1021.0, slice hm-s12.3;
/// docs/development/machines-and-chemistry/tall-things.md, HM420 to HM423): every other faction with a town, or people on the road, near enough to see it in
/// this light and this weather (<see cref="PlumeSightRule"/>). What they learn is one fact about the home, kept by the knowledge kit: that a works is running
/// there, and which one, once near. It ages and is forgotten.
/// <para><b>It only learns.</b> Nothing here aims, sizes, times, adds or cancels a raid (src/AGENTS.md, the storyteller rule; the owner's card).</para>
/// <para>Two simplifications: the land is taken as flat, and people on the road tell their own at once.</para>
/// <para>Cost: once a game hour, for each home where something shows: one distance for each town and each party on the road.</para>
/// </summary>
public static class SeenPlumes
{
    sealed class Eyes : IPhobosPlumeWatch
    {
        public string? InspectLine(IPhobosPlume plume) => SeenPlumes.InspectLine(plume);

        public float? CarriedTo(PlanetTile tile) => tile.Valid && WorldPlaces.OnSurface(tile) ? ((float)GroundSheets.WindFrom(tile) + 180f) % 360f : null;
    }

    internal static void Register() => Plumes.Watch = new Eyes();

    /// <summary>From how far a works is seen by a town's lookout, in km: by day and by night, as it works now, in clear weather.</summary>
    readonly record struct Reach(double Day, double Night)
    {
        public double Now(Map map) => map.skyManager.CurSkyGlow >= PlumeSightRule.DayFrom ? Day : Night;
    }

    static Reach ReachOf(IPhobosPlume plume, double eyeMetres)
    {
        double top = TallThings.Of(plume.Works), rise = plume.RiseMetres;
        return new Reach(PlumeSightRule.ReachKm(PlumeSightRule.DayMetres(top, rise), eyeMetres),
            PlumeSightRule.ReachKm(PlumeSightRule.NightMetres(top, plume.Shines, rise > 0, top >= BuildingLampRule.ObstructionFromMetres), eyeMetres));
    }

    /// <summary>Whether the weather over a home hides its smoke and its lights.</summary>
    static bool Hidden(Map map) => PlumeSightRule.Hidden(map.weatherManager.RainRate, map.weatherManager.SnowRate, map.weatherManager.CurWeatherAccuracyMultiplier);

    /// <summary>The other factions' towns and people on the road on this world, each with the height of its eyes, in metres.</summary>
    static IEnumerable<(Faction Faction, PlanetTile Tile, double Eyes)> Lookouts(PlanetTile home)
    {
        List<WorldObject> all = Find.WorldObjects.AllWorldObjects;
        for (int i = 0; i < all.Count; i++)
        {
            WorldObject each = all[i];
            if (each is not (Settlement or Caravan or WorldObject_PhobosRoadTraveller) || !Watches(each.Faction) || !WorldPlaces.SameLayer(each.Tile, home)) continue;
            yield return (each.Faction, each.Tile, each is Settlement ? SeaFinding.CoastEyeMetres : SeaFinding.DeckEyeMetres);
        }
    }

    static bool Watches(Faction? faction) => faction is { IsPlayer: false, defeated: false, Hidden: false, temporary: false } && faction.def.humanlikeFaction;

    /// <summary>The hourly look. <paramref name="asIfNearer"/>: for a dev action, as if every lookout stood that many km nearer, in clear weather. The number of factions to whom
    /// it is news.</summary>
    internal static int Hourly(double asIfNearer = 0)
    {
        int news = 0;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile) && Plumes.On(map).Count > 0 && (asIfNearer > 0 || !Hidden(map))) news += Look(map, asIfNearer);
        return news;
    }

    static int Look(Map map, double asIfNearer)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return 0;
        // The one seen from furthest off gives the home away; any of them, near enough, is made out for what it is.
        IPhobosPlume? best = null;
        double bestKm = 0;
        IReadOnlyList<IPhobosPlume> plumes = Plumes.On(map);
        for (int i = 0; i < plumes.Count; i++)
        {
            if (plumes[i].Works.Faction != Faction.OfPlayer) continue;
            double km = ReachOf(plumes[i], SeaFinding.CoastEyeMetres).Now(map);
            if (km > bestKm) (best, bestKm) = (plumes[i], km);
        }
        if (best == null) return 0;
        double roadKm = ReachOf(best, SeaFinding.DeckEyeMetres).Now(map);
        Dictionary<Faction, (bool Kind, double Km)>? saw = null;
        foreach ((Faction faction, PlanetTile tile, double eyes) in Lookouts(map.Tile))
        {
            double km = Math.Max(0, SeaFinding.MetresApart(tile, map.Tile) / 1000.0 - asIfNearer);
            (bool sees, bool kind) = PlumeSightRule.Sees(km, eyes == SeaFinding.CoastEyeMetres ? bestKm : roadKm);
            if (!sees) continue;
            saw ??= new Dictionary<Faction, (bool, double)>();
            saw[faction] = saw.TryGetValue(faction, out (bool Kind, double Km) had) ? (had.Kind || kind, Math.Min(had.Km, km)) : (kind, km);
        }
        if (saw == null) return 0;
        List<string>? told = null;
        List<int>? looks = null;
        foreach ((Faction faction, (bool kind, double km)) in saw)
        {
            if (kind) looks ??= Look(best);
            bool prized = AttackReasons.LivesByRaiding(faction) && PrizeShare(kit.Known(Known.Of(faction), Known.Of(map), KnowledgeDefOf.PhobosFramework_WayPlumeSeen)) > 0f;
            if (Learn(kit, faction, map, kind ? looks : null)) (told ??= new List<string>()).Add(faction.Name);
            if (!prized && kind) Prized(kit, faction, map, best.Works);
            string how = map.skyManager.CurSkyGlow >= PlumeSightRule.DayFrom ? "day" : "night";
            if (Seen.Wants("framework.plume-seen", best.Works, how))
                Seen.Note("framework.plume-seen", best.Works, faction.Name, how, new[]
                {
                    new KeyValuePair<string, double>("km", km), new KeyValuePair<string, double>("over", km - bestKm), new KeyValuePair<string, double>("kind", kind ? 1 : 0),
                });
        }
        if (told != null)
            Messages.Message("PhobosPlume_MsgSeen".Translate((map.Parent?.LabelCap ?? "").Named("HOME"), told.ToCommaList(useAnd: true).Named("LIST")).Resolve(), best.Works,
                MessageTypeDefOf.NeutralEvent, historical: true);
        return told?.Count ?? 0;
    }

    /// <summary>One faction learns that a works is running at a home; near, which one and how great (<see cref="Look"/>). What it once made out it keeps while the fact lasts.
    /// True for news.</summary>
    static bool Learn(GameComponent_PhobosKnowledge kit, Faction faction, Map map, List<int>? looks)
    {
        PhobosWayOfLearningDef way = KnowledgeDefOf.PhobosFramework_WayPlumeSeen;
        IEnumerable<int> known = looks ?? kit.Known(Known.Of(faction), Known.Of(map), way)?.detail ?? new List<int> { 0 };
        return kit.Note(Known.Of(faction), Known.Of(map), way, Find.TickManager.TicksGame, detail: known.ToList());
    }

    // ---- A great works as a prize (Framework 0.1034.0; HM485 in docs/development/machines-and-chemistry/works-grim-side.md; the owner's yes of 31 Dec 2026) ----

    /// <summary>The ground a machine or a tank covers, in cells, from which it is a large one to somebody far off [A]: a lime kiln's three by three.</summary>
    const int LargeCells = 9;

    /// <summary>The fewest large machines of a great works [A], and what those they saw must be worth, in silver: to be a prize at all, and to be a whole one [A, for the replay to set].</summary>
    public const int FewestLarge = 3;
    public const float WorksLeast = 2000f, WorksFull = 10000f;

    /// <summary>What eyes near enough make out of a works: which it is, what its large machines are worth, in silver, and how many they are. Only what stands in the open is seen: a machine under
    /// a roof is a shed like any other, and what a tank holds nobody sees from there.</summary>
    static List<int> Look(IPhobosPlume plume)
    {
        int large = 0;
        float silver = 0f;
        foreach (Thing machine in plume.Whole)
        {
            if (machine.def.size.Area < LargeCells || !NoticedWorks.InTheOpen(machine)) continue;
            large++;
            silver += machine.GetStatValue(StatDefOf.MarketValueIgnoreHp);
        }
        return new List<int> { plume.Works.thingIDNumber, (int)silver, large };
    }

    /// <summary>How much of a prize's strength a fact of this way gives a faction that lives by raiding: by how great a works they made out. 0 for one they only saw from far.</summary>
    public static float PrizeShare(KnownFact? fact) =>
        fact != null && fact.way == KnowledgeDefOf.PhobosFramework_WayPlumeSeen.defName && fact.detail.Count > 2
            ? AttackReasonRule.WorksShare(fact.detail[2], fact.detail[1], FewestLarge, WorksLeast, WorksFull) : 0f;

    /// <summary>Raiders who have just made out a great works: the colony is told once, as it can tell who is within sight.</summary>
    static void Prized(GameComponent_PhobosKnowledge kit, Faction faction, Map map, Thing works)
    {
        if (!AttackReasons.LivesByRaiding(faction) || kit.Known(Known.Of(faction), Known.Of(map), KnowledgeDefOf.PhobosFramework_WayPlumeSeen) is not { } fact) return;
        float share = PrizeShare(fact);
        if (share <= 0f) return;
        Messages.Message("PhobosPlume_MsgPrize".Translate(faction.NameColored.Named("FACTION"), (map.Parent?.LabelCap ?? "").Named("HOME")).Resolve(), works, MessageTypeDefOf.CautionInput, historical: true);
        if (Seen.Wants("framework.works-prized", works))
            Seen.Note("framework.works-prized", works, faction.Name, null, new[]
            {
                new KeyValuePair<string, double>("machines", fact.detail[2]), new KeyValuePair<string, double>("silver", fact.detail[1]), new KeyValuePair<string, double>("share", share),
            });
    }

    /// <summary>The works a fact of this way names, by its thing's number; 0 for one that only says that something runs there, and for a fact of any other way.</summary>
    public static int WorksSeen(KnownFact? fact) =>
        fact != null && fact.way == KnowledgeDefOf.PhobosFramework_WayPlumeSeen.defName && fact.detail.Count > 0 ? fact.detail[0] : 0;

    // ---- The pane ----

    /// <summary>From how far it is seen as it works now, by day and by night, and by how many towns; null while it shows nothing.</summary>
    static string? InspectLine(IPhobosPlume plume)
    {
        Thing works = plume.Works;
        if (works is not { Spawned: true } || works.Faction != Faction.OfPlayer || works.Map is not { IsPlayerHome: true } map || !WorldPlaces.OnSurface(map.Tile)) return null;
        Reach reach = ReachOf(plume, SeaFinding.CoastEyeMetres);
        if (reach is { Day: <= 0, Night: <= 0 }) return null;
        double most = Math.Max(reach.Day, reach.Night);
        string line = (reach.Night <= 0 ? "PhobosPlume_LineDay" : reach.Day <= 0 ? "PhobosPlume_LineNight" : "PhobosPlume_LineBoth")
            .Translate(reach.Day.ToString("0").Named("DAY"), reach.Night.ToString("0").Named("NIGHT")).Resolve();
        int towns = TownsWithin(map.Tile, most);
        string who = towns == 0 ? "PhobosPlume_NoTown".Translate().Resolve() : towns == 1 ? "PhobosPlume_OneTown".Translate().Resolve() : "PhobosPlume_Towns".Translate(towns.Named("COUNT")).Resolve();
        bool hidden = Hidden(map);
        if (Seen.Wants("framework.plume-line", works, hidden ? "hidden" : "clear"))
            Seen.Note("framework.plume-line", works, works.def.defName, hidden ? "hidden" : "clear", new[]
            {
                new KeyValuePair<string, double>("day", reach.Day), new KeyValuePair<string, double>("night", reach.Night), new KeyValuePair<string, double>("towns", towns),
            });
        return line + " " + who + (hidden ? " " + "PhobosPlume_Hidden".Translate().Resolve() : "");
    }

    static int countedTick = -1, counted;
    static (PlanetTile Tile, double Km) countedFor;

    /// <summary>How many other factions' towns stand within a distance; kept for a second, as a pane asks every frame.</summary>
    static int TownsWithin(PlanetTile home, double km)
    {
        int now = Find.TickManager.TicksGame;
        if (countedTick >= 0 && now >= countedTick && now - countedTick < 60 && countedFor == (home, km)) return counted;
        (countedTick, countedFor) = (now, (home, km));
        return counted = Lookouts(home).Count(each => each.Eyes == SeaFinding.CoastEyeMetres && SeaFinding.MetresApart(each.Tile, home) / 1000.0 <= km);
    }
}
