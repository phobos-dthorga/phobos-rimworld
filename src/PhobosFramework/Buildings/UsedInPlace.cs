using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Buildings;

/// <summary>
/// Where on a building a person using it for recreation is drawn (Framework 0.862.0): on a rowing machine's seat, or inside a cabin. In XML:
/// <code>&lt;li Class="Phobos.Framework.Buildings.PhobosUsedInPlaceExtension"&gt;&lt;near&gt;(-0.49, -0.10)&lt;/near&gt;&lt;far&gt;(-0.49, -0.45)&lt;/far&gt;&lt;strokeTicks&gt;150&lt;/strokeTicks&gt;&lt;/li&gt;</code>
/// Places are in cells from the building's middle, as it is drawn facing north, and turn with it. The person stays, for the game, in the cell before the
/// building; only the picture moves. A building people go inside is drawn above them: give it the altitudeLayer PawnUnused and a roof.
/// </summary>
public class PhobosUsedInPlaceExtension : DefModExtension
{
    /// <summary>Where the body is, or where its stroke starts, in cells from the building's middle.</summary>
    public Vector2 near;
    /// <summary>Where its stroke ends; read only with <see cref="strokeTicks"/>.</summary>
    public Vector2 far;
    /// <summary>Ticks from one stroke's start to the next one's; 0 for somebody who keeps still. 60 ticks are a second at normal speed.</summary>
    public int strokeTicks;
    /// <summary>The share of a stroke spent going from <see cref="near"/> to <see cref="far"/>.</summary>
    public float driveShare = 1f / 3f;
    /// <summary>Ticks it takes to get on, or in.</summary>
    public int easeTicks = 40;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (strokeTicks < 0) yield return "PhobosUsedInPlaceExtension: strokeTicks is below 0";
        if (driveShare <= 0f || driveShare >= 1f) yield return "PhobosUsedInPlaceExtension: driveShare is not between 0 and 1";
    }
}

/// <summary>
/// Recreation at a building with <see cref="PhobosUsedInPlaceExtension"/>: each person takes a free cell along its front, the interaction cell first, so as many
/// can use it at once as the job allows and its front has room for.
/// </summary>
public class JoyGiver_PhobosUseInPlace : JoyGiver_InteractBuilding
{
    protected override Job? TryGivePlayJob(Pawn pawn, Thing t)
    {
        if (t.IsForbidden(pawn)) return null;
        if (Free(pawn, t, t.InteractionCell)) return JobMaker.MakeJob(def.jobDef, t, t.InteractionCell);
        Rot4 front = t.Rotation.Opposite;
        foreach (IntVec3 edge in t.OccupiedRect().GetEdgeCells(front))
        {
            IntVec3 cell = edge + front.FacingCell;
            if (cell != t.InteractionCell && Free(pawn, t, cell)) return JobMaker.MakeJob(def.jobDef, t, cell);
        }
        return null;
    }

    static bool Free(Pawn pawn, Thing t, IntVec3 cell) =>
        cell.InBounds(t.Map) && cell.Standable(t.Map) && !cell.IsForbidden(pawn) && !t.Map.pawnDestinationReservationManager.IsReserved(cell)
        && pawn.CanReserveSittableOrSpot(cell) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some);
}

/// <summary>
/// The game's own watching job, with the person drawn on the building or in it, facing the way it faces, as its <see cref="PhobosUsedInPlaceExtension"/> says.
/// It ends when the building's power does.
/// </summary>
public class JobDriver_PhobosUseInPlace : JobDriver_WatchBuilding
{
    /// <summary>Ticks since the person began, from what the game saves of this step; below 0 until then.</summary>
    protected int TicksInUse => job.def.joyDuration - ticksLeftThisToil;

    public override Vector3 ForcedBodyOffset
    {
        get
        {
            if (TargetA.Thing is not { Spawned: true } thing || pawn.pather.Moving || pawn.Position != job.targetB.Cell) return Vector3.zero;
            if (thing.def.GetModExtension<PhobosUsedInPlaceExtension>() is not { } place) return Vector3.zero;
            Vector2 at = Vector2.Lerp(place.near, place.far, BodyPathRule.Along(TicksInUse, place.strokeTicks, place.driveShare));
            Vector3 body = thing.TrueCenter() + new Vector3(at.x, 0f, at.y).RotatedBy(thing.Rotation) - pawn.Position.ToVector3Shifted();
            body.y = 0f;
            return body * BodyPathRule.GettingOn(TicksInUse, place.easeTicks);
        }
    }

    protected override void WatchTickAction(int delta)
    {
        if (TargetA.Thing.TryGetComp<CompPowerTrader>() is { PowerOn: false })
        {
            EndJobWith(JobCondition.Incompletable);
            return;
        }
        base.WatchTickAction(delta);
        pawn.rotationTracker.FaceCell(pawn.Position + TargetA.Thing.Rotation.FacingCell);
        if (Seen.Wants("buildings.used-in-place", TargetA.Thing, TargetA.Thing.def.defName))
            Seen.Note("buildings.used-in-place", TargetA.Thing, pawn.LabelShort, TargetA.Thing.def.defName);
    }
}
