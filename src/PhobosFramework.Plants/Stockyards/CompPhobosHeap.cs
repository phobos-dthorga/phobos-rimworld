using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>
/// Gives a stockyard its heap: how many tonnes it keeps (<c>tonnes</c>), and how many cells along its back edge are the loading end where hands, trucks and belts reach it
/// (<c>loadingCells</c>). The building's thingClass must be Building_PhobosStockyard, with tickerType Rare. What may lie on it is a PhobosHeapGoodsDef.
/// </summary>
public class CompProperties_PhobosHeap : CompProperties
{
    /// <summary>The most the heap keeps, in tonnes, over all its bays.</summary>
    public float tonnes = 100f;
    /// <summary>How many cells are ordinary storage, where goods come in and lie ready.</summary>
    public int loadingCells = 2;
    /// <summary>Heard while a coal on it smoulders (a sound that goes on), once as one begins to, and once as it is turned or goes out; left out, silent.</summary>
    public SoundDef? smoulderSound, catchesSound, cooledSound;

    public CompProperties_PhobosHeap() => compClass = typeof(CompPhobosHeap);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (tonnes <= 0f || loadingCells < 1) yield return "has a heap that holds nothing, or no loading end";
        if (!typeof(Building_PhobosStockyard).IsAssignableFrom(parentDef.thingClass)) yield return "has a heap, but its thingClass is not a Building_PhobosStockyard";
        if (parentDef.tickerType != TickerType.Rare) yield return "has a heap, which needs tickerType Rare";
        if (smoulderSound is { sustain: false }) yield return "names a smoulderSound that is heard once: it needs sustain";
        if (catchesSound is { sustain: true } || cooledSound is { sustain: true }) yield return "names a catchesSound or cooledSound that goes on: each is heard once";
        if (loadingCells * (parentDef.building?.maxItemsInCell ?? 1) <= HeapRule.MostReady) yield return "has a loading end with no place for what comes in: it needs more than " + HeapRule.MostReady;
    }
}

/// <summary>
/// A stockyard's heap (HM252 to HM256 of docs/development/machines-and-chemistry/heavy-lifts.md): four bays, each good one count. Once each 250 ticks it takes in what is more than
/// ready at the loading end, and lays out what is short. Hands, trucks and belts know only the loading end, which is ordinary storage; only a stacker digs in the heap itself.
/// A bay holds one good, or, while its stacker has a crusher, all stones of one kind (<see cref="HeapGoods.KindOf"/>), each still with a count of its own.
/// </summary>
public class CompPhobosHeap : ThingComp
{
    /// <summary>The most stacks put down if the yard is destroyed all the same.</summary>
    public const int MostSpilledStacks = 60;
    /// <summary>The most stones one press marks to be brought, so nobody's day is filled by one click.</summary>
    public const int MarkedAtOnce = 100;

    List<HeapBay> bays = new();
    bool emptying;
    HeapTurning? turning;
    [Unsaved]
    StockyardPicture? picture;
    [Unsaved]
    HeapEmbers? embers;
    /// <summary>Takes nothing in: being emptied, or marked to be taken down. Worked out again as it spawns.</summary>
    [Unsaved]
    bool closed;
    /// <summary>The stacker that runs on its kerbs, or null. It says so itself.</summary>
    [Unsaved]
    internal CompPhobosStacker? stacker;
    [Unsaved]
    readonly List<Thing> atEnd = new(), elsewhere = new();

    public CompProperties_PhobosHeap Props => (CompProperties_PhobosHeap)props;
    public Building_PhobosStockyard Yard => (Building_PhobosStockyard)parent;
    public IReadOnlyList<HeapBay> Bays => bays;
    public HeapTurning Turning => turning ??= new HeapTurning(this);
    StockyardPicture Picture => picture ??= new StockyardPicture(parent);
    HeapEmbers Embers => embers ??= new HeapEmbers(this);
    public double Capacity => Props.tonnes * 1000.0;
    public bool Emptying => emptying;
    public bool NoBayFree => LowestFree() < 0;
    /// <summary>A stacker at work turns warm coal, so no builder is called to it.</summary>
    public bool TurnedByStacker => stacker is { Works: true };
    public int Places => Props.loadingCells * parent.def.building.maxItemsInCell;
    public float Celsius => parent.Map.mapTemperature.OutdoorTemp;

