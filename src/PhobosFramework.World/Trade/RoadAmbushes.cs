using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.Trade;

/// <summary>An attack on somebody's goods on the road, for the player to go to (Framework 0.555.0; MD17 #3, "rescue on the road").</summary>
/// <param name="Owner">The sender's name, as registered with <see cref="RoadAmbushes.Register"/>: it is told how it ended.</param>
/// <param name="Key">The sender's own number for it (an order).</param>
/// <param name="Couriers">Whose people carry the goods.</param>
/// <param name="Attackers">Who attacks them: hostile to the couriers and to the player (<see cref="RoadAmbushes.AttackersFor"/>).</param>
/// <param name="At">Where on the world it happens.</param>
/// <param name="People">How many couriers hold out.</param>
/// <param name="WindowTicks">How long they hold out: reach them before it ends, and the goods and the people can be saved.</param>
/// <param name="LateTicks">How long the place stays after that, with what the attackers left.</param>
/// <param name="LateShare">The share of the goods still there after the window, by count.</param>
/// <param name="Points">The attackers' strength, in raid points.</param>
public sealed record RoadAmbushNews(string Owner, int Key, Faction Couriers, Faction Attackers, PlanetTile At, int People, int WindowTicks, int LateTicks, float LateShare, float Points);

/// <summary>How an attack on the road ended, for its sender.</summary>
public enum RoadAmbushEnd
{
    /// <summary>The attackers were beaten while a courier still stood: what is handed back goes on, as the sender meant it to.</summary>
    Saved,

    /// <summary>Nobody came in time, or every courier fell: nothing is handed back. What lies there is the player's to take.</summary>
    Late,
}

/// <summary>
/// Attacks on goods on the road that the player can go to (Framework 0.555.0; docs/development/mail-and-data-connections.md, MD17 #3). Asks nothing of
/// who sends the goods or why: a sender makes one with <see cref="Make"/>, handing over the goods themselves, and is told how it ended by its
/// registered name, so nothing that cannot be saved is kept with a site. FD21's crash site is the pattern.
/// <para>Cost: nothing per tick. Each site looks every 250 ticks at its window, and on its map at who still stands. The map is the game's own,
/// made only when a caravan of the player's enters it. Saved: the site, its goods and its people.</para>
/// </summary>
public static class RoadAmbushes
{
    static readonly Dictionary<string, Action<int, RoadAmbushEnd, List<Thing>>> told = new();

    /// <summary>A sender says how it is told the end of an attack of its, by its key: how it ended and the goods handed back (empty when late).</summary>
    public static void Register(string owner, Action<int, RoadAmbushEnd, List<Thing>> ended) => told[owner] = ended;

    internal static void Tell(string owner, int key, RoadAmbushEnd end, List<Thing> back)
    {
        if (told.TryGetValue(owner, out Action<int, RoadAmbushEnd, List<Thing>>? ended)) ended(key, end, back);
    }

    /// <summary>Who attacks the couriers: the one named where it is hostile to both, else another such faction, or null where there is none.</summary>
    public static Faction? AttackersFor(Faction couriers, Faction? named)
    {
        static bool Fits(Faction? f, Faction couriers) => f is { defeated: false, IsPlayer: false, temporary: false } && f.def.humanlikeFaction && f != couriers
            && f.HostileTo(Faction.OfPlayer) && f.HostileTo(couriers) && !f.Hidden;
        if (Fits(named, couriers)) return named;
        return Find.FactionManager.AllFactionsListForReading.Where(f => Fits(f, couriers)).RandomElementWithFallback();
    }

    /// <summary>
    /// Puts the place on the world map, near <see cref="RoadAmbushNews.At"/>, the goods moved into it from <paramref name="goods"/>; null, with the goods
    /// left where they were, where there is no land to put it on. The sender tells the player of it.
    /// </summary>
    public static WorldObject_PhobosRoadAmbush? Make(RoadAmbushNews news, ThingOwner goods)
    {
        if (news.People <= 0 || !WorldPlaces.OnSurface(news.At)
            || !TileFinder.TryFindPassableTileWithTraversalDistance(news.At, 0, 1, out PlanetTile tile, static t => !Find.World.Impassable(t) && !Find.WorldObjects.AnyWorldObjectAt(t),
                ignoreFirstTilePassability: true, tileFinderMode: TileFinderMode.Near)) return null;
        var site = (WorldObject_PhobosRoadAmbush)SiteMaker.MakeSite(RoadAmbushDefOf.PhobosRoad_AmbushPart, tile, news.Couriers, ifHostileThenMustRemainHostile: false,
            worldObjectDef: RoadAmbushDefOf.PhobosRoad_Ambush);
        site.Set(news, goods);
        Find.WorldObjects.Add(site);
        return site;
    }
}

