using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// A colonist at a station working meteor scatter (Radio 0.455.0; docs/development/radio-meteor-scatter.md, MS3): at the desk for as long as the
/// path's pings take at the hour's rate (15 game minutes to an hour), sending and listening in weak-signal digital, then the contact.
/// </summary>
public class JobDriver_PhobosWorkMeteor : JobDriver_PhobosAtDesk
{
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(job.targetA.Thing));
        yield return GoToDesk();
        Toil work = Seated("PhobosRadio_WorkMeteor");
        work.defaultCompleteMode = ToilCompleteMode.Delay;
        work.defaultDuration = RadioMeteorScatter.WorkTicks(job.targetA.Thing);
        work.WithProgressBarToilDelay(TargetIndex.A);
        yield return work;
        yield return Toils_General.Do(() =>
        {
            if (!RadioMeteorScatter.Work(job.targetA.Thing, pawn))
                Messages.Message("PhobosRadioMeteor_Gone".Translate(pawn.LabelShort.Named("NAME")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent,
                    historical: false);
        });
    }
}

/// <summary>The station's right-click option to work meteor scatter (MS3).</summary>
public static class WorkMeteorMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || station.parent.Map != pawn.Map || !station.Props.isStation) yield break;
        var open = RadioMeteorScatter.From(station.parent).Where(l => l.Settlement != null).ToList();
        if (open.Count == 0 || RadioMeteorScatter.Next(station.parent) is not { } next) yield break;
        string label = "PhobosRadioMeteor_Menu".Translate(next.Settlement!.LabelCap.Named("SETTLEMENT"), next.Minutes.ToString("0").Named("MINUTES"),
            open.Count.Named("COUNT")).Resolve();
        // The route's answer, as every desk menu gives it; the same needs as a bounce: weak-signal digital at a station.
        string? refused = RadioRoutes.AtDesk(pawn, station.parent, RadioCallNeeds.Bounce);
        if (refused != null)
        {
            yield return new FloatMenuOption(label + ": " + refused, null);
            yield break;
        }
        Thing desk = station.parent;
        yield return new FloatMenuOption(label, () => pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(RadioMeteorDefOf.PhobosRadio_WorkMeteor, desk), JobTag.Misc));
    }
}
