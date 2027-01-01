using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using Verse;

namespace Phobos.Medical.BroughtBack;

/// <summary>
/// "Ask me" (SV167), and a mind of which only a copy is left (SV174): bring them back, or let them rest. It waits for ever and is never answered for the player; the Healthcare page
/// answers the same question for one person at a time. It goes once nobody in it is asked about any more.
/// </summary>
public sealed class ChoiceLetter_PhobosBringBack : ChoiceLetter_PhobosOffer
{
    List<int> people = new();
    bool copies;

    public void Set(List<ReturnNote> asked, bool aboutCopies)
    {
        people = asked.Select(static note => note.Person).ToList();
        copies = aboutCopies;
        bool one = asked.Count == 1;
        string names = asked.Select(static note => note.Cause.Length > 0 ? "PhobosBack_AskNameCause".Translate(note.Name.Named("NAME"), note.Cause.Named("CAUSE")).Resolve() : note.Name).ToLineList("  - ");
        NamedArgument who = asked[0].Name.Named("NAME");
        Label = one ? "PhobosBack_AskLabelOne".Translate(who) : "PhobosBack_AskLabelMany".Translate(asked.Count.Named("COUNT"));
        Text = copies
            ? one ? "PhobosBack_AskCopyOne".Translate(who) : "PhobosBack_AskCopyMany".Translate(names.Named("NAMES"))
            : one ? "PhobosBack_AskOne".Translate(who) : "PhobosBack_AskMany".Translate(names.Named("NAMES"));
        lookTargets = new LookTargets(asked.Select(static note => note.Body).Where(static body => body is { Destroyed: false }).Cast<Thing>());
    }

    IEnumerable<ReturnNote> Asked => GameComponent_PhobosReturns.Current is { } kept ? kept.Notes.Where(note => note.Asking && people.Contains(note.Person)) : Enumerable.Empty<ReturnNote>();

    protected override bool StillOpen => Asked.Any();

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            bool one = Asked.Count() == 1;
            yield return Answer((copies ? "PhobosBack_AnswerCopy" : one ? "PhobosBack_AnswerBack" : "PhobosBack_AnswerBackAll").Translate().Resolve(), () => SayAll(true));
            yield return Answer((one ? "PhobosBack_AnswerRest" : "PhobosBack_AnswerRestAll").Translate().Resolve(), () => SayAll(false));
        }
    }

    void SayAll(bool bringBack)
    {
        foreach (ReturnNote note in Asked.ToList()) GameComponent_PhobosReturns.Current!.Say(note, bringBack);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref people, "PhobosBackLetterPeople", LookMode.Value);
        Scribe_Values.Look(ref copies, "PhobosBackLetterCopies");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) people ??= new List<int>();
    }
}
