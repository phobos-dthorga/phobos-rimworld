using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// Makes a building the post of a travelling hoist (Framework 0.1068.0): a gantry crane's own figures and pictures, and how much it lifts of ordinary goods at a time. Its
/// carriage is the truck that runs along each wall, its bridge a plain girder as long as the widest hall, of which it shows as much as its hall is wide. It needs no rail, no
/// wind figures and no operator.
/// </summary>
public class CompProperties_PhobosTravellingHoist : CompProperties_PhobosGantryCrane
{
    public float liftKilograms = 1000f;

    public CompProperties_PhobosTravellingHoist() => compClass = typeof(CompPhobosTravellingHoist);

    protected override IEnumerable<string> OfItsOwn(ThingDef parentDef)
    {
        if (liftKilograms <= 0f) yield return "is a hoist that lifts nothing";
        if (parentDef.size != IntVec2.One) yield return "is a hoist whose post is larger than one cell, so the wall it stands at is not certain";
    }
}

/// <summary>
/// A travelling hoist under a roof (Framework 0.1068.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM250): a beam from the wall its post stands at to the one opposite, which
/// travels along both. It is a gantry crane with other rails and no wind, so heavy parts, builds and vehicles beneath it are the crane's own code. Between them it carries goods by
/// itself: what a machine beneath it needs, out of another machine or from a stack that lies there; what a machine has made, to storage beneath it; and loose goods, to where the storage
/// wants them. It takes nothing anybody has claimed or forbidden, and brings nothing from outside its hall.
/// <para>Cost: as a gantry crane, and a look over the hall's machines and storage four times in a thousand ticks while it has nothing to do.</para>
/// </summary>
public partial class CompPhobosTravellingHoist : CompPhobosGantryCrane
{
    /// <summary>Where it stands with goods: on the way to them, over them, and so on to where they go.</summary>
    enum Leg { None, ToGoods, Lower, Raise, ToPlace, SetDown, RaiseEmpty }

    const int AskTicks = 250;

    Leg leg;
    Thing? source; // a machine, or a stack
    string outlet = ""; // which of that machine's stores
    int count;
    Thing? machineTo; // a machine that wants them, or else a cell
    IntVec3 cellTo = IntVec3.Invalid;
    bool onGround; // that cell is only clear ground
    [Unsaved] int askAt;

    public new CompProperties_PhobosTravellingHoist Props => (CompProperties_PhobosTravellingHoist)props;
    Thing? Goods => load.Count > 0 && load[0] is not PhobosHeavyPart ? load[0] : null;

