namespace Phobos.Framework.Kit;

/// <summary>How much of the trade's language a screen speaks: the same three as a mod's display mode, in the same order. The kit's own, so that the
/// kit needs nothing else of the Framework; a caller passes its mode as <c>(KitWording)(int)mode</c>.</summary>
public enum KitWording
{
    Plain,
    Operator,
    Engineer,
}

/// <summary>
/// One term of a screen, with its name in each display mode (Framework 0.869.0; LC65 and the lookup half of LC83 in
/// docs/development/launch-control.md): plain words in Plain, the trade's words in Engineer, and Operator between. Each name is a language key,
/// so a term is translated as any text is. A screen keeps its terms in one table (a static class of these), and every text that names the thing
/// asks the table, so within one mode one thing has one name. No game in it.
/// <para><b>How to use it</b>: <c>static readonly KitTerm BestTime = new("MyMod_Term_BestTime_Plain", "MyMod_Term_BestTime_Operator",
/// "MyMod_Term_BestTime_Engineer");</c> then <c>BestTime.Key((KitWording)(int)mode).Translate()</c>. Where a name takes figures, its three texts take the same
/// placeholders. A term that reads the same in two modes gives the same key twice.</para>
/// </summary>
public readonly record struct KitTerm(string Plain, string Operator, string Engineer)
{
    /// <summary>The language key of the term's name in <paramref name="mode"/>.</summary>
    public string Key(KitWording mode) => mode switch
    {
        KitWording.Plain => Plain,
        KitWording.Operator => Operator,
        _ => Engineer,
    };
}
