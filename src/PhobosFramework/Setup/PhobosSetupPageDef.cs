using Verse;

namespace Phobos.Framework.Setup;

/// <summary>
/// One mod's card in the setup wizard's "What we found" step (Framework 0.362.0 as a page; round two, 10 Dec 2026, a card only:
/// docs/development/first-load-setup-wizard.md). <c>label</c> is its title and <c>description</c> what the mod does; the picture is the
/// mod's own preview. Its choices are questions now (<see cref="PhobosSetupQuestionDef"/>), and what it does with other authors' mods is
/// its tie-ins (<see cref="PhobosTieInDef"/>), shown only when those mods are loaded.
/// </summary>
public class PhobosSetupPageDef : Def
{
    /// <summary>Where the card sits among the others; cards of equal order keep the mods' load order (100).</summary>
    public float order = 100f;
    /// <summary>Raise it when the card says something new, so players who saw an older one see it again (1).</summary>
    public int version = 1;
    /// <summary>The player guide's chapter for this mod, opened in the browser.</summary>
    public string? guideUrl;
}

/// <summary>
/// What a mod does, as a list on its setup card (Framework 0.681.0, the welcome kit: docs/modding/welcome-kit.md). Write it by hand, or let
/// the welcome kit's generator make it from your Workshop page's What it does list (our mods' is generated at every build and upload).
/// It joins the card named by <c>card</c>, or, without one, the first card of the mod it comes from. A change here never shows the card
/// to a player again: raise the card's <c>version</c> for that.
/// </summary>
public class PhobosSetupFeaturesDef : Def
{
    /// <summary>The card the list joins; none: the first card (by order) of the mod this Def is in.</summary>
    public PhobosSetupPageDef? card;
    /// <summary>The features, in order.</summary>
    public System.Collections.Generic.List<PhobosSetupFeature> features = new();

    public override System.Collections.Generic.IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (features.Count == 0) yield return "lists no features";
        for (int i = 0; i < features.Count; i++)
            if (features[i].label.NullOrEmpty()) yield return "feature " + i + " has no label";
    }
}

/// <summary>One thing a mod does: a short label, the text after it, and the group it is listed under (all but the label optional).</summary>
public class PhobosSetupFeature
{
    [MustTranslate] public string? group;
    [MustTranslate] public string? label;
    [MustTranslate] public string? text;
}

/// <summary>
/// One thing a mod of ours does with another author's mod, as the setup wizard tells it (round two; the owner's card of 10 Dec 2026, "every
/// tie-in, one line"). It is shown only while every mod it names is loaded; put it inside the tie-in's own <c>Mods/&lt;Other&gt;/</c> folder
/// and the mod's <c>LoadFolders.xml</c> loads it only then. <c>description</c> is the one plain line; the other mod's name comes from the
/// game, or from <c>label</c> when given.
/// </summary>
public class PhobosTieInDef : Def
{
    /// <summary>The other mods, by package ID: all of them loaded, or it is not shown.</summary>
    public System.Collections.Generic.List<string> packageIds = new();
    /// <summary>Ours steps back where theirs does the same thing, rather than adding to it.</summary>
    public bool standsDown;

    public override System.Collections.Generic.IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (packageIds.Count == 0) yield return "names no other mod";
        if (description.NullOrEmpty()) yield return "has no description: the one line the wizard shows";
    }
}