    public double Held
    {
        get
        {
            double held = 0;
            for (int i = 0; i < bays.Count; i++) held += bays[i].Kilograms;
            return held;
        }
    }

    public bool HoldsAnything
    {
        get
        {
            for (int i = 0; i < bays.Count; i++)
                if (bays[i].count > 0) return true;
            return false;
        }
    }

    /// <summary>A good no loaded mod knows, where nothing else is left on the heap: only clearing it away empties the yard. Else null.</summary>
    public HeapBay? OnlyUnknown
    {
        get
        {
            HeapBay? unknown = null;
            for (int i = 0; i < bays.Count; i++)
            {
                if (bays[i].count <= 0) continue;
                if (bays[i].good != null) return null;
                unknown = bays[i];
            }
            return unknown;
        }
    }

    public HeapBay? BayOf(ThingDef def)
    {
        for (int i = 0; i < bays.Count; i++)
            if (bays[i].good == def) return bays[i];
        return null;
    }

    int LowestFree()
    {
        for (int place = 0; place < HeapRule.Bays; place++)
            if (BayAt(place) == null) return place;
        return -1;
    }

    /// <summary>The place a good has or would be given: its own, one it may share, or the lowest free; -1 for none.</summary>
    public int PlaceFor(ThingDef def) => BayOf(def)?.place ?? (Shared(def)?.place ?? LowestFree());

    /// <summary>A stone of the same kind whose bay this one may join: only while a crusher breaks them to one size.</summary>
    HeapBay? Shared(ThingDef def)
    {
        if (stacker is not { Crushes: true } || HeapGoods.KindOf(def) is not { } kind) return null;
        for (int i = 0; i < bays.Count; i++)
            if (HeapGoods.KindOf(bays[i].good) == kind) return bays[i];
        return null;
    }

    /// <summary>The heaps as they are listed: by place, those that share one together, and null for a free place.</summary>
    public List<HeapBay?> Rows()
    {
        var rows = new List<HeapBay?>();
        for (int place = 0; place < HeapRule.Bays; place++)
        {
            int before = rows.Count;
            for (int i = 0; i < bays.Count; i++)
                if (bays[i].place == place) rows.Add(bays[i]);
            if (rows.Count == before) rows.Add(null);
        }
        return rows;
    }

    /// <summary>Another good in the same bay, or null.</summary>
    public HeapBay? SharesWith(HeapBay bay)
    {
        for (int i = 0; i < bays.Count; i++)
            if (bays[i] != bay && bays[i].place == bay.place) return bays[i];
        return null;
    }

    public HeapBay? BayAt(int place)
    {
        for (int i = 0; i < bays.Count; i++)
            if (bays[i].place == place) return bays[i];
        return null;
    }

    /// <summary>The storage tick is the only order for a good. By its Def: a tick by hit points would call the heap's own fresh stacks unwanted.</summary>
    public bool Ticked(ThingDef? def) => def != null && Yard.GetStoreSettings().filter.Allows(def);

    /// <summary>
    /// Whether the yard takes this thing now, asked by haulers, trucks and belts through <see cref="HeapFilter"/>. The weight never refuses what lies at the end (it would be
    /// carried off, laid out again and carried off for ever) nor what is in hands or aboard a truck (it would be tipped on the ground); it only stops more being fetched.
    /// </summary>
    public bool Takes(Thing thing)
    {
        if (closed || PlaceFor(thing.def) < 0) return false;
        return !thing.Spawned || HeapRule.CallsForMore(Capacity, Held) || Yard.IsLoadingCell(thing.Position);
    }

