using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Plants;

/// <summary>
/// Makes a building the stand of a stacker over a stockyard (Framework 0.1068.0): how much it digs at a time, its pace, and its pictures. The building needs tickerType Normal and a
/// CompPowerTrader, and stands beside a yard. An upgrade that grants <see cref="CompPhobosStacker.CrusherGrant"/> gives it a crusher, which draws the upgrade's <see cref="CompPhobosStacker.CrusherWatts"/> while stone goes through it.
/// </summary>
public class CompProperties_PhobosStacker : CompProperties
{
    public float loadKilograms = 500f;
    /// <summary>The ticks it takes over a cell, over digging a load, and over giving one.</summary>
    public float ticksPerCell = 30f, digTicks = 180f, giveTicks = 120f;
    /// <summary>What it draws while it does nothing, in watts; at work it draws its power comp's figure.</summary>
    public float idlePower = 80f;
    /// <summary>Its pictures: the bridge drawn lying across an upright yard, the bucket wheel under it, and the crusher at its end.</summary>
    public GraphicData? bridge, wheel, crusher;
    /// <summary>Heard while it works: one that goes on, or none.</summary>
    public SoundDef? workSound;

    public CompProperties_PhobosStacker() => compClass = typeof(CompPhobosStacker);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (loadKilograms <= 0f || ticksPerCell <= 0f || digTicks <= 0f || giveTicks <= 0f) yield return "is a stacker that digs nothing, or takes no time over it";
        if (bridge == null || wheel == null || crusher == null) yield return "is a stacker with no picture of its bridge, its wheel or its crusher";
        if (parentDef.tickerType != TickerType.Normal) yield return "is a stacker, which needs tickerType Normal";
        if (parentDef.GetCompProperties<CompProperties_Power>() == null) yield return "is a stacker with no power comp";
        if (workSound is { sustain: false }) yield return "names a workSound that is heard once: it needs sustain";
    }
}

/// <summary>Whether a stacker works, and if not, the one reason.</summary>
public enum StackerState
{
    Working,
    NoYard,
    /// <summary>It stands in the way of the loading end.</summary>
    AtLoadingEnd,
    /// <summary>Another stacker runs on that yard.</summary>
    Taken,
    NoPower,
}

/// <summary>
/// A stacker and reclaimer over a stockyard (Framework 0.1068.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM254 and HM255). What stands on the map is its stand; the bridge
/// runs on the yard's own kerbs and is only drawn, so nobody's way changes. It digs in the heap and gives to the machines that stand beside the yard, the emptiest first, by the player's
/// own rules for haulers; and it turns coal that warms, before anything else. With a crusher, stone for a kiln goes in broken to one size (<see cref="PlantSizing"/>). Without power it
/// holds what it carries, and people work the loading end as ever.
/// <para>Cost: one comparison a tick. It looks once a second at work and every 250 ticks otherwise. It is drawn only while on screen, in about a dozen meshes.</para>
/// </summary>
public class CompPhobosStacker : ThingComp, IFxSource, IFxDrawn, IFxCovers
{
    enum Job { None, ToHeap, Dig, ToMachine, Give, ToCoal, Turn }

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Plants");

    public const string CrusherGrant = "CrushesStone", CrusherWatts = "crusherWatts";
    const int LookTicks = 60, IdleTicks = 250;

    CarriageMove along = CarriageMove.Resting(0), across = CarriageMove.Resting(HeapPictureRule.BayEast[1]), task; // the bridge, the wheel on it, and digging or giving from 0 to 1
    double alongTo, acrossTo = HeapPictureRule.BayEast[1], taskTo; // where each is bound, kept while it is stopped on its way
    Job job;
    Thing? machine; // the one it digs for
    ThingDef? good; // wanted, and then carried
    int count; // carried; 0 before it has dug
    int coal = -1; // the bay it turns
    float turned; // tonnes of it

