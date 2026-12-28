using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Incidents;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Framework.Skies;

/// <summary>A flight that came down (Framework 0.459.0).</summary>
/// <param name="Faction">Whose it was.</param>
/// <param name="At">Where it was hit.</param>
/// <param name="People">How many lived through it.</param>
/// <param name="Goods">What it carried; some of it is still there.</param>
/// <param name="Known">Somebody who was aboard and whom the player has met, among those people, or null.</param>
/// <param name="ShotBy">Who shot it down, where that is known: they may send people after it.</param>
/// <param name="StoryShare">The storyteller's share of a chance (<see cref="StoryMercy.Share"/>) as it was before this.</param>
public sealed record CrashNews(Faction Faction, PlanetTile At, int People, List<ThingDefCountClass>? Goods = null, Pawn? Known = null, Faction? ShotBy = null, float StoryShare = 1f);

[DefOf]
public static class CrashDefOf
{
    public static WorldObjectDef PhobosSky_CrashSite = null!;
    public static SitePartDef PhobosSky_CrashPart = null!;
    public static JobDef PhobosSky_CarryOut = null!;
    public static HistoryEventDef PhobosSky_Rescued = null!;
    public static ThingDef ShipChunk = null!;
    public static ThingDef Filth_Fuel = null!;
    public static ThingDef Filth_Ash = null!;

    static CrashDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(CrashDefOf));
}

/// <summary>
/// The place where somebody's flight came down, for the player to go to (Framework 0.459.0; docs/development/faction-dispatches.md, FD21: "the mirror"). It asks nothing of who sent it or why it fell,
/// so anything that flies may end in one: a dispatch, another faction's flight, an incident.
/// </summary>
public static class CrashSites
{
    /// <summary>How long their own people take to get there (authored).</summary>
    public const int OwnPeopleTicks = 4 * GenDate.TicksPerDay;

    /// <summary>How far from the hit it may come down, in tiles.</summary>
    const int NearTiles = 2;

    /// <summary>The chance that whoever shot it down sends people after it, before the storyteller's share (authored).</summary>
    const float HuntChance = 0.5f;

    /// <summary>Puts the place on the world map, or gives null where there is no land to come down on. Whoever asks tells the player of it.</summary>
    public static WorldObject_PhobosCrashSite? Make(CrashNews news)
    {
        if (news.People <= 0 || !WorldPlaces.OnSurface(news.At)
            || !TileFinder.TryFindPassableTileWithTraversalDistance(news.At, 0, NearTiles, out PlanetTile tile, static t => !Find.World.Impassable(t) && !Find.WorldObjects.AnyWorldObjectAt(t), ignoreFirstTilePassability: true,
                tileFinderMode: TileFinderMode.Near)) return null;
        var site = (WorldObject_PhobosCrashSite)SiteMaker.MakeSite(CrashDefOf.PhobosSky_CrashPart, tile, news.Faction, ifHostileThenMustRemainHostile: false, worldObjectDef: CrashDefOf.PhobosSky_CrashSite);
        site.Set(news, FrameworkMod.Settings.crashEnemies && news.ShotBy is { defeated: false } by && by.def.humanlikeFaction && by.HostileTo(Faction.OfPlayer) && by.HostileTo(news.Faction)
            && Rand.Chance(HuntChance * news.StoryShare) ? news.ShotBy : null);
        site.GetComponent<TimeoutComp>()?.StartTimeout(OwnPeopleTicks);
        Find.WorldObjects.Add(site);
        return site;
    }
}

/// <summary>
/// The place itself. Those who lived through it lie there; each is safe once they are treated, carried out or away, and their faction is grateful. If nobody goes, their own people fetch them.
/// </summary>
public sealed class WorldObject_PhobosCrashSite : Site
{
    /// <summary>What each of them is worth in goodwill (authored).</summary>
    const int GoodwillEach = 10;

    const int LookTicks = 250;

    /// <summary>How long after the player those who shot it down get there, in ticks (authored).</summary>
    static readonly IntRange HuntAfter = new((int)(1.5f * GenDate.TicksPerHour), 5 * GenDate.TicksPerHour);

    /// <summary>The strength of them, as a share of what the game would send against those who are there (authored).</summary>
    const float HuntPoints = 0.8f;

