using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using SmashTools;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>An arm's picture of a tool, by what the tool is for: a bucket's, a breaker's.</summary>
public class ArmToolLook
{
    public ToolPurpose purpose = ToolPurpose.Digging;
    public GraphicDataOverlay? look;
}

/// <summary>An upgrade's picture on the house (Framework 0.792.0), turned with it: shown while its upgrade node is unlocked, its middle this
/// far from the turning point in the house's own cells (east and north with the house pointing north).</summary>
public class HouseLook
{
    public string node = "";
    public float x;
    public float z;
    public GraphicDataOverlay? look;
}

/// <summary>An upgrade's picture along the arm (Framework 0.796.0: the auxiliary lines), drawn over whichever arm picture is shown while its
/// node is unlocked, at its own size: its middle this far out from the arm's foot, in cells, so it starts at the house in every pose.</summary>
public class ArmLook
{
    public string node = "";
    public float fromFoot;
    public GraphicDataOverlay? look;
}

/// <summary>A lifting machine's balance figures as its Def writes them, in tonnes and metres from its slewing centre (Framework 0.796.0;
/// <see cref="BalanceSpec"/>). Authored per machine [A].</summary>
public class ArmBalance
{
    /// <summary>The machine without its counterweight.</summary>
    public float machineTonnes = 17f;
    /// <summary>From the slewing centre to the edge it would tip over ahead (the track's end) and to one side (the track's outer edge).</summary>
    public float frontEdge = 2f;
    public float sideEdge = 1.5f;
    public float counterweightTonnes = 4f;
    /// <summary>How far behind the slewing centre the counterweight's weight sits.</summary>
    public float counterweightBehind = 2.5f;
    /// <summary>What its hydraulics can lift at the arm's end on a planet like home.</summary>
    public float hydraulicLiftTonnes = 6f;
    /// <summary>How long one of the map's cells is on this machine, in metres: its drawn size against its real one [A].</summary>
    public float metresPerCell = 1.1f;

    /// <summary>The boom and arm, without the tool: taken halfway out to the load, they pull the machine over too.</summary>
    public float frontGearTonnes;
    public BalanceSpec Spec => new(machineTonnes, frontEdge, sideEdge, counterweightTonnes, counterweightBehind, hydraulicLiftTonnes, frontGearTonnes);
}

/// <summary>A working arm on a turning house, configured in its vehicle's Def (Framework 0.787.0; docs/development/vehicle-excavator.md).</summary>
public class CompProperties_PhobosToolArm : VehicleCompProperties
{
    /// <summary>The size of tool its coupler takes.</summary>
    public ToolSize takes = ToolSize.Heavy;
    /// <summary>The tool a new machine comes with on its arm.</summary>
    public ThingDef? startingTool;
    /// <summary>The house's turning point, in cells from the middle of the body's picture with the vehicle facing north.</summary>
    public float pivotX;
    public float pivotZ;
    /// <summary>How far out the tool sits for each picture of the arm, in cells from the turning point; the last is its reach [A].</summary>
    public float tuckedReach = 2f;
    public float workingReach = 3.5f;
    public float stretchedReach = 5f;
    /// <summary>How fast the house turns, in degrees a tick: a real 21-tonne machine slews about 11 turns a minute, 1.1 a tick [S, the design].</summary>
    public float degreesPerTick = 1.1f;
    /// <summary>The house, drawn alone on a square canvas whose middle is its turning point, facing north.</summary>
    public GraphicDataOverlay? house;
    /// <summary>The arm drawn in, at its working length and stretched, each drawn alone pointing north, its foot at the bottom.</summary>
    public GraphicDataOverlay? armTucked;
    public GraphicDataOverlay? armWorking;
    public GraphicDataOverlay? armStretched;
    /// <summary>How far out along the heading each arm picture's middle sits, in cells from the turning point (Framework 0.792.0): its foot on the
    /// house's pin, its end at the reach. Worked out from the pictures, so a picture and its place change together.</summary>
    public float armTuckedAt;
    public float armWorkingAt;
    public float armStretchedAt;
    /// <summary>How far past the arm's end the tool picture's middle sits, in cells: its hinge on the arm's end pin.</summary>
    public float toolBeyond;
    /// <summary>Each tool's picture on the arm's end, by purpose, drawn alone pointing north, its hinge at the bottom.</summary>
    public List<ArmToolLook> toolLooks = new();
    /// <summary>Upgrades drawn on the house, turned with it (Framework 0.792.0): the grade control's aerial.</summary>
    public List<HouseLook> houseLooks = new();
    /// <summary>Upgrades drawn along the arm, one picture per arm pose (Framework 0.796.0): the auxiliary lines.</summary>
    public List<ArmLook> armLooks = new();
    /// <summary>The upgrade that gives the arm an auxiliary hydraulic circuit, without which a powered tool (a breaker) cannot work (Framework
    /// 0.796.0, slice F2). Null: the arm has one built in.</summary>
    public string? auxiliaryNode;
    /// <summary>How the machine balances a load on its arm (Framework 0.796.0): the balance rule's figures, read when it swings a bucketful into a
    /// truck. Null: no chart, so it lifts whatever the truck has room for.</summary>
    public ArmBalance? balance;

