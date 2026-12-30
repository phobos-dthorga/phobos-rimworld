using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// Letting things go on an attack run (Framework 0.919.0, slice ar-s2; docs/development/aircraft-attack-runs.md, AR20 to AR25): each leaves as she
/// comes to its place on the line, from the station it hangs on, and is carried down by the map's own attack runs.
/// </summary>
public partial class CompPhobosFlight
{
    /// <summary>How long before the first may leave its holder is told to make ready, on top of what it says it needs, ticks.</summary>
    const int ReadyMarginTicks = 60;

    /// <summary>Lets go of everything now due (AR10): a bomb or a rocket inside the kind's degrees and cells of the line, a guided one with its target
    /// inside its reach and, where it follows a light or a transmitter, with that there. What is not let go stays aboard.</summary>
    void ReleaseDue(AttackRun r, PhobosAttackRunKindDef kind, double open, double close)
    {
        VehiclePawn v = Vehicle;
        if (AttackRunWeapons.Find(this, r.weaponKey) is not RunStore weapon)
        {
            EndRun(RunEnd.Empty);
            return;
        }
        int ready = weapon.Holder.TicksToReady(weapon.Def);
        if (r.along >= open - RunSpeed(kind) * (ready + ReadyMarginTicks) / 60.0 && r.along <= close) weapon.Holder.MakeReady(weapon.Def);
        if (!r.onLine) return;
        RunPlan plan = r.Plan;
        FlightPose line = r.Line;
        double at = AttackRunRule.OnLine(line, x, z).Along;
        while (run == r && r.fired + r.held < plan.Count && plan.Drops[r.fired + r.held].leaves <= at)
        {
            int index = r.fired + r.held;
            // Framework 0.958.3: where it hangs is read before it is let go. The last one off a station left that station out of the holder's list,
            // so it was drawn leaving from her middle.
            RunStation station = weapon.Station(plan.Drops[index].station);
            if (!MayRelease(r, weapon, plan, index) || !weapon.Holder.Release(weapon.Def, plan.Drops[index].station))
            {
                r.held++;
                if (Seen.Wants("aircraft.run-released", v, "held")) Seen.Note("aircraft.run-released", v, weapon.Label, "held");
                continue;
            }
            r.fired++;
            r.lastLeft = Find.TickManager.TicksGame;
            Launch(r, weapon, plan, index, station);
        }
    }

    bool MayRelease(AttackRun r, RunStore weapon, RunPlan plan, int index)
    {
        PhobosAttackRunKindDef kind = weapon.Kind;
        if (weapon.Refusal() != null || weapon.Holder.TicksToReady(weapon.Def) > 0) return false;
        if (!plan.Targeted) return AttackRunRule.MayFire(plan.Flown(r.Line), SwungPose, kind.maxDegreesOff, kind.maxCellsAside);
        LocalTargetInfo target = TargetOf(r, index);
        Vector3 there = ReleaseLanding.TargetPoint(target);
        if (!ReleaseRule.InsideReach(Pose, there.x, there.z, weapon.Figures.reachCells, kind.noseDegrees)) return false;
        if (kind.shape == RunShape.Seeker) return GroundSeekers.Finds(Vehicle.Map, Vehicle.Faction, target.Thing);
        if (kind.guidedOnly && weapon.Figures.guidance == StoreGuidance.Satellite) return NavigationSignal.On(Vehicle.Map);
        return weapon.Figures.guidance != StoreGuidance.Laser || TargetLights.Lit(Vehicle.Map, Vehicle.Faction, target, out _);
    }

    static LocalTargetInfo TargetOf(AttackRun r, int index) =>
        index < r.aims.Count ? r.aims[index] : new LocalTargetInfo(GunLineLanding.CellAt(r.lineX, r.lineZ));

