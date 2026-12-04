using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// An important message's letter at the side of the screen (Framework 0.439.0; docs/development/radio-mail.md, "How it tells you"): a click opens the mail at it. It goes by
/// itself once the message has been read in the mail, or thrown away.
/// </summary>
public sealed class Letter_PhobosMail : Letter
{
    int message;
    string words = "";

    internal static Letter_PhobosMail For(PhobosMessage message)
    {
        var letter = (Letter_PhobosMail)LetterMaker.MakeLetter(PhobosMailDefOf.PhobosFramework_Mail);
        letter.message = message.id;
        letter.Label = "PhobosMail_LetterLabel".Translate(message.from.Named("FROM"));
        letter.words = message.subject + "\n\n" + message.words;
        if (message.place is { Destroyed: false } place) letter.lookTargets = new LookTargets(place);
        letter.relatedFaction = message.place?.Faction;
        return letter;
    }

    /// <summary>Takes a message's letter off the screen, if it is there.</summary>
    internal static void Drop(PhobosMessage message)
    {
        if (Find.LetterStack?.LettersListForReading.OfType<Letter_PhobosMail>().FirstOrDefault(letter => letter.message == message.id) is { } letter) Find.LetterStack.RemoveLetter(letter);
    }

    protected override string GetMouseoverText() => words;

    public override void OpenLetter()
    {
        PhobosMessage? kept = PhobosMail.WithId(message);
        if (Find.LetterStack.LettersListForReading.Contains(this)) Find.LetterStack.RemoveLetter(this);
        // One thrown away, or let go since, can still be read in the game's history.
        if (kept != null) PhobosMail.Open(kept);
        else Find.WindowStack.Add(new Dialog_MessageBox(words, title: Label));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref message, "PhobosMailMessage");
        Scribe_Values.Look(ref words, "PhobosMailWords", "");
    }
}