    public CompProperties_PhobosToolArm() => compClass = typeof(CompPhobosToolArm);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (startingTool?.GetModExtension<PhobosToolExtension>() == null) yield return "its starting tool is not a tool";
        if (!(tuckedReach > 0f && tuckedReach <= workingReach && workingReach <= stretchedReach)) yield return "its arm's reaches must rise, tucked to stretched";
    }
}

/// <summary>
/// A working arm on a house that turns on its tracks (Framework 0.787.0; docs/development/vehicle-excavator.md, "Art"): the tool it holds, an item
/// of its own so its wear goes with it; which way the house points; and its pictures, the house, one of three arms for the reach (tucked, working,
/// stretched) and the tool at the arm's end, each turned with the house. The arm turns but never lifts: the game turns pictures only flat. What the
/// arm does is the job's, which only asks it to turn, how far it reaches and how sharp its tool is. Presentation reads state and changes none.
/// </summary>
public class CompPhobosToolArm : VehicleComp, IThingHolder
{
    const string OverlayKey = "PhobosToolArm";
    const string ToolKey = "PhobosArmTool";

    ThingOwner<Thing> tool;
    bool fitted;
    bool renewOrdered;
    float renewWorkDone;
    // Framework 0.796.0: the tool asked for in place of this one, and the work done on the swap.
    Thing? wantedTool;
    float swapWorkDone;

    // Derived, never saved: the house points where the vehicle faces after a load, and turns to its work from there.
    float heading = float.NaN;
    ArmPose pose = ArmPose.Working;
    GraphicOverlay? houseOverlay, armOverlay, toolOverlay;
    readonly List<(GraphicOverlay overlay, HouseLook look)> houseLookOverlays = new();
    readonly List<(GraphicOverlay overlay, ArmLook look)> armLookOverlays = new();
    ArmPose drawnPose = (ArmPose)(-1);
    Thing? drawnTool;
    int drawnLooks = -1;

    public CompPhobosToolArm() => tool = new ThingOwner<Thing>(this, oneStackOnly: true);

    public CompProperties_PhobosToolArm Props => (CompProperties_PhobosToolArm)props;

    /// <summary>The tool on the arm, or null.</summary>
    public Thing? Tool => tool.Count > 0 ? tool[0] : null;

    /// <summary>The tool's figures, or null with none.</summary>
    public PhobosToolExtension? ToolFigures => Tool?.def.GetModExtension<PhobosToolExtension>();

    /// <summary>How much of its work the tool still does, 0 to 1: blunt teeth dig slower, worn-out ones not at all (ToolWearRule).</summary>
    public float Sharpness => Tool is { } held ? (float)ToolWearRule.WorkFactor(ToolWearRule.Share(held.HitPoints, held.MaxHitPoints), ToolFigures?.Stages) : 0f;

    /// <summary>The tool's health as a share, for the inspect line.</summary>
    public float ToolHealth => Tool is { } held ? (float)ToolWearRule.Share(held.HitPoints, held.MaxHitPoints) : 0f;

    /// <summary>How far the arm reaches from the house's turning point, in cells.</summary>
    public float Reach => Props.stretchedReach;

    /// <summary>Which way the house points, in the game's degrees.</summary>
    public float Heading => float.IsNaN(heading) ? Vehicle.FullRotation.AsAngle : heading;