    // ---- On the map ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosHeap>.Add(parent.Map, this);
        closed = IsClosed();
        Show(redraw: false);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<CompPhobosHeap>.Remove(map, this);
        Turning.Despawned(map);
        embers?.End();
        base.PostDeSpawn(map, mode);
    }

    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (previousMap != null && HoldsAnything) Spill(parent.Position, previousMap);
    }

    bool IsClosed() => emptying || parent.Map.designationManager.DesignationOn(parent, DesignationDefOf.Deconstruct) != null;

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned) return;
        Look(parent.Map);
        WarmUp(GenTicks.TickRareInterval / (float)GenDate.TicksPerDay);
        Embers.Look();
        Turning.Register();
        Show(redraw: true);
    }

    // ---- The look ----

    void Look(Map map)
    {
        Yard.StandAlone();
        bool wasClosed = closed;
        closed = IsClosed();
        bool changed = wasClosed != closed;
        bool counts = Seen.On;
        int before = counts ? Pieces(map) : 0;

        Gather(map);
        foreach (Thing thing in elsewhere) changed |= Take(thing, BayOf(thing.def)!, Capacity) > 0;

        var goods = new GoodHere[bays.Count];
        for (int i = 0; i < goods.Length; i++)
        {
            HeapBay bay = bays[i];
            bay.row = i;
            if (bay.good is { } good) goods[i] = new GoodHere(HeapRule.Stacks(bay.count, good.stackLimit), bay.outside, bay.ready, Ticked(good));
        }
        HeapMoves[] moves = HeapRule.Plan(goods, closed, Places);

        // The smallest stacks first, so part stacks join up.
        atEnd.Sort(static (a, b) => a.stackCount.CompareTo(b.stackCount));
        foreach (Thing thing in atEnd)
        {
            HeapBay bay = BayOf(thing.def)!;
            if (bay.outside > moves[bay.row].Ready) changed |= Take(thing, bay, Capacity) > 0;
        }

        // A full heap and an end full of one good would lock the others in: push a surplus stack up to make a place.
        int free = Yard.FreePlaces(), wanted = moves.Sum(static move => move.LayOut);
        int toFree = closed ? 0 : HeapRule.PlacesToFree(free, wanted);
        for (int i = 0; i < atEnd.Count && toFree > 0; i++)
        {
            Thing thing = atEnd[i];
            HeapBay bay = BayOf(thing.def)!;
            if (thing.Destroyed || bay.outside <= moves[bay.row].Ready || HeapRule.RoomFor(Capacity + HeapRule.OverForSwaps, Held, thing.def.BaseMass) < thing.stackCount) continue;
            changed |= Take(thing, bay, Capacity + HeapRule.OverForSwaps) > 0;
            toFree--;
        }

        var lay = moves.Select(static move => move.LayOut).ToArray();
        for (bool put = true; put;)
        {
            put = false;
            for (int i = 0; i < lay.Length; i++)
            {
                if (lay[i] <= 0 || !PutOne(bays[i], map)) continue;
                lay[i]--;
                put = changed = true;
            }
        }
        changed |= FreeBays();

        if (counts)
        {
            int after = Pieces(map);
            if (Seen.WantsResult("framework.heap-balance", after == before, parent))
                Seen.Result("framework.heap-balance", after == before, parent, parent.def.defName, null, new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", after) });
        }
        if (changed) Yard.Notify_SettingsChanged();
    }

    /// <summary>Lists what may join the heap, whole before anything is destroyed, opens a bay for a good that has none, and counts each good's stacks at the end.</summary>
    void Gather(Map map)
    {
        atEnd.Clear();
        elsewhere.Clear();
        for (int i = 0; i < bays.Count; i++) bays[i].outside = 0;
        foreach (IntVec3 cell in parent.OccupiedRect())
        {
            bool end = Yard.IsLoadingCell(cell);
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing.def.category != ThingCategory.Item || HeapGoods.Of(thing.def) == null) continue;
                bool takes = !closed && Ticked(thing.def) && IsLoose(thing, map);
                if ((BayOf(thing.def) ?? (takes ? Open(thing.def) : null)) is not { } bay) continue;
                if (end) bay.outside++;
                if (takes) (end ? atEnd : elsewhere).Add(thing);
            }
        }
    }

    /// <summary>Nobody has a claim on it: not forbidden, not somebody's to fetch, not a quest's, and not on fire (the heap must not put a fire out by swallowing it).</summary>
    static bool IsLoose(Thing thing, Map map) => !thing.IsForbidden(Faction.OfPlayer) && !thing.IsBurning() && !(thing.questTags is { Count: > 0 })
        && !map.reservationManager.IsReservedByAnyoneOf(thing, Faction.OfPlayer);

    HeapBay? Open(ThingDef def)
    {
        int place = PlaceFor(def);
        if (place < 0) return null;
        var bay = new HeapBay { good = def, goodName = def.defName, place = place };
        bays.Add(bay);
        if (SharesWith(bay) != null && Seen.Wants("framework.heap-shared", parent)) Seen.Note("framework.heap-shared", parent, parent.def.defName);
        return bay;
    }

    /// <summary>Puts as much of a stack onto the heap as fits. A piece's damage is forgotten there.</summary>
    int Take(Thing thing, HeapBay bay, double capacity)
    {
        int whole = thing.stackCount, n = Math.Min(whole, HeapRule.RoomFor(capacity, Held, thing.def.BaseMass));
        if (n <= 0) return 0;
        bool end = Yard.IsLoadingCell(thing.Position);
        thing.SplitOff(n).Destroy();
        bay.warmed = (float)HeapRule.WithFresh(bay.warmed, bay.count, n);
        bay.count += n;
        if (n == whole && end) bay.outside--;
        if (Seen.Wants("framework.heap-in", parent, thing.def.defName))
            Seen.Note("framework.heap-in", parent, parent.def.defName, thing.def.defName, new[] { new KeyValuePair<string, double>("tonnes", bay.Tonnes) });
        return n;
    }

    /// <summary>Lays one stack out at the emptier loading cell. It counts what lies there first: the game puts a stack of one into a full cell too.</summary>
    bool PutOne(HeapBay bay, Map map)
    {
        if (bay.good is not { } good || bay.count <= 0) return false;
        IntVec3 best = IntVec3.Invalid;
        int fewest = parent.def.building.maxItemsInCell;
        foreach (IntVec3 cell in Yard.AllSlotCellsList())
        {
            int lies = cell.GetItemCount(map);
            if (lies >= fewest) continue;
            fewest = lies;
            best = cell;
        }
        if (!best.IsValid) return false;
        Thing thing = ThingMaker.MakeThing(good);
        int n = thing.stackCount = Math.Min(bay.count, good.stackLimit);
        bool placed = GenPlace.TryPlaceThing(thing, best, map, ThingPlaceMode.Direct);
        int went = placed ? n : n - (thing.Destroyed ? 0 : thing.stackCount);   // What joined another stack before it failed is out.
        if (!placed && !thing.Destroyed) thing.Destroy();
        if (went <= 0) return false;
        bay.warmed = (float)HeapRule.WithTaken(bay.warmed, bay.count, went);
        bay.count -= went;
        bay.outside++;
        if (Seen.Wants("framework.heap-out", parent, good.defName)) Seen.Note("framework.heap-out", parent, parent.def.defName, good.defName);
        return true;
    }

    /// <summary>A bay is free once its good is off the heap, and for a ticked good once none lies ready either, so it keeps its ready number until then.</summary>
    bool FreeBays()
    {
        bool freed = false;
        for (int i = bays.Count - 1; i >= 0; i--)
        {
            HeapBay bay = bays[i];
            bool leaving = closed || !Ticked(bay.good);
            if (bay.count > 0 || bay.good == null || (!leaving && bay.outside > 0)) continue;
            bays.RemoveAt(i);
            freed = true;
            if (!leaving) continue;
            Messages.Message("PhobosYard_BayCleared".Translate(bay.Label.Named("GOOD"), parent.LabelShort.Named("YARD")), parent, MessageTypeDefOf.TaskCompletion, historical: false);
            if (Seen.Wants("framework.heap-cleared", parent)) Seen.Note("framework.heap-cleared", parent, parent.def.defName);
        }
        return freed;
    }

    int Pieces(Map map)
    {
        int pieces = 0;
        for (int i = 0; i < bays.Count; i++) pieces += bays[i].count;
        foreach (IntVec3 cell in parent.OccupiedRect())
            foreach (Thing thing in cell.GetThingList(map))
                if (thing.def.category == ThingCategory.Item && HeapGoods.Of(thing.def) != null) pieces += thing.stackCount;
        return pieces;
    }

    // ---- What its stacker does in it (HM254) ----

    /// <summary>So many of a good leave the heap for a machine beside the yard; says how many there were.</summary>
    internal int Dig(HeapBay bay, int most)
    {
        int n = Math.Min(most, bay.count);
        if (n <= 0) return 0;
        bay.warmed = (float)HeapRule.WithTaken(bay.warmed, bay.count, n);
        bay.count -= n;
        return n;
    }

    /// <summary>What a machine did not take comes back. Its bay may be another good's by now: then it is put down at the yard.</summary>
    internal void PutBack(ThingDef def, int count)
    {
        if (count <= 0) return;
        if ((BayOf(def) ?? Open(def)) is { } bay)
        {
            bay.warmed = (float)HeapRule.WithFresh(bay.warmed, bay.count, count);
            bay.count += count;
        }
        else CompPhobosStacker.PutDown(def, count, parent.Position, parent.Map);
    }

    // ---- Orders, from the tab ----

    public void SetReady(HeapBay bay, int stacks) => bay.ready = Mathf.Clamp(stacks, 0, HeapRule.MostReady);

    public void SetEmptying(bool on)
    {
        emptying = on;
        if (!parent.Spawned) return;
        closed = IsClosed();
        Yard.Notify_SettingsChanged();
    }

    /// <summary>Forgets a good no loaded mod knows, which can never be put out. The tab asks first.</summary>
    public void ClearAway(HeapBay bay)
    {
        if (bay.good != null || !bays.Remove(bay)) return;
        Messages.Message("PhobosYard_Cleared".Translate(bay.Label.Named("GOOD"), bay.count.Named("COUNT")), parent, MessageTypeDefOf.NeutralEvent);
    }

    /// <summary>Why no stone can be called for now, or null. Cheap, as the tab asks each frame: it never looks over the map.</summary>
    public string? BringRefusal() =>
        closed ? "PhobosYard_BringNotNow".Translate().Resolve()
        : !HeapRule.CallsForMore(Capacity, Held) ? "PhobosYard_Full".Translate().Resolve()
        : !HeapGoods.Things.Any(def => def.designateHaulable && Ticked(def)) ? "PhobosYard_BringNoneTicked".Translate().Resolve()
        : null;

    /// <summary>Marks the nearest loose stones the yard has room and a bay for with the game's own haul mark, a hundred at a press, and says how many. Looks over the map once, at the press.</summary>
    public void BringLooseStone()
    {
        Map map = parent.Map;
        IntVec3 end = Yard.AllSlotCellsList()[0];
        double kilograms = Held;
        int waiting = 0;
        var found = new List<Thing>();
        foreach (ThingDef def in HeapGoods.Things)
        {
            if (!def.designateHaulable || !Ticked(def) || PlaceFor(def) < 0) continue;
            foreach (Thing thing in map.listerThings.ThingsOfDef(def))
            {
                if (thing.Fogged() || thing.IsForbidden(Faction.OfPlayer) || thing.IsInAnyStorage()) continue;
                if (map.designationManager.DesignationOn(thing, DesignationDefOf.Haul) != null)
                {
                    kilograms += def.BaseMass;
                    waiting++;
                }
                else found.Add(thing);
            }
        }
        found.Sort((a, b) => a.Position.DistanceToSquared(end).CompareTo(b.Position.DistanceToSquared(end)));
        int marked = 0, freeBays = Rows().Count(static bay => bay == null);
        double tonnes = 0;
        var newKinds = new HashSet<object>();
        foreach (Thing thing in found)
        {
            if (marked >= MarkedAtOnce || kilograms + thing.def.BaseMass > Capacity) break;
            // Not more new kinds than there are bays.
            object? newKind = BayOf(thing.def) != null || Shared(thing.def) != null ? null : stacker is { Crushes: true } && HeapGoods.KindOf(thing.def) is { } kind ? kind : thing.def;
            if (newKind != null && !newKinds.Contains(newKind) && newKinds.Count >= freeBays) continue;
            if (!map.reachability.CanReach(end, thing, PathEndMode.Touch, TraverseParms.For(TraverseMode.PassDoors))) continue;
            if (newKind != null) newKinds.Add(newKind);
            map.designationManager.AddDesignation(new Designation(thing, DesignationDefOf.Haul));
            kilograms += thing.def.BaseMass;
            tonnes += thing.def.BaseMass / 1000.0;
            marked++;
        }
        string said = marked == 0 ? (waiting > 0 ? "PhobosYard_BringWaiting".Translate(waiting.Named("COUNT")) : "PhobosYard_BringNone".Translate()).Resolve()
            : "PhobosYard_Brought".Translate(marked.Named("COUNT"), tonnes.ToString("0.0").Named("TONNES"), (found.Count - marked).Named("LEFT")).Resolve();
        Messages.Message(said, parent, MessageTypeDefOf.TaskCompletion, historical: false);
        if (marked > 0 && Seen.Wants("framework.heap-marked", parent)) Seen.Note("framework.heap-marked", parent, parent.def.defName, null, new[] { new KeyValuePair<string, double>("marked", marked) });
    }

    // ---- Coal that warms (HM256). No dice: days, tonnes and the weather. ----

    void WarmUp(float days)
    {
        for (int i = 0; i < bays.Count; i++)
        {
            HeapBay bay = bays[i];
            if (HeapGoods.Of(bay.good)?.warms is not { } warms) continue;
            if (!warms.On)
            {
                bay.warmed = bay.burning = 0f;
                bay.smoulders = false;
                continue;
            }
            if (!bay.smoulders)
            {
                float before = bay.warmed;
                bay.warmed = (float)HeapRule.Warm(bay.warmed, bay.Tonnes, warms.leastTonnes, warms.days, Celsius, days);
                if (before < HeapRule.TurnsAt && bay.warmed >= HeapRule.TurnsAt && Seen.Wants("framework.heap-warm", parent, "warm")) Seen.Note("framework.heap-warm", parent, parent.def.defName, "warm");
                if (bay.warmed < 1f) continue;
                bay.smoulders = true;
                Embers.Catches();
                Find.LetterStack.ReceiveLetter("PhobosYard_SmouldersLabel".Translate(), "PhobosYard_SmouldersText".Translate(bay.Label.Named("GOOD"), parent.LabelShort.Named("YARD"),
                    warms.leastTonnes.ToString("0").Named("TONNES")), LetterDefOf.NegativeEvent, parent);
                if (Seen.Wants("framework.heap-warm", parent, "smoulders")) Seen.Note("framework.heap-warm", parent, parent.def.defName, "smoulders");
            }
            if (bay.Tonnes < warms.leastTonnes)
            {
                bay.smoulders = false;
                bay.burning = 0f;
                bay.warmed = (float)HeapRule.AfterGoingOut;
                Embers.Cooled(bay.place);
                Messages.Message("PhobosYard_WentOut".Translate(bay.Label.Named("GOOD"), parent.LabelShort.Named("YARD")), parent, MessageTypeDefOf.NeutralEvent);
                if (Seen.Wants("framework.heap-warm", parent, "out")) Seen.Note("framework.heap-warm", parent, parent.def.defName, "out");
                continue;
            }
            bay.burning += (float)(bay.count * HeapRule.BurnsADay * days);
            int gone = Math.Min(bay.count, (int)bay.burning);
            bay.burning -= gone;
            bay.count -= gone;
        }
    }

    /// <summary>A heap too small to warm is only cooling, however warm it still is.</summary>
    static HeapWarming? Warms(HeapBay bay) => HeapGoods.Of(bay.good)?.warms is { On: true } warms && bay.Tonnes >= warms.leastTonnes ? warms : null;

    public bool WantsTurning(HeapBay? bay) => bay != null && (bay.smoulders || bay.warmed >= HeapRule.TurnsAt) && Warms(bay) != null;

    /// <summary>The coal to turn now: the one begun while it still needs it, else the warmest.</summary>
    public HeapBay? ToTurn(int begun)
    {
        if (BayAt(begun) is { } same && WantsTurning(same)) return same;
        HeapBay? warmest = null;
        for (int i = 0; i < bays.Count; i++)
            if (WantsTurning(bays[i]) && (warmest == null || bays[i].warmed > warmest.warmed)) warmest = bays[i];
        return warmest;
    }

    internal void Turned(HeapBay bay)
    {
        bool smouldered = bay.smoulders;
        bay.warmed = bay.burning = 0f;
        bay.smoulders = false;
        if (smouldered) Embers.Cooled(bay.place);
        Messages.Message("PhobosYard_Turned".Translate(bay.Label.Named("GOOD"), parent.LabelShort.Named("YARD")), parent, MessageTypeDefOf.TaskCompletion, historical: false);
        bool cool = !WantsTurning(BayAt(bay.place));
        if (Seen.WantsResult("framework.heap-turned", cool, parent)) Seen.Result("framework.heap-turned", cool, parent, parent.def.defName);
    }

    public double DaysLeft(HeapBay bay) => Warms(bay) is { } warms ? HeapRule.DaysToCatch(bay.warmed, warms.days, Celsius) : double.PositiveInfinity;

    // ---- What is seen of it ----

    void Show(bool redraw)
    {
        var tonnes = new double[HeapRule.Bays];
        var looks = new HeapLook[HeapRule.Bays];
        var largest = new double[HeapRule.Bays];
        foreach (HeapBay bay in bays)
        {
            if (bay.good is not { } good) continue;
            tonnes[bay.place] += bay.Tonnes;
            if (bay.Tonnes <= largest[bay.place]) continue;   // A shared bay looks like the stone it has most of.
            largest[bay.place] = bay.Tonnes;
            looks[bay.place] = StockyardPicture.LookOf(good, HeapGoods.Of(good));
        }
        Picture.Look(tonnes, looks, Props.tonnes / HeapRule.Bays, redraw);
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        Picture.Print(layer);
    }

    public override string CompInspectStringExtra()
    {
        string goods = bays.Where(static bay => bay.count > 0).Select(static bay => bay.good == null ? bay.Label : bay.Tonnes.ToString("0.0") + " t " + bay.Label).ToCommaList();
        string line = "PhobosYard_Total".Translate((Held / 1000.0).ToString("0.0").Named("HELD"), Props.tonnes.ToString("0").Named("ROOM")).Resolve();
        if (goods.Length > 0) line += " (" + goods + ")";
        return Trouble() is { } trouble ? line + "\n" + trouble : line;
    }

    /// <summary>The one thing it waits for or suffers from, the worst first; null for none.</summary>
    public string? Trouble()
    {
        for (int i = 0; i < bays.Count; i++)
            if (bays[i].smoulders) return WarmWords(bays[i]);
        for (int i = 0; i < bays.Count; i++)
            if (WantsTurning(bays[i])) return WarmWords(bays[i]);
        if (OnlyUnknown is { } unknown && (emptying || closed)) return "PhobosYard_OnlyUnknown".Translate(unknown.Label.Named("GOOD")).Resolve();
        if (emptying) return (HoldsAnything ? "PhobosYard_EmptyingLine" : "PhobosYard_EmptiedLine").Translate().Resolve();
        if (!HoldsAnything && bays.Count == 0) return "PhobosYard_EmptyBring".Translate().Resolve();
        return HeapRule.CallsForMore(Capacity, Held) ? null : "PhobosYard_Full".Translate().Resolve();
    }

    public string WarmWords(HeapBay bay)
    {
        NamedArgument good = bay.Label.Named("GOOD");
        if (bay.smoulders) return (TurnedByStacker ? "PhobosYard_SmoulderLineStacker".Translate(good) : "PhobosYard_SmoulderLine".Translate(good)).Resolve();
        NamedArgument days = Math.Max(1, DaysLeft(bay)).ToString("0").Named("DAYS");
        return (TurnedByStacker ? "PhobosYard_WarmLineStacker".Translate(good, days) : "PhobosYard_WarmLine".Translate(good, days)).Resolve();
    }

    double Worth
    {
        get
        {
            double worth = 0;
            for (int i = 0; i < bays.Count; i++) worth += bays[i].good is { } good ? (double)bays[i].count * good.BaseMarketValue : 0;
            return worth;
        }
    }

    /// <summary>What lies on the heap counts as wealth, as it would on the ground.</summary>
    public override float GetStatOffset(StatDef stat) => stat == StatDefOf.MarketValue || stat == StatDefOf.MarketValueIgnoreHp ? (float)Worth : 0f;

    public override void GetStatsExplanation(StatDef stat, StringBuilder sb, string whitespace = "")
    {
        if (stat != StatDefOf.MarketValue && stat != StatDefOf.MarketValueIgnoreHp) return;
        sb.AppendLine(whitespace + "PhobosYard_WorthLine".Translate(Worth.ToString("0").Named("VALUE")).Resolve());
    }

    // ---- Leaving ----

    /// <summary>The yard is gone though it held something: only developer tools or another mod do that, as taking it down is refused. As much as will go is put down; a letter names the rest.</summary>
    void Spill(IntVec3 at, Map map)
    {
        int stacks = 0;
        bool room = true;
        foreach (HeapBay bay in bays)
        {
            while (room && bay.good is { } good && bay.count > 0 && stacks < MostSpilledStacks)
            {
                Thing thing = ThingMaker.MakeThing(good);
                int n = thing.stackCount = Math.Min(bay.count, good.stackLimit);
                room = GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near);
                bay.count -= room ? n : n - (thing.Destroyed ? 0 : thing.stackCount);
                if (!room && !thing.Destroyed) thing.Destroy();
                stacks++;
            }
        }
        string lost = bays.Where(static bay => bay.count > 0)
            .Select(static bay => bay.good == null ? bay.Label + " x" + bay.count : bay.Tonnes.ToString("0.0") + " t " + bay.Label).ToCommaList();
        if (lost.Length > 0)
            Find.LetterStack.ReceiveLetter("PhobosYard_LostLabel".Translate(), "PhobosYard_LostText".Translate(parent.LabelShort.Named("YARD"), lost.Named("WHAT")), LetterDefOf.NegativeEvent, new TargetInfo(at, map));
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref bays, "PhobosHeap_bays", LookMode.Deep);
        Scribe_Values.Look(ref emptying, "PhobosHeap_emptying");
        Turning.ExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        bays ??= new List<HeapBay>();
        bays.RemoveAll(static bay => bay == null || (bay.count <= 0 && bay.good == null));
        // A place that is missing, or given twice to goods that cannot share one: the next free one. With none free they share all the same, so nothing is ever without a bay.
        var taken = new Dictionary<int, HeapBay>();
        foreach (HeapBay bay in bays)
        {
            if (bay.place is >= 0 and < HeapRule.Bays && (taken.TryAdd(bay.place, bay) || taken.Count >= HeapRule.Bays
                || (HeapGoods.KindOf(bay.good) is { } kind && HeapGoods.KindOf(taken[bay.place].good) == kind))) continue;
            bay.place = Math.Max(0, HeapRule.LowestFree(taken.Keys));
            taken[bay.place] = bay;
        }
    }

    /// <summary>Dev only: puts so many tonnes of a good straight onto the heap, and sets how warm it is.</summary>
    internal void DebugFill(ThingDef good, double tonnes, float warmed)
    {
        if ((BayOf(good) ?? Open(good)) is not { } bay)
        {
            Log.Message("[Phobos] No bay is free for " + good.label + ".");
            return;
        }
        bay.count += Math.Min((int)(tonnes * 1000.0 / good.BaseMass), HeapRule.RoomFor(Capacity, Held, good.BaseMass));
        if (HeapGoods.Of(good)?.warms != null) bay.warmed = warmed;
        Log.Message("[Phobos] " + parent.LabelCap + ": " + bay.Tonnes.ToString("0.0") + " t of " + good.label + ", warmed " + bay.warmed.ToString("P0")
            + (HeapGoods.Of(good)?.warms != null && Warms(bay) == null ? ". It will only cool: there is too little of it, or its setting is off." : "."));
        Show(redraw: true);
    }
}
