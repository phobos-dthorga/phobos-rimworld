using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Identity;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the radio makes of a copied person (Radio 0.229.0; docs/development/identity-keepsakes-and-duplicates.md, DU2 and DU5), heard through the
/// Framework's <see cref="Duplicates.Made"/>. A copy of the colony's remembers its hours on the air, so it is licensed at once, under a callsign of its
/// own; the QSL cards earned before stay with the original. Where the original writes to pen pals, a letter asks whether the copy writes to them too.
/// <para>Cost: nothing per tick; once, when a copy is made.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class RadioDuplicates
{
    /// <summary>How the copy and a pen pal know each other, as <see cref="Physics.PenPalRule.FirstTrust"/> and the letters' words name it.</summary>
    public const string Twice = "twice";

    static RadioDuplicates() => Duplicates.Made += Made;

    static void Made(Pawn original, Pawn copy)
    {
        if (copy.Faction != Faction.OfPlayer || copy.Dead) return;
        // DU2: a licence of its own. A callsign belongs to one person.
        if (RadioLicences.Of(copy) == null && RadioOperators.CallsignOf(copy) is { } call)
        {
            string text = "PhobosRadioDup_Licensed".Translate(copy.LabelShort.Named("NAME"), call.Named("CALLSIGN")).Resolve();
            Messages.Message(text, copy, MessageTypeDefOf.NeutralEvent, historical: false);
            RadioLog.Add(RadioLogKind.Talk, text);
            if (Seen.Wants("radio.duplicate-licence", copy)) Seen.Note("radio.duplicate-licence", copy, call);
        }
        // DU5: two letters in the same hand.
        if (!FrameworkMod.Settings.duplicatesNotice || !copy.IsColonist) return;
        List<Pawn> pals = PalsOf(original);
        if (pals.Count == 0) return;
        var letter = (ChoiceLetter_PhobosTwoHands)LetterMaker.MakeLetter(RadioDuplicatesDefOf.PhobosRadio_TwoHands);
        letter.Set(original, copy, pals);
        Find.LetterStack.ReceiveLetter(letter);
    }

    /// <summary>Those out in the world the original writes to by letter, alive.</summary>
    static List<Pawn> PalsOf(Pawn original) =>
        PenPals.All.Where(each => each.Pair.ours == original && !each.Pair.BothOurs && each.Pair.other is { Dead: false })
            .Select(static each => each.Pair.other!).Distinct().ToList();

    /// <summary>The copy writes to the original's pen pals too (DU5): each begins with them, puzzled at first. Says how many.</summary>
    internal static void WriteToo(Pawn original, Pawn copy, List<Pawn> pals)
    {
        int begun = 0;
        Map? home = RadioCarrier.HomeOf(copy) ?? Find.Maps.FirstOrDefault(static map => map.IsPlayerHome);
        if (home != null && !copy.Dead)
            foreach ((PhobosCorrespondence pair, PenPalWorker worker) in PenPals.All.ToList())
                if (pair.ours == original && pair.other is { Dead: false } other && pals.Contains(other) && worker.Begin(copy, new PenPalPerson(other, Twice, 1f), home) != null)
                    begun++;
        Messages.Message("PhobosRadioDup_WritesToo".Translate(copy.LabelShort.Named("NAME"), begun.Named("COUNT")), copy,
            begun > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.duplicate-two-hands", copy, "write")) Seen.Note("radio.duplicate-two-hands", copy, begun + " begun", "write");
    }

    /// <summary>The letters are left to the original (DU5).</summary>
    internal static void LeaveToOriginal(Pawn copy)
    {
        if (Seen.Wants("radio.duplicate-two-hands", copy, "leave")) Seen.Note("radio.duplicate-two-hands", copy, "left", "leave");
    }
}

/// <summary>"Two letters in the same hand" (DU5): may the copy write to the original's pen pals too? Saved with the game until answered.</summary>
public class ChoiceLetter_PhobosTwoHands : ChoiceLetter
{
    Pawn? original, copy;
    List<Pawn> pals = new();

    public void Set(Pawn original, Pawn copy, List<Pawn> pals)
    {
        this.original = original;
        this.copy = copy;
        this.pals = pals;
        string names = pals.Select(static pal => pal.LabelShort).ToCommaList(useAnd: true);
        Label = "PhobosRadioDup_TwoHandsLabel".Translate(copy.LabelShort.Named("NAME"));
        Text = "PhobosRadioDup_TwoHandsText".Translate(original.LabelShort.Named("ORIGINAL"), copy.LabelShort.Named("NAME"), names.Named("PALS"));
        lookTargets = new LookTargets(copy);
    }

    bool Open => original != null && copy is { Dead: false, IsColonist: true };

    public override IEnumerable<DiaOption> Choices
    {
        get
        {
            if (ArchivedOnly || !Open)
            {
                yield return Option_Close;
                yield break;
            }
            yield return new DiaOption("PhobosRadioDup_TwoHandsWrite".Translate(copy!.LabelShort.Named("NAME")))
            {
                action = () =>
                {
                    RadioDuplicates.WriteToo(original!, copy, pals);
                    Find.LetterStack.RemoveLetter(this);
                },
                resolveTree = true,
            };
            yield return new DiaOption("PhobosRadioDup_TwoHandsLeave".Translate(original!.LabelShort.Named("ORIGINAL")))
            {
                action = () =>
                {
                    RadioDuplicates.LeaveToOriginal(copy);
                    Find.LetterStack.RemoveLetter(this);
                },
                resolveTree = true,
            };
            yield return Option_Postpone;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref original, "PhobosTwoHandsOriginal");
        Scribe_References.Look(ref copy, "PhobosTwoHandsCopy");
        Scribe_Collections.Look(ref pals, "PhobosTwoHandsPals", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) pals = pals?.Where(static pal => pal != null).ToList() ?? new List<Pawn>();
    }
}

[DefOf]
public static class RadioDuplicatesDefOf
{
    public static LetterDef PhobosRadio_TwoHands = null!;

    static RadioDuplicatesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioDuplicatesDefOf));
}
