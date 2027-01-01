using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Plants;

/// <summary>
/// What a travelling hoist carries next (Framework 0.1068.0, HM250). Machines beneath it come first, the emptiest store before the others: out of another machine, or from a stack that
/// lies there. Then scrap for a furnace that melts it. Then what a machine has made, to storage beneath it. Then loose goods, to better storage beneath it. The player's choices for haulers (which goods, which levels,
/// storage and its priority, forbidden things) hold for the hoist too.
/// </summary>
public partial class CompPhobosTravellingHoist
{
    static readonly List<CompPhobosPlant> plants = new();
    static readonly List<Thing> loose = new();
    static readonly List<(SlotGroup group, IntVec3 cell)> storage = new();
    /// <summary>One of each good a machine has made, never on a map: what a storage is asked whether it takes.</summary>
    static readonly Dictionary<ThingDef, Thing> samples = new();

    // ---- The player's rules for haulers, asked for a hook ----

    bool Usable(CompPhobosPlant plant) => plant.Run != null && plant.parent.Faction == parent.Faction && IsUnder(plant.parent) && !plant.parent.IsForbidden(parent.Faction) && !plant.parent.IsBurning();

    /// <summary>How many a store gives now. What is being emptied out is people's work: where it goes is the player's business.</summary>
    static int Ready(CompPhobosPlant plant, PlantHatch hatch)
    {
        if (!(hatch.gives || hatch.both) || !plant.Keeps(hatch) || plant.Emptying(hatch)) return 0;
        if (hatch.both) return PlantHands.ToGive(plant, hatch, forced: false);
        (double held, double room) = PlantHands.Stock(plant, hatch);
        double each = hatch.goods[0].Kilograms;
        return PlantGoodsRule.WorthEmptying(held, room, each, hatch.load, forced: false) ? PlantGoodsRule.Whole(held, each) : 0;
    }

    /// <summary>How many of a good a store takes now, beside what people already bring; 0 for none.</summary>
    static int WantedBy(CompPhobosPlant plant, PlantHatch hatch, PlantGood good)
    {
        if (hatch.gives || !plant.Keeps(hatch)) return 0;
        if (!hatch.both) return PlantHands.Wants(null, plant, hatch, good, forced: false);
        if (plant.Emptying(hatch) || !plant.Uses(hatch, good) || !plant.KeptFor(hatch, good) || !OneGoodRule.Allows(PlantHands.HeldForNow(plant, hatch, null), hatch.goods.IndexOf(good))) return 0;
        (double held, double room) = PlantHands.StockOf(plant, hatch, good);
        HatchLevels levels = plant.LevelsOf(hatch);
        return TwoWayHatchRule.ToBring(held, room, good.Kilograms, levels.fillTo, PlantHands.Outside(plant.parent.Map, good.thing!), levels.keepOut, forced: false);
    }

    static int WantedBy(CompPhobosPlant plant, ThingDef def)
    {
        if (plant.Run == null) return 0;
        foreach (PlantHatch hatch in plant.Hatches)
            if (!hatch.gives && hatch.goods.Find(good => good.thing == def) is { } good) return WantedBy(plant, hatch, good);
        return 0;
    }

    // ---- What to carry ----

    /// <summary>Looks over its hall once: the machines, the loose stacks and the storage in it.</summary>
    void Survey()
    {
        Forgotten();
        Map map = parent.Map;
        IReadOnlyList<CompPhobosPlant> all = MapRegistry<CompPhobosPlant>.On(map);
        for (int i = 0; i < all.Count; i++) if (Usable(all[i])) plants.Add(all[i]);
        for (int i = 0; i < track.Length; i++)
            for (int j = 1; j < track.Gauge; j++)
            {
                (int x, int z) = track.Cell(i, j);
                var cell = new IntVec3(x, 0, z);
                if (!Clear(cell)) continue;
                if (cell.GetSlotGroup(map) is { } group) storage.Add((group, cell));
                List<Thing> here = cell.GetThingList(map);
                for (int k = 0; k < here.Count; k++) if (here[k].def.category == ThingCategory.Item && IsLoose(here[k])) loose.Add(here[k]);
            }
    }

    bool Choose()
    {
        Survey();
        try
        {
            return FeedOne() || ChargeOne() || EmptyOne() || StoreOne();
        }
        finally
        {
            Forgotten();
        }
    }

    static void Forgotten()
    {
        plants.Clear();
        loose.Clear();
        storage.Clear();
    }