[DefOf]
public static class RoadAmbushDefOf
{
    public static WorldObjectDef PhobosRoad_Ambush = null!;
    public static SitePartDef PhobosRoad_AmbushPart = null!;
    public static HistoryEventDef PhobosRoad_Rescued = null!;

    static RoadAmbushDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RoadAmbushDefOf));
}

/// <summary>
/// The place itself. Within the window the couriers hold out there against the attackers, with the goods; a caravan of the player's that enters fights
/// beside them. Beaten off while a courier stands, the goods still on the ground go back to the sender. After the window the couriers are gone, and the
/// place keeps what the attackers left, guarded by some of them, for a few days.
/// </summary>
public sealed class WorldObject_PhobosRoadAmbush : Site
{
    const int LookTicks = 250;

    /// <summary>How far from the goods the attackers come in, in cells (authored).</summary>
    const int AttackersFrom = 22;

    /// <summary>The guards left after the window, as a share of the attackers' strength (authored).</summary>
    const float GuardShare = 0.5f;

    string owner = "";
    int key;
    Faction? attackers;
    int people;
    int windowEnds;
    int lateTicks;
    float lateShare;
    float points;
    bool late;
    bool ended;
    /// <summary>The goods while nobody has come: held by a holder of their own, since the game's place keeps its held things to itself.</summary>
    readonly GoodsHolder holder;
    ThingOwner<Thing> goods;
    List<Thing> onMap = new();
    List<Pawn> couriers = new();
    int nextLook;

    public WorldObject_PhobosRoadAmbush()
    {
        holder = new GoodsHolder(this);
        goods = new ThingOwner<Thing>(holder, oneStackOnly: false, LookMode.Deep);
    }

    sealed class GoodsHolder : IThingHolder
    {
        readonly WorldObject_PhobosRoadAmbush site;

        public GoodsHolder(WorldObject_PhobosRoadAmbush site) => this.site = site;

        public IThingHolder ParentHolder => site;

        public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

        public ThingOwner GetDirectlyHeldThings() => site.goods;
    }

    /// <summary>Whether the couriers still hold out: the window has not passed.</summary>
    public bool InWindow => !late;

    /// <summary>Ticks until the window ends.</summary>
    public int TicksLeft => Math.Max(0, windowEnds - Find.TickManager.TicksGame);

    public Faction? Attackers => attackers;

    internal void Set(RoadAmbushNews news, ThingOwner from)
    {
        (owner, key, attackers, people, lateTicks, lateShare, points) = (news.Owner, news.Key, news.Attackers, news.People, news.LateTicks, news.LateShare, news.Points);
        windowEnds = Find.TickManager.TicksGame + news.WindowTicks;
        from.TryTransferAllToContainer(goods, canMergeWithExistingStacks: false);
    }

