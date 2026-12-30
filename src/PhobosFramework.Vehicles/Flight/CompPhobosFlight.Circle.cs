using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>One guided thing to be let go from wherever she flies, and its own target (Framework 0.1013.0). Saved with the aircraft.</summary>
public sealed class CircleAim : IExposable
{
    /// <summary>The weapon, by its key (<see cref="RunStore.Key"/>).</summary>
    public string weaponKey = "";
    public LocalTargetInfo target = LocalTargetInfo.Invalid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref weaponKey, "weaponKey", "");
        Scribe_TargetInfo.Look(ref target, "target", LocalTargetInfo.Invalid);
    }
}

/// <summary>What one waits for before it may be let go from the circle.</summary>
public enum CircleWait
{
    None,
    /// <summary>The aircraft is dropping loads, off the map or not in steady flight.</summary>
    Busy,
    /// <summary>The target is not within reach from where she is now.</summary>
    Far,
    /// <summary>The target went beneath a mountain's roof.</summary>
    Mountain,
    NoLight,
    NoSignal,
    NotSending,
    /// <summary>What covers it is still opening.</summary>
    Opening,
}

/// <summary>
/// Letting guided things go from her circle, or from wherever she flies (Framework 0.1013.0; docs/development/aircraft/vehicle-ac130u.md, GS37): no line and
/// no path. She flies on as she was and her guns go on firing; each leaves once its target is within the kind's
/// <see cref="PhobosAttackRunKindDef.circleReachCells"/>, in any direction, and what guides it is there. Any run kind may allow it. The placer, the friends
/// counted, the fall and the burst are the attack run's own. Costs nothing until an order is given, then one look every <see cref="LookTicks"/> ticks.
/// </summary>
public partial class CompPhobosFlight
{
    const int LookTicks = 15;

    List<CircleAim> circleAims = new();
    int circleLastLeft = -9999;
    // The kinds the player set to a run, for this aircraft; every other that may is let go from the circle.
    List<PhobosAttackRunKindDef> kindsOnRun = new();
    // What the first of them waits for, as last looked at; not saved.
    CircleWait circleWaits;

    /// <summary>What is still to be let go, in the order it was asked for.</summary>
    public IReadOnlyList<CircleAim> CircleAims => circleAims;

    /// <summary>Whether this aircraft lets this kind go from where she flies, by the player's choice (the first choice is that she does).</summary>
    public bool FromCircle(PhobosAttackRunKindDef kind) => kind.circleReachCells > 0f && !kindsOnRun.Contains(kind);

    public void SetFromCircle(PhobosAttackRunKindDef kind, bool fromCircle)
    {
        kindsOnRun.Remove(kind);
        if (!fromCircle) kindsOnRun.Add(kind);
    }

    void ExposeCircle()
    {
        // An aircraft that never used it writes nothing.
        if (Scribe.mode != LoadSaveMode.Saving || circleAims.Count > 0) Scribe_Collections.Look(ref circleAims, "PhobosFlight_CircleAims", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.Saving || kindsOnRun.Count > 0) Scribe_Collections.Look(ref kindsOnRun, "PhobosFlight_KindsOnRun", LookMode.Def);
        Scribe_Values.Look(ref circleLastLeft, "PhobosFlight_CircleLastLeft", -9999);
        circleAims ??= new List<CircleAim>();
        kindsOnRun ??= new List<PhobosAttackRunKindDef>();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        circleAims.RemoveAll(a => a == null || a.weaponKey.NullOrEmpty() || !a.target.IsValid);
        kindsOnRun.RemoveAll(k => k == null);
    }

    // ---- The order ----

    int WaitingOf(string weaponKey)
    {
        int waiting = 0;
        for (int i = 0; i < circleAims.Count; i++)
        {
            if (circleAims[i].weaponKey == weaponKey) waiting++;
        }
        return waiting;
    }