    int people;
    List<ThingDefCountClass> goods = new();
    Faction? hunters;
    int huntAt = -1;
    bool visited;
    List<Pawn> waiting = new();
    int nextLook;

    public bool Hunted => hunters != null;

    internal void Set(CrashNews news, Faction? hunters)
    {
        people = news.People;
        goods = news.Goods?.Where(static g => g?.thingDef != null && g.count > 0).Select(static g => new ThingDefCountClass(g.thingDef, g.count)).ToList() ?? new List<ThingDefCountClass>();
        this.hunters = hunters;
        if (news.Known is not { Dead: false, Destroyed: false, Discarded: false } known || !Find.WorldPawns.Contains(known)) return;
        Find.WorldPawns.RemovePawn(known);
        parts[0].things = new ThingOwner<Pawn>(parts[0], oneStackOnly: false);
        parts[0].things.TryAdd(known);
    }

    /// <summary>Whether this is one of those who still wait for help here.</summary>
    public bool Waits(Pawn pawn) => waiting.Contains(pawn);

    /// <summary>Those who lived through it, and what is left of what they carried, for the map that is being made.</summary>
    internal void Arrive(Map map, IntVec3 at)
    {
        visited = true;
        var found = new List<Pawn>();
        if (parts[0].things is { } held)
            foreach (Pawn pawn in held.OfType<Pawn>().ToList()) found.Add((Pawn)held.Take(pawn));
        while (found.Count < people && Faction != null)
        {
            PawnKindDef kind = Faction.RandomPawnKind();
            found.Add(PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction, PawnGenerationContext.NonPlayer, map.Tile, forceGenerateNewPawn: true, allowDead: false, allowDowned: false,
                canGeneratePawnRelations: false, mustBeCapableOfViolence: false)));
        }
        foreach (Pawn pawn in found)
        {
            // The game's own way with people who are found hurt: they wait for help, and don't bleed to death before it can come.
            HealthUtility.DamageUntilDowned(pawn, allowBleedingWounds: false);
            HealthUtility.DamageLegsUntilIncapableOfMoving(pawn, allowBleedingWounds: false);
            if (pawn.Dead) continue;
            if (!CellFinder.TryFindRandomCellNear(at, map, 7, c => c.Standable(map) && !c.Fogged(map) && c.GetFirstPawn(map) == null, out IntVec3 cell)) cell = at;
            GenSpawn.Spawn(pawn, cell, map);
            waiting.Add(pawn);
        }
        foreach (ThingDefCountClass good in goods) good.count = GenMath.RoundRandom(good.count * Rand.Range(0.5f, 0.9f));
        foreach (Thing thing in GameComponent_PhobosDispatches.Make(goods.Where(static g => g.count > 0).ToList()))
            if (GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near, out Thing placed)) placed.SetForbidden(false, warnOnFail: false);
        goods.Clear();
        Hold(map);
        if (hunters != null) huntAt = Find.TickManager.TicksGame + HuntAfter.RandomInRange;
        if (Seen.Wants("sky.crash-map")) Seen.Note("sky.crash-map", waiting.FirstOrDefault(), waiting.Count + " of " + Faction?.Name);
    }

    /// <summary>They are nobody's to take along by accident: with a purpose of their own a caravan leaves them, and who can walk again goes home.</summary>
    void Hold(Map map)
    {
        foreach (Pawn pawn in waiting)
            if (pawn.Spawned && pawn.Map == map && pawn.GetLord() == null && pawn.Faction == Faction) LordMaker.MakeNewLord(Faction, new LordJob_PhobosSurvivor(), map, new[] { pawn });
    }

    protected override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (!HasMap || Find.TickManager.TicksGame is var now && now < nextLook) return;
        nextLook = now + LookTicks;
        Look();
        Hold(Map);
        if (hunters is not { } by || now < huntAt) return;
        hunters = null;
        Hunt(by, Map);
    }

    void Look()
    {
        foreach (Pawn pawn in waiting.ToList())
        {
            if (pawn.Dead || pawn.Destroyed)
            {
                waiting.Remove(pawn);
                Messages.Message("PhobosSky_CrashDied".Translate(pawn.LabelShort.Named("PERSON"), (Faction?.Name ?? "").Named("FACTION")).Resolve(), new LookTargets(PositionOf(pawn)), MessageTypeDefOf.NegativeEvent);
            }
            else if (pawn.IsPrisoner || pawn.Faction != Faction) waiting.Remove(pawn);
            else if (!pawn.SpawnedOrAnyParentSpawned) Safe(pawn, "away");
            else if (!pawn.health.HasHediffsNeedingTend()) Safe(pawn, "treated");
        }
    }

    GlobalTargetInfo PositionOf(Pawn pawn) => pawn.Corpse is { Spawned: true } corpse ? corpse : new GlobalTargetInfo(Tile);

    /// <summary>One of them will live, thanks to the player.</summary>
    internal void Safe(Pawn pawn, string how)
    {
        if (!waiting.Remove(pawn) || Faction == null) return;
        Messages.Message("PhobosSky_CrashSafe".Translate(pawn.LabelShort.Named("PERSON"), Faction.Name.Named("FACTION")).Resolve(), pawn.SpawnedOrAnyParentSpawned ? new LookTargets(pawn) : new LookTargets(this),
            MessageTypeDefOf.PositiveEvent);
        FactionThanks.Give(Faction, GoodwillEach, CrashDefOf.PhobosSky_Rescued);
        Seen.Note("sky.crash-safe", pawn, pawn.LabelShort, how);
    }

    /// <summary>Those who shot it down come for who and what is left.</summary>
    static void Hunt(Faction by, Map map)
    {
        if (by.defeated || !by.HostileTo(Faction.OfPlayer)) return;
        var parms = new IncidentParms
        {
            target = map, faction = by, forced = true, raidStrategy = RaidStrategyDefOf.ImmediateAttack, raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn,
            points = UnityEngine.Mathf.Max(StorytellerUtility.DefaultThreatPointsNow(map) * HuntPoints, by.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat)),
        };
        if (!IncidentDefOf.RaidEnemy.Worker.TryExecute(parms)) return;
        StoryMercy.Note();
        Seen.Note("sky.crash-hunted", null, by.Name);
    }

    public override void Notify_MyMapAboutToBeRemoved()
    {
        Look();
        if (waiting.Count > 0)
        {
            Messages.Message("PhobosSky_CrashLeft".Translate((Faction?.Name ?? "").Named("FACTION"), waiting.Select(static p => p.LabelShort).ToCommaList(useAnd: true).Named("PEOPLE")).Resolve(), MessageTypeDefOf.NeutralEvent);
            waiting.Clear();
        }
        base.Notify_MyMapAboutToBeRemoved();
    }

    public override void Destroy()
    {
        if (!visited && Faction != null) Messages.Message("PhobosSky_CrashOver".Translate(Faction.Name.Named("FACTION"), WorldPlaces.Describe(Tile).Named("PLACE")).Resolve(), new LookTargets(new GlobalTargetInfo(Tile)), MessageTypeDefOf.NeutralEvent);
        base.Destroy();
    }

    /// <summary>What the player is told as they get there.</summary>
    internal string ArrivedText => "PhobosSky_CrashArrived".Translate((Faction?.Name ?? "").Named("FACTION")).Resolve() + (hunters == null ? "" : "\n\n" + "PhobosSky_CrashHunted".Translate(hunters.Name.Named("ENEMY")).Resolve());

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref people, "PhobosCrash_People");
        Scribe_Collections.Look(ref goods, "PhobosCrash_Goods", LookMode.Deep);
        Scribe_References.Look(ref hunters, "PhobosCrash_Hunters");
        Scribe_Values.Look(ref huntAt, "PhobosCrash_HuntAt", -1);
        Scribe_Values.Look(ref visited, "PhobosCrash_Visited");
        Scribe_Collections.Look(ref waiting, "PhobosCrash_Waiting", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        goods ??= new List<ThingDefCountClass>();
        goods.RemoveAll(static g => g?.thingDef == null);
        waiting ??= new List<Pawn>();
        waiting.RemoveAll(static p => p == null);
    }
}