    void Carry(Thing what, string store, int many, Thing? machine, IntVec3 cell)
    {
        source = what;
        outlet = store;
        count = many;
        machineTo = machine;
        cellTo = cell;
        onGround = false;
    }

    /// <summary>A machine's store that wants something which another machine beneath has ready, or which lies here.</summary>
    bool FeedOne()
    {
        CompPhobosPlant? to = null;
        Thing? what = null;
        string store = "";
        int many = 0;
        double emptiest = double.MaxValue;
        foreach (CompPhobosPlant plant in plants)
            foreach (PlantHatch hatch in plant.Hatches)
            {
                if (hatch.gives) continue;
                (double held, double room) = PlantHands.Stock(plant, hatch);
                double full = held + room <= 0 ? 1 : held / (held + room);
                if (full >= emptiest) continue;
                foreach (PlantGood good in hatch.goods)
                {
                    int wants = good.thing == null ? 0 : Mathf.Min(WantedBy(plant, hatch, good), MostOf(good.thing));
                    if (wants <= 0 || SourceOf(good.thing!, plant, hatch.both) is not { } from) continue;
                    (to, what, store, many, emptiest) = (plant, from.thing, from.store, wants, full);
                    break;
                }
            }
        if (to == null) return false;
        Carry(what!, store, many, to.parent, IntVec3.Invalid);
        return true;
    }

    /// <summary>A furnace that melts scrap, charged with any steel thing its own list allows that lies beneath the beam, the nearest first.</summary>
    bool ChargeOne()
    {
        if (loose.Count == 0) return false;
        Vector3 here = At(along.At(Now), across.At(Now));
        foreach (CompPhobosPlant plant in plants)
        {
            if (plant.parent.GetComp<CompPhobosScrapIntake>() is not { HasRoom: true } intake) continue;
            Thing? nearest = null;
            float least = float.MaxValue;
            foreach (Thing stack in loose)
            {
                float far = (stack.DrawPos - here).sqrMagnitude;
                if (far >= least || intake.Takes(stack) <= 0) continue;
                least = far;
                nearest = stack;
            }
            if (nearest == null) continue;
            Carry(nearest, "", Mathf.Min(intake.Takes(nearest), MostOf(nearest.def)), plant.parent, IntVec3.Invalid);
            return true;
        }
        return false;
    }

    static int WantedBy(CompPhobosPlant plant, Thing held) => WantedBy(plant, held.def) is > 0 and var wants ? wants : plant.parent.GetComp<CompPhobosScrapIntake>()?.Takes(held) ?? 0;

    /// <summary>Another machine that has it ready, or else the nearest stack. Between two stores both ways nothing is carried: it would only go round.</summary>
    (Thing thing, string store)? SourceOf(ThingDef def, CompPhobosPlant but, bool toBoth)
    {
        foreach (CompPhobosPlant plant in plants)
        {
            if (plant == but) continue;
            foreach (PlantHatch hatch in plant.Hatches)
            {
                if (!(hatch.gives || (hatch.both && !toBoth)) || Ready(plant, hatch) <= 0) continue;
                if ((hatch.both ? hatch.goods[plant.HeldFor(hatch)] : hatch.goods[0]).thing == def) return (plant.parent, hatch.vessel);
            }
        }
        Vector3 here = At(along.At(Now), across.At(Now));
        Thing? nearest = null;
        float least = float.MaxValue;
        foreach (Thing stack in loose)
        {
            if (stack.def != def) continue;
            float far = (stack.DrawPos - here).sqrMagnitude;
            if (far >= least) continue;
            least = far;
            nearest = stack;
        }
        return nearest == null ? null : (nearest, "");
    }

    /// <summary>What a machine has made, to storage beneath the beam: a shelf beside the forging press, for its smith.</summary>
    bool EmptyOne()
    {
        if (storage.Count == 0) return false;
        foreach (CompPhobosPlant plant in plants)
            foreach (PlantHatch hatch in plant.Hatches)
            {
                int ready = Ready(plant, hatch);
                if (ready <= 0) continue;
                ThingDef def = (hatch.both ? hatch.goods[plant.HeldFor(hatch)] : hatch.goods[0]).thing!;
                if (!samples.TryGetValue(def, out Thing? sample)) samples[def] = sample = ThingMaker.MakeThing(def);
                IntVec3 cell = StorageFor(sample, StoragePriority.Unstored);
                if (!cell.IsValid) continue;
                Carry(plant.parent, hatch.vessel, Mathf.Min(ready, MostOf(def)), null, cell);
                return true;
            }
        return false;
    }

