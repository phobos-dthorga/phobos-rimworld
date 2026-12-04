using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// One of a pair of code books (Radio 0.197.0; docs/development/radio-mail.md, ML28), on its way to whoever is to read the colony's letters, or carried by those who write from the
/// road. Its twin stays at the station where it was written. What it is good for is <see cref="CodeBooks"/>' to say: the book knows only whose it is.
/// </summary>
public sealed class CodeBook : ThingWithComps
{
    /// <summary>The pair it belongs to, by number.</summary>
    internal int pair;
    internal string homeName = "?", farName = "?";
    /// <summary>For whoever carries it on the road; otherwise for a town or another home.</summary>
    internal bool road;

    public override string LabelNoCount => road ? "PhobosRadioSeal_BookRoad".Translate(homeName.Named("HOME")).Resolve() : "PhobosRadioSeal_BookFor".Translate(farName.Named("PLACE")).Resolve();

    public override string GetInspectString()
    {
        string text = base.GetInspectString(), what = CodeBooks.BookText(this);
        return text.NullOrEmpty() ? what : text + "\n" + what;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref pair, "PhobosCodePair");
        Scribe_Values.Look(ref homeName, "PhobosCodeHome", "?");
        Scribe_Values.Look(ref farName, "PhobosCodeFar", "?");
        Scribe_Values.Look(ref road, "PhobosCodeRoad");
    }
}