    private protected override string SeenAs => "hoist-";
    private protected override float Hang => 1.2f;
    private protected override double NearestRail => 0.8;
    private protected override bool Clear(IntVec3 cell) => cell.Roofed(parent.Map);
    private protected override double WindKnots => 0;
    private protected override bool OnErrand => leg != Leg.None;
    public override bool WantsOperator => false;
    private protected override CraneTrackFault FindTrack(out CraneTrack found) => HoistHalls.Find(parent.Map, parent.Position, out found);
    private protected override bool Shares(CompPhobosGantryCrane other, CraneTrack rails) => other is CompPhobosTravellingHoist hoist && hoist.track.Crosses(rails);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref leg, "PhobosHoist_Leg");
        Scribe_References.Look(ref source, "PhobosHoist_Source");
        Scribe_Values.Look(ref outlet, "PhobosHoist_Outlet", "");
        Scribe_Values.Look(ref count, "PhobosHoist_Count");
        Scribe_References.Look(ref machineTo, "PhobosHoist_MachineTo");
        Scribe_Values.Look(ref cellTo, "PhobosHoist_CellTo", IntVec3.Invalid);
        Scribe_Values.Look(ref onGround, "PhobosHoist_OnGround");
        outlet ??= "";
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        End();
    }

    void End()
    {
        leg = Leg.None;
        source = machineTo = null;
        outlet = "";
        count = 0;
        cellTo = IntVec3.Invalid;
        onGround = false;
    }

    // ---- One errand ----

    private protected override void ErrandAgain(int now)
    {
        leg = load.Count > 0 ? Leg.Raise : Leg.RaiseEmpty;
        Hook(down: false, now);
    }

    private protected override bool Errand(int now, bool toPins)
    {
        switch (leg)
        {
            case Leg.None:
                if (toPins || now < askAt) return false;
                askAt = now + AskTicks;
                if (!Choose()) return false;
                leg = Leg.ToGoods;
                GoOver(SpotOf(source!), now);
                return true;
            case Leg.ToGoods:
                if (toPins || !StillThere())
                {
                    End();
                    BoundHere(now);
                    return true;
                }
                leg = Leg.Lower;
                Hook(down: true, now);
                return true;
            case Leg.Lower:
                leg = Fetch() ? Leg.Raise : Leg.RaiseEmpty;
                Hook(down: false, now);
                return true;
            case Leg.Raise:
                if (Goods is not { } up)
                {
                    leg = Leg.RaiseEmpty;
                    return true;
                }
                // With nowhere at all to set it down it holds it, and looks again.
                if (!StillWanted(up))
                {
                    if (now < askAt) return false;
                    askAt = now + AskTicks;
                    if (!FindPlace(up)) return false;
                }
                leg = Leg.ToPlace;
                GoOver(machineTo != null ? SpotOf(machineTo) : cellTo.ToVector3Shifted(), now);
                return true;
            case Leg.ToPlace:
                if (Goods is not { } held || !StillWanted(held))
                {
                    leg = Leg.Raise;
                    return true;
                }
                leg = Leg.SetDown;
                Hook(down: true, now);
                return true;
            case Leg.SetDown:
                SetDown();
                leg = load.Count > 0 ? Leg.Raise : Leg.RaiseEmpty;
                Hook(down: false, now);
                return true;
            default:
                End();
                askAt = now; // and looks at once for the next
                return true;
        }
    }

    /// <summary>The middle of what of it lies beneath the beam, which is all a hook needs.</summary>
    Vector3 SpotOf(Thing thing)
    {
        Vector3 sum = Vector3.zero;
        int cells = 0;
        foreach (IntVec3 cell in thing.OccupiedRect())
        {
            if (!Over(cell)) continue;
            sum += cell.ToVector3Shifted();
            cells++;
        }
        return cells == 0 ? thing.DrawPos : sum / cells;
    }

    bool IsUnder(Thing thing)
    {
        if (!thing.Spawned || thing.Map != parent.Map) return false;
        foreach (IntVec3 cell in thing.OccupiedRect()) if (Over(cell)) return true;
        return false;
    }

    /// <summary>A stack nobody has a claim on, lying beneath the beam.</summary>
    bool IsLoose(Thing thing) => thing.Spawned && thing.def.category == ThingCategory.Item && thing is not (PhobosHeavyPart or Corpse) && Over(thing.Position)
        && !thing.IsForbidden(parent.Faction) && !thing.IsBurning() && thing.def.EverHaulable && !parent.Map.reservationManager.IsReservedByAnyoneOf(thing, parent.Faction);

    int MostOf(ThingDef def) => Mathf.Max(1, Mathf.FloorToInt(Props.liftKilograms / Mathf.Max(0.001f, def.BaseMass)));

    bool StillThere()
    {
        if (source is not { Destroyed: false } from) return false;
        if (outlet == "") return IsLoose(from);
        return IsUnder(from) && from.TryGetComp<CompPhobosPlant>() is { } plant && plant.Hatches.Any(hatch => hatch.vessel == outlet && Ready(plant, hatch) > 0);
    }

    bool Fetch()
    {
        if (!StillThere()) return false;
        Thing? taken;
        if (outlet == "") taken = source!.SplitOff(Mathf.Min(count, source.stackCount));
        else
        {
            CompPhobosPlant plant = source!.TryGetComp<CompPhobosPlant>()!;
            taken = PlantHands.Draw(plant, plant.Hatches.First(hatch => hatch.vessel == outlet && Ready(plant, hatch) > 0), count, forced: false, StreamRoute.Machine);
        }
        return taken != null && load.TryAddOrTransfer(taken, canMergeWithExistingStacks: false);
    }

    bool StillWanted(Thing held)
    {
        if (machineTo != null) return machineTo.TryGetComp<CompPhobosPlant>() is { } plant && Usable(plant) && WantedBy(plant, held) > 0;
        return cellTo.IsValid && Over(cellTo) && (onGround ? cellTo.Standable(parent.Map) : cellTo.GetSlotGroup(parent.Map) is { } group && group.parent.Accepts(held) && StoreUtility.IsGoodStoreCell(cellTo, parent.Map, held, null, parent.Faction));
    }

    void SetDown()
    {
        if (Goods is not { } held) return;
        string how = machineTo != null ? "machine" : onGround ? "ground" : "storage";
        string name = held.LabelCapNoCount;
        int before = held.stackCount, put = 0;
        if (machineTo != null)
        {
            if (machineTo.TryGetComp<CompPhobosPlant>() is { } plant && StillWanted(held))
            {
                if (WantedBy(plant, held.def) > 0)
                {
                    put = PlantHands.Give(plant, held.def, before, StreamRoute.Machine);
                    if (put > 0) held.SplitOff(put).Destroy();
                }
                else if (plant.parent.GetComp<CompPhobosScrapIntake>() is { } intake)
                {
                    put = intake.PutIn(held, StreamRoute.Machine);
                    how = "scrap";
                }
            }
        }
        else if (cellTo.IsValid)
        {
            load.TryDrop(held, cellTo, parent.Map, onGround ? ThingPlaceMode.Near : ThingPlaceMode.Direct, out Thing _);
            put = before - (Goods?.stackCount ?? 0);
        }
        // What is left over looks for another place.
        machineTo = null;
        cellTo = IntVec3.Invalid;
        onGround = false;
        if (put > 0 && Seen.Wants("framework.hoist-carried", parent, how))
            Seen.Note("framework.hoist-carried", parent, name, how, new[] { new KeyValuePair<string, double>("count", put) });
    }
}