    /// <summary>How many more targets she takes for this weapon now: up to the kind's most at once, and never more than hang aboard.</summary>
    public int CircleRoom(RunWeapon weapon) => Math.Max(0, Math.Min(weapon.Kind.maxTargets, weapon.Rounds) - WaitingOf(weapon.Key));

    /// <summary>Why this weapon cannot be let go from here, before any target is marked, or null. Her operators aim it, so her pilot need not be shown the
    /// ground at night.</summary>
    public string? CircleRefusal(RunWeapon weapon) => AloftRefusal() ?? weapon.Refusal()
        ?? (CircleRoom(weapon) > 0 ? null : "PhobosCircle_RefuseMany".Translate(WaitingOf(weapon.Key).Named("COUNT"), weapon.Kind.unitsLabel.Named("UNITS")).Resolve());

    /// <summary>Whether a place ever comes within this reach from the circle she flies, or from where she hovers. Flying on, she may yet come nearer to any.</summary>
    public bool CircleReaches(double px, double pz, double reach) => state == FlightState.Orbit && !float.IsNaN(orbitX)
        ? ReleaseRule.NearestFromCircle(orbitX, orbitZ, orbitRadius, px, pz) <= reach
        : state != FlightState.Hover || ReleaseRule.InsideReach(Pose, px, pz, reach, 180);

    /// <summary>The player's order (GS37): one for each target, on top of those that still wait. False, with the reason said, where refused.</summary>
    public bool OrderFromCircle(RunStore weapon, RunAims aims)
    {
        VehiclePawn v = Vehicle;
        string? refused = CircleRefusal(weapon);
        RunLayout? layout = refused == null ? RunLayout.LayFromCircle(this, weapon, aims) : null;
        refused ??= layout!.Refusal;
        if (refused != null)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        for (int i = 0; i < layout!.Landings.Count; i++) circleAims.Add(new CircleAim { weaponKey = weapon.Key, target = layout.Landings[i].Target });
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        Messages.Message("PhobosCircle_MsgOrdered".Translate(who, layout.Landings.Count.Named("COUNT"), weapon.Kind.unitsLabel.Named("UNITS")).Resolve(), v,
            MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("aircraft.circle-ordered", v, weapon.Kind.defName))
            Seen.Note("aircraft.circle-ordered", v, weapon.Label, weapon.Kind.defName, new List<KeyValuePair<string, double>>
            {
                new("targets", layout.Landings.Count), new("friends", layout.Friends.Count), new("circling", state == FlightState.Orbit ? 1 : 0),
            });
        return true;
    }

    /// <summary>The player calls off what has not left yet; it stays aboard.</summary>
    public void CancelCircle()
    {
        if (circleAims.Count == 0) return;
        Messages.Message("PhobosCircle_MsgCancelled".Translate(Vehicle.LabelShort.Named("VEHICLE"), circleAims.Count.Named("COUNT")).Resolve(), Vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("aircraft.circle-kept", Vehicle, "CalledOff"))
            Seen.Note("aircraft.circle-kept", Vehicle, circleAims[0].weaponKey, "CalledOff", new List<KeyValuePair<string, double>>
            {
                new("waiting", circleAims.Count), new("aboard", AttackRunWeapons.Find(this, circleAims[0].weaponKey)?.Rounds ?? 0),
            });
        circleAims.Clear();
    }

    // ---- Each look ----

    static bool Gone(LocalTargetInfo target, Map map) => target.Thing is { } thing && (!thing.Spawned || thing.Map != map || thing is Pawn { Dead: true });

