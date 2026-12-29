using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.Traffic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A fox hunt (Radio 0.611.0; docs/development/radio-life-on-the-air.md, RN38): somebody has hidden a small transmitter out of doors, and a colonist finds it for fun, by the bearings they will
/// use on raiders one day. Real radio amateurs race at it. It needs a radio station at the colony, weather fit to be out in and ground they may walk on; what is hidden is no item, and nothing is
/// left behind.
/// <para>Cost: asked only when the game seeks recreation for a colonist; at most twenty cells looked at.</para>
/// </summary>
public class JoyGiver_PhobosFoxHunt : JoyGiver
{
    const int Tries = 20;

    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Map is not { IsPlayerHome: true } map || !RadioUsers.Hears(pawn) || RadioNet.For(map).Stations.Count == 0 || !JoyUtility.EnjoyableOutsideNow(pawn)) return null;
        IntRange cells = PhobosTrafficRulesDef.Current.foxCells;
        for (int i = 0; i < Tries; i++)
        {
            Vector3 way = Vector3Utility.HorizontalVectorFromAngle(Rand.Range(0f, 360f));
            IntVec3 fox = (pawn.Position.ToVector3Shifted() + way * cells.RandomInRange).ToIntVec3();
            if (FitToStand(fox, pawn) && !fox.Roofed(map)) return JobMaker.MakeJob(def.jobDef, fox, pawn.Position);
        }
        return null;
    }

    internal static bool FitToStand(IntVec3 cell, Pawn pawn) => cell.InBounds(pawn.Map) && !cell.Fogged(pawn.Map) && cell.Standable(pawn.Map) && !cell.IsForbidden(pawn)
        && pawn.CanReach(cell, PathEndMode.OnCell, Danger.None);
}

/// <summary>Out to a hidden transmitter (target A) from where they set out (target B), stopping to take a bearing on the way.</summary>
public class JobDriver_PhobosFoxHunt : JobDriver
{
    const int BearingTicks = 180;

    int taken;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !JoyUtility.EnjoyableOutsideNow(pawn));
        int stops = FoxHuntRule.Stops(pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0);
        for (int i = 0; i < stops; i++)
        {
            int number = i;
            yield return Walk(() => Stop(number, stops));
            Toil bearing = ToilMaker.MakeToil("PhobosRadio_FoxBearing");
            bearing.initAction = () => pawn.pather.StopDead();
            bearing.tickIntervalAction = delta =>
            {
                // They turn the aerial about until it is quietest.
                if (pawn.IsHashIntervalTick(45, delta)) pawn.rotationTracker.FaceCell(pawn.Position + GenAdj.CardinalDirections[Find.TickManager.TicksGame / 45 % 4]);
                Enjoy(delta);
            };
            bearing.defaultCompleteMode = ToilCompleteMode.Delay;
            bearing.defaultDuration = BearingTicks;
            bearing.handlingFacing = true;
            bearing.AddFinishAction(() => taken = number + 1);
            yield return bearing;
        }
        yield return Walk(() => job.targetA.Cell);
        yield return Toils_General.Do(() =>
        {
            RadioLog.Add(RadioLogKind.Talk, "PhobosRadioFoxHunt_Found".Translate(pawn.LabelShort.Named("PAWN"), taken.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.fox-hunt", pawn)) Seen.Note("radio.fox-hunt", pawn, pawn.LabelShort, null, new[]
            {
                new KeyValuePair<string, double>("bearings", taken), new KeyValuePair<string, double>("cells", (job.targetA.Cell - job.targetB.Cell).LengthHorizontal),
            });
        });
    }

    /// <summary>The stop of this number, or where they are now, where nobody could stand at it.</summary>
    IntVec3 Stop(int number, int stops)
    {
        IntVec3 from = job.targetB.Cell, fox = job.targetA.Cell;
        (double x, double z) = FoxHuntRule.Stop(from.x, from.z, fox.x, fox.z, number, stops);
        var stop = new IntVec3((int)System.Math.Round(x), 0, (int)System.Math.Round(z));
        return JoyGiver_PhobosFoxHunt.FitToStand(stop, pawn) ? stop : pawn.Position;
    }

    Toil Walk(System.Func<IntVec3> where)
    {
        Toil walk = ToilMaker.MakeToil("PhobosRadio_FoxWalk");
        walk.initAction = () =>
        {
            IntVec3 cell = where();
            if (pawn.Position == cell) ReadyForNextToil();
            else pawn.pather.StartPath(cell, PathEndMode.OnCell);
        };
        walk.tickIntervalAction = Enjoy;
        walk.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        return walk;
    }

    void Enjoy(int delta)
    {
        pawn.skills?.Learn(SkillDefOf.Intellectual, PhobosTrafficRulesDef.Current.foxXpPerTick * delta);
        JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref taken, "PhobosRadio_FoxBearings");
    }
}
