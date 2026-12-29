using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Incidents;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.WorldMap;

[DefOf]
public static class RaidColumnDefOf
{
    public static WorldObjectDef PhobosRoad_RaidColumn = null!;
    public static WorldObjectDef PhobosRoad_RaidMet = null!;

    static RaidColumnDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RaidColumnDefOf));
}

/// <summary>
/// A held raid on the road (Framework 0.861.0; FA30, FA31, FA39 in docs/development/faction-attacks.md, slice fa-s5). While one of our warnings holds a
/// raid that will walk in from a town, it is a column on the world map, walking the last of its way to the colony and there when the raid is due. A
/// caravan of the player's stopped on its tile may attack it: <b>the held raid itself then comes on that tile's map</b>, through the game's own raid
/// worker, so every mod that adds to a raid (VehicleRaid's vehicles, from what its town has at home) adds to this one. Afterwards the raid is as
/// strong as those still standing: it goes on to the colony, later by the time the fight took, or turns back.
/// <para><b>The storyteller's choices stand</b> (src/AGENTS.md): when it comes, who sends it and how large it is are the raid's own. Only the
/// player's own fighting thins it, delays it or turns it back. A raid nobody warned of, one that comes by air or by pod, and one with no way
/// by land from its town make no column.</para>
/// <para>Behind "Enemies plan their raids". Cost: once per held raid, one search for a way (<see cref="RoadRoutes"/>); then one world object for the hours of the
/// hold, a few sums every 250 ticks.</para>
/// </summary>
public static class RaidColumns
{
    /// <summary>The side of the map a column is met on, in cells (authored [A]: room for vehicles, more than the game's 75 to 110 for an ambush).</summary>
    const int MapSize = 150;

    /// <summary>Tiles a day, at the pace of the game's own caravans on foot.</summary>
    const float TilesPerDay = (float)GenDate.TicksPerDay / CaravanTicksPerMoveUtility.DefaultTicksPerMove;

    /// <summary>How fast raiders on foot walk the world, in tiles an hour, day and night (Framework 0.865.0).</summary>
    public static float TilesPerHour => TilesPerDay / GenDate.HoursPerDay;

    static bool On => FrameworkMod.Settings.factionsPlanAttacks;

    /// <summary>True while a raid is coming on the map its column is met on: only vehicles that drive come with it (FA39). One call's scope, never saved.</summary>
    internal static bool Meeting { get; private set; }

    /// <summary>
    /// Whether a raid about to be held walks in from a town of its faction's with a way by land to the colony. Its faction, plan, way in and home are chosen now if
    /// nothing chose them yet, and stay with a raid that does; one that does not gets back what it came with.
    /// </summary>
    internal static bool Chosen(FiringIncident fi)
    {
        if (!On || fi?.def?.Worker is not IncidentWorker_RaidEnemy worker || fi.parms is not { quest: null, target: Map map } parms) return false;
        RaidChoices before = RaidChoices.Of(parms);
        Settlement? had = RaidHomes.Known(parms);
        int plan = AttackPlans.Of(parms)?.id ?? -1;
        if (RaidChoices.MakeNow(worker, parms) && parms.raidArrivalMode.walkIn && RaidHomes.For(parms) is { } home && WayFrom(home.Tile, map) != null) return true;
        if (before.PutBack(parms) && had != null && had.Faction == parms.faction)
        {
            RaidHomes.Keep(parms, had);
            AttackPlans.Relink(parms, plan);
        }
        return false;
    }

    /// <summary>
    /// The way a raid whose choices are made walks to the colony (Framework 0.865.0; RH11, slice fa-s10), from its town to the tile beside the colony, or null for one that
    /// does not walk in, has no town, or has no way by land. For a warning, so it does not ask whether columns are shown. It gives the raid its town where
    /// it had none: a caller who then holds nothing puts back what it chose (<see cref="RaidChoices"/>).
    /// </summary>
    public static List<PlanetTile>? WayOf(IncidentParms? parms) =>
        parms is { quest: null, target: Map map, raidArrivalMode.walkIn: true } && RaidHomes.For(parms) is { } home ? WayFrom(home.Tile, map) : null;

