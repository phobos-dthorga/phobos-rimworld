using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Rooms;

/// <summary>
/// Rooms that close (Framework 0.703.0; RL1 to RL10 in docs/development/rooms-that-close.md): the one service that lifts a room's map into its
/// ledger, checks, and removes the map; and sets it all down again on a map made for it. Written from the game's gravship (lift with
/// <c>PreSwapMap</c> and <c>DeSpawn(DestroyMode.WillReplace)</c>, set down with <c>GenSpawn.Spawn</c> and <c>PostSwapMap</c>) as our own code,
/// since the game's calls stand down without Odyssey. Nothing here names a vehicle or a submarine; a host (<see cref="IPhobosRoomHost"/>)
/// makes the map and gives the orders.
/// <para>Cost: nothing while closed. Closing and opening each walk the room's things once.</para>
/// </summary>
public static class RoomLedgers
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Rooms");

    // ---- What closing does with a thing, and why a room may not close (RL2, RL5) ----

    /// <summary>What closing does with this thing (RL2).</summary>
    public static LiftChoice Choose(Thing thing) => RoomLedgerRule.Choose(new LiftFacts(
        IsMote: thing is Mote, IsSkyfaller: thing is Skyfaller, BroughtAlong: thing.def.bringAlongOnGravship,
        IsEthereal: thing.def.category == ThingCategory.Ethereal, IsBlueprintOrFrame: thing is Blueprint || thing is Frame, AtItsOwnCell: true));

    static HediffDef? labour, pushing;
    static bool birthsLooked;

    /// <summary>Whether this person is in labour, which holds a room open (RL5).</summary>
    internal static bool GivingBirth(Pawn pawn)
    {
        if (!ModsConfig.BiotechActive || pawn.health?.hediffSet == null) return false;
        if (!birthsLooked)
        {
            labour = DefDatabase<HediffDef>.GetNamedSilentFail("PregnancyLabor");
            pushing = DefDatabase<HediffDef>.GetNamedSilentFail("PregnancyLaborPushing");
            birthsLooked = true;
        }
        return (labour != null && pawn.health.hediffSet.HasHediff(labour)) || (pushing != null && pawn.health.hediffSet.HasHediff(pushing));
    }

    /// <summary>
    /// RL5's counts on a map, but for things that may not be lifted (none here: a room adds them itself): fires, hostiles who can still fight,
    /// mental breaks, operations and births. One count for rooms that close and places that rest (Framework 0.726.0), so both wait for the
    /// same things.
    /// </summary>
    public static CloseFacts Facts(Map map)
    {
        int hostiles = 0, breaks = 0, operations = 0, births = 0;
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (pawn.HostileTo(Faction.OfPlayer) && !pawn.Downed && !pawn.Dead) hostiles++;
            if (pawn.InMentalState) breaks++;
            if (pawn.CurJobDef == JobDefOf.DoBill && pawn.CurJob?.targetA.Thing is Pawn) operations++;
            if (GivingBirth(pawn)) births++;
        }
        return new CloseFacts(map.listerThings.ThingsOfDef(ThingDefOf.Fire).Count, hostiles, breaks, operations, births, Unliftable: 0);
    }

    /// <summary>Why the room open as this map may not close now, or null (RL5). Abandoning waits for nothing.</summary>
    public static string? CloseRefusal(Map map, bool abandoning = false)
    {
        if (abandoning) return null;
        Thing? unliftable = map.listerThings.AllThings.FirstOrDefault(static thing => Choose(thing) == LiftChoice.Refuse);
        // A worsening condition holds the room open (PE31, slice sub-pe-s6): nothing worsens or is tended while held.
        Pawn? worse = null;
        string? condition = null;
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if ((condition = Health.WorseningConditions.First(pawn)) == null) continue;
            worse = pawn;
            if (Seen.Wants("rooms.wait-worsening", pawn)) Seen.Note("rooms.wait-worsening", pawn, condition);
            break;
        }
        CloseFacts facts = Facts(map) with { Unliftable = unliftable == null ? 0 : 1, Worsening = worse == null ? 0 : 1 };
        return RoomLedgerRule.Wait(facts) switch
        {
            CloseWait.Fire => "PhobosRooms_WaitFire".Translate().Resolve(),
            CloseWait.Fight => "PhobosRooms_WaitFight".Translate().Resolve(),
            CloseWait.MentalBreak => "PhobosRooms_WaitMentalBreak".Translate().Resolve(),
            CloseWait.Operation => "PhobosRooms_WaitOperation".Translate().Resolve(),
            CloseWait.Birth => "PhobosRooms_WaitBirth".Translate().Resolve(),
            CloseWait.Worsening => "PhobosRooms_WaitWorsening".Translate(worse!.LabelShort.Named("PERSON"), condition.Named("CONDITION")).Resolve(),
            CloseWait.Unliftable => "PhobosRooms_WaitUnliftable".Translate(unliftable!.LabelShort.Named("THING")).Resolve(),
            _ => null,
        };
    }

    // ---- Closing (RL1 to RL4, RL7) ----

    /// <summary>
    /// Closes a room: lifts everything on its map into the ledger, with what the map held that is no thing; checks that every thing lifted is
    /// held and nothing liftable is left; and only then removes the map, when it is a pocket map. If the check fails, everything is set back
    /// where it was, the room stays open, and <paramref name="why"/> says so. <paramref name="planKey"/>: the plan the room is laid out from
    /// now (RL6); <paramref name="isFixed"/>: which things are the plan's own fixtures.
    /// </summary>
    public static bool TryClose(PhobosRoomLedger ledger, Map map, string planKey, Predicate<Thing>? isFixed, out string? why, bool abandoning = false)
    {
        why = CloseRefusal(map, abandoning);
        if (why != null) return false;
        if (ledger.Held.Count > 0)
        {
            // Something is still held from an opening that could not set it down (RL7): it stays, and the room's things join it.
            if (Logger.DebugEnabled) Logger.Debug($"closing {ledger.roomKey} of {ledger.hostId} with {ledger.Held.Count} still held");
        }
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
            if (pawn.carryTracker?.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out Thing _);

        List<Thing> lift = map.listerThings.AllThings.Where(static thing => Choose(thing) == LiftChoice.Lift).ToList();
        ledger.ClearLayers();
        WriteLayers(ledger, map);
        WriteMarks(ledger, map, lift);
        ledger.KeepCensus(Settling.Census.Of(lift));

        // Lift in the gravship's order: beds and items first, buildings last, so what hangs on a wall goes before the wall.
        lift.SortByDescending(SetDownOrder);
        foreach (Thing thing in lift) thing.PreSwapMap();
        var liftedIds = new List<int>(lift.Count);
        // Lifted off the map but refused by the ledger (fault-read 16 Dec 2026, A10): kept here, so a failed close can put them back too.
        var notHeld = new List<(Thing Thing, IntVec3 Cell, Rot4 Rotation)>();
        foreach (Thing thing in lift)
        {
            bool drafted = thing is Pawn { drafter.Drafted: true };
            IntVec3 stood = thing.Position;
            Rot4 facing = thing.Rotation;
            if (thing.Spawned) thing.DeSpawn(DestroyMode.WillReplace);
            if (thing is Pawn pawn) pawn.playerSettings?.Notify_MapRemoved(map);
            liftedIds.Add(thing.thingIDNumber);
            if (!ledger.Held.TryAdd(thing, canMergeWithExistingStacks: false))
            {
                notHeld.Add((thing, stood, facing));
                continue;
            }
            ledger.places.Add(new PhobosHeldPlace
            {
                thing = thing, x = thing.Position.x, z = thing.Position.z, rotation = thing.Rotation.AsInt, drafted = drafted,
                fixedPiece = isFixed?.Invoke(thing) ?? false,
            });
        }

        var heldIds = new HashSet<int>(ledger.Held.Select(static thing => thing.thingIDNumber));
        IEnumerable<int> stillThere = map.listerThings.AllThings.Where(static thing => Choose(thing) == LiftChoice.Lift).Select(static thing => thing.thingIDNumber);
        if (!RoomLedgerRule.NothingInNeither(liftedIds, heldIds, stillThere, out List<int> missing, out List<int> stray))
        {
            Logger.Warn($"room {ledger.roomKey} of {ledger.hostId} not closed: {missing.Count} lifted but not held, {stray.Count} left on the map; setting everything back");
            SetDownThings(ledger, map, bare: true);
            PutBack(notHeld, map);
            ledger.ClearLayers();
            why = "PhobosRooms_CheckFailed".Translate((missing.Count + stray.Count).Named("COUNT")).Resolve();
            return false;
        }

        Closed(ledger, map, planKey);
        return true;
    }

    /// <summary>The ledger holds the room now: written closed, and its pocket map removed.</summary>
    static void Closed(PhobosRoomLedger ledger, Map map, string? planKey)
    {
        ledger.closed = true;
        ledger.closedAt = GameNow.Ticks();
        ledger.planKey = planKey ?? "";
        ledger.heldCount = ledger.Held.Count;
        ledger.openMap = null;
        if (map.Parent is PocketMapParent) RemovePocketMap(map);
    }

    // ---- The forced close (LS6 in strategic-submarine-loss.md, Framework 0.880.0) ----

    /// <summary>
    /// Closes a room whose host is being lost, and never refuses: nothing waits, and a thing or a layer that throws stops nothing else. Everything a
    /// normal close lifts is lifted. What the ledger will not hold goes with the goods sent in (<see cref="PhobosRoomLedger.Stowage"/>), and what
    /// neither holds is <b>lost with the host</b>: destroyed, and named in the list this returns, so nothing is ever silently gone. A person nothing
    /// could hold is killed and named, never left on a map about to be removed. Fires go out with the map.
    /// </summary>
    public static List<string> ForceClose(PhobosRoomLedger ledger, Map map, string planKey, Predicate<Thing>? isFixed)
    {
        var lost = new List<string>();
        foreach (Thing fire in map.listerThings.ThingsOfDef(ThingDefOf.Fire).ToList()) Try("a fire", () => fire.Destroy(DestroyMode.Vanish));
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
            if (pawn.carryTracker?.CarriedThing != null) Try(pawn.LabelShort, () => pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out Thing _));
        List<Thing> lift = map.listerThings.AllThings.Where(static thing => Choose(thing) == LiftChoice.Lift).ToList();
        ledger.ClearLayers();
        Try("its floors and zones", () => WriteLayers(ledger, map));
        Try("its marks", () => WriteMarks(ledger, map, lift));
        Try("its census", () => ledger.KeepCensus(Settling.Census.Of(lift)));
        lift.SortByDescending(SetDownOrder);
        foreach (Thing thing in lift) Try(thing.LabelShort, thing.PreSwapMap);
        foreach (Thing thing in lift)
        {
            bool drafted = thing is Pawn { drafter.Drafted: true };
            IntVec3 stood = thing.Position;
            int facing = thing.Rotation.AsInt;
            Try(thing.LabelShort, () =>
            {
                if (thing.Spawned) thing.DeSpawn(DestroyMode.WillReplace);
                if (thing is Pawn pawn) pawn.playerSettings?.Notify_MapRemoved(map);
            });
            if (thing.Spawned || thing.Destroyed) continue;
            bool held = false;
            Try(thing.LabelShort, () => held = ledger.Held.TryAdd(thing, canMergeWithExistingStacks: false));
            if (held) ledger.places.Add(new PhobosHeldPlace { thing = thing, x = stood.x, z = stood.z, rotation = facing, drafted = drafted, fixedPiece = isFixed?.Invoke(thing) ?? false });
            else Try(thing.LabelShort, () => ledger.Stowage.Things.TryAdd(thing, canMergeWithExistingStacks: false));
        }

        var kept = new HashSet<int>(ledger.Held.Concat(ledger.Stowage.Things).Select(static thing => thing.thingIDNumber));
        List<Thing> there = map.listerThings.AllThings.Where(static thing => Choose(thing) != LiftChoice.Leave).ToList();
        // A thing destroyed on its way off (a frame, a filth) is no loss of the player's to name; whoever and whatever still is, is.
        Dictionary<int, Thing> known = lift.Where(static thing => !thing.Destroyed).Concat(there).GroupBy(static thing => thing.thingIDNumber).ToDictionary(static same => same.Key, static same => same.First());
        foreach (int id in RoomLedgerRule.LostWithHost(lift.Select(static thing => thing.thingIDNumber), kept, there.Select(static thing => thing.thingIDNumber)))
        {
            if (!known.TryGetValue(id, out Thing? thing)) continue;
            lost.Add(thing.LabelShort);
            Logger.Warn($"room {ledger.roomKey} of {ledger.hostId}, closed by force: {thing.LabelShort} could not be held, and is lost with it");
            Try(thing.LabelShort, () =>
            {
                if (thing is Pawn { Dead: false } pawn) pawn.Kill(null);
                else if (!thing.Destroyed) thing.Destroy(DestroyMode.Vanish);
            });
        }
        Closed(ledger, map, planKey);
        if (Seen.Wants("rooms.force-closed", ledger.host?.RoomHost, lost.Count == 0 ? "whole" : "with losses"))
            Seen.Note("rooms.force-closed", ledger.host?.RoomHost, $"{ledger.roomKey}: {ledger.Held.Count} held, {lost.Count} lost", lost.Count == 0 ? "whole" : "with losses", new[]
            {
                new KeyValuePair<string, double>("held", ledger.Held.Count), new KeyValuePair<string, double>("lost", lost.Count),
                // What is neither held nor gone for good and named: always none, or something was silently lost.
                new KeyValuePair<string, double>("neither", lift.Count(thing => thing is not Pawn { Dead: true } && !thing.Destroyed && !kept.Contains(thing.thingIDNumber))),
            });
        return lost;

        void Try(string what, Action act)
        {
            try { act(); }
            catch (Exception error) { Logger.Error($"room {ledger.roomKey} of {ledger.hostId}, closed by force: {what}: {error}"); }
        }
    }

    /// <summary>
    /// Puts someone or something into a closed room at a cell, as if it had been there when the room closed (LS7: whoever sat at a lost hull's
    /// controls). It leaves whatever held it. False if the ledger will not hold it; it is then held by nothing, for the caller to deal with.
    /// </summary>
    public static bool PutIn(PhobosRoomLedger ledger, Thing thing, IntVec3 cell)
    {
        if (thing.Spawned) thing.DeSpawn(DestroyMode.WillReplace);
        thing.holdingOwner?.Remove(thing);
        if (!ledger.Held.TryAdd(thing, canMergeWithExistingStacks: false)) return false;
        ledger.places.Add(new PhobosHeldPlace { thing = thing, x = cell.x, z = cell.z, rotation = thing.Rotation.AsInt });
        ledger.heldCount = ledger.Held.Count;
        return true;
    }

    /// <summary>Takes someone out of a closed room, to be set down elsewhere by the caller.</summary>
    public static void TakeOut(PhobosRoomLedger ledger, Thing thing)
    {
        ledger.Held.Remove(thing);
        ledger.places.RemoveAll(place => place.thing == thing);
        ledger.heldCount = ledger.Held.Count;
    }

    /// <summary>A room never opened, or open no more with nothing written, becomes a closed one that holds nothing: opened later, it is laid out from
    /// its plan and whoever was put in it set down there (RL6's way for a changed plan).</summary>
    public static void CloseEmpty(PhobosRoomLedger ledger)
    {
        if (ledger.closed || ledger.IsOpen) return;
        ledger.closed = true;
        ledger.closedAt = GameNow.Ticks();
        ledger.planKey = "";
        ledger.heldCount = ledger.Held.Count;
    }

    /// <summary>After harm to what a closed room holds: a thing destroyed leaves the ledger; a body takes the place of the one who died there.</summary>
    public static void Tidy(PhobosRoomLedger ledger)
    {
        for (int i = ledger.places.Count - 1; i >= 0; i--)
        {
            PhobosHeldPlace place = ledger.places[i];
            if (place.thing is Pawn { Dead: true } dead && dead.Corpse is { } body && ledger.Held.Contains(body)) place.thing = body;
            else if (place.thing is { Destroyed: true }) ledger.places.RemoveAt(i);
        }
    }

    /// <summary>A failed close: what the ledger refused goes back where it stood, or nearby (A10).</summary>
    static void PutBack(List<(Thing Thing, IntVec3 Cell, Rot4 Rotation)> notHeld, Map map)
    {
        foreach ((Thing thing, IntVec3 cell, Rot4 rotation) in notHeld)
        {
            if (thing.Spawned || thing.Destroyed) continue;
            if (thing.def.category == ThingCategory.Item) GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Near);
            else GenSpawn.Spawn(thing, cell, map, rotation, WipeMode.VanishOrMoveAside);
            if (thing.Spawned) thing.PostSwapMap();
            else Logger.Warn($"{thing.LabelShort} could not be put back after a failed close");
        }
    }

    /// <summary>Removes a pocket map the game's way, keeping the world view the player had (as the cabins do).</summary>
    public static void RemovePocketMap(Map map)
    {
        WorldRenderMode wanted = Find.World.renderer.wantedMode;
        PocketMapUtility.DestroyPocketMap(map);
        Find.World.renderer.wantedMode = wanted;
    }

    static int SetDownOrder(Thing thing) => RoomLedgerRule.SetDownOrder(thing is Building_Bed, thing.def.building?.isAttachment ?? false,
        thing.def.category == ThingCategory.Item, thing.def.gravshipSpawnPriority);

    /// <summary>Floors, foundations, roofs, colours, gases and closed rooms' temperatures, as layers over the whole map (RL3).</summary>
    static void WriteLayers(PhobosRoomLedger ledger, Map map)
    {
        ledger.width = map.Size.x;
        ledger.length = map.Size.z;
        var rooms = new HashSet<Room>();
        foreach (IntVec3 cell in map.AllCells.OrderBy(static c => RoomLedgerRule.Pack(c.x, c.z)))
        {
            ledger.terrain.Add(ledger.PaletteIndex(map.terrainGrid.TopTerrainAt(cell)));
            ledger.foundation.Add(ledger.PaletteIndex(map.terrainGrid.FoundationAt(cell)));
            ledger.roof.Add(ledger.PaletteIndex(map.roofGrid.RoofAt(cell)));
            ledger.colour.Add(ledger.PaletteIndex(map.terrainGrid.ColorAt(cell)));
            uint gas = map.gasGrid.GetDirect(cell);
            int packed = RoomLedgerRule.Pack(cell.x, cell.z);
            if (gas != 0)
            {
                ledger.gases.Add(packed);
                ledger.gases.Add(unchecked((int)gas));
            }
            if (cell.GetRoom(map) is { UsesOutdoorTemperature: false } room && rooms.Add(room))
            {
                ledger.temperatures.Add(packed);
                ledger.temperatures.Add((int)Math.Round(room.Temperature * 100f));
            }
            // Cell designations only (fault-read 16 Dec 2026, A1): the game's list for a cell also holds those on the things standing there,
            // which WriteMarks keeps on their things. Set down on a bare cell, one of those made the game throw part-way through opening.
            foreach (Designation designation in map.designationManager.AllDesignationsAt(cell))
                if (IsCellDesignation(designation.def))
                    ledger.marks.Add(new PhobosHeldMark { kind = "designation", cell = packed, designation = designation.def });
        }
        foreach (Zone zone in map.zoneManager.AllZones)
        {
            var held = new PhobosHeldZone { label = zone.label ?? "", color = zone.color, hidden = zone.Hidden, cells = zone.Cells.Select(static c => RoomLedgerRule.Pack(c.x, c.z)).ToList() };
            if (zone is Zone_Stockpile stockpile)
            {
                held.kind = "stockpile";
                held.settings = new StorageSettings();
                held.settings.CopyFrom(stockpile.settings);
            }
            else if (zone is Zone_Growing growing)
            {
                held.kind = "growing";
                held.plantDef = growing.GetPlantDefToGrow();
                held.allowSow = growing.allowSow;
                held.allowCut = growing.allowCut;
            }
            else continue;
            ledger.zones.Add(held);
        }
        foreach (Area area in map.areaManager.AllAreas)
        {
            string? kind = area switch
            {
                Area_Home => "home", Area_BuildRoof => "buildRoof", Area_NoRoof => "noRoof", Area_SnowOrSandClear => "snowClear",
                Area_PollutionClear => "pollutionClear", Area_Allowed => "allowed", _ => null,
            };
            if (kind == null) continue;
            List<int> cells = area.ActiveCells.Select(static c => RoomLedgerRule.Pack(c.x, c.z)).ToList();
            if (cells.Count == 0 && kind != "allowed") continue;
            ledger.zones.Add(new PhobosHeldZone { kind = kind, label = area.RenamableLabel ?? "", color = area.Color, cells = cells });
        }
    }

    /// <summary>Storage groups, bills that store to the room's stockpiles, power switches and designations on things (RL3).</summary>
    static void WriteMarks(PhobosRoomLedger ledger, Map map, List<Thing> lift)
    {
        var lifted = new HashSet<Thing>(lift);
        foreach (StorageGroup group in map.storageGroups.StorageGroupsForReading.ToList())
        {
            var held = new PhobosHeldZone { kind = "storageGroup", label = group.RenamableLabel ?? "", settings = new StorageSettings() };
            held.settings.CopyFrom(group.GetStoreSettings());
            foreach (IStorageGroupMember member in group.members.ToList())
            {
                if (member is not Thing thing || !lifted.Contains(thing)) continue;
                held.members.Add(thing);
            }
            if (held.members.Count == 0) continue;
            ledger.zones.Add(held);
            foreach (Thing member in held.members) ((IStorageGroupMember)member).SetStorageGroup(null);
        }
        foreach (Thing thing in lift)
        {
            if (thing is IBillGiver { BillStack: { } bills })
            {
                for (int index = 0; index < bills.Count; index++)
                {
                    Bill bill = bills[index];
                    // A bill pointing at a stockpile or a group of this map would name something gone once the map is removed: its name is kept,
                    // the bill set to the best stockpile, and the name matched again on opening, as the gravship does (UpdateBillDestinations).
                    if (StoreName(bill.GetSlotGroup()) is { } store)
                    {
                        ledger.marks.Add(new PhobosHeldMark { kind = "bill", thing = thing, index = index, text = store });
                        bill.SetStoreMode(BillStoreModeDefOf.BestStockpile);
                    }
                    if (bill is Bill_Production production && StoreName(production.GetIncludeSlotGroup()) is { } counted)
                    {
                        ledger.marks.Add(new PhobosHeldMark { kind = "billCount", thing = thing, index = index, text = counted });
                        production.SetIncludeGroup(null);
                    }
                }
            }
            if (thing.TryGetComp<CompPowerTrader>() is { } power) ledger.marks.Add(new PhobosHeldMark { kind = "power", thing = thing, on = power.PowerOn });
            foreach (Designation designation in map.designationManager.AllDesignationsOn(thing))
                ledger.marks.Add(new PhobosHeldMark { kind = "designation", thing = thing, designation = designation.def });
        }

        string? StoreName(ISlotGroup? group) => group switch
        {
            StorageGroup storage when storage.Map == map => storage.RenamableLabel,
            SlotGroup { parent: Zone_Stockpile zone } when zone.Map == map => zone.RenamableLabel,
            _ => null,
        };
    }

    // ---- Opening (RL6, RL7) ----

    /// <summary>
    /// Sets a closed room down on a map made for it. <paramref name="bare"/>: the map was made bare because the room opens under the plan it
    /// closed under (<see cref="RoomLedgerRule.OpensBare"/>), so floors, roofs, zones and areas come back as well and the plan's fixtures with
    /// them; otherwise only the free things and the people are set down. A thing that no longer fits is packed and set down nearby where it can
    /// be; one that cannot stays held and is named in a message (RL7). The number still held.
    /// </summary>
    public static int Open(PhobosRoomLedger ledger, Map map, bool bare)
    {
        // Opening always runs to its end (fault-read 16 Dec 2026, A1): a layer, a thing or a mark that throws is named in the log and passed
        // over, so the ledger never stays closed with half its room set down on an open map. What could not be set down stays held (RL7).
        if (bare)
        {
            try { SetDownLayers(ledger, map); }
            catch (Exception error) { Logger.Error($"room {ledger.roomKey} of {ledger.hostId}: its floors, zones or marks were not all set down: {error}"); }
        }
        // Its people's minds by the hours closed (slice sub-pe-s3): read before its things are set down, settled once they stand on the map.
        Settling.MindLines.RoomMinds minds = ReadMinds(ledger);
        int kept = SetDownThings(ledger, map, bare);
        SettleMinds(ledger, minds);
        ledger.ClearLayers();
        ledger.closed = false;
        ledger.openMap = map;
        ledger.heldCount = ledger.Held.Count;
        // Goods sent in while it was closed (RL12) go to its stores: a stockpile or shelf cell that takes them, else its middle.
        SetDownStowed(ledger.Stowage, map);
        if (kept > 0)
            Messages.Message("PhobosRooms_KeptHeld".Translate(kept.Named("COUNT"), string.Join(", ", ledger.Held.Select(static thing => thing.LabelShort)).Named("THINGS")),
                new LookTargets(map.Center, map), MessageTypeDefOf.CautionInput, historical: false);
        return kept;
    }

    static Settling.MindLines.RoomMinds ReadMinds(PhobosRoomLedger ledger)
    {
        try { return Settling.MindLines.Read(ledger); }
        catch (Exception error)
        {
            Logger.Error($"room {ledger.roomKey} of {ledger.hostId}: its people's minds were not read, and wait: {error}");
            return new Settling.MindLines.RoomMinds(new List<Pawn>(), 0, 0, -1, default);
        }
    }

    /// <summary>Settles the minds read at opening, by the hours closed; a fault is named in the log and the minds wait, as before the line.</summary>
    static void SettleMinds(PhobosRoomLedger ledger, Settling.MindLines.RoomMinds minds)
    {
        try
        {
            if (Settling.MindLines.Room(minds, GameNow.Ticks()) is not { } report) return;
            if (Logger.DebugEnabled) Logger.Debug($"room {ledger.roomKey} of {ledger.hostId} minds settled: {Settling.MindLines.Describe(report)}");
            Thing? host = ledger.host?.RoomHost;
            string variant = report.sections < 0 ? "no-bill" : report.sections >= WatchBillRule.Sections ? "full" : "short";
            if (Seen.Wants("rooms.minds-settled", host, variant))
                Seen.Note("rooms.minds-settled", host, Settling.MindLines.Describe(report), variant, new[]
                {
                    new KeyValuePair<string, double>("people", report.people), new KeyValuePair<string, double>("sleepHours", report.sleepHours),
                    new KeyValuePair<string, double>("kinds", report.kinds),
                });
        }
        catch (Exception error) { Logger.Error($"room {ledger.roomKey} of {ledger.hostId}: its people's minds were not settled: {error}"); }
    }

    static IntVec3 Cell(int packed)
    {
        (int x, int z) = RoomLedgerRule.Unpack(packed);
        return new IntVec3(x, 0, z);
    }

    static void SetDownLayers(PhobosRoomLedger ledger, Map map)
    {
        if (ledger.width == map.Size.x && ledger.length == map.Size.z)
        {
            int index = 0;
            foreach (IntVec3 cell in map.AllCells.OrderBy(static c => RoomLedgerRule.Pack(c.x, c.z)))
            {
                if (ledger.PaletteDef<TerrainDef>(ledger.foundation, index) is { } foundation && map.terrainGrid.FoundationAt(cell) != foundation)
                    map.terrainGrid.SetFoundation(cell, foundation);
                if (ledger.PaletteDef<TerrainDef>(ledger.terrain, index) is { } floor && map.terrainGrid.TopTerrainAt(cell) != floor) map.terrainGrid.SetTerrain(cell, floor);
                if (ledger.PaletteDef<ColorDef>(ledger.colour, index) is { } colour) map.terrainGrid.SetTerrainColor(cell, colour);
                map.roofGrid.SetRoof(cell, ledger.PaletteDef<RoofDef>(ledger.roof, index));
                index++;
            }
        }
        else Logger.Warn($"room {ledger.roomKey} of {ledger.hostId} closed as {ledger.width} x {ledger.length} and opens as {map.Size.x} x {map.Size.z}: floors and roofs not set down");
        for (int at = 0; at + 1 < ledger.gases.Count; at += 2)
        {
            IntVec3 cell = Cell(ledger.gases[at]);
            if (cell.InBounds(map)) map.gasGrid.SetDirect(cell, unchecked((uint)ledger.gases[at + 1]));
        }
        foreach (PhobosHeldZone held in ledger.zones)
        {
            IEnumerable<IntVec3> cells = held.cells.Select(Cell).Where(cell => cell.InBounds(map));
            switch (held.kind)
            {
                case "stockpile":
                    var stockpile = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager) { label = held.label, color = held.color, Hidden = held.hidden };
                    if (held.settings != null) stockpile.settings.CopyFrom(held.settings);
                    map.zoneManager.RegisterZone(stockpile);
                    foreach (IntVec3 cell in cells) stockpile.AddCell(cell);
                    break;
                case "growing":
                    var growing = new Zone_Growing(map.zoneManager) { label = held.label, color = held.color, allowSow = held.allowSow, allowCut = held.allowCut };
                    if (held.plantDef != null) growing.SetPlantDefToGrow(held.plantDef);
                    map.zoneManager.RegisterZone(growing);
                    foreach (IntVec3 cell in cells) growing.AddCell(cell);
                    break;
                case "home": foreach (IntVec3 cell in cells) map.areaManager.Home[cell] = true; break;
                case "buildRoof": foreach (IntVec3 cell in cells) map.areaManager.BuildRoof[cell] = true; break;
                case "noRoof": foreach (IntVec3 cell in cells) map.areaManager.NoRoof[cell] = true; break;
                case "snowClear": foreach (IntVec3 cell in cells) map.areaManager.SnowOrSandClear[cell] = true; break;
                case "pollutionClear":
                    if (ModsConfig.BiotechActive) foreach (IntVec3 cell in cells) map.areaManager.PollutionClear[cell] = true;
                    break;
                case "allowed":
                    Area_Allowed? allowed = map.areaManager.AllAreas.OfType<Area_Allowed>().FirstOrDefault(area => area.RenamableLabel == held.label);
                    if (allowed == null && map.areaManager.TryMakeNewAllowed(out Area_Allowed made))
                    {
                        made.SetLabel(held.label);
                        made.SetColor(held.color);
                        allowed = made;
                    }
                    if (allowed != null) foreach (IntVec3 cell in cells) allowed[cell] = true;
                    break;
            }
        }
        foreach (PhobosHeldMark mark in ledger.marks)
        {
            // A thing's designation saved as a cell mark before the fix of A1 is passed over: its thing's own mark sets it down.
            if (mark.kind != "designation" || mark.thing != null || !IsCellDesignation(mark.designation) || mark.cell < 0) continue;
            IntVec3 cell = Cell(mark.cell);
            if (cell.InBounds(map) && map.designationManager.DesignationAt(cell, mark.designation) == null)
                map.designationManager.AddDesignation(new Designation(cell, mark.designation));
        }
    }

    /// <summary>Whether a designation is set on a cell (mining, a floor to smooth) rather than on a thing (haul, deconstruct, uninstall).</summary>
    static bool IsCellDesignation(DesignationDef? def) => def != null && def.targetType == TargetType.Cell;

    /// <summary>Things, then people, then what points at them. The number still held after.</summary>
    static int SetDownThings(PhobosRoomLedger ledger, Map map, bool bare)
    {
        var spawned = new List<Thing>();
        var placeOf = new Dictionary<Thing, PhobosHeldPlace>();
        foreach (PhobosHeldPlace place in ledger.places)
            if (place.thing != null) placeOf[place.thing] = place;
        List<Thing> things = ledger.Held.Where(static thing => thing is not Pawn).ToList();
        things.SortBy(SetDownOrder);
        foreach (Thing thing in things)
        {
            placeOf.TryGetValue(thing, out PhobosHeldPlace? place);
            if (!bare && place is { fixedPiece: true })
            {
                // The old plan's own fixture: the new plan made its own (RL6). Made from nothing, so nothing of the player's is lost.
                ledger.Held.Remove(thing);
                thing.Destroy(DestroyMode.Vanish);
                continue;
            }
            IntVec3 cell = place != null ? new IntVec3(place.x, 0, place.z) : map.Center;
            Rot4 rotation = place != null ? new Rot4(place.rotation) : thing.Rotation;
            try
            {
                if (SetDown(ledger, thing, cell, rotation, map) is { } down) spawned.Add(down);
            }
            catch (Exception error)
            {
                // One thing that throws never stops the rest (A1): it stays held, or stands where it got to.
                Logger.Error($"room {ledger.roomKey} of {ledger.hostId}: {thing.LabelShort} not set down: {error}");
                KeepIfLost(ledger, thing, spawned);
            }
        }
        foreach (Pawn pawn in ledger.Held.OfType<Pawn>().ToList())
        {
            placeOf.TryGetValue(pawn, out PhobosHeldPlace? place);
            IntVec3 cell = place != null ? new IntVec3(place.x, 0, place.z) : map.Center;
            if (!cell.InBounds(map) || !cell.Standable(map)) cell = CellFinder.StandableCellNear(cell.InBounds(map) ? cell : map.Center, map, 8f);
            if (!cell.IsValid) continue;
            try
            {
                ledger.Held.Remove(pawn);
                GenSpawn.Spawn(pawn, cell, map, place != null ? new Rot4(place.rotation) : Rot4.South);
                spawned.Add(pawn);
                if (pawn.drafter != null && place != null) pawn.drafter.Drafted = place.drafted;
                if ((pawn.Downed || pawn.Deathresting) && map.thingGrid.ThingAt<Building_Bed>(pawn.Position) is { } bed) RestUtility.TuckIntoBed(bed, pawn, pawn, rescued: false);
            }
            catch (Exception error)
            {
                Logger.Error($"room {ledger.roomKey} of {ledger.hostId}: {pawn.LabelShort} not set down: {error}");
                KeepIfLost(ledger, pawn, spawned);
            }
        }
        SetDownMarks(ledger, map);
        if (bare)
            for (int at = 0; at + 1 < ledger.temperatures.Count; at += 2)
                if (Cell(ledger.temperatures[at]) is { } cell && cell.InBounds(map) && cell.GetRoom(map) is { UsesOutdoorTemperature: false } room)
                    room.Temperature = ledger.temperatures[at + 1] / 100f;
        foreach (Thing thing in spawned)
            if (!thing.Destroyed) thing.PostSwapMap();
        return ledger.Held.Count;
    }

    /// <summary>After a throw while setting a thing down: one that ended on no map and in no holder goes back into the ledger, never lost.</summary>
    static void KeepIfLost(PhobosRoomLedger ledger, Thing thing, List<Thing> spawned)
    {
        if (thing.Spawned)
        {
            if (!spawned.Contains(thing)) spawned.Add(thing);
            return;
        }
        if (!thing.Destroyed && thing.holdingOwner == null) ledger.Held.TryAdd(thing, canMergeWithExistingStacks: false);
    }

    /// <summary>One held thing set down at its cell, or nearby; a building that no longer fits packed and set down nearby; null when it stays held.</summary>
    static Thing? SetDown(PhobosRoomLedger ledger, Thing thing, IntVec3 cell, Rot4 rotation, Map map)
    {
        if (thing.def.category == ThingCategory.Item)
        {
            ledger.Held.Remove(thing);
            if (cell.InBounds(map) && GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Direct, out Thing placed)) return placed;
            if (GenPlace.TryPlaceThing(thing, cell.InBounds(map) ? cell : map.Center, map, ThingPlaceMode.Near, out placed)) return placed;
            ledger.Held.TryAdd(thing, canMergeWithExistingStacks: false);
            return null;
        }
        if (Fits(thing.def, cell, rotation, map))
        {
            ledger.Held.Remove(thing);
            return GenSpawn.Spawn(thing, cell, map, rotation, WipeMode.VanishOrMoveAside);
        }
        if (!thing.def.Minifiable) return null;
        ledger.Held.Remove(thing);
        MinifiedThing packed = thing.MakeMinified();
        if (GenPlace.TryPlaceThing(packed, cell.InBounds(map) ? cell : map.Center, map, ThingPlaceMode.Near, out Thing down)) return down;
        // Nowhere to put even the packed thing: it is held packed, and named.
        ledger.Held.TryAdd(packed, canMergeWithExistingStacks: false);
        return null;
    }

    /// <summary>Whether a thing of this Def would stand at this cell without wiping anything there.</summary>
    static bool Fits(ThingDef def, IntVec3 cell, Rot4 rotation, Map map)
    {
        foreach (IntVec3 at in GenAdj.OccupiedRect(cell, rotation, def.size))
        {
            if (!at.InBounds(map)) return false;
            foreach (Thing there in map.thingGrid.ThingsListAtFast(at))
                if (there.def.category != ThingCategory.Item && there is not Pawn && GenSpawn.SpawningWipes(def, there.def)) return false;
        }
        return true;
    }

    static void SetDownMarks(PhobosRoomLedger ledger, Map map)
    {
        foreach (PhobosHeldZone held in ledger.zones)
        {
            if (held.kind != "storageGroup") continue;
            List<IStorageGroupMember> members = held.members.Where(member => member.Spawned && member.Map == map).OfType<IStorageGroupMember>().ToList();
            if (members.Count == 0) continue;
            StorageGroup group = map.storageGroups.NewGroup(held.label);
            if (held.settings != null) group.GetStoreSettings().CopyFrom(held.settings);
            foreach (IStorageGroupMember member in members) member.SetStorageGroup(group);
        }
        foreach (PhobosHeldMark mark in ledger.marks)
        {
            if (mark.thing is not { Spawned: true } thing || thing.Map != map) continue;
            try { SetDownMark(mark, thing, map); }
            catch (Exception error) { Logger.Error($"room {ledger.roomKey} of {ledger.hostId}: a {mark.kind} mark on {thing.LabelShort} not set down: {error}"); }
        }
    }

    static void SetDownMark(PhobosHeldMark mark, Thing thing, Map map)
    {
        switch (mark.kind)
        {
            case "bill":
            case "billCount":
                if (thing is not IBillGiver { BillStack: { } bills } || mark.index >= bills.Count || Store(map, mark.text) is not { } store) break;
                if (mark.kind == "bill") bills[mark.index].SetStoreMode(BillStoreModeDefOf.SpecificStockpile, store);
                else if (bills[mark.index] is Bill_Production production) production.SetIncludeGroup(store);
                break;
            case "power":
                if (thing.TryGetComp<CompPowerTrader>() is { } power) power.PowerOn = mark.on;
                break;
            case "designation":
                if (mark.designation is { targetType: TargetType.Thing } && map.designationManager.DesignationOn(thing, mark.designation) == null)
                    map.designationManager.AddDesignation(new Designation(thing, mark.designation));
                break;
        }
    }

    static ISlotGroup? Store(Map map, string name)
    {
        foreach (StorageGroup group in map.storageGroups.StorageGroupsForReading)
            if (group.RenamableLabel == name) return group;
        foreach (Zone zone in map.zoneManager.AllZones)
            if (zone is Zone_Stockpile stockpile && stockpile.RenamableLabel == name) return stockpile.GetSlotGroup();
        return null;
    }

    /// <summary>Sets down at opening what was sent in while the room was closed: in the room's best store for each thing, else near its middle.</summary>
    static void SetDownStowed(Phobos.Framework.Bridges.PhobosStowage stowage, Map map)
    {
        foreach (Thing thing in stowage.Things.ToList())
        {
            stowage.Things.Remove(thing);
            IntVec3 near = StoreUtility.TryFindBestBetterStoreCellFor(thing, null, map, StoragePriority.Unstored, Faction.OfPlayer, out IntVec3 store)
                ? store : map.Center;
            if (!GenPlace.TryPlaceThing(thing, near, map, ThingPlaceMode.Near)) stowage.Things.TryAdd(thing);
        }
    }

    // ---- Setting a room ashore: its host gone (RL10) ----

    /// <summary>
    /// Empties a closed room onto a map near a cell: people stood nearby, goods set down, buildings packed where they can be; the rest (a fixed
    /// hull's walls) named in a letter with <paramref name="reason"/>. Nobody is lost with a host: whoever lies in a building that cannot be packed
    /// (a casket, a grave) is set down before it goes, and the dead are aged only once they lie on the map (Framework 0.914.1, SV38).
    /// </summary>
    public static void SetAshore(PhobosRoomLedger ledger, Map map, IntVec3 near, string reason)
    {
        var left = new List<string>();
        // Its food aged while it was closed, as at an opening (fault-read A11): packs and containers too. Its dead wait until they are set down.
        int rotTicks = Settling.SettleUp.ClosedRotTicks(ledger, map.mapTemperature.OutdoorTemp);
        List<Corpse> bodies = Settling.SettleUp.SpoilGoods(ledger.Held.ToList(), rotTicks);
        // And its people's minds, as at an opening (slice sub-pe-s3).
        Settling.MindLines.RoomMinds minds = ReadMinds(ledger);
        foreach (Thing thing in ledger.Held.ToList())
        {
            ledger.Held.Remove(thing);
            if (thing is Pawn pawn)
            {
                IntVec3 cell = CellFinder.StandableCellNear(near, map, 12f);
                GenSpawn.Spawn(pawn, cell.IsValid ? cell : CellFinder.RandomCell(map), map);
                continue;
            }
            Thing put = thing.def.category == ThingCategory.Item || !thing.def.Minifiable ? thing : thing.MakeMinified();
            if (put.def.category != ThingCategory.Item && put is not MinifiedThing)
            {
                left.Add(thing.LabelShort);
                // A building that vanishes takes what it holds with it [C: Building_Casket.Destroy], people included: they come out first.
                if (thing is IThingHolder holder && holder.GetDirectlyHeldThings() is { Count: > 0 } inside && !inside.TryDropAll(near, map, ThingPlaceMode.Near))
                    left.AddRange(inside.Select(static kept => kept.LabelShort));
                thing.Destroy(DestroyMode.Vanish);
                continue;
            }
            if (!GenPlace.TryPlaceThing(put, near, map, ThingPlaceMode.Near))
            {
                left.Add(put.LabelShort);
                put.Destroy(DestroyMode.Vanish);
            }
        }
        Phobos.Framework.Bridges.RoomBridges.Spill(ledger.Stowage, map, near);
        if (bodies.Count > 0)
        {
            int offMap = Settling.SettleUp.SpoilBodies(bodies, rotTicks);
            Thing? host = ledger.host?.RoomHost;
            if (Seen.WantsResult("rooms.ashore-bodies", offMap == 0, host))
                Seen.Result("rooms.ashore-bodies", offMap == 0, host, $"{bodies.Count} bodies aged {rotTicks} ticks on the map, {offMap} not on it", null, new[]
                {
                    new KeyValuePair<string, double>("bodies", bodies.Count), new KeyValuePair<string, double>("offMap", offMap),
                    new KeyValuePair<string, double>("rotTicks", rotTicks),
                });
        }
        SettleMinds(ledger, minds);
        ledger.ClearLayers();
        ledger.closed = false;
        ledger.heldCount = 0;
        string lost = left.Count == 0 ? "" : "PhobosRooms_SetAshoreLeft".Translate(string.Join(", ", left).Named("THINGS")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRooms_SetAshoreLabel".Translate(),
            "PhobosRooms_SetAshoreText".Translate(reason.Named("REASON"), lost.Named("LEFT")), LetterDefOf.NeutralEvent, new LookTargets(near, map));
    }
}
