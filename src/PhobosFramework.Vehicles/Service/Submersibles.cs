using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Sea;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>
/// What the rest of the game asks about boats that are under, and the one place orders to a whole caravan go through. The set of hidden hulls is derived and never saved: each comp puts itself
/// back when it spawns. It is here so that the patches, some of which run for every pawn in the game, cost one empty check while no boat is under.
/// </summary>
public static class Submersibles
{
    const string DiveIcon = "Phobos/VehicleSystems/Dive";
    const string SurfaceIcon = "Phobos/VehicleSystems/Surface";
    const string StayDownIcon = "Phobos/VehicleSystems/StayDown";
    const string SettleIcon = "Phobos/VehicleSystems/Settle";
    const string SpeedIcon = "Phobos/VehicleSystems/DiveSpeed";
    const int PercentSteps = 100;

    static readonly HashSet<VehiclePawn> hidden = new();
    static Game? owner;
    static int lastLandingRefusalTick = -1;

    /// <summary>Whether any hull of the game in play is under. The set outlives a game, so one left from the last is let go here too, not only when a
    /// hull of this one goes under (the fault-read of 16 Dec 2026, C6): a game with no submarine never calls SetHidden. One empty check while none is.</summary>
    public static bool AnyHidden => hidden.Count > 0 && ForThisGame();

    public static bool IsHidden(VehiclePawn vehicle) => AnyHidden && hidden.Contains(vehicle);

    internal static void SetHidden(VehiclePawn vehicle, bool on)
    {
        ForThisGame();
        if (on) hidden.Add(vehicle);
        else hidden.Remove(vehicle);
    }

    /// <summary>True when the set is this game's; else empties it for this game, and false.</summary>
    static bool ForThisGame()
    {
        if (ReferenceEquals(owner, Current.Game)) return true;
        hidden.Clear();
        owner = Current.Game;
        return false;
    }

    /// <summary>The Defs that carry the comp, read once: every vehicle in every game asks for the comp, some on every step, and Vehicle Framework's
    /// cached lookup walks the vehicle's whole list of comps when it has none (the fault-read of 16 Dec 2026, C2). Not saved.</summary>
    static HashSet<ThingDef>? diveDefs;
    static HashSet<ThingDef> DiveDefs => diveDefs ??= new HashSet<ThingDef>(DefDatabase<VehicleDef>.AllDefsListForReading
        .Where(static def => def.GetCompProperties<CompProperties_PhobosSubmersible>() != null));

    public static CompPhobosSubmersible? CompOf(VehiclePawn vehicle) => DiveDefs.Contains(vehicle.def) ? vehicle.GetCachedComp<CompPhobosSubmersible>() : null;

    /// <summary>A hull that is under keeps what cannot reach it from reaching it; true if the hit is wholly stopped.</summary>
    public static bool AbsorbHit(VehiclePawn vehicle, ref DamageInfo dinfo) => CompOf(vehicle)?.AbsorbBelow(ref dinfo) ?? false;

    /// <summary>Whether this searcher must leave a hull that is under alone. A hull with no comp is left alone, as it was when it went into the set.</summary>
    public static bool OutOfReach(VehiclePawn vehicle, IAttackTargetSearcher? searcher) => CompOf(vehicle)?.OutOfReachOf(searcher) ?? true;

    public static bool TurretHeld(VehicleTurret turret) => turret.vehicle != null && IsHidden(turret.vehicle) && (CompOf(turret.vehicle)?.HoldsBelow(turret) ?? false);

