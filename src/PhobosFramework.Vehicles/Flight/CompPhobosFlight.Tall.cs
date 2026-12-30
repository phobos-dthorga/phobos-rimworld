using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft and the tall things it flies over (Framework 0.1021.0, slice hm-s12.3; docs/development/machines-and-chemistry/tall-things.md, HM417 to
/// HM419). It flies higher over one, on the way it was going anyway: no way round is looked for, and nothing is ever struck. A low run is looked at
/// once, as it is ordered (<see cref="TallNear.InTheWay"/>), and a landing beside one is steeper and slower. Every faction's aircraft on our flight
/// does it; an aircraft on another mod's flight knows nothing of it. Nothing here is saved.
/// </summary>
public partial class CompPhobosFlight
{
    const int TallLookTicks = 15;

    // Metres above its own flying height now, and what its last look asked for. Not saved: a load over a tower has it back up within a second.
    float over, overWanted;    // not saved
    bool overAbove;    // not saved

    // The tall thing beside the place it lands at, looked at again each second of the landing.
    IntVec3 besideCell = IntVec3.Invalid;    // not saved
    Rot4 besideRot;    // not saved
    int besideAt = -1000;    // not saved
    Thing? beside;    // not saved

    /// <summary>How fast it climbs over something, metres a second: as it climbs away from the ground.</summary>
    float ClimbMetresPerSecond => Props.flightHeightMetres / Mathf.Max(0.1f, Props.climbSeconds);

    float HalfWidth => Vehicle.VehicleDef.Size.x / 2f;

    /// <summary>The way its shadow and its lines slide from it, for the height it is at now.</summary>
    public (double X, double Z) ShadowOffsetNow => FlightPathRule.ShadowOffset(1, HeightMetresNow / FlightRules.MetresPerCell);

    /// <summary>On the low part of a run it keeps to the run's height: what stands there was looked at when it was ordered.</summary>
    bool LowOnRun
    {
        get
        {
            if (drop is { lapes: true, linedUp: true }) return true;
            if (run is not { waiting: false, kind: { } kind } r) return false;
            LowPass pass = LowOf(r.Path, kind, RunSpeed(kind), r.Path.Length + kind.leadInCells + r.Plan.LastAt - r.Plan.FirstAt + r.Plan.PastEnd);
            return r.along >= pass.LowFrom - pass.DownCells && r.along <= pass.LowTo;
        }
    }

    /// <summary>How high it flies a run laid along a way, cell by cell: down in time for its line, and up again once past its end.</summary>
    public LowPass LowOf(RunPath path, PhobosAttackRunKindDef kind, double cellsPerSecond, double clearAlong) =>
        LowOf(path.Length, clearAlong, RunPlan.HeightMetres(this, kind), cellsPerSecond);

    LowPass LowOf(double lowFrom, double lowTo, double lowMetres, double cellsPerSecond)
    {
        double whole = Props.flightHeightMetres, share = 1 - lowMetres / whole;
        return new LowPass(lowFrom, lowTo, lowMetres, whole, cellsPerSecond * Props.descentSeconds * share, cellsPerSecond * Props.climbSeconds * share);
    }

    /// <summary>One tick of its height above its own (HM417).</summary>
    void TallStep(float dt, int now)
    {
        bool looks = (now + Vehicle.thingIDNumber) % TallLookTicks == 0;
        if (looks) TallLook();
        if (over == overWanted) return;
        over = (float)TallPassRule.Step(over, overWanted, overAbove, ClimbMetresPerSecond, dt);
    }

    void TallLook()
    {
        (overWanted, overAbove) = (0f, false);
        if (state is not (FlightState.Moving or FlightState.Orbit or FlightState.Hover)) return;
        if (TallThings.On(Vehicle.Map).Count == 0) return;
        if (LowOnRun)
        {
            LowRunLook();
            return;
        }
        // The last straight to a strip has its own height; what stands beside it makes it steeper (HM419).
        if (OnApproach && wingWay!.along >= wingFinalFrom) return;
        float own = climb * Props.flightHeightMetres;
        TallNear.Gather(Vehicle.Map);
        (double wanted, bool above) = TallPassRule.Wanted(TallNear.Boxes, Pose, HalfWidth, own, ClimbMetresPerSecond, speed);
        (overWanted, overAbove) = ((float)wanted, above);
        // Read back: over a tall thing it is as far above it as it should be.
        if (above && over >= overWanted - 0.5f && Seen.Wants("aircraft.over-tall", Vehicle))
        {
            Seen.Note("aircraft.over-tall", Vehicle, values: new List<KeyValuePair<string, double>>
            {
                new("height", own + over), new("own", own), new("tall", own + wanted - TallPassRule.OverMetres),
            });
        }
    }

    /// <summary>Read back on the low part of a run: nothing beneath it reaches up to it.</summary>
    void LowRunLook()
    {
        TallNear.Gather(Vehicle.Map, seenOnly: Vehicle.Faction == RimWorld.Faction.OfPlayer);
        double height = HeightMetresNow, tallest = 0;
        for (int i = 0; i < TallNear.Boxes.Count; i++)
            if (TallNear.Boxes[i].From(x, z) <= HalfWidth && TallNear.Boxes[i].Metres > tallest) tallest = TallNear.Boxes[i].Metres;
        if (tallest <= 0) return;
        bool clear = tallest < height;
        if (Seen.WantsResult("aircraft.run-over-tall", clear, Vehicle))
            Seen.Result("aircraft.run-over-tall", clear, Vehicle, values: new List<KeyValuePair<string, double>> { new("height", height), new("tall", tallest) });
    }

    // ---- Landing beside one (HM419) ----

    /// <summary>The tall thing that makes a landing there steeper and slower, or null.</summary>
    public Thing? TallBeside(IntVec3 cell, Rot4 rot)
    {
        if (!cell.IsValid || !Vehicle.Spawned) return null;
        int now = Find.TickManager.TicksGame;
        if (besideCell == cell && besideRot == rot && now >= besideAt && now - besideAt < JudgeEveryTicks && beside is not { Spawned: false }) return beside;
        (besideCell, besideRot, besideAt) = (cell, rot, now);
        return beside = TallNear.Beside(Vehicle.Map, Vehicle.VehicleRect(cell, rot));
    }

    /// <summary>Its speed on the approach to a place: slower where something tall stands beside it, and never under the speed it leaves a strip at.</summary>
    public float ApproachSpeedAt(IntVec3 cell, Rot4 rot) =>
        TallBeside(cell, rot) == null ? ApproachSpeedNow : Mathf.Max(LiftOffSpeed, ApproachSpeedNow * (float)TallPassRule.SlowShare);

    /// <summary>How far out its descent to a strip begins, cells.</summary>
    float ApproachDescentAt(IntVec3 cell, Rot4 rot) =>
        Props.approachDescentCells * (TallBeside(cell, rot) == null ? 1f : (float)TallPassRule.SteepShare);

    /// <summary>How long it takes to settle straight down where it is to land, seconds from its flying height.</summary>
    float SettleSeconds => Props.descentSeconds * (TallBeside(landCell, landRot) == null ? 1f : (float)TallPassRule.SettleTimes);

    void NoteLandedBeside(string how)
    {
        if (TallBeside(landCell, landRot) is { } tall && Seen.Wants("aircraft.landed-beside-tall", Vehicle, how))
        {
            Seen.Note("aircraft.landed-beside-tall", Vehicle, tall.def.defName, how, new List<KeyValuePair<string, double>>
            {
                new("tall", TallThings.Of(tall)), new("cells", TallNear.CellsFrom(Vehicle.VehicleRect(landCell, landRot), tall)),
            });
        }
    }
}

/// <summary>The tall things of a map as pilots see them (Framework 0.1021.0): the ground each stands on and how high, for <see cref="TallPassRule"/>.</summary>
public static class TallNear
{
    static readonly List<TallBox> boxes = new();
    static readonly List<Thing> things = new();

    /// <summary>What the last <see cref="Gather"/> found; use it at once.</summary>
    public static IReadOnlyList<TallBox> Boxes => boxes;

    /// <summary>Lists a map's tall things. With <paramref name="seenOnly"/>, those the player has seen: a refusal must not tell of one they have not.</summary>
    public static void Gather(Map map, bool seenOnly = false)
    {
        boxes.Clear();
        things.Clear();
        IReadOnlyList<IPhobosTall> all = TallThings.On(map);
        for (int i = 0; i < all.Count; i++)
        {
            Thing thing = all[i].TallThing;
            double metres = all[i].TallMetres;
            if (metres <= 0 || !thing.Spawned || (seenOnly && thing.Position.Fogged(map))) continue;
            boxes.Add(BoxOf(thing.OccupiedRect(), metres));
            things.Add(thing);
        }
    }

    static TallBox BoxOf(CellRect rect, double metres = 0) => new(rect.minX, rect.minZ, rect.maxX + 1, rect.maxZ + 1, metres);

    /// <summary>The first tall thing a run would be flown through, or null (HM418).</summary>
    public static Thing? InTheWay(CompPhobosFlight flight, System.Func<double, FlightPose> at, LowPass pass, double from, double to)
    {
        VehiclePawn v = flight.Vehicle;
        if (TallThings.On(v.Map).Count == 0) return null;
        Gather(v.Map, seenOnly: v.Faction == RimWorld.Faction.OfPlayer);
        int met = TallPassRule.Meets(at, pass, from, to, v.VehicleDef.Size.x / 2f, boxes);
        return met < 0 ? null : things[met];
    }

    /// <summary>The tallest thing that makes a landing on this ground steeper and slower, or null (HM419).</summary>
    public static Thing? Beside(Map map, CellRect place)
    {
        if (TallThings.On(map).Count == 0) return null;
        Gather(map, seenOnly: true);
        int found = TallPassRule.Beside(BoxOf(place), boxes);
        return found < 0 ? null : things[found];
    }

    public static double CellsFrom(CellRect place, Thing thing) => TallPassRule.Apart(BoxOf(place), BoxOf(thing.OccupiedRect()));

    /// <summary>What a tall thing beside a landing place costs, in words.</summary>
    public static string BesideWords(Thing thing) =>
        "PhobosTall_Beside".Translate(thing.LabelShort.Named("THING"), TallThings.Of(thing).ToString("0").Named("METRES")).Resolve();
}