    /// <summary>Lets go of the first that may leave now, one at a time and never sooner after the last than its kind asks (GS37).</summary>
    void CircleStep(int now)
    {
        VehiclePawn v = Vehicle;
        circleWaits = CircleWait.None;
        bool first = true;
        for (int i = 0; i < circleAims.Count; i++)
        {
            CircleAim aim = circleAims[i];
            var weapon = AttackRunWeapons.Find(this, aim.weaponKey) as RunStore;
            string? lost = weapon == null || weapon.Refusal() != null ? "Empty" : Gone(aim.target, v.Map) ? "Gone" : null;
            if (lost != null)
            {
                circleAims.RemoveAt(i--);
                Messages.Message(("PhobosCircle_Msg" + lost).Translate(v.LabelShort.Named("VEHICLE"), RunLayout.TargetName(aim.target).Named("TARGET")).Resolve(), v, MessageTypeDefOf.CautionInput, historical: false);
                if (Seen.Wants("aircraft.circle-kept", v, lost)) Seen.Note("aircraft.circle-kept", v, aim.weaponKey, lost);
                continue;
            }
            CircleWait waits = WaitsFor(weapon!, aim.target);
            if (first) circleWaits = waits;
            first = false;
            if (waits != CircleWait.None || now - circleLastLeft < weapon!.Kind.secondsBetween * TicksPerSecond || !LetGoAt(weapon, aim.target)) continue;
            circleAims.RemoveAt(i);
            circleLastLeft = now;
            return;
        }
    }

    /// <summary>What this one waits for now. One whose cover must open is told to make ready once all else is well.</summary>
    CircleWait WaitsFor(RunStore weapon, LocalTargetInfo target)
    {
        Map map = Vehicle.Map;
        if (Dropping || BeyondEdge || !FlightStates.Steady(state)) return CircleWait.Busy;
        Vector3 there = ReleaseLanding.TargetPoint(target);
        if (!ReleaseRule.InsideReach(Pose, there.x, there.z, weapon.Kind.circleReachCells, 180)) return CircleWait.Far;
        IntVec3 cell = GunLineLanding.CellAt(there.x, there.z);
        if (!cell.InBounds(map) || cell.GetRoof(map) is { isThickRoof: true }) return CircleWait.Mountain;
        if (weapon.Kind.shape == RunShape.Seeker)
        {
            if (!GroundSeekers.Finds(map, Vehicle.Faction, target.Thing)) return CircleWait.NotSending;
        }
        else if (weapon.Figures.guidance == StoreGuidance.Laser)
        {
            if (!TargetLights.Lit(map, Vehicle.Faction, target, out _)) return CircleWait.NoLight;
        }
        else if (!NavigationSignal.On(map)) return CircleWait.NoSignal;
        if (weapon.Holder.TicksToReady(weapon.Def) <= 0) return CircleWait.None;
        weapon.Holder.MakeReady(weapon.Def);
        return CircleWait.Opening;
    }

    /// <summary>One leaves for its target, from the fullest of its stations, so that two wings empty evenly.</summary>
    bool LetGoAt(RunStore weapon, LocalTargetInfo target)
    {
        VehiclePawn v = Vehicle;
        if (weapon.Fullest() is not { } station) return false;
        var aims = new RunAims();
        aims.Targets.Add(target);
        RunLayout layout = RunLayout.LayFromCircle(this, weapon, aims);
        if (layout.Landings.Count == 0 || !weapon.Holder.Release(weapon.Def, station.Id)) return false;
        (double cells, double seconds, float height) = Fly(weapon, layout.Plan, layout.Landings[0], station);
        string how = state.ToString();
        if (Seen.Wants("aircraft.circle-released", v, how))
        {
            Vector3 there = ReleaseLanding.TargetPoint(target);
            Seen.Note("aircraft.circle-released", v, weapon.Label, how, new List<KeyValuePair<string, double>>
            {
                new("cells", cells), new("seconds", seconds), new("metresUp", height), new("left", weapon.Rounds),
                new("offNose", Math.Abs(FlightPathRule.Turn(heading, FlightPathRule.HeadingTo(there.x - x, there.z - z, heading)))),
            });
        }
        return true;
    }