    /// <summary>One leaves its station, where it hung until now, for where the plan puts it (or for its target).</summary>
    void Launch(AttackRun r, RunStore weapon, RunPlan plan, int index, RunStation station)
    {
        VehiclePawn v = Vehicle;
        PhobosAttackRunKindDef kind = weapon.Kind;
        int now = Find.TickManager.TicksGame;
        // In the dark with no night sight, or let go unaimed, it strays by where the crew have weaved to as it leaves (AR48).
        (double Along, double Aside) strayed = DarkAimRule.Strays(index, plan.Wide, (now + v.thingIDNumber) / (double)TicksPerSecond);
        StoreLanding landing = ReleaseLanding.Where(v.Map, r.Line, plan, index, RunPlan.HeightMetres(this, kind), RunSpeed(kind), r.Aims, strayed);
        (double cells, double seconds, float height) = Fly(weapon, plan, landing, station);
        // One that falls for want of the navigation signal is noted apart from those that are guided.
        string seen = plan.Falls ? "Unguided" : kind.shape.ToString();
        if (plan.ByDark && Seen.Wants("aircraft.run-dark-wide", v, seen))
        {
            Seen.Note("aircraft.run-dark-wide", v, weapon.Label, seen, new List<KeyValuePair<string, double>>
            {
                new("wide", plan.Wide), new("strayed", Math.Sqrt(strayed.Along * strayed.Along + strayed.Aside * strayed.Aside)),
            });
        }
        if (Seen.Wants("aircraft.run-released", v, seen))
        {
            Seen.Note("aircraft.run-released", v, weapon.Label, seen, new List<KeyValuePair<string, double>>
            {
                new("degreesOff", Math.Abs(FlightPathRule.Turn(heading, r.lineHeading))), new("cellsAhead", cells), new("seconds", seconds), new("metresUp", height),
                new("strayed", Math.Sqrt(strayed.Along * strayed.Along + strayed.Aside * strayed.Aside)),
            });
        }
        // No two of a pass are meant for one place (Framework 0.1011.0): two from one station once were.
        if (plan.Targeted || plan.Heavy || plan.Count < 2) return;
        double apart = plan.Apart(index);
        if (Seen.WantsResult("aircraft.run-apart", apart >= 1, v, seen))
            Seen.Result("aircraft.run-apart", apart >= 1, v, weapon.Label, seen, new List<KeyValuePair<string, double>> { new("apart", apart), new("aPass", plan.Count) });
    }

    /// <summary>How long a guided one flies over so many cells from here, seconds: by its own motor, or gliding, never faster over the ground than she lets it go
    /// at and never sooner down than it would fall.</summary>
    public double FlySeconds(PhobosAttackRunKindDef kind, double cells) => kind.storeSpeed > 0f ? cells / kind.storeSpeed
        : Math.Max(ReleaseRule.FallSeconds(HeightNow), cells / Math.Max(1.0, speed));

    /// <summary>How high she is, metres.</summary>
    float HeightNow => Mathf.Max(1f, climb * Props.flightHeightMetres);

    /// <summary>One into the air, from the station it hung on to where it comes down: on a run, and from her circle (Framework 0.1013.0). Gives how far it goes,
    /// how long it takes, and how high it left.</summary>
    (double Cells, double Seconds, float MetresUp) Fly(RunStore weapon, RunPlan plan, StoreLanding landing, RunStation station)
    {
        VehiclePawn v = Vehicle;
        Map map = v.Map;
        PhobosAttackRunKindDef kind = weapon.Kind;
        FlightPose left = ReleaseLanding.Point(Pose, station.Along, station.Aside), to = landing.At;
        float height = HeightNow;
        int now = Find.TickManager.TicksGame;
        double cells = Math.Sqrt((to.X - left.X) * (to.X - left.X) + (to.Z - left.Z) * (to.Z - left.Z));
        double seconds = plan.Heavy ? kind.MapFallSeconds : plan.Targeted || kind.storeSpeed > 0f ? FlySeconds(kind, cells) : ReleaseRule.FallSeconds(height);
        MapComponent_PhobosAttackRuns.Of(map)?.Add(new StoreInAir
        {
            store = weapon.Def, from = v, faction = v.Faction, fromX = (float)left.X, fromZ = (float)left.Z, fromHeight = height,
            toX = (float)to.X, toZ = (float)to.Z, heading = (float)(cells > 1 && !plan.Heavy ? FlightPathRule.HeadingTo(to.X - left.X, to.Z - left.Z, heading) : heading),
            leftTick = now, landTick = now + Math.Max(1, (int)Math.Round(seconds * 60)), target = plan.Targeted ? landing.Target : LocalTargetInfo.Invalid,
            stripShare = plan.StripShare, duds = plan.Duds,
            markX = (float)to.X, markZ = (float)to.Z, windX = plan.WindX, windZ = plan.WindZ, onGround = plan.OnGround,
        });
        IntVec3 at = GunLineLanding.CellAt(left.X, left.Z);
        if (at.InBounds(map)) weapon.Figures.releaseSound?.PlayOneShot(new TargetInfo(at, map));
        return (cells, seconds, height);
    }
}