    /// <summary>Where the house turns, on the map, in cells.</summary>
    public Vector3 Pivot
    {
        get
        {
            (float x, float z) offset = HingeRule.Rotate(Props.pivotX, Props.pivotZ, Vehicle.FullRotation.AsAngle);
            Vector3 centre = Vehicle.DrawPos;
            return new Vector3(centre.x + offset.x, 0f, centre.z + offset.z);
        }
    }

    /// <summary>Whether a cell is within the arm's reach of the house's turning point now.</summary>
    public bool Reaches(IntVec3 cell) => Reaches(cell, Pivot);

    /// <summary>Whether a cell is within the arm's reach of a turning point.</summary>
    public bool Reaches(IntVec3 cell, Vector3 pivot) => DigRule.InReach(cell.x + 0.5f - pivot.x, cell.z + 0.5f - pivot.z, Reach);

    /// <summary>
    /// Turns the house towards a cell for this many ticks and reaches the arm to it, returning whether it now points at it closely enough to work.
    /// Called by the job doing the work, a few times a second while it works.
    /// </summary>
    public bool TurnTo(IntVec3 cell, int ticks)
    {
        Vector3 pivot = Pivot;
        double dx = cell.x + 0.5f - pivot.x, dz = cell.z + 0.5f - pivot.z;
        double target = DigRule.Heading(dx, dz);
        heading = (float)DigRule.TurnToward(Heading, target, Props.degreesPerTick, ticks);
        pose = DigRule.Pose(System.Math.Sqrt(dx * dx + dz * dz), Props.tuckedReach, Props.workingReach);
        return DigRule.Aimed(heading, target);
    }

    /// <summary>Wears the tool for this much work on this ground (ToolWearRule, by the ground's hardness against the tool's own ground, and the
    /// wear settings). A tool worn to nothing stays on the arm, worn out, until renewed.</summary>
    public void Wear(double hours, double pace, PhobosGroundKindDef? ground)
    {
        if (Tool is not { } held || ToolFigures is not { } figures) return;
        double loss = ToolWearRule.Loss(figures.wearPerHour, hours, pace, Digging.HardnessFor(ground, figures.ordinaryGround), MachineWear.Factor);
        if (loss <= 0) return;
        // Wear builds up below a whole hit point between looks: the remainder is kept as work towards the next.
        wearOwed += loss;
        int whole = (int)wearOwed;
        if (whole <= 0) return;
        wearOwed -= whole;
        held.HitPoints = Mathf.Max(0, held.HitPoints - whole);
    }

    double wearOwed;

    // ---- Renewing the tool (new teeth) ----

    /// <summary>Whether the player has asked for the tool to be renewed, and it still needs it.</summary>
    public bool RenewWanted => renewOrdered && Tool is { } held && held.HitPoints < held.MaxHitPoints && Vehicle.Spawned;

    /// <summary>How far the renewing has got, 0 to 1.</summary>
    public float RenewProgress => ToolFigures is { renewWork: > 0f } figures ? Mathf.Clamp01(renewWorkDone / figures.renewWork) : 0f;

    /// <summary>Adds a hand's work to the renewing; true once it is done, the tool whole again and the order cleared.</summary>
    public bool AddRenewWork(float amount)
    {
        if (Tool is not { } held || ToolFigures is not { } figures) return false;
        renewWorkDone += amount;
        if (renewWorkDone < figures.renewWork) return false;
        held.HitPoints = held.MaxHitPoints;
        renewWorkDone = 0f;
        renewOrdered = false;
        wearOwed = 0;
        Messages.Message("PhobosToolArm_Renewed".Translate(Vehicle.LabelShort.Named("VEHICLE"), held.LabelNoCount.Named("TOOL"),
            figures.renewLabel.Named("WHAT")).Resolve(), Vehicle, MessageTypeDefOf.PositiveEvent, historical: false);
        Seen.Note("vehicles.tool-renewed", Vehicle, held.def.defName);
        return true;
    }

    // ---- A powered tool, and the balance (Framework 0.796.0, slice F2) ----

    /// <summary>Whether the arm has an auxiliary hydraulic circuit to run a powered tool: built in, or its upgrade fitted.</summary>
    public bool HasAuxiliary => Props.auxiliaryNode == null || VehicleUpgrades.Unlocked(Vehicle, Props.auxiliaryNode);