    /// <summary>The columns now on the road (Framework 0.865.0), for what looks along the ground. A walk along the few raids held.</summary>
    public static IEnumerable<WorldObject_PhobosRaidColumn> OnRoad() => GameComponent_PhobosRaidHolds.Current?.Columns() ?? Enumerable.Empty<WorldObject_PhobosRaidColumn>();

    /// <summary>The column a raid just held became (Framework 0.865.0), or null: for its letter to point at.</summary>
    public static WorldObject_PhobosRaidColumn? ColumnOf(FiringIncident fi) => GameComponent_PhobosRaidHolds.Current?.Find(fi)?.road as WorldObject_PhobosRaidColumn;

    /// <summary>
    /// The colony has heard whose the raiders on this column are (Framework 0.1004.0; docs/development/signals-intelligence-files.md, NR4), by its world object's number: they are named from now on.
    /// Whether that was news. Nothing else about the raid changes.
    /// </summary>
    public static bool NameKnown(int column)
    {
        if (GameComponent_PhobosRaidHolds.Current is not { } holds) return false;
        foreach (WorldObject_PhobosRaidColumn each in holds.Columns())
            if (each.ID == column && holds.At(each) is { known: false } raid) return raid.known = true;
        return false;
    }

    /// <summary>The way by land to the colony, up to the tile before it; null where there is none of two tiles or more.</summary>
    static List<PlanetTile>? WayFrom(PlanetTile from, Map map)
    {
        if (!WorldPlaces.OnSurface(from) || !WorldPlaces.SameLayer(from, map.Tile) || RoadRoutes.Between(from, map.Tile, pathfinder: false) is not { Count: > 2 } way) return null;
        return way.GetRange(0, way.Count - 1);
    }

