using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Medical.BroughtBack.Rules;
using Phobos.Medical.Care;
using Phobos.Triage;
using RimWorld;
using Verse;

namespace Phobos.Medical.BroughtBack;

/// <summary>The column "brought back" (SV167): whether somebody of a row who dies with a stack is to live again. Everybody starts at never. Its list names the dead, one line each.</summary>
public sealed class CareOrder_BroughtBack : CareOrderWorker
{
    public override bool Exists => GameComponent_PhobosReturns.CanBe;

    public override PatientPreference Person => TriagePreferences.BroughtBack;

    public override int StartFor(CareStanding standing) => (int)ReturnAnswer.Never;

    public override string ListKey => "PhobosBack_List";

    public override string NobodyKey => "PhobosBack_Nobody";

    public override void Changed(Map map) => GameComponent_PhobosReturns.Moved();

    public override string? HintFor(int answer, IReadOnlyList<Pawn> people)
    {
        if (answer == (int)ReturnAnswer.Never || people.Count == 0) return null;
        int have = 0;
        for (int i = 0; i < people.Count; i++)
        {
            if (NeuralStacks.In(people[i]) != null) have++;
        }
        return (have == 0 ? "PhobosBack_HaveNone" : "PhobosBack_Have").Translate(have.Named("COUNT"), people.Count.Named("ALL")).Resolve();
    }

    public override void Others(CareReading reading)
    {
        if (GameComponent_PhobosReturns.Current is not { } kept) return;
        IReadOnlyList<ReturnNote> notes = kept.Notes;
        for (int i = 0; i < notes.Count; i++)
        {
            ReturnNote note = notes[i];
            // Where nobody can say where they are, every page names them.
            if (note.Look.State == CareState.None || note.Map != null && note.Map != reading.Map) continue;
            string line = "PhobosBack_Line".Translate(note.Name.Named("NAME"), note.Look.Why.Named("WHY")).Resolve();
            reading.AddOther(CareSheet.RowOf(note.Standing, note.Group).Key, def, new CareLook(note.Look.State, line), () => Ask(note));
        }
    }

    /// <summary>What may be done for one of the dead: a look at them, and the player's word for them alone.</summary>
    static void Ask(ReturnNote note)
    {
        var choices = new List<FloatMenuOption>();
        Thing? at = note.Gestator is { Spawned: true } bench ? bench : note.Sleeve is { Spawned: true } sleeve ? sleeve : note.Where ?? note.Body;
        if (at is { Destroyed: false, MapHeld: not null }) choices.Add(new FloatMenuOption("PhobosBack_GoTo".Translate(), () => CameraJumper.TryJumpAndSelect(at)));
        if (note.Asking || !note.Wanted)
            choices.Add(new FloatMenuOption((note.Copy >= 0 ? "PhobosBack_AnswerCopy" : "PhobosBack_AnswerBack").Translate(), () => GameComponent_PhobosReturns.Current?.Say(note, true)));
        if (note.Wanted) choices.Add(new FloatMenuOption("PhobosBack_AnswerRest".Translate(), () => GameComponent_PhobosReturns.Current?.Say(note, false)));
        Find.WindowStack.Add(new FloatMenu(choices, note.Name));
    }
}