    /// <summary>Loose goods, to storage beneath the beam that wants them more than where they lie.</summary>
    bool StoreOne()
    {
        if (storage.Count == 0) return false;
        foreach (Thing stack in loose)
        {
            // Left alone where haulers would leave it: chunks nobody asked for stay where they are.
            if (!stack.def.alwaysHaulable && parent.Map.designationManager.DesignationOn(stack, DesignationDefOf.Haul) == null && !stack.IsInValidStorage()) continue;
            IntVec3 cell = StorageFor(stack, StoreUtility.CurrentStoragePriorityOf(stack));
            if (!cell.IsValid) continue;
            Carry(stack, "", Mathf.Min(stack.stackCount, MostOf(stack.def)), null, cell);
            return true;
        }
        return false;
    }

    /// <summary>The best storage beneath the beam for a thing that ranks above this; of several alike, where its winch has least to go.</summary>
    IntVec3 StorageFor(Thing thing, StoragePriority above)
    {
        Vector3 here = At(along.At(Now), across.At(Now));
        IntVec3 best = IntVec3.Invalid;
        float least = float.MaxValue;
        StoragePriority priority = above;
        foreach ((SlotGroup group, IntVec3 cell) in storage)
        {
            StoragePriority ranks = group.Settings.Priority;
            if (ranks <= above || ranks < priority) continue;
            float far = (cell.ToVector3Shifted() - here).sqrMagnitude;
            if ((ranks == priority && far >= least) || !group.parent.Accepts(thing) || !StoreUtility.IsGoodStoreCell(cell, parent.Map, thing, null, parent.Faction)) continue;
            (priority, least, best) = (ranks, far, cell);
        }
        return best;
    }

    /// <summary>A new place for what hangs from its hook: a machine, storage, or the nearest clear ground. False with none at all.</summary>
    bool FindPlace(Thing held)
    {
        Survey();
        try
        {
            return FindPlaceNow(held);
        }
        finally
        {
            Forgotten();
        }
    }

    bool FindPlaceNow(Thing held)
    {
        foreach (CompPhobosPlant plant in plants)
        {
            if (plant.parent == source || WantedBy(plant, held) <= 0) continue;
            (machineTo, cellTo, onGround) = (plant.parent, IntVec3.Invalid, false);
            return true;
        }
        IntVec3 cell = StorageFor(held, StoragePriority.Unstored);
        bool ground = !cell.IsValid;
        if (ground)
            foreach (IntVec3 near in GenRadial.RadialCellsAround(NearestOnMap(At(along.At(Now), across.At(Now)), parent.Map), 20f, useCenter: true))
            {
                if (!Over(near) || !near.Standable(parent.Map) || near.GetFirstItem(parent.Map) != null || near.GetFirstBuilding(parent.Map) is { def.IsDoor: true }) continue;
                cell = near;
                break;
            }
        (machineTo, cellTo, onGround) = (null, cell, ground);
        return cell.IsValid;
    }

    // ---- What the player reads ----

    private protected override string StateWords(string key) => ("PhobosHoist_State" + key).Translate(HallTrackRule.Narrowest.Named("NARROWEST"), HallTrackRule.Widest.Named("WIDEST"), HallTrackRule.Shortest.Named("SHORTEST")).Resolve();
    private protected override string? WindWords() => null;
    private protected override (string label, string desc) PinWords() => ("PhobosHoist_Pin".Translate(), "PhobosHoist_PinDesc".Translate());
    private protected override string OutOfReach(NamedArgument carrier) => "PhobosHoist_OutOfReach".Translate(carrier).Resolve();
    private protected override string NoGround(NamedArgument part) => "PhobosHoist_NoGround".Translate(part).Resolve();
    private protected override (string desc, string stop, string noTrack, string will) UnloadWords() => ("PhobosHoist_UnloadDesc", "PhobosHoist_StopUnloadingDesc", "PhobosHoist_NoHallYet", "PhobosHoist_WillUnload");