    /// <summary>Puts a held raid's column on the world map, as far out as it walks in the time left. <paramref name="from"/>: where it was met, for one that goes on.</summary>
    internal static void SetOut(PhobosHeldRaid raid, PlanetTile? from = null)
    {
        if (raid.home is not { } home || raid.map is not { } map || raid.faction is not { } faction || WayFrom(from ?? home.Tile, map) is not { } way) return;
        float days = (raid.fireTick - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay;
        if (days <= 0f) return;
        // One that goes on starts where it was met; its pace is what brings it there in time.
        int steps = from != null ? way.Count - 1 : RaidColumnRule.Steps(TilesPerDay, days, way.Count - 1);
        if (WorldObjectMaker.MakeWorldObject(RaidColumnDefOf.PhobosRoad_RaidColumn) is not WorldObject_PhobosRaidColumn column) return;
        way = way.GetRange(way.Count - 1 - steps, steps + 1);
        column.SetFaction(faction);
        column.Tile = way[0];
        column.Set(home, null, way, steps / days, "raid", map.Parent.LabelCap);
        raid.road = column;
        Find.WorldObjects.Add(column);
        if (Seen.Wants("world.raid-column", null, from == null ? "set out" : "went on"))
            Seen.Note("world.raid-column", null, faction.Name + " from " + home.LabelCap + " to " + map.Parent.LabelCap, from == null ? "set out" : "went on",
                new[] { new KeyValuePair<string, double>("tiles", steps) });
    }

    /// <summary>Why this caravan cannot attack the column now, or null.</summary>
    internal static string? WhyNoMeeting(WorldObject_PhobosRaidColumn column, Caravan caravan)
    {
        if (RoadParties.WhyNoAttack(column, caravan) is { } why) return why;
        return Find.WorldObjects.AnyMapParentAt(column.Tile) || Current.Game.FindMap(column.Tile) != null ? "PhobosColumn_NoRoom".Translate().Resolve() : null;
    }

    /// <summary>The caravan falls on the column: the held raid comes here instead, on the map of this tile.</summary>
    internal static void Meet(WorldObject_PhobosRaidColumn column, Caravan caravan)
    {
        if (WhyNoMeeting(column, caravan) != null) return;
        LongEventHandler.QueueLongEvent(() => Fight(column, caravan), "GeneratingMapForNewEncounter", doAsynchronously: false, null);
    }

    static void Fight(WorldObject_PhobosRaidColumn column, Caravan caravan)
    {
        // Asked again: the raid may have come, or the caravan gone, since the button.
        if (caravan.Destroyed || column.Destroyed || WhyNoMeeting(column, caravan) != null || GameComponent_PhobosRaidHolds.Current?.At(column) is not { } raid
            || RaidHolds.TakeForMeeting(raid) is not { } firing) return;
        raid.metLeft = Math.Max(1, raid.fireTick - Find.TickManager.TicksGame);
        column.Destroy();
        Map map;
        WorldObject_PhobosColumnFight fight;
        try
        {
            map = CaravanIncidentUtility.GetOrGenerateMapForIncident(caravan, new IntVec3(MapSize, 1, MapSize), RaidColumnDefOf.PhobosRoad_RaidMet);
            fight = (WorldObject_PhobosColumnFight)map.Parent;
        }
        catch
        {
            // No map to meet it on: the raid comes to the colony as if nobody had met it.
            RaidHolds.PutBack(raid, firing);
            throw;
        }
        fight.SetFaction(raid.faction);
        raid.road = fight;
        raid.met = firing;
        MultipleCaravansCellFinder.FindStartingCellsFor2Groups(map, out IntVec3 ours, out IntVec3 theirs);
        CaravanEnterMapUtility.Enter(caravan, map, _ => CellFinder.RandomSpawnCellForPawnNear(ours, map), CaravanDropInventoryMode.DoNotDrop, draftColonists: true);
        Come(raid, firing, map, theirs);
        fight.Begin(map);
        Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
        if (Seen.Wants("world.raid-column-met", null, fight.WithVehicles ? "with vehicles" : "on foot"))
            Seen.Note("world.raid-column-met", null, raid.faction?.Name + ", " + raid.points.ToString("0") + " points", fight.WithVehicles ? "with vehicles" : "on foot",
                new[] { new KeyValuePair<string, double>("strength", fight.CameWith) });
    }

    /// <summary>
    /// The raid itself, on the map it is met on: a copy of its own choices with this map as its target. It walks in and attacks, whatever it had planned for
    /// the colony (a siege has nothing to besiege here). Its town, and the plan it became, go with it, so its losses are counted as any raid's.
    /// </summary>
    static void Come(PhobosHeldRaid raid, FiringIncident firing, Map map, IntVec3 at)
    {
        IncidentParms parms = firing.parms.ShallowCopy();
        parms.target = map;
        parms.spawnCenter = at;
        parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
        parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
        parms.attackTargets = null;
        parms.pawnGroups = null;
        parms.forced = true;
        RaidHomes.Keep(parms, raid.home);
        AttackPlans.Relink(parms, raid.plan);
        Meeting = true;
        try
        {
            firing.def.Worker.TryExecute(parms);
        }
        catch (Exception e)
        {
            // Another mod's part of a raid failed here: whoever is on the map fights, and with nobody there the raid goes on as it was.
            FrameworkMod.Logger.Error("A raid met on the road did not come as it should: " + e);
        }
        finally
        {
            Meeting = false;
        }
    }

    /// <summary>
    /// The fight on the road is over, or the player's people have left it: the raid goes on to the colony as strong as those still standing, or turns back
    /// (FA31), and the player is told which.
    /// </summary>
    internal static void Settled(WorldObject_PhobosColumnFight fight, float cameWith, float standing)
    {
        if (GameComponent_PhobosRaidHolds.Current is not { } holds || holds.At(fight) is not { met: { } firing } raid) return;
        if (raid.map is not { } map || !Find.Maps.Contains(map) || raid.faction is not { } faction)
        {
            holds.Remove(raid);
            return;
        }
        double left = RaidColumnRule.PointsLeft(raid.points, cameWith, standing);
        // Never more than it came with: a raid that small to begin with turns back only for what it lost.
        float least = Mathf.Min(raid.points, faction.def.MinPointsToGeneratePawnGroup(firing.parms.pawnGroupKind ?? PawnGroupKindDefOf.Combat));
        NamedArgument who = faction.Name.Named("FACTION"), colony = map.Parent.LabelCap.Named("COLONY");
        if (RaidColumnRule.TurnsBack(left, least) || !faction.HostileTo(Faction.OfPlayer))
        {
            holds.Remove(raid);
            AttackPlans.TurnedBack(raid.plan);
            Find.LetterStack.ReceiveLetter("PhobosColumn_TurnedBackLabel".Translate(), "PhobosColumn_TurnedBackText".Translate(who, colony), LetterDefOf.PositiveEvent,
                new LookTargets(map.Parent), faction);
            if (Seen.Wants("world.raid-column-end", null, "turned back")) Seen.Note("world.raid-column-end", null, faction.Name, "turned back");
            return;
        }
        float before = raid.points;
        raid.points = firing.parms.points = (float)left;
        RaidHolds.PutBack(raid, firing);
        SetOut(raid, fight.Tile);
        Find.LetterStack.ReceiveLetter("PhobosColumn_GoesOnLabel".Translate(), (left < before - 0.5 ? "PhobosColumn_GoesOnThinned" : "PhobosColumn_GoesOnWhole")
            .Translate(who, colony, raid.metLeft.ToStringTicksToPeriod().Named("TIME")), LetterDefOf.ThreatSmall, new LookTargets(raid.road ?? map.Parent), faction);
        if (Seen.Wants("world.raid-column-end", null, "went on"))
            Seen.Note("world.raid-column-end", null, faction.Name + ", " + before.ToString("0") + " to " + left.ToString("0") + " points", "went on",
                new[] { new KeyValuePair<string, double>("share", before > 0f ? left / before : 1.0) });
    }
}

/// <summary>
/// A held raid's column on its way (Framework 0.861.0; FA39): a party on the road that trades with nobody, waits for nobody, and leaves the map when its raid
/// comes or turns back. It is shown from the first, since a warning put it there, but only a warning that told whose raid it is names them (FA32); a caravan of
/// the player's beside it sees for itself. Its raid is found through the holds' saved record (<see cref="PhobosHeldRaid.road"/>); it saves nothing of its own.
/// </summary>
public sealed class WorldObject_PhobosRaidColumn : WorldObject_PhobosRoadTraveller
{
    const int LookTicks = 250;
    /// <summary>How near a caravan must be to see who they are, in tiles (authored [A]).</summary>
    const float SeenTiles = 1.5f;