/// <summary>Somebody who lived through it lies there until they can walk, and then goes home.</summary>
public sealed class LordJob_PhobosSurvivor : LordJob_ExitMapBest
{
    /// <summary>They are hurt to begin with, and falling again changes nothing.</summary>
    public override bool ShouldRemovePawn(Pawn p, PawnLostCondition reason) => reason != PawnLostCondition.Incapped;
}

public sealed class SitePartWorker_PhobosCrash : SitePartWorker
{
    public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
    {
        base.GetArrivedLetterPart(map, out preferredLetterDef, out lookTargets);
        return (map.Parent as WorldObject_PhobosCrashSite)?.ArrivedText ?? def.arrivedLetter;
    }
}

/// <summary>What is left of what came down, and those who lived through it, near the middle of the map.</summary>
public class GenStep_PhobosCrash : GenStep_Scatterer
{
    public override int SeedPart => 604418833;

    protected override bool CanScatterAt(IntVec3 c, Map map) => base.CanScatterAt(c, map) && c.Standable(map) && !c.Fogged(map) && !c.Roofed(map);

    protected override void ScatterAt(IntVec3 loc, Map map, GenStepParams parms, int count = 1)
    {
        Near(CrashDefOf.ShipChunk, 1, 3, loc, map);
        Near(ThingDefOf.ChunkSlagSteel, Rand.RangeInclusive(4, 7), 9, loc, map);
        Filth(CrashDefOf.Filth_Fuel, 8, 5, loc, map);
        Filth(CrashDefOf.Filth_Ash, 14, 8, loc, map);
        (map.Parent as WorldObject_PhobosCrashSite)?.Arrive(map, loc);
        MapGenerator.SetVar("RectOfInterest", CellRect.CenteredOn(loc, 6, 6));
    }