    /// <summary>Why the tool on the arm cannot be worked for want of a circuit, or null: a powered tool needs the auxiliary circuit.</summary>
    public string? PoweredRefusal() => ToolFigures is { powered: true } && !HasAuxiliary && Tool is { } held
        ? "PhobosToolArm_NeedsAuxiliary".Translate(Vehicle.LabelShort.Named("VEHICLE"), held.LabelNoCount.Named("TOOL")).Resolve()
        : null;

    /// <summary>
    /// What the arm may safely lift into a cell beyond its own tool, in kilograms, and what the balance rule makes of this load there: the reach
    /// from the turning point in metres, the house's turn from the tracks' front, and the ground under the machine (the balance rule's first reader).
    /// Without balance figures in its Def it lifts whatever the room allows.
    /// </summary>
    public double SafeLiftInto(IntVec3 cell, double loadKilograms, out BalanceVerdict verdict)
    {
        verdict = BalanceVerdict.CanLift;
        if (Props.balance is not { } balance) return double.MaxValue;
        Vector3 pivot = Pivot;
        double dx = cell.x + 0.5f - pivot.x, dz = cell.z + 0.5f - pivot.z;
        double reach = System.Math.Sqrt(dx * dx + dz * dz) * balance.metresPerCell;
        double turn = QuarryRule.DegreesFromFront(DigRule.Heading(dx, dz), Vehicle.FullRotation.AsAngle);
        double firmness = Vehicle.Spawned ? QuarryRule.Firmness(Vehicle.Position.GetTerrain(Vehicle.Map)?.pathCost ?? 0) : 1;
        // The game gives a map no gravity of its own, so the home world's stands (the rule takes one for a next game).
        double tool = Tool?.GetStatValue(StatDefOf.Mass) ?? 0;
        BalanceSpec spec = balance.Spec;
        verdict = QuarryRule.Judge(spec, reach, turn, tool, loadKilograms, firmness);
        return QuarryRule.SafeLiftKilograms(spec, reach, turn, tool, firmness);
    }

    // ---- Changing the tool by hand (Framework 0.796.0, slice F2): without a quick coupler, a swap is work at the machine ----

    /// <summary>The tool the player has asked to be fitted, while it still lies on this map; null otherwise.</summary>
    public Thing? WantedTool => wantedTool is { Destroyed: false } want && want.MapHeld == Vehicle.MapHeld && want != Tool ? want : null;

    /// <summary>Whether a tool may go on this arm: one of the size its coupler takes.</summary>
    public bool Fits(ThingDef def) => def.GetModExtension<PhobosToolExtension>() is { } figures && figures.size == Props.takes;

    /// <summary>How close to the machine the wanted tool must lie to be fitted, in cells from its body [A]: beside it, where the arm can reach it down.</summary>
    public const int SwapNearCells = 2;

    /// <summary>Whether the wanted tool lies beside the machine, ready to fit, so builders can work the swap.</summary>
    public bool WantedToolBeside => WantedTool is { Spawned: true } want && Vehicle.Spawned &&
        Vehicle.OccupiedRect().ExpandedBy(SwapNearCells).Contains(want.Position);

    /// <summary>The work the swap takes: the larger of the two tools' swap work, as both come off or go on [A].</summary>
    public float SwapWork => Mathf.Max(ToolFigures?.swapWork ?? 0f, WantedTool?.def.GetModExtension<PhobosToolExtension>()?.swapWork ?? 0f);

    /// <summary>How far the swap has got, 0 to 1.</summary>
    public float SwapProgress => SwapWork > 0f ? Mathf.Clamp01(swapWorkDone / SwapWork) : 0f;

    /// <summary>Asks for this tool to be fitted, or calls it off with null. A service for the button, which only delegates.</summary>
    public void OrderSwap(Thing? want)
    {
        wantedTool = want;
        swapWorkDone = 0f;
        if (want != null)
        {
            Messages.Message("PhobosToolArm_SwapOrdered".Translate(Vehicle.LabelShort.Named("VEHICLE"), want.LabelNoCount.Named("TOOL")).Resolve(), Vehicle,
                MessageTypeDefOf.SilentInput, historical: false);
        }
    }

