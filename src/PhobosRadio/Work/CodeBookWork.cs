using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Work;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>Writing two code books alike at a station's desk (Radio 0.197.0; docs/development/radio-mail.md, ML28), for one place or for the road.</summary>
public class JobDriver_PhobosWriteCodeBook : JobDriver_PhobosLongDeskWork
{
    /// <summary>For whom the next job is; a place of null is the road.</summary>
    internal static (bool Given, MapParent? Far) Pending;

    MapParent? far;
    bool road;

    protected override string Key => CodeBooks.Key(Desk.Map, road ? null : far);
    protected override float Hours => RadioRulesDef.Current.codeBookHours;
    protected override bool Once => false;

    public override void Notify_Starting()
    {
        base.Notify_Starting();
        if (!Pending.Given) return;
        (far, road) = (Pending.Far, Pending.Far == null);
        Pending = default;
    }

    public override string GetReport() => (road ? "PhobosRadioSeal_ReportRoad".Translate() : "PhobosRadioSeal_Report".Translate((far?.LabelCap ?? "?").Named("PLACE"))).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !road && far is not { Destroyed: false } || !RadioFlare.Works(Desk));
        yield return GoToDesk();
        yield return WorkAtIt("PhobosRadio_WriteCodeBook");
    }

    protected override void Finish()
    {
        if (CodeBooks.Written(Desk.Map, far, road) is not { } book) return;
        Place(book);
        Messages.Message((road ? "PhobosRadioSeal_WrittenRoad".Translate(pawn.LabelShort.Named("PAWN")) : "PhobosRadioSeal_Written".Translate(pawn.LabelShort.Named("PAWN"), far!.LabelCap.Named("PLACE"))).Resolve(), book,
            MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.code-written", pawn)) Seen.Note("radio.code-written", pawn, book.LabelNoCount);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref far, "PhobosRadio_CodesFor");
        Scribe_Values.Look(ref road, "PhobosRadio_CodesForRoad");
    }
}

/// <summary>A station's right-click option for a colonist: write a code book, for a place from a list or for the road.</summary>
public static class CodeBookMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        Thing desk = station.parent;
        if (!pawn.IsColonistPlayerControlled || desk.Map is not { IsPlayerHome: true } home || home != pawn.Map || !station.Props.isStation || !RadioFlare.Works(desk) || !SatelliteMail.Offered) yield break;
        string label = "PhobosRadioSeal_Menu".Translate().Resolve();
        string? why = !pawn.CanReach(desk, PathEndMode.Touch, Danger.Some) ? "NoPath".Translate().CapitalizeFirst().Resolve() : !DeskSeats.CanSit(pawn, desk) ? "PhobosRadioHomes_NoSeat".Translate().Resolve() : null;
        yield return why != null ? new FloatMenuOption(label + ": " + why, null) : new FloatMenuOption(label, () => Find.WindowStack.Add(new FloatMenu(Options(home, pawn, desk).ToList())));
    }

    static IEnumerable<FloatMenuOption> Options(Map home, Pawn pawn, Thing desk)
    {
        yield return new FloatMenuOption("PhobosRadioSeal_ForRoad".Translate().Resolve() + Unfinished(home, null), () => Write(pawn, desk, null));
        foreach ((MapParent place, string? refusal) in CodeBooks.Places(home))
            yield return refusal != null ? new FloatMenuOption(place.LabelCap + ": " + refusal, null) : new FloatMenuOption(place.LabelCap + Unfinished(home, place), () => Write(pawn, desk, place));
    }

    static string Unfinished(Map home, MapParent? far) => DeskWork.Done(CodeBooks.Key(home, far)) > 0f ? " " + "PhobosRadioHomes_Unfinished".Translate().Resolve() : "";

    static void Write(Pawn pawn, Thing desk, MapParent? far)
    {
        JobDriver_PhobosWriteCodeBook.Pending = (true, far);
        pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(MailEyesDefOf.PhobosRadio_WriteCodeBook, desk), JobTag.Misc);
        JobDriver_PhobosWriteCodeBook.Pending = default;
    }
}