    static void Near(ThingDef def, int count, int radius, IntVec3 loc, Map map)
    {
        for (int i = 0; i < count; i++)
            if (CellFinder.TryFindRandomCellNear(loc, map, radius, c => GenAdj.OccupiedRect(c, Rot4.North, def.size).All(o => o.InBounds(map) && o.Standable(map) && o.GetEdifice(map) == null && o.GetFirstItem(map) == null), out IntVec3 cell))
                GenSpawn.Spawn(ThingMaker.MakeThing(def), cell, map);
    }

    static void Filth(ThingDef def, int count, int radius, IntVec3 loc, Map map)
    {
        for (int i = 0; i < count; i++)
            if (CellFinder.TryFindRandomCellNear(loc, map, radius, c => c.Standable(map), out IntVec3 cell)) FilthMaker.TryMakeFilth(cell, map, def);
    }
}

/// <summary>Carries one of them to the edge of the map, where their own people take them over. With a vehicle that has a stretcher rack they can go home with the player's people instead.</summary>
public sealed class JobDriver_PhobosCarryOut : JobDriver
{
    Pawn Survivor => (Pawn)TargetThingA;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(TargetA, job, errorOnFailed: errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.A).FailOn(() => !Survivor.Downed);
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell).FailOn(() => pawn.carryTracker.CarriedThing != Survivor);
        yield return Toils_General.Do(() =>
        {
            if (pawn.Map.Parent is not WorldObject_PhobosCrashSite site || pawn.carryTracker.CarriedThing is not Pawn carried) return;
            pawn.carryTracker.innerContainer.Remove(carried);
            carried.GetLord()?.Notify_PawnLost(carried, PawnLostCondition.ExitedMap);
            Find.WorldPawns.PassToWorld(carried);
            site.Safe(carried, "carried");
        });
    }
}

/// <summary>The order for it, on the menu of somebody who lies at such a place.</summary>
public sealed class FloatMenuOptionProvider_PhobosCarryOut : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;

    protected override bool AppliesInt(FloatMenuContext context) => context.map.Parent is WorldObject_PhobosCrashSite;

    protected override FloatMenuOption? GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
    {
        if (!clickedPawn.Downed || clickedPawn.MapHeld?.Parent is not WorldObject_PhobosCrashSite site || !site.Waits(clickedPawn)) return null;
        Pawn carrier = context.FirstSelectedPawn;
        string label = "PhobosSky_CarryOut".Translate(clickedPawn.LabelShort.Named("PERSON")).Resolve();
        if (!carrier.CanReserveAndReach(clickedPawn, PathEndMode.ClosestTouch, Danger.Deadly) || !RCellFinder.TryFindBestExitSpot(carrier, out IntVec3 edge))
            return new FloatMenuOption(label + ": " + "NoPath".Translate().CapitalizeFirst(), null);
        return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () =>
        {
            Job job = JobMaker.MakeJob(CrashDefOf.PhobosSky_CarryOut, clickedPawn, edge);
            job.count = 1;
            carrier.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }, MenuOptionPriority.High), carrier, clickedPawn);
    }
}