    /// <summary>What is still to be let go and what it waits for, for her inspect text; null with nothing waiting.</summary>
    string? CircleInspect()
    {
        if (circleAims.Count == 0) return null;
        NamedArgument count = circleAims.Count.Named("COUNT"), target = RunLayout.TargetName(circleAims[0].target).Named("TARGET");
        string why = ("PhobosCircle_Waits" + circleWaits).Translate(target).Resolve();
        return "PhobosCircle_Inspect".Translate(count, why.Named("WHY")).Resolve();
    }
}

public sealed partial class RunLayout
{
    /// <summary>Whether it is let go from where she flies, with no line and no way onto one.</summary>
    public bool FromHere;

    /// <summary>
    /// Lays out what she would let go from where she is, one for each target (GS37): where each comes down, who of ours is in it, and why it may not be. The
    /// same places, reaches and friends as a run's.
    /// </summary>
    public static RunLayout LayFromCircle(CompPhobosFlight flight, RunStore weapon, RunAims aims)
    {
        VehiclePawn vehicle = flight.Vehicle;
        Map map = vehicle.Map;
        PhobosAttackRunKindDef kind = weapon.Kind;
        FlightPose from = flight.Pose;
        Vector3 first = ReleaseLanding.TargetPoint(aims.Targets[0]);
        double toward = FlightPathRule.HeadingTo(first.x - from.X, first.z - from.Z, from.Heading);
        var layout = new RunLayout { Kind = kind, FromHere = true, Line = new FlightPose(first.x, first.z, toward), Speed = flight.Speed, HeightCells = GunLineLanding.HeightCells(flight, kind) };
        layout.Plan = RunPlan.For(flight, weapon, false, aims, 0, toward);
        bool thick = layout.LayStores(flight, weapon, map, aims);
        // Drawn round her, not round each target.
        layout.ReachCells = 0f;
        CountFriends(layout, map, vehicle);
        layout.Refusal = weapon.Refusal() ?? NoSignal(weapon, map) ?? layout.FarRefusal(flight, weapon);
        if (layout.Refusal != null) return layout;
        if (layout.Plan.Count <= 0 || !layout.Plan.Targeted) layout.Refusal = "PhobosAttackRun_RefuseNoStores".Translate(vehicle.LabelShort.Named("VEHICLE"), weapon.Label.Named("WEAPON")).Resolve();
        else if (thick) layout.Refusal = "PhobosAttackRun_RefuseMountain".Translate().Resolve();
        return layout;
    }

    /// <summary>Why one that finds its way by the navigation signal alone cannot be let go here, or null (<see cref="PhobosAttackRunKindDef.guidedOnly"/>).</summary>
    static string? NoSignal(RunWeapon weapon, Map map) =>
        weapon is RunStore { Kind.guidedOnly: true, Figures.guidance: StoreGuidance.Satellite } && !NavigationSignal.On(map) ? "PhobosAttackRun_RefuseNoSignal".Translate(weapon.Label.Named("WEAPON")).Resolve() : null;

    /// <summary>Why a target cannot be struck from the circle she flies, or null.</summary>
    string? FarRefusal(CompPhobosFlight flight, RunStore weapon)
    {
        for (int i = 0; i < Landings.Count; i++)
        {
            StoreLanding landing = Landings[i];
            if (landing.Meets == RoundMeets.OffMap) return "PhobosAttackRun_RefuseOffMap".Translate().Resolve();
            NamedArgument target = TargetName(landing.Target).Named("TARGET");
            if (Kind.shape == RunShape.Seeker && !GroundSeekers.Finds(flight.Vehicle.Map, flight.Vehicle.Faction, landing.Target.Thing))
                return "PhobosAttackRun_RefuseNotSending".Translate(target, weapon.Label.Named("WEAPON")).Resolve();
            if (!flight.CircleReaches(landing.At.X, landing.At.Z, Kind.circleReachCells))
                return "PhobosCircle_RefuseFar".Translate(target, Kind.circleReachCells.ToString("0").Named("REACH")).Resolve();
        }
        return null;
    }
}