    /// <summary>Adds a hand's work to the swap; once it is done the old tool is set down beside the machine, the new one is on the arm, and true is
    /// returned. Several builders may share it (the many-hands rule): the work is held here.</summary>
    public bool AddSwapWork(float amount)
    {
        if (WantedTool is not { Spawned: true } want || !WantedToolBeside) return false;
        swapWorkDone += amount;
        if (swapWorkDone < SwapWork) return false;
        Map map = Vehicle.Map;
        IntVec3 at = want.Position;
        Thing? old = Tool;
        if (old != null) tool.TryDrop(old, at, map, ThingPlaceMode.Near, out _);
        want.DeSpawn();
        tool.TryAdd(want);
        wantedTool = null;
        swapWorkDone = 0f;
        wearOwed = 0;
        Messages.Message("PhobosToolArm_Swapped".Translate(Vehicle.LabelShort.Named("VEHICLE"), want.LabelNoCount.Named("TOOL")).Resolve(), Vehicle,
            MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("vehicles.tool-swapped", Vehicle, want.def.defName))
            Seen.Note("vehicles.tool-swapped", Vehicle, want.def.defName, variant: ToolFigures?.purpose.ToString());
        return true;
    }

    /// <summary>The tools of the size this arm takes lying on its map, not forbidden: what the change button offers.</summary>
    IEnumerable<Thing> ToolsOnMap()
    {
        if (!Vehicle.Spawned) yield break;
        foreach (Thing thing in Vehicle.Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
        {
            if (thing.Spawned && Fits(thing.def) && !thing.IsForbidden(Faction.OfPlayer)) yield return thing;
        }
    }

    // ---- The comp ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // A new machine comes with its tool on the arm; once fitted, a later empty arm stays empty (a tool taken off).
        if (!fitted && Props.startingTool != null)
        {
            fitted = true;
            if (Tool == null) tool.TryAdd(ThingMaker.MakeThing(Props.startingTool));
        }
        LongEventHandler.ExecuteWhenFinished(Draw);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        RemoveOverlays();
        base.PostDeSpawn(map, mode);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // A wrecked machine leaves its tool where it stood, worn as it was.
        if (previousMap != null && Tool != null) tool.TryDropAll(Vehicle.PositionHeld, previousMap, ThingPlaceMode.Near);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref tool, ToolKey, this);
        Scribe_Values.Look(ref fitted, "PhobosArmFitted");
        Scribe_Values.Look(ref renewOrdered, "PhobosArmRenewOrdered");
        Scribe_Values.Look(ref renewWorkDone, "PhobosArmRenewWork");
        Scribe_Values.Look(ref wearOwed, "PhobosArmWearOwed");
        Scribe_References.Look(ref wantedTool, "PhobosArmWantedTool");
        Scribe_Values.Look(ref swapWorkDone, "PhobosArmSwapWork");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) tool ??= new ThingOwner<Thing>(this, oneStackOnly: true);
    }

    public ThingOwner GetDirectlyHeldThings() => tool;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, tool);

    public override string CompInspectStringExtra()
    {
        if (Tool is not { } held)
        {
            string none = "PhobosToolArm_NoTool".Translate().Resolve();
            return WantedTool is { } coming ? none + "\n" + "PhobosToolArm_SwapWaiting".Translate(coming.LabelNoCount.Named("TOOL")).Resolve() : none;
        }
        string line = "PhobosToolArm_ToolLine".Translate(held.LabelNoCount.Named("TOOL"), ToolHealth.ToStringPercent().Named("HEALTH")).Resolve();
        if (Sharpness <= 0f) line += "\n" + "PhobosToolArm_WornOut".Translate(held.LabelNoCount.Named("TOOL")).Resolve();
        else if (Sharpness < 1f) line += "\n" + "PhobosToolArm_Blunt".Translate(held.LabelNoCount.Named("TOOL"), Sharpness.ToStringPercent().Named("PACE")).Resolve();
        if (RenewWanted) line += "\n" + "PhobosToolArm_RenewWaiting".Translate((ToolFigures?.renewLabel ?? "").Named("WHAT"), RenewProgress.ToStringPercent().Named("DONE")).Resolve();
        if (PoweredRefusal() is { } unpowered) line += "\n" + unpowered;
        if (WantedTool is { } want)
        {
            line += "\n" + (WantedToolBeside
                ? "PhobosToolArm_SwapWorking".Translate(want.LabelNoCount.Named("TOOL"), SwapProgress.ToStringPercent().Named("DONE")).Resolve()
                : "PhobosToolArm_SwapWaiting".Translate(want.LabelNoCount.Named("TOOL")).Resolve());
        }
        return line;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer) yield break;
        yield return ChangeToolGizmo();
        if (Tool is not { } held || ToolFigures is not { } figures) yield break;
        var renew = new Command_Toggle
        {
            defaultLabel = "PhobosToolArm_Renew".Translate(figures.renewLabel.Named("WHAT")).Resolve(),
            defaultDesc = "PhobosToolArm_RenewDesc".Translate(held.LabelNoCount.Named("TOOL"), figures.renewLabel.Named("WHAT"),
                figures.renewCount.Named("COUNT"), (figures.renewStuff?.label ?? "").Named("STUFF")).Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/Arm/RenewTool"),
            isActive = () => renewOrdered,
            toggleAction = () => renewOrdered = !renewOrdered,
        };
        if (!renewOrdered && held.HitPoints >= held.MaxHitPoints) renew.Disable("PhobosToolArm_RenewNotNeeded".Translate(held.LabelNoCount.Named("TOOL")).Resolve());
        yield return renew;
    }

    /// <summary>The change-tool button: a menu of the tools of this arm's size on the map, or, with a swap asked for, calling it off. Presentation
    /// only: every choice goes to <see cref="OrderSwap"/>.</summary>
    Gizmo ChangeToolGizmo()
    {
        Thing? want = WantedTool;
        var change = new Command_Action
        {
            defaultLabel = want != null ? "PhobosToolArm_SwapCancel".Translate().Resolve() : "PhobosToolArm_Swap".Translate().Resolve(),
            defaultDesc = "PhobosToolArm_SwapDesc".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/Arm/ChangeTool"),
        };
        if (want != null)
        {
            change.action = () => OrderSwap(null);
            return change;
        }
        var options = new List<FloatMenuOption>();
        foreach (Thing found in ToolsOnMap())
        {
            Thing choice = found;
            options.Add(new FloatMenuOption("PhobosToolArm_SwapChoice".Translate(choice.LabelNoCount.Named("TOOL"),
                ((float)ToolWearRule.Share(choice.HitPoints, choice.MaxHitPoints)).ToStringPercent().Named("HEALTH")).Resolve(), () => OrderSwap(choice)));
        }
        if (options.Count == 0) change.Disable("PhobosToolArm_SwapNone".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        change.action = () => Find.WindowStack.Add(new FloatMenu(options));
        return change;
    }

    // ---- Its pictures (presentation only) ----

    GraphicDataOverlay? ArmLook(ArmPose at) => at switch
    {
        ArmPose.Tucked => Props.armTucked,
        ArmPose.Stretched => Props.armStretched,
        _ => Props.armWorking,
    };

    GraphicDataOverlay? ToolLook()
    {
        if (ToolFigures is not { } figures) return null;
        foreach (ArmToolLook look in Props.toolLooks)
        {
            if (look.purpose == figures.purpose) return look.look;
        }
        return null;
    }

    void RemoveOverlays()
    {
        Vehicle.DrawTracker?.overlayRenderer?.RemoveOverlays(OverlayKey);
        houseOverlay = armOverlay = toolOverlay = null;
        houseLookOverlays.Clear();
        armLookOverlays.Clear();
        drawnPose = (ArmPose)(-1);
        drawnTool = null;
        drawnLooks = -1;
    }

    /// <summary>Lays the house, the arm for the reach and the tool on the vehicle again, when what is drawn has changed.</summary>
    void Draw()
    {
        GraphicOverlayRenderer? renderer = Vehicle.DrawTracker?.overlayRenderer;
        if (renderer == null || !Vehicle.Spawned) return;
        RemoveOverlays();
        if (Props.house != null) renderer.AddOverlay(OverlayKey, houseOverlay = GraphicOverlay.Create(Props.house, Vehicle));
        if (ArmLook(pose) is { } arm) renderer.AddOverlay(OverlayKey, armOverlay = GraphicOverlay.Create(arm, Vehicle));
        if (ToolLook() is { } look) renderer.AddOverlay(OverlayKey, toolOverlay = GraphicOverlay.Create(look, Vehicle));
        foreach (HouseLook extra in Props.houseLooks)
        {
            if (extra.look == null || !VehicleUpgrades.Unlocked(Vehicle, extra.node)) continue;
            GraphicOverlay made = GraphicOverlay.Create(extra.look, Vehicle);
            renderer.AddOverlay(OverlayKey, made);
            houseLookOverlays.Add((made, extra));
            if (Seen.Wants("vehicles.house-look.drawn", Vehicle, extra.node))
                Seen.Note("vehicles.house-look.drawn", Vehicle, extra.node, variant: extra.node);
        }
        foreach (ArmLook extra in Props.armLooks)
        {
            if (extra.look == null || !VehicleUpgrades.Unlocked(Vehicle, extra.node)) continue;
            GraphicOverlay made = GraphicOverlay.Create(extra.look, Vehicle);
            renderer.AddOverlay(OverlayKey, made);
            armLookOverlays.Add((made, extra));
            if (Seen.Wants("vehicles.house-look.drawn", Vehicle, extra.node))
                Seen.Note("vehicles.house-look.drawn", Vehicle, extra.node, variant: extra.node);
        }
        if (armOverlay != null && Seen.Wants("vehicles.tool-arm.drawn", Vehicle, pose.ToString()))
            Seen.Note("vehicles.tool-arm.drawn", Vehicle, pose.ToString(), variant: pose.ToString());
        drawnPose = pose;
        drawnTool = Tool;
        drawnLooks = LooksShown();
        Turn();
    }

    /// <summary>Keeps the pictures turned with the house: a few field writes a frame, nothing worked out.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (!Vehicle.Spawned) return;
        if (drawnPose != pose || drawnTool != Tool || (Find.TickManager.TicksGame % 250 == 0 && drawnLooks != LooksShown())) Draw();
        else Turn();
    }

    /// <summary>Which of the house's upgrade pictures are due, as bits: read a few times a minute while drawn, to pick up an upgrade fitted.</summary>
    int LooksShown()
    {
        int bits = 0;
        for (int i = 0; i < Props.houseLooks.Count && i < 31; i++)
        {
            if (VehicleUpgrades.Unlocked(Vehicle, Props.houseLooks[i].node)) bits |= 1 << i;
        }
        for (int i = 0; i < Props.armLooks.Count && Props.houseLooks.Count + i < 31; i++)
        {
            if (VehicleUpgrades.Unlocked(Vehicle, Props.armLooks[i].node)) bits |= 1 << (Props.houseLooks.Count + i);
        }
        return bits;
    }

    float ArmAt(ArmPose at) => at switch
    {
        ArmPose.Tucked => Props.armTuckedAt,
        ArmPose.Stretched => Props.armStretchedAt,
        _ => Props.armWorkingAt,
    };

    static Vector3 Out(Vector3 from, float x, float z, float degrees)
    {
        (float x, float z) turned = HingeRule.Rotate(x, z, degrees);
        return new Vector3(from.x + turned.x, 0f, from.z + turned.z);
    }

    void Turn()
    {
        Rot8 facing = Vehicle.FullRotation;
        float turned = Heading - facing.AsAngle;
        (float x, float z) pivot = HingeRule.Rotate(Props.pivotX, Props.pivotZ, facing.AsAngle);
        var at = new Vector3(pivot.x, 0f, pivot.z);
        if (houseOverlay != null) Place(houseOverlay, turned, at);
        foreach ((GraphicOverlay overlay, HouseLook look) in houseLookOverlays) Place(overlay, turned, Out(at, look.x, look.z, Heading));
        // The arm out along the house's heading, its foot on the house's pin; the tool beyond the arm's end by the reach of the arm drawn.
        if (armOverlay != null) Place(armOverlay, turned, Out(at, 0f, ArmAt(pose), Heading));
        if (armLookOverlays.Count > 0)
        {
            // The arm picture's foot: its middle less half its length, as the arm is drawn pointing north along the heading.
            float foot = ArmAt(pose) - (ArmLook(pose)?.graphicData?.drawSize.y ?? 0f) / 2f;
            foreach ((GraphicOverlay overlay, ArmLook look) in armLookOverlays) Place(overlay, turned, Out(at, 0f, foot + look.fromFoot, Heading));
        }
        if (toolOverlay != null)
        {
            float reach = (float)DigRule.ToolDistance(pose, Props.tuckedReach, Props.workingReach, Props.stretchedReach);
            Place(toolOverlay, turned, Out(at, 0f, reach + Props.toolBeyond, Heading));
        }
    }

    static void Place(GraphicOverlay overlay, float rotation, Vector3 offset)
    {
        overlay.Transform.rotation = rotation;
        OverlayPosition.Set(overlay.Transform, offset);
    }
}