    /// <summary>Refuses to land anyone from a hull that is under, once however many are being landed.</summary>
    public static void RefuseLanding(VehiclePawn vehicle)
    {
        int now = Find.TickManager.TicksGame;
        if (now == lastLandingRefusalTick) return;
        lastLandingRefusalTick = now;
        Messages.Message("PhobosSubmersible_RefuseLanding".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), vehicle, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>The boats of a caravan that can dive; empty if any vehicle of it cannot or anyone is walking, because a caravan goes under whole or not at all.</summary>
    public static List<CompPhobosSubmersible> DivingBoats(VehicleCaravan caravan)
    {
        List<VehiclePawn> vehicles = caravan.VehiclesListForReading;
        var boats = vehicles.Select(CompOf).Where(c => c != null).Select(c => c!).ToList();
        return boats.Count == vehicles.Count && caravan.PawnsListForReading.All(p => p is VehiclePawn) ? boats : new List<CompPhobosSubmersible>();
    }

    /// <summary>A caravan is out of reach only when all of it is under.</summary>
    public static bool CaravanHidden(VehicleCaravan caravan)
    {
        // As DivingBoats, with nothing made (C2): the storyteller asks this of every vehicle caravan whenever it picks a target.
        List<VehiclePawn> vehicles = caravan.VehiclesListForReading;
        if (vehicles.Count == 0) return false;
        foreach (VehiclePawn vehicle in vehicles)
            if (CompOf(vehicle) is not { Hidden: true }) return false;
        foreach (Pawn pawn in caravan.PawnsListForReading)
            if (pawn is not VehiclePawn) return false;
        return true;
    }

    /// <summary>The whole caravan goes down or comes up: the first refusal stops all of it, and says why.</summary>
    public static void ToggleCaravan(VehicleCaravan caravan)
    {
        List<CompPhobosSubmersible> boats = DivingBoats(caravan);
        if (boats.Count == 0) return;
        if (boats.Any(b => b.Down))
        {
            string? stuck = boats.Select(b => b.SurfaceRefusal()).FirstOrDefault(r => r != null);
            if (stuck != null) Messages.Message(stuck, caravan, MessageTypeDefOf.RejectInput, historical: false);
            else foreach (CompPhobosSubmersible boat in boats) boat.Surface();
            return;
        }
        string? refused = boats.Select(b => b.DiveRefusal()).FirstOrDefault(r => r != null);
        if (refused != null)
        {
            Messages.Message(refused, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (CompPhobosSubmersible boat in boats) boat.TryDive();
    }

    /// <summary>One standing order for the whole caravan, so no boat of it comes up alone.</summary>
    public static void SetCaravanStayDown(VehicleCaravan caravan, bool on)
    {
        foreach (CompPhobosSubmersible boat in DivingBoats(caravan)) boat.SetStayDown(on);
    }

    /// <summary>Why this caravan may not take its next step on the surface, or null (the owner's answer to sub-surfaced-over-ice): a boat of it that is
    /// not under would sail onto ice thicker than its hull can break. Vehicle Framework routes a diving hull across the pack by its Def, not
    /// knowing whether it is dived. One look at the tile's biome for every step off sea ice, and nothing per tick.</summary>
    public static string? SurfacedIceRefusal(VehicleCaravan caravan, PlanetTile next)
    {
        if (!SeaFinding.IceAt(next)) return null;
        foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
            if (CompOf(vehicle)?.SurfacedIceRefusal(next) is { } refused) return refused;
        return null;
    }

    /// <summary>Stops a caravan at the edge of ice it cannot sail onto, and tells the player why, once for the step refused: it waits there until
    /// they dive and order it on again. Any faction's caravan stops; only the player's is told.</summary>
    public static void StopAtIce(VehicleCaravan caravan, VehicleCaravan_PathFollower pather)
    {
        if (!pather.NextTile.Valid || pather.NextTile == caravan.Tile || SurfacedIceRefusal(caravan, pather.NextTile) is not { } refused) return;
        pather.StopDead();
        if (caravan.Faction == Faction.OfPlayer) VehicleNotices.Send(refused, caravan, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Rest on the bottom or lift off. Presentation only: the action is what the caller says it is.</summary>
    public static Command_Toggle SettleGizmo(bool settled, string? refused, Action toggle)
    {
        var command = new Command_Toggle
        {
            defaultLabel = (settled ? "PhobosSubmersible_GizmoLiftOff" : "PhobosSubmersible_GizmoSettle").Translate().Resolve(),
            defaultDesc = "PhobosSubmersible_GizmoSettleDesc".Translate().Resolve(),
            icon = SystemIcons.For(SettleIcon),
            isActive = () => settled,
            toggleAction = toggle,
        };
        if (refused != null) command.Disable(refused);
        return command;
    }

    /// <summary>Rig for quiet (SF7). Presentation only: the action is what the caller says it is. Its picture is the quiet switch's (UA9), ours.</summary>
    public static Command_Toggle QuietGizmo(bool on, string? refused, Action toggle)
    {
        var command = new Command_Toggle
        {
            defaultLabel = "PhobosSubmersible_GizmoQuiet".Translate().Resolve(),
            defaultDesc = "PhobosSubmersible_GizmoQuietDesc".Translate().Resolve(),
            icon = SystemIcons.EmissionControl,
            isActive = () => on,
            toggleAction = toggle,
        };
        if (refused != null) command.Disable(refused);
        return command;
    }

    /// <summary>The standing order to stay under once the air and charge run out. Presentation only: the action is what the caller says it is.</summary>
    public static Command_Toggle StayDownGizmo(bool on, string? refused, Action toggle)
    {
        var command = new Command_Toggle
        {
            defaultLabel = "PhobosSubmersible_GizmoStayDown".Translate().Resolve(),
            defaultDesc = "PhobosSubmersible_GizmoStayDownDesc".Translate().Resolve(),
            icon = SystemIcons.For(StayDownIcon),
            isActive = () => on,
            toggleAction = toggle,
        };
        if (refused != null) command.Disable(refused);
        return command;
    }

    /// <summary>The depth button of a hull with more than two rungs (Framework 0.729.0; SF1): it names where the hull is and opens a list of its rungs, each
    /// greyed with its reason where it cannot be held. Presentation only: each rung's order is the comp's own.</summary>
    public static Command_Action RungGizmo(CompPhobosSubmersible boat)
    {
        string where = boat.MovingRungs
            ? "PhobosSubmersible_GizmoDepthGoing".Translate(boat.RungLabel(boat.TargetRung).Named("RUNG")).Resolve()
            : boat.RungLabel(boat.Rung);
        return new Command_Action
        {
            defaultLabel = "PhobosSubmersible_GizmoDepth".Translate(where.Named("RUNG")).Resolve(),
            defaultDesc = "PhobosSubmersible_GizmoDepthDesc".Translate().Resolve(),
            icon = SystemIcons.For(boat.Down ? SurfaceIcon : DiveIcon),
            action = () =>
            {
                var options = new List<FloatMenuOption>();
                for (int i = 0; i < boat.RungCount; i++)
                {
                    int index = i;
                    string label = "PhobosSubmersible_RungOption".Translate(boat.RungLabel(index).Named("RUNG"), boat.DepthOf(index).ToString("0").Named("DEPTH")).Resolve();
                    string? refused = boat.GoRefusal(index);
                    options.Add(refused == null ? new FloatMenuOption(label, () => boat.TryGoTo(index)) : new FloatMenuOption("PhobosSubmersible_RungOptionRefused".Translate(label.Named("OPTION"), refused.Named("WHY")).Resolve(), null));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            },
        };
    }

    /// <summary>The speed button of boats with a speed order (Framework 0.731.0; SF5's slider, the owner's answer to sf-speeds): it names their share of best
    /// speed and opens the game's own slider, showing as it moves how far a typical listening array would hear the first of them. Presentation only:
    /// each boat's order is its own comp's.</summary>
    public static Command_Action SpeedGizmo(IReadOnlyList<CompPhobosSubmersible> boats)
    {
        CompPhobosSubmersible first = boats[0];
        int now = Mathf.RoundToInt(first.SpeedShare * PercentSteps);
        int slowest = Mathf.CeilToInt(first.SlowestSpeedShare * PercentSteps);
        // Each value's words kept while the slider is open (C10): the figure walks every vessel in the world, and the slider asks each frame.
        var words = new Dictionary<int, string>();
        return new Command_Action
        {
            defaultLabel = "PhobosSubmersible_GizmoSpeed".Translate(first.SpeedShare.ToStringPercent().Named("SHARE")).Resolve(),
            defaultDesc = "PhobosSubmersible_GizmoSpeedDesc".Translate().Resolve(),
            icon = SystemIcons.For(SpeedIcon),
            action = () => Find.WindowStack.Add(new Dialog_Slider(
                percent => words.TryGetValue(percent, out string? kept) ? kept : words[percent] = "PhobosSubmersible_SpeedSlider".Translate(((float)percent / PercentSteps).ToStringPercent().Named("SHARE"),
                    first.HeardWithinKmAt((float)percent / PercentSteps).ToString("0.0").Named("KM")).Resolve(),
                slowest, PercentSteps, percent =>
                {
                    foreach (CompPhobosSubmersible boat in boats) boat.SetSpeedShare((float)percent / PercentSteps);
                }, now)),
        };
    }

    /// <summary>The share of its best speed this vehicle may use, for the speed caps on the map and the world map: a boat's speed order, or all of it.</summary>
    public static float SpeedShareOf(VehiclePawn vehicle) => CompOf(vehicle)?.SpeedShare ?? 1f;

    /// <summary>The dive or surface button: one look for a boat and for a caravan. Presentation only: the action is what the caller says it is.</summary>
    public static Command_Action ToggleGizmo(bool down, string? refused, CompProperties_PhobosSubmersible props, Action action)
    {
        var command = new Command_Action
        {
            defaultLabel = (down ? "PhobosSubmersible_GizmoSurface".Translate() : "PhobosSubmersible_GizmoDive".Translate()).Resolve(),
            defaultDesc = down
                ? "PhobosSubmersible_GizmoSurfaceDesc".Translate(props.surfaceSeconds.ToString("0").Named("SECONDS")).Resolve()
                : "PhobosSubmersible_GizmoDiveDesc".Translate(props.diveSeconds.ToString("0").Named("SECONDS")).Resolve(),
            icon = SystemIcons.For(down ? SurfaceIcon : DiveIcon),
            action = action,
        };
        if (refused != null) command.Disable(refused);
        return command;
    }
}

/// <summary>
/// A hull that is under. Once spotted it shows as a dark shape in the water; until then a boat of ours shows only a faint mark at its middle, so the player can find it and click it, and anyone else's
/// shows nothing. The picture is the game's own shadow for a falling crate.
/// </summary>
[StaticConstructorOnStartup]
public static class SubmersibleDraw
{
    /// <summary>A shadow reads as a hull when it is a little wider than the footprint.</summary>
    const float Overhang = 1.15f;
    /// <summary>The own boat's mark: small and faint, so it reads as a periscope's ripple and never as the hull.</summary>
    const float MarkSize = 1.5f;
    const float MarkOpacity = 0.35f;
    const string ShadowTexture = "Things/Skyfaller/SkyfallerShadowRectangle";
    static readonly Material Shadow = MaterialPool.MatFrom(ShadowTexture, ShaderDatabase.Transparent);
    static readonly Material Mark = MaterialPool.MatFrom(ShadowTexture, ShaderDatabase.Transparent, new Color(1f, 1f, 1f, MarkOpacity));

    public static void Draw(VehiclePawn vehicle)
    {
        // The player's own hull shows as found only once its crew knows it (SF14); another side's, whenever the player's people follow it.
        bool spotted = Submersibles.CompOf(vehicle)?.FollowedAsKnown ?? false;
        if (!spotted && vehicle.Faction != Faction.OfPlayer) return;
        Vector3 at = ((Thing)vehicle).DrawPos;
        at.y = AltitudeLayer.Shadows.AltitudeFor();
        IntVec2 size = vehicle.def.size;
        Vector3 scale = spotted ? new Vector3(size.x * Overhang, 1f, size.z * Overhang) : new Vector3(MarkSize, 1f, MarkSize);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(vehicle.FullRotation.AsAngle, Vector3.up), scale), spotted ? Shadow : Mark, 0);
    }
}

/// <summary>On every vehicle caravan: the reserve of any boats in it, the time passing for them, and the order to go under as one (added by an XML patch).</summary>
public class WorldObjectComp_PhobosSubmersibleCaravan : WorldObjectComp
{
    const int AdvanceInterval = GenTicks.TickRareInterval;

    VehicleCaravan? Caravan => parent as VehicleCaravan;

    public override void CompTickInterval(int delta)
    {
        base.CompTickInterval(delta);
        if (Caravan is not { } caravan || !parent.IsHashIntervalTick(AdvanceInterval, delta)) return;
        foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
        {
            Submersibles.CompOf(vehicle)?.Advance();
            // Her holes, her doors and her depth at sea as on a map (Framework 0.880.0, LS1): a holed boat is not dry for being out of sight.
            if (caravan.Faction == Faction.OfPlayer && HullHits.Of(vehicle) is { } hits) HullHits.Look(hits);
        }
    }

    public override string? CompInspectStringExtra()
    {
        if (Caravan is not { } caravan) return null;
        var lines = caravan.VehiclesListForReading.Select(v => (vehicle: v, comp: Submersibles.CompOf(v))).Where(p => p.comp != null)
            .Select(p => "PhobosSubmersible_CaravanLine".Translate(p.vehicle.LabelShort.Named("VEHICLE"), p.comp!.StateLine().Named("STATE")).Resolve()).ToList();
        foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
            if (HullHits.Of(vehicle) is { } hits && HullHits.Inspect(hits) is { Length: > 0 } water) lines.Add(vehicle.LabelShort + ": " + water);
        if (WaterCases.InspectLine(caravan) is { } caught) lines.Add(caught);
        if (PortCalls.InspectLine(caravan) is { } port) lines.Add(port);
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (Caravan is not { } caravan || caravan.Faction != Faction.OfPlayer) yield break;
        List<CompPhobosSubmersible> boats = Submersibles.DivingBoats(caravan);
        if (boats.Count == 0) yield break;
        bool down = boats.Any(b => DiveRule.GoingOrGone(b.Phase));
        yield return Submersibles.ToggleGizmo(down, boats.Select(b => down ? b.SurfaceOrderRefusal() : b.DiveRefusal()).FirstOrDefault(r => r != null), boats[0].Props, () => Submersibles.ToggleCaravan(caravan));
        bool stayDown = boats.All(b => b.StayDown);
        yield return Submersibles.StayDownGizmo(stayDown, boats.Select(b => b.SurfaceRefusal()).FirstOrDefault(r => r != null), () => Submersibles.SetCaravanStayDown(caravan, !stayDown));
        List<CompPhobosSubmersible> ordered = boats.Where(b => b.HasSpeedOrder).ToList();
        if (ordered.Count > 0) yield return Submersibles.SpeedGizmo(ordered);
    }
}
