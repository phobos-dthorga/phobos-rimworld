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
    /// <summary>The arm drawn in, at its working length and stretched, each on the house's canvas.</summary>
    public GraphicDataOverlay? armTucked;
    public GraphicDataOverlay? armWorking;
    public GraphicDataOverlay? armStretched;
    /// <summary>Each tool's picture on the arm's end, by purpose, on a canvas whose middle is the tool.</summary>
    public List<ArmToolLook> toolLooks = new();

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

    // Derived, never saved: the house points where the vehicle faces after a load, and turns to its work from there.
    float heading = float.NaN;
    ArmPose pose = ArmPose.Working;
    GraphicOverlay? houseOverlay, armOverlay, toolOverlay;
    ArmPose drawnPose = (ArmPose)(-1);
    Thing? drawnTool;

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
        if (Scribe.mode == LoadSaveMode.PostLoadInit) tool ??= new ThingOwner<Thing>(this, oneStackOnly: true);
    }

    public ThingOwner GetDirectlyHeldThings() => tool;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, tool);

    public override string CompInspectStringExtra()
    {
        if (Tool is not { } held) return "PhobosToolArm_NoTool".Translate().Resolve();
        string line = "PhobosToolArm_ToolLine".Translate(held.LabelNoCount.Named("TOOL"), ToolHealth.ToStringPercent().Named("HEALTH")).Resolve();
        if (Sharpness <= 0f) line += "\n" + "PhobosToolArm_WornOut".Translate(held.LabelNoCount.Named("TOOL")).Resolve();
        else if (Sharpness < 1f) line += "\n" + "PhobosToolArm_Blunt".Translate(held.LabelNoCount.Named("TOOL"), Sharpness.ToStringPercent().Named("PACE")).Resolve();
        if (RenewWanted) line += "\n" + "PhobosToolArm_RenewWaiting".Translate((ToolFigures?.renewLabel ?? "").Named("WHAT"), RenewProgress.ToStringPercent().Named("DONE")).Resolve();
        return line;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer || Tool is not { } held || ToolFigures is not { } figures) yield break;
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
        drawnPose = (ArmPose)(-1);
        drawnTool = null;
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
        drawnPose = pose;
        drawnTool = Tool;
        Turn();
    }

    /// <summary>Keeps the pictures turned with the house: a few field writes a frame, nothing worked out.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (!Vehicle.Spawned) return;
        if (drawnPose != pose || drawnTool != Tool) Draw();
        else Turn();
    }

    void Turn()
    {
        Rot8 facing = Vehicle.FullRotation;
        float turned = Heading - facing.AsAngle;
        (float x, float z) pivot = HingeRule.Rotate(Props.pivotX, Props.pivotZ, facing.AsAngle);
        var at = new Vector3(pivot.x, 0f, pivot.z);
        if (houseOverlay != null) Place(houseOverlay, turned, at);
        if (armOverlay != null) Place(armOverlay, turned, at);
        if (toolOverlay != null)
        {
            // The tool at the arm's end: out along the house's heading by the reach of the arm drawn.
            float reach = (float)DigRule.ToolDistance(pose, Props.tuckedReach, Props.workingReach, Props.stretchedReach);
            (float x, float z) end = HingeRule.Rotate(0f, reach, Heading);
            Place(toolOverlay, turned, new Vector3(at.x + end.x, 0f, at.z + end.z));
        }
    }

    static void Place(GraphicOverlay overlay, float rotation, Vector3 offset)
    {
        overlay.Transform.rotation = rotation;
        OverlayPosition.Set(overlay.Transform, offset);
    }
}