    protected override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (Find.TickManager.TicksGame is var now && now < nextLook) return;
        nextLook = now + LookTicks;
        if (HasMap)
        {
            Look();
            return;
        }
        if (!late && now >= windowEnds) GoneLate();
    }

    /// <summary>The window passed with nobody there: the couriers are gone, the attackers took part of the goods, and the place stays a few days.</summary>
    void GoneLate()
    {
        late = true;
        foreach (Thing thing in goods.ToList())
        {
            int keep = GenMath.RoundRandom(thing.stackCount * lateShare);
            if (keep <= 0) thing.Destroy();
            else if (keep < thing.stackCount) thing.SplitOff(thing.stackCount - keep).Destroy();
        }
        GetComponent<TimeoutComp>()?.StartTimeout(lateTicks);
        End(RoadAmbushEnd.Late, new List<Thing>());
    }

    void End(RoadAmbushEnd end, List<Thing> back)
    {
        if (ended) return;
        ended = true;
        RoadAmbushes.Tell(owner, key, end, back);
        if (Seen.Wants("road.ambush-end", null, end.ToString())) Seen.Note("road.ambush-end", null, Faction?.Name + ": " + back.Count, end.ToString());
    }

    /// <summary>The map is being made: the couriers and the goods by them, and the attackers coming in; or, late, what the attackers left and their guards.</summary>
    internal void Arrive(Map map, IntVec3 at)
    {
        foreach (Thing thing in goods.ToList())
        {
            Thing taken = goods.Take(thing);
            if (!GenPlace.TryPlaceThing(taken, at, map, ThingPlaceMode.Near, out Thing placed)) continue;
            // Theirs while they hold out; the player's once nobody is left to claim it.
            placed.SetForbidden(!late, warnOnFail: false);
            onMap.Add(placed);
        }
        if (Faction != null && !late)
        {
            for (int i = 0; i < people; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(Faction.RandomPawnKind(), Faction, PawnGenerationContext.NonPlayer, map.Tile,
                    forceGenerateNewPawn: true, mustBeCapableOfViolence: true, canGeneratePawnRelations: false));
                if (!CellFinder.TryFindRandomCellNear(at, map, 5, c => c.Standable(map) && c.GetFirstPawn(map) == null, out IntVec3 cell)) cell = at;
                GenSpawn.Spawn(pawn, cell, map);
                couriers.Add(pawn);
            }
            if (couriers.Count > 0) LordMaker.MakeNewLord(Faction, new LordJob_DefendPoint(at, 6f, 8f, addFleeToil: false), map, couriers);
        }
        SpawnAttackers(map, at, late ? points * GuardShare : points);
        if (Seen.Wants("road.ambush-map", null, late ? "late" : "in time")) Seen.Note("road.ambush-map", couriers.FirstOrDefault(), couriers.Count + " of " + Faction?.Name, late ? "late" : "in time");
    }

    void SpawnAttackers(Map map, IntVec3 at, float strength)
    {
        if (attackers is not { defeated: false } by) return;
        var parms = new PawnGroupMakerParms
        {
            groupKind = PawnGroupKindDefOf.Combat, faction = by, tile = map.Tile, generateFightersOnly = true, dontUseSingleUseRocketLaunchers = true,
            points = Mathf.Max(strength, by.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat)),
        };
        List<Pawn> group = PawnGroupMakerUtility.GeneratePawns(parms).ToList();
        if (group.Count == 0) return;
        if (!CellFinder.TryFindRandomCellNear(at, map, AttackersFrom, c => c.Standable(map) && c.DistanceTo(at) > AttackersFrom * 0.6f, out IntVec3 from)) from = at;
        foreach (Pawn pawn in group)
        {
            if (!CellFinder.TryFindRandomCellNear(from, map, 4, c => c.Standable(map) && c.GetFirstPawn(map) == null, out IntVec3 cell)) cell = from;
            GenSpawn.Spawn(pawn, cell, map);
        }
        LordJob job = late ? new LordJob_DefendPoint(at, 8f, 12f) : new LordJob_AssaultColony(by, canKidnap: false, canTimeoutOrFlee: true, sappers: false, useAvoidGridSmart: false, canSteal: false);
        LordMaker.MakeNewLord(by, job, map, group);
    }

    /// <summary>On the map: once the attackers are beaten or gone, the goods go back with a courier who stands, or are the player's.</summary>
    void Look()
    {
        couriers.RemoveAll(static p => p == null || p.Dead || p.Destroyed);
        if (ended || attackers == null) return;
        bool attackersLeft = Map.mapPawns.SpawnedPawnsInFaction(attackers).Any(static p => !p.Downed && !p.IsPrisoner && !p.Dead);
        if (attackersLeft) return;
        List<Pawn> standing = couriers.Where(static p => p.Spawned && !p.Downed).ToList();
        if (standing.Count == 0 || late)
        {
            foreach (Thing thing in onMap) if (thing.Spawned) thing.SetForbidden(false, warnOnFail: false);
            End(RoadAmbushEnd.Late, new List<Thing>());
            return;
        }
        // Saved: what still lies here goes on with them. What the player already picked up stays the player's.
        var back = new List<Thing>();
        foreach (Thing thing in onMap)
            if (thing is { Spawned: true, Destroyed: false } && thing.Map == Map)
            {
                thing.DeSpawn();
                back.Add(thing);
            }
        onMap.Clear();
        foreach (Pawn pawn in standing) pawn.GetLord()?.RemovePawn(pawn);
        LordMaker.MakeNewLord(Faction, new LordJob_ExitMapBest(), Map, standing);
        GetComponent<TimeoutComp>()?.StartTimeout(GenDate.TicksPerHour);
        End(RoadAmbushEnd.Saved, back);
    }

    public override void Notify_MyMapAboutToBeRemoved()
    {
        // Left before it was over: nothing goes on.
        if (!ended) End(RoadAmbushEnd.Late, new List<Thing>());
        late = true;
        GetComponent<TimeoutComp>()?.StartTimeout(GenDate.TicksPerHour);
        base.Notify_MyMapAboutToBeRemoved();
    }

    public override void Destroy()
    {
        goods.ClearAndDestroyContents();
        base.Destroy();
    }

    /// <summary>What the player is told as they get there.</summary>
    internal string ArrivedText => late
        ? "PhobosRoad_AmbushArrivedLate".Translate((attackers?.Name ?? "?").Named("ATTACKERS"), (Faction?.Name ?? "?").Named("FACTION")).Resolve()
        : "PhobosRoad_AmbushArrived".Translate((Faction?.Name ?? "?").Named("FACTION"), (attackers?.Name ?? "?").Named("ATTACKERS")).Resolve();

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string more = late ? "PhobosRoad_AmbushInspectLate".Translate().Resolve()
            : "PhobosRoad_AmbushInspect".Translate((attackers?.Name ?? "?").Named("ATTACKERS"), TicksLeft.ToStringTicksToPeriod().Named("TIME")).Resolve();
        return text.NullOrEmpty() ? more : text + "\n" + more;
    }

    public override void GetChildHolders(List<IThingHolder> outChildren)
    {
        base.GetChildHolders(outChildren);
        outChildren.Add(holder);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref owner, "PhobosRoad_Owner", "");
        Scribe_Values.Look(ref key, "PhobosRoad_Key");
        Scribe_References.Look(ref attackers, "PhobosRoad_Attackers");
        Scribe_Values.Look(ref people, "PhobosRoad_People");
        Scribe_Values.Look(ref windowEnds, "PhobosRoad_WindowEnds");
        Scribe_Values.Look(ref lateTicks, "PhobosRoad_LateTicks");
        Scribe_Values.Look(ref lateShare, "PhobosRoad_LateShare");
        Scribe_Values.Look(ref points, "PhobosRoad_Points");
        Scribe_Values.Look(ref late, "PhobosRoad_Late");
        Scribe_Values.Look(ref ended, "PhobosRoad_Ended");
        Scribe_Deep.Look(ref goods, "PhobosRoad_Goods", holder);
        Scribe_Collections.Look(ref onMap, "PhobosRoad_OnMap", LookMode.Reference);
        Scribe_Collections.Look(ref couriers, "PhobosRoad_Couriers", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        goods ??= new ThingOwner<Thing>(holder, oneStackOnly: false, LookMode.Deep);
        onMap ??= new List<Thing>();
        onMap.RemoveAll(static t => t == null);
        couriers ??= new List<Pawn>();
        couriers.RemoveAll(static p => p == null);
    }
}

public sealed class SitePartWorker_PhobosRoadAmbush : SitePartWorker
{
    public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
    {
        base.GetArrivedLetterPart(map, out preferredLetterDef, out lookTargets);
        return (map.Parent as WorldObject_PhobosRoadAmbush)?.ArrivedText ?? def.arrivedLetter;
    }
}

/// <summary>The couriers and their goods near the middle of the map, and the attackers coming in.</summary>
public class GenStep_PhobosRoadAmbush : GenStep_Scatterer
{
    public override int SeedPart => 728113054;

    protected override bool CanScatterAt(IntVec3 c, Map map) => base.CanScatterAt(c, map) && c.Standable(map) && !c.Fogged(map) && !c.Roofed(map);

    protected override void ScatterAt(IntVec3 loc, Map map, GenStepParams parms, int count = 1)
    {
        (map.Parent as WorldObject_PhobosRoadAmbush)?.Arrive(map, loc);
        MapGenerator.SetVar("RectOfInterest", CellRect.CenteredOn(loc, 8, 8));
    }
}