    [Unsaved] StackerState state = StackerState.NoYard;
    [Unsaved] bool looked;
    [Unsaved] int lookAt, trackAt, workedTo;
    [Unsaved] CompPhobosHeap? heap;
    [Unsaved] CompPowerTrader? power;
    [Unsaved] CompPhobosBuildingUpgrades? upgrades;
    [Unsaved] Sustainer? sound;
    [Unsaved] readonly List<CompPhobosPlant> beside = new();

    public CompProperties_PhobosStacker Props => (CompProperties_PhobosStacker)props;
    static int Now => Find.TickManager.TicksGame;
    bool Moving(int now) => along.Moving(now) || across.Moving(now) || task.Moving(now);
    /// <summary>It sees to the yard: it turns the coal, and feeds what stands beside it.</summary>
    public bool Works => state == StackerState.Working && heap != null;
    public bool Crushes => upgrades?.Grants(CrusherGrant) == true;
    /// <summary>What it carries goes through the crusher's rolls.</summary>
    bool Crushing => count > 0 && Crushes && HeapGoods.KindOf(good) != null;
    Thing Yard => heap!.parent;

    // ---- On the map ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        MapComponent_PhobosFx.For(parent.Map)?.AddSource(parent, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        Leave(map);
        MapComponent_PhobosFx.For(map)?.RemoveSource(parent);
        sound?.End();
        sound = null;
        looked = false;
        state = StackerState.NoYard;
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        CraneMoves.Expose(ref along, "PhobosStacker_Along");
        CraneMoves.Expose(ref across, "PhobosStacker_Across");
        CraneMoves.Expose(ref task, "PhobosStacker_Task");
        Scribe_Values.Look(ref alongTo, "PhobosStacker_AlongTo", along.To);
        Scribe_Values.Look(ref acrossTo, "PhobosStacker_AcrossTo", across.To);
        Scribe_Values.Look(ref taskTo, "PhobosStacker_TaskTo", task.To);
        Scribe_Values.Look(ref job, "PhobosStacker_Job");
        Scribe_References.Look(ref machine, "PhobosStacker_Machine");
        Scribe_Defs.Look(ref good, "PhobosStacker_Good");
        Scribe_Values.Look(ref count, "PhobosStacker_Count");
        Scribe_Values.Look(ref coal, "PhobosStacker_Coal", -1);
        Scribe_Values.Look(ref turned, "PhobosStacker_Turned");
    }

    /// <summary>It has no yard any more: what it carries goes back to the heap, or is put down by its stand.</summary>
    void Leave(Map map)
    {
        PutBack(map);
        if (heap is { } was && was.stacker == this) was.stacker = null;
        heap = null;
        beside.Clear();
        End();
    }

    void PutBack(Map map)
    {
        if (count > 0 && good is { } carried)
        {
            if (heap is { parent.Spawned: true } yard) yard.PutBack(carried, count);
            else PutDown(carried, count, parent.Position, map);
        }
        count = 0;
    }

    internal static void PutDown(ThingDef what, int count, IntVec3 at, Map map)
    {
        while (count > 0)
        {
            Thing thing = ThingMaker.MakeThing(what);
            count -= thing.stackCount = Math.Min(count, what.stackLimit);
            if (GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near)) continue;
            Logger.Warn("No room near " + at + " to put down " + thing.LabelCap + ".");
            if (!thing.Destroyed) thing.Destroy();
            return;
        }
    }

    void End()
    {
        job = Job.None;
        machine = null;
        good = null;
        coal = -1;
        turned = 0f;
        task = CarriageMove.Resting(0);
        taskTo = 0;
    }

    // ---- Its yard ----

    /// <summary>The yard a stand here would run on, and what is wrong with the place. Asked before it is built as well.</summary>
    public static StackerState PlaceOf(CellRect stand, Map map, Thing? self, out CompPhobosHeap? yard)
    {
        yard = null;
        var found = StackerState.NoYard;
        IReadOnlyList<CompPhobosHeap> heaps = MapRegistry<CompPhobosHeap>.On(map);
        for (int i = 0; i < heaps.Count; i++)
        {
            CompPhobosHeap one = heaps[i];
            if (!StackerRule.Beside(Ends(stand), Ends(one.parent.OccupiedRect()))) continue;
            StackerState here = one.Yard.AllSlotCellsList().Any(cell => StackerRule.Beside(Ends(stand), (cell.x, cell.z, cell.x, cell.z))) ? StackerState.AtLoadingEnd
                : one.stacker is { } other && other.parent != self && (self == null || other.parent.thingIDNumber < self.thingIDNumber) ? StackerState.Taken
                : StackerState.Working;
            if (here != StackerState.Working)
            {
                found = here;
                continue;
            }
            yard = one;
            return here;
        }
        return found;
    }

    static (int, int, int, int) Ends(CellRect rect) => (rect.minX, rect.minZ, rect.maxX, rect.maxZ);

    void FindYard()
    {
        StackerState place = PlaceOf(parent.OccupiedRect(), parent.Map, parent, out CompPhobosHeap? yard);
        if (yard != heap)
        {
            if (heap != null || looked) Leave(parent.Map);
            heap = yard;
        }
        if (yard != null) yard.stacker = this;
        state = place != StackerState.Working ? place : power is { PowerOn: false } ? StackerState.NoPower : StackerState.Working;
        beside.Clear();
        if (yard == null)
        {
            if (job != Job.None) Leave(parent.Map);
            return;
        }
        foreach (CompPhobosPlant plant in PlantHands.On(parent.Map, parent.Faction))
            if (plant.parent.Spawned && IsBeside(plant.parent)) beside.Add(plant);
    }

    bool IsBeside(Thing thing) => StackerRule.Beside(Ends(thing.OccupiedRect()), Ends(Yard.OccupiedRect()));

    /// <summary>A place over the yard, on the map.</summary>
    Vector3 At(double alongIt, double acrossIt) => Yard.DrawPos + new Vector3((float)acrossIt, 0f, (float)alongIt).RotatedBy(Yard.Rotation);

    /// <summary>A thing's middle as the yard has it: along, and across.</summary>
    (double along, double across) Local(Thing thing)
    {
        Vector3 at = (thing.DrawPos - Yard.DrawPos).RotatedBy(-Yard.Rotation.AsAngle);
        return (at.z, at.x);
    }

    // ---- Its work ----

    public override void CompTick()
    {
        base.CompTick();
        int now = Now;
        if (now < lookAt || !parent.Spawned) return;
        Look(now);
    }

    void Look(int now)
    {
        if (!looked || job == Job.None || now >= trackAt)
        {
            FindYard();
            trackAt = now + IdleTicks;
        }
        else if (heap is not { parent.Spawned: true }) FindYard();
        else state = power is { PowerOn: false } ? StackerState.NoPower : StackerState.Working;
        looked = true;
        int passed = Mathf.Clamp(now - workedTo, 0, LookTicks);
        workedTo = now;
        if (state == StackerState.Working)
        {
            if (job == Job.Turn) Turn(passed, now);
            for (int i = 0; i < 5 && !Moving(now) && Next(now); i++) { }
        }
        else if (Moving(now))
        {
            along = along.Stop(now);
            across = across.Stop(now);
            task = task.Stop(now);
        }
        bool busy = Works && job != Job.None;
        if (power is { PowerOn: true }) power.PowerOutput = -(busy ? power.Props.PowerConsumption + (Crushing ? upgrades!.Figure(CrusherWatts, 0f) : 0f) : Props.idlePower);
        Sound(busy);
        lookAt = now + (job == Job.None || !Works ? IdleTicks : LookTicks);
        if (along.Moving(now)) lookAt = Math.Min(lookAt, along.Arrives);
        if (across.Moving(now)) lookAt = Math.Min(lookAt, across.Arrives);
        if (task.Moving(now)) lookAt = Math.Min(lookAt, task.Arrives);
    }

    /// <summary>On to where it was bound, if it was stopped on the way. False where it is there.</summary>
    bool GoOn(int now)
    {
        if (Math.Abs(along.At(now) - alongTo) < 0.001 && Math.Abs(across.At(now) - acrossTo) < 0.001 && Math.Abs(task.At(now) - taskTo) < 0.001) return false;
        along = along.Go(alongTo, now, Props.ticksPerCell);
        across = across.Go(acrossTo, now, Props.ticksPerCell);
        task = task.Go(taskTo, now, job == Job.Give ? Props.giveTicks : Props.digTicks);
        return true;
    }

    void GoTo(double alongIt, double acrossIt, int now)
    {
        task = CarriageMove.Resting(0);
        taskTo = 0;
        alongTo = alongIt;
        acrossTo = acrossIt;
        GoOn(now);
    }

    void Begin(Job what, int now)
    {
        job = what;
        task = CarriageMove.Resting(0);
        taskTo = 1;
        GoOn(now);
    }

    /// <summary>What it does once nothing of it moves. False when there is nothing more to begin now.</summary>
    bool Next(int now)
    {
        if (job != Job.None && GoOn(now)) return true;
        switch (job)
        {
            case Job.ToHeap:
                if (Wanted() <= 0)
                {
                    End();
                    return true;
                }
                Begin(Job.Dig, now);
                return true;
            case Job.Dig:
                int most = Wanted();
                if (most <= 0 || (count = heap!.Dig(heap.BayOf(good!)!, most)) <= 0)
                {
                    End();
                    return true;
                }
                good!.soundDrop?.PlayOneShot(new TargetInfo(Yard.Position, parent.Map));
                job = Job.ToMachine;
                GoTo(StackerRule.GivesFrom(Local(machine!).along, 0).along, across.At(now), now);
                return true;
            case Job.ToMachine:
                Begin(Job.Give, now);
                return true;
            case Job.Give:
                Give();
                End();
                return true;
            case Job.ToCoal:
                job = Job.Turn;
                return true;
            case Job.Turn:
                // To and fro over the heap, slowly, until all of it has been through the wheel.
                double middle = heap!.BayAt(coal) is { } bay ? HeapPictureRule.BayNorth[bay.place] : along.At(now);
                alongTo = Math.Clamp(middle + (along.At(now) > middle ? -TurnSwing : TurnSwing), -StackerRule.AlongMost, StackerRule.AlongMost);
                along = along.Go(alongTo, now, Props.ticksPerCell * 3);
                return true;
            default:
                return ChooseCoal(now) || Choose(now);
        }
    }

    /// <summary>How many of its good it can dig for its machine now: both may have changed since it set off.</summary>
    int Wanted()
    {
        if (good is not { } what || heap?.BayOf(what) is not { smoulders: false } bay || machine is not { Spawned: true } || !IsBeside(machine) || beside.Find(each => each.parent == machine) is not { } plant || !Open(plant)) return 0;
        foreach (PlantHatch hatch in plant.Hatches)
            if (Fills(plant, hatch) && hatch.goods.Find(each => each.thing == what) is { } kind)
                return StackerRule.Load(PlantHands.Wants(null, plant, hatch, kind, false), bay.count, what.BaseMass, Props.loadKilograms);
        return 0;
    }

    static bool Open(CompPhobosPlant plant) => plant.parent.Spawned && !plant.parent.IsForbidden(Faction.OfPlayer) && !plant.parent.IsBurning();
    /// <summary>Only what goes in and stays in: a store that goes both ways keeps what haulers bring by its own levels.</summary>
    static bool Fills(CompPhobosPlant plant, PlantHatch hatch) => !hatch.gives && !hatch.both && plant.Keeps(hatch);

    /// <summary>The emptiest store beside the yard that wants something on the heap.</summary>
    bool Choose(int now)
    {
        double least = double.MaxValue;
        HeapBay? from = null;
        foreach (CompPhobosPlant plant in beside)
        {
            if (!Open(plant)) continue;
            foreach (PlantHatch hatch in plant.Hatches)
            {
                if (!Fills(plant, hatch)) continue;
                (double held, double room) = PlantHands.Stock(plant, hatch);
                double full = held / Math.Max(1, held + room);
                if (full >= least) continue;
                foreach (PlantGood kind in hatch.goods)
                {
                    if (kind.thing is not { } what || heap!.BayOf(what) is not { smoulders: false, count: > 0 } bay || PlantHands.Wants(null, plant, hatch, kind, false) <= 0) continue;
                    least = full;
                    from = bay;
                    machine = plant.parent;
                    break;
                }
            }
        }
        if (from == null) return false;
        good = from.good;
        job = Job.ToHeap;
        GoTo(HeapPictureRule.BayNorth[from.place], HeapPictureRule.BayEast[from.place], now);
        return true;
    }

    /// <summary>The load goes into its machine, and what does not fit goes back to the heap.</summary>
    void Give()
    {
        if (good is not { } carried || count <= 0) return;
        if (machine is { Spawned: true } && IsBeside(machine) && machine.TryGetComp<CompPhobosPlant>() is { } plant && Open(plant))
        {
            bool sized = Crushes && plant.Hatches.Any(hatch => hatch.sized.Count > 0 && hatch.goods.Any(each => each.thing == carried));
            int went = PlantHands.Give(plant, carried, count, StreamRoute.Machine, sized);
            count -= went;
            string how = sized ? "crushed" : "plain";
            if (went > 0 && Seen.Wants("framework.stacker-fed", parent, how))
                Seen.Note("framework.stacker-fed", parent, carried.label + ", " + machine.def.defName, how, new[] { new KeyValuePair<string, double>("kilograms", went * carried.BaseMass) });
        }
        PutBack(parent.Map);
    }

    // ---- Coal that warms ----

    bool ChooseCoal(int now)
    {
        if (heap!.ToTurn(coal) is not { } bay) return false;
        coal = bay.place;
        turned = 0f;
        job = Job.ToCoal;
        GoTo(HeapPictureRule.BayNorth[bay.place], HeapPictureRule.BayEast[bay.place], now);
        return true;
    }

    void Turn(int ticks, int now)
    {
        // Fresh coal may have cooled it meanwhile, or there is too little left to warm.
        if (heap!.BayAt(coal) is not { } bay || !heap.WantsTurning(bay))
        {
            along = along.Stop(now);
            End();
            return;
        }
        turned += (float)(StackerRule.TurnsTonnesAnHour * ticks / GenDate.TicksPerHour);
        if (turned < bay.Tonnes) return;
        if (Seen.Wants("framework.stacker-turned", parent)) Seen.Note("framework.stacker-turned", parent, bay.Label, null, new[] { new KeyValuePair<string, double>("tonnes", bay.Tonnes) });
        heap.Turned(bay);
        along = along.Stop(now);
        End();
    }

    void Sound(bool busy)
    {
        if (!busy || Props.workSound == null)
        {
            sound?.End();
            sound = null;
            return;
        }
        if (sound is not { Ended: false }) sound = Props.workSound.TrySpawnSustainer(SoundInfo.InMap(new TargetInfo(Yard.Position, parent.Map), MaintenanceType.None));
    }

    // ---- How it looks ----

    const float TruckShade = 0.16f, PieceSize = 0.24f, CrushedSize = 0.13f;
    const int PieceTicks = 150, Pieces = 7;
    /// <summary>Where the crusher sits on the bridge, from the yard's middle, and how far to and fro the bridge goes over the heap as it digs and as it turns coal.</summary>
    const float CrusherAcross = 3.9f, DigSwing = 0.7f, TurnSwing = 2.2f;
    static readonly Color Shade = new(0f, 0f, 0f, TruckShade);

    public CellRect Covers => heap == null ? parent.OccupiedRect() : Yard.OccupiedRect().ExpandedBy(1).Encapsulate(parent.OccupiedRect());

    /// <summary>It goes to and fro over the heap while it digs there.</summary>
    double BridgeAt(int now) => along.At(now) + (job == Job.Dig ? DigSwing * Math.Sin(task.At(now) * 2 * Math.PI) : 0);

    int StandSide => Local(parent).across < 0 ? -1 : 1;

    public void Emit(Map map, int ticks)
    {
        if (heap == null || !Works || job is not (Job.Dig or Job.Turn or Job.Give) || MapComponent_PhobosFx.For(map) is not { } fx) return;
        int now = Now;
        ThingDef? what = job == Job.Turn ? heap.BayAt(coal)?.good : good;
        if (what == null) return;
        Color colour = StockyardPicture.LookOf(what, HeapGoods.Of(what)).First;
        FxEmission dust = FxEmission.Of(FleckDefOf.DustPuffThick, 0f, job == Job.Give ? 0.8f : 1.2f);
        dust.colour = new Color(colour.r, colour.g, colour.b, 0.35f);
        dust.spread = 0.5f;
        dust.drift = true;
        dust.rank = FxRank.Work;
        double over = job == Job.Give && machine is { Spawned: true } ? StackerRule.GivesFrom(0, Local(machine).across).side * StackerRule.AcrossMost : across.At(now);
        for (int left = FxRule.Count(900f, ticks, Rand.Value); left > 0; left--) fx.MakeAt(At(BridgeAt(now), over), 0f, dust);
    }

    static void Plane(Vector3 at, float height, Vector2 size, float turned, Material material) =>
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new Vector3(at.x, height, at.z), Quaternion.AngleAxis(turned, Vector3.up), new Vector3(size.x, 1f, size.y)), material, 0);

    public void Draw(Map map)
    {
        if (heap is not { parent.Spawned: true } || Props.bridge == null || Props.wheel == null || Props.crusher == null) return;
        int now = Now;
        // Over people, and under a gantry crane that may span the yard.
        float high = AltitudeLayer.Skyfaller.AltitudeFor() - 0.1f, turned = Yard.Rotation.IsHorizontal ? 90f : 0f;
        double place = BridgeAt(now), wheel = across.At(now), crusher = StandSide * CrusherAcross;
        Vector3 middle = At(place, 0);
        Plane(middle + new Vector3(0.25f, 0f, -0.4f), high, Props.bridge.drawSize * 0.96f, turned, SolidColorMaterials.SimpleSolidColorMaterial(Shade));
        Plane(At(place, wheel), high + 0.01f, Props.wheel.drawSize, turned, Props.wheel.Graphic.MatSingle);
        Plane(middle, high + 0.02f, Props.bridge.drawSize, turned, Props.bridge.Graphic.MatSingle);
        if (count > 0 && good != null && machine is { Spawned: true }) Belt(place, wheel, crusher, now, high + 0.03f, turned);
        if (Crushes) Plane(At(place, crusher), high + 0.04f, Props.crusher.drawSize, turned, Props.crusher.Graphic.MatSingle);
    }

    /// <summary>The load on its way along the belt, in the colour of its stone: whole up to the crusher, and small after it.</summary>
    void Belt(double place, double wheel, double crusher, int now, float height, float turned)
    {
        Material stone = SolidColorMaterials.SimpleSolidColorMaterial(StockyardPicture.LookOf(good!, HeapGoods.Of(good!)).First);
        double end = StackerRule.GivesFrom(0, Local(machine!).across).side * StackerRule.AcrossMost;
        double? by = Crushing ? crusher : null;
        int still = Works ? now : 0;
        for (int i = 0; i < Pieces; i++)
        {
            (double over, bool crushed) = StackerRule.OnBelt(wheel, by, end, (still % PieceTicks / (double)PieceTicks + i / (double)Pieces) % 1);
            Plane(At(place, over), height, Vector2.one * (crushed ? CrushedSize : PieceSize), turned + i * 37f, stone);
        }
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (heap is not { parent.Spawned: true }) return;
        GenDraw.DrawFieldEdges(Yard.OccupiedRect().Cells.ToList());
        foreach (CompPhobosPlant plant in beside)
            if (plant.parent.Spawned) GenDraw.DrawLineBetween(parent.DrawPos, plant.parent.DrawPos);
    }

    // ---- What is said ----

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        if (!looked) Look(Now);
        var text = new StringBuilder(StateWords());
        if (heap == null) return text.ToString();
        if (Orders() is { } orders) text.Append('\n').Append(orders);
        text.Append('\n').Append(beside.Count == 0 ? "PhobosStacker_NoneBeside".Translate().Resolve()
            : "PhobosStacker_Beside".Translate(beside.Select(static plant => plant.parent.LabelShort).Distinct().ToCommaList().Named("MACHINES")).Resolve());
        return text.ToString();
    }

    string StateWords() => state switch
    {
        StackerState.NoYard => "PhobosStacker_StateNoYard".Translate().Resolve(),
        StackerState.AtLoadingEnd => "PhobosStacker_StateAtLoadingEnd".Translate().Resolve(),
        StackerState.Taken => "PhobosStacker_StateTaken".Translate().Resolve(),
        StackerState.NoPower => "PhobosStacker_StateNoPower".Translate().Resolve(),
        _ => job == Job.None ? "PhobosStacker_StateReady".Translate().Resolve() : "PhobosStacker_StateWorking".Translate().Resolve(),
    };

    string? Orders()
    {
        if (job is Job.ToCoal or Job.Turn)
            return heap!.BayAt(coal) is { } bay ? "PhobosStacker_OrdersTurns".Translate(bay.Label.Named("GOOD"), Math.Min(bay.Tonnes, turned).ToString("0").Named("TURNED"), bay.Tonnes.ToString("0").Named("TONNES")).Resolve() : null;
        if (good == null || machine == null) return null;
        return count > 0 ? "PhobosStacker_OrdersGives".Translate((count * good.BaseMass).ToString("N0").Named("KILOGRAMS"), good.label.Named("GOOD"), machine.LabelShort.Named("MACHINE")).Resolve()
            : "PhobosStacker_OrdersDigs".Translate(good.label.Named("GOOD"), machine.LabelShort.Named("MACHINE")).Resolve();
    }
}

/// <summary>A stacker's stand goes beside a stockyard, clear of its loading end, one to a yard. The yard it would run on is outlined.</summary>
public class PlaceWorker_PhobosStacker : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null) =>
        CompPhobosStacker.PlaceOf(GenAdj.OccupiedRect(loc, rot, checkingDef.Size), map, thing ?? thingToIgnore, out _) switch
        {
            StackerState.NoYard => new AcceptanceReport("PhobosStacker_PlaceNoYard".Translate()),
            StackerState.AtLoadingEnd => new AcceptanceReport("PhobosStacker_PlaceAtLoadingEnd".Translate()),
            StackerState.Taken => new AcceptanceReport("PhobosStacker_PlaceTaken".Translate()),
            _ => true,
        };

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (CompPhobosStacker.PlaceOf(GenAdj.OccupiedRect(center, rot, def.Size), Find.CurrentMap, thing, out CompPhobosHeap? yard) == StackerState.Working && yard != null)
            GenDraw.DrawFieldEdges(yard.parent.OccupiedRect().Cells.ToList());
    }
}