    int nextLook, toldAt = -1;
    /// <summary>What the pane shows, looked up again every 250 ticks; never saved.</summary>
    int landVehicles, due = -1;
    bool known;

    protected override bool TakesVehicle => false;
    protected override bool Trades => false;
    protected override bool WaitsForCaravans => false;
    protected override bool StaysAtEnd => true;
    public override bool Shown => true;

    protected override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (Destroyed || Find.TickManager.TicksGame is var now && now < nextLook) return;
        nextLook = Find.TickManager.TicksGame + LookTicks;
        if (!Look()) Destroy();
    }

    /// <summary>Reads its raid again; false once there is none.</summary>
    bool Look()
    {
        if (GameComponent_PhobosRaidHolds.Current?.At(this) is not { } raid) return false;
        Caravan? here = null;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled) continue;
            if (!raid.known && WorldPlaces.TilesApart(caravan.Tile, Tile) <= SeenTiles) raid.known = true;
            if (caravan.Tile == Tile && !caravan.pather.Moving) here = caravan;
        }
        due = raid.fireTick;
        known = raid.known;
        landVehicles = known && from != null && RaidVehicles.MayBring(Faction) ? RoadParties.Vehicles?.LandAtHome(from) ?? 0 : 0;
        if (here != null && toldAt != Tile.tileId)
        {
            toldAt = Tile.tileId;
            Messages.Message("PhobosColumn_ReachedCaravan".Translate(LabelCap.Named("COLUMN"), here.LabelCap.Named("CARAVAN")), new LookTargets(here), MessageTypeDefOf.ThreatSmall);
        }
        return true;
    }

    protected override IEnumerable<Gizmo> MeetingGizmos(Caravan caravan)
    {
        if (!caravan.IsPlayerControlled) yield break;
        var attack = new Command_Action
        {
            defaultLabel = "PhobosRoad_PartyAttack".Translate(),
            defaultDesc = "PhobosColumn_AttackDesc".Translate(toName.Named("COLONY")),
            icon = RoadParties.AttackButton,
            action = () => RaidColumns.Meet(this, caravan),
        };
        if (RaidColumns.WhyNoMeeting(this, caravan) is { } why) attack.Disable(why);
        yield return attack;
    }

    /// <summary>Whether the player knows whose they are (Framework 0.865.0; FA32).</summary>
    public bool Known
    {
        get
        {
            Fresh();
            return known;
        }
    }

    /// <summary>Read at once when it is made or loaded, so its first pane is right.</summary>
    void Fresh()
    {
        if (due < 0) Look();
    }

    public override string Label
    {
        get
        {
            Fresh();
            return (known && Faction != null ? "PhobosColumn_Label".Translate(Faction.Name.Named("FACTION")) : "PhobosColumn_LabelUnknown".Translate()).Resolve();
        }
    }

    public override Material Material
    {
        get
        {
            Fresh();
            return MaterialPool.MatFrom(def.texture, ShaderDatabase.WorldOverlayTransparentLit, known && Faction != null ? Faction.Color : Color.gray, WorldMaterials.DynamicObjectRenderQueue);
        }
    }

    public override string GetInspectString()
    {
        Fresh();
        string time = Math.Max(0, due - Find.TickManager.TicksGame).ToStringTicksToPeriod();
        string text = (known ? "PhobosColumn_Panel".Translate(fromName.Named("FROM"), toName.Named("COLONY"), time.Named("TIME"))
            : "PhobosColumn_PanelUnknown".Translate(toName.Named("COLONY"), time.Named("TIME"))).Resolve();
        if (landVehicles > 0) text += "\n" + "PhobosColumn_Vehicles".Translate(landVehicles.Named("COUNT")).Resolve();
        return text + "\n" + "PhobosColumn_HowToMeet".Translate().Resolve();
    }
}