    private protected override string? Orders()
    {
        if (!OnErrand) return base.Orders();
        string goal = (machineTo?.LabelShort ?? (onGround ? "PhobosHoist_Ground" : "PhobosHoist_Storage").Translate().Resolve());
        if (Goods is { } held) return "PhobosHoist_OrdersCarries".Translate(held.LabelShort.Named("GOODS"), goal.Named("GOAL")).Resolve();
        if (leg is not (Leg.ToGoods or Leg.Lower) || source == null) return null;
        return outlet == "" ? "PhobosHoist_OrdersFetches".Translate(source.LabelShort.Named("GOODS"), goal.Named("GOAL")).Resolve() : "PhobosHoist_OrdersEmpties".Translate(source.LabelShort.Named("MACHINE"), goal.Named("GOAL")).Resolve();
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        if (HasTrack) base.PostDrawExtraSelectionOverlays();
        else if (parent.Spawned) HoistHalls.Show(parent.Map, parent.Position);
    }

    // ---- How it is drawn ----

    /// <summary>One girder of the gantry's bridge picture, the lower one: where it lies in the picture's height, as shares from the bottom. Its plain part is longer than the widest hall.</summary>
    const float GirderLow = 0.247f, GirderHigh = 0.419f;

    [Unsaved] Mesh? girder;
    [Unsaved] int girderOf = -1;

    private protected override Thing? Hanging => Load ?? Goods;
    private protected override float HangsUp(bool loaded) => loaded ? 1.3f : 0.9f;

    private protected override void DrawNow(int now)
    {
        if (Props.bridge == null || Props.trolley == null || Props.carriage == null || Props.hook == null) return;
        // Under a roof, over everybody in it, and never over the roof's own drawing of smoke or weather.
        float high = AltitudeLayer.MoteOverhead.AltitudeFor(), turned = track.AlongX ? 90f : 0f, down = (float)hook.At(now);
        double place = along.At(now);
        Vector3 winch = At(place, across.At(now)), middle = At(place, track.Gauge / 2.0), low = At(place, 0.35), far = At(place, track.Gauge - 0.35);
        Vector3 fall = new(0.25f, 0f, -0.35f);
        float length = track.Gauge - 0.4f, deep = Props.bridge.drawSize.y * (GirderHigh - GirderLow);
        if (girder == null || girderOf != track.Gauge)
        {
            if (girder != null) Object.Destroy(girder);
            float share = length / Props.bridge.drawSize.x;
            girder = Cut(new Vector2(length, deep), new Rect(0.5f - share / 2f, GirderLow, share, GirderHigh - GirderLow));
            girderOf = track.Gauge;
        }
        Plane(middle + fall, high, new Vector2(length, deep), turned, SolidColorMaterials.SimpleSolidColorMaterial(ShadeOfBeam));
        // Each truck covers the cut end of the beam. The two are turned about, so their lamps are not side by side.
        Picture(Props.carriage, low, high + 0.022f, turned + 180f);
        Picture(Props.carriage, far, high + 0.022f, turned);
        Graphics.DrawMesh(girder, Matrix4x4.TRS(new Vector3(middle.x, high + 0.02f, middle.z), Quaternion.AngleAxis(turned, Vector3.up), Vector3.one), Props.bridge.Graphic.MatSingle, 0);
        Vector3 hangs = HookAt(now), ropes = winch - new Vector3(0f, 0f, 0.3f);
        if (Hanging is { } held)
        {
            float grown = 1f + 0.1f * (1f - down);
            Vector2 size = held.Graphic.drawSize;
            Plane(hangs + fall * (1f - down), high + 0.025f, size * 1.1f, 0f, Shadow);
            Plane(hangs, high + 0.03f, size * grown, 0f, held.Graphic.MatSingleFor(held));
            hangs += new Vector3(0f, 0f, 0.25f);
        }
        Rope(ropes, hangs + new Vector3(0f, 0f, 0.25f), high + 0.035f);
        Picture(Props.hook, hangs, high + 0.04f, 0f);
        Picture(Props.trolley, winch, high + 0.05f, turned);
        if (!Moving(now) || !BuildingFx.Shown) return;
        // The lamp on each truck, in turn, while anything of it moves.
        Vector3 lamp = Quaternion.AngleAxis(turned, Vector3.up) * new Vector3(0f, 0f, Props.carriage.drawSize.y * TruckLamp);
        if (FxRule.LampLit(true, now, LampPeriod, 0, 0.4)) Lamp(far + lamp, TruckLampSize);
        if (FxRule.LampLit(true, now, LampPeriod, 0.5, 0.4)) Lamp(low - lamp, TruckLampSize);
    }

    /// <summary>How far from its middle the truck's lamp is in its picture, as a share of it, and how large the light is, in cells.</summary>
    const float TruckLamp = 0.246f, TruckLampSize = 0.2f;

    static readonly Color ShadeOfBeam = new(0f, 0f, 0f, 0.16f);
}
