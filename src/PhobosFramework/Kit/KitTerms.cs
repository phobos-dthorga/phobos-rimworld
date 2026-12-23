using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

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

/// <summary>A word of a screen's that a player may not know (Framework 0.873.0; LC83 in docs/development/launch-control.md): its name in each display mode,
/// and the language key of the one explanation it has in them all.</summary>
public readonly record struct KitDefinedTerm(KitTerm Name, string Explained);

/// <summary>
/// Says what a word means, where a screen uses it (Framework 0.873.0; LC83 in docs/development/launch-control.md): its name, its one explanation, and its
/// names in the other display modes ("Also called: launch window"), so a player who changes mode, or reads a guide written in another, is not
/// lost. A screen keeps its words in one table of <see cref="KitDefinedTerm"/>s, and its tips and its guide page both read that. No game in it.
/// <para>Cost: nothing until the mouse is over the word.</para>
/// </summary>
public static class KitTerms
{
    /// <summary>The word's name in <paramref name="mode"/>.</summary>
    public static string Name(KitDefinedTerm term, KitWording mode) => term.Name.Key(mode).Translate().Resolve();

    /// <summary>The word's tip: its name, what it means, and what else it is called.</summary>
    public static string Tip(KitDefinedTerm term, KitWording mode)
    {
        string name = Name(term, mode), tip = "<b>" + name.CapitalizeFirst() + "</b>\n" + term.Explained.Translate().Resolve();
        var others = new List<string>();
        foreach (KitWording other in Enum.GetValues(typeof(KitWording)))
            if (Name(term, other) is var called && called != name && !others.Contains(called)) others.Add(called);
        return others.Count == 0 ? tip : tip + "\n\n" + "PhobosKit_TermAlso".Translate(others.ToCommaList().Named("NAMES")).Resolve();
    }

    /// <summary>Gives <paramref name="rect"/> the word's tip, after <paramref name="first"/> where that place has something of its own to say.</summary>
    public static void TipOn(Rect rect, KitDefinedTerm term, KitWording mode, string? first = null)
    {
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, first == null ? Tip(term, mode) : first + "\n\n" + Tip(term, mode));
    }
}