/// <summary>
/// The fight with a column (Framework 0.861.0; FA31): the game's own battlefield of an ambush, which keeps who came and how strong they were. When
/// nobody of theirs stands any more, or the player's people have left the map, the raid is settled by those still standing (<see cref="RaidColumns.Settled"/>). One downed,
/// dead, taken, fleeing or leaving no longer stands.
/// </summary>
public sealed class WorldObject_PhobosColumnFight : CaravansBattlefield
{
    const int LookTicks = 250;

    List<int> raiders = new();
    float cameWith;
    bool settled;
    int nextLook; // not saved: looked at again at once after a load

    /// <summary>How strong they were when they came, in the game's combat power.</summary>
    internal float CameWith => cameWith;

    /// <summary>Whether vehicles came with them; asked once, not saved.</summary>
    internal bool WithVehicles { get; private set; }

    static float Power(Pawn pawn) => Mathf.Max(1f, pawn.kindDef.combatPower);

    /// <summary>The raid has come: everyone of its faction on this new map is one of them.</summary>
    internal void Begin(Map map)
    {
        foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction))
        {
            raiders.Add(pawn.thingIDNumber);
            cameWith += Power(pawn);
            if (RoadParties.Vehicles?.IsVehicle(pawn) == true) WithVehicles = true;
        }
        // Nobody came (another mod stopped it): it went round, and goes on whole.
        if (raiders.Count == 0) Settle();
    }

    float Standing()
    {
        if (!HasMap || Faction == null) return 0f;
        float standing = 0f;
        foreach (Pawn pawn in Map.mapPawns.SpawnedPawnsInFaction(Faction))
            if (!pawn.Dead && !pawn.Downed && !pawn.IsPrisoner && pawn.MentalStateDef != MentalStateDefOf.PanicFlee && raiders.Contains(pawn.thingIDNumber)
                && pawn.GetLord() is { } group && group.CurLordToil is not LordToil_ExitMap) standing += Power(pawn);
        return standing;
    }

    void Settle()
    {
        if (settled) return;
        settled = true;
        RaidColumns.Settled(this, cameWith, Standing());
    }

    protected override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (settled || !HasMap || Find.TickManager.TicksGame is var now && now < nextLook) return;
        nextLook = Find.TickManager.TicksGame + LookTicks;
        if (Standing() <= 0f) Settle();
    }

    public override void Notify_MyMapAboutToBeRemoved()
    {
        Settle();
        base.Notify_MyMapAboutToBeRemoved();
    }

    public override void Destroy()
    {
        Settle();
        base.Destroy();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref raiders, "PhobosMet_Raiders", LookMode.Value);
        Scribe_Values.Look(ref cameWith, "PhobosMet_CameWith");
        Scribe_Values.Look(ref settled, "PhobosMet_Settled");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) raiders ??= new List<int>();
    }
}
