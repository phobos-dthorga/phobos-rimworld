using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Guide;

/// <summary>
/// One page of the in-game guide, the D'thorga Guide (Framework 0.718.0; docs/development/in-game-guide.md). Written by phobos-modkit's guide
/// (1.265.0) from a repository's Markdown player guide at every install and upload, into the mod that owns the page
/// (<c>Defs/PhobosGuide.xml</c>), never by hand: the guide in the game is the guide on the web. <c>label</c> is the page's title and
/// <c>description</c> its lead. Any mod may ship pages of its own the same way; every text is translated with DefInjected, as any Def's are.
/// </summary>
public class PhobosGuideDef : Def
{
    /// <summary>The page's name, its file's name without .md ("radar"): how links and covers name it.</summary>
    [NoTranslate] public string page = "";
    /// <summary>Its place in the guide's index: pages list in this order.</summary>
    public int order;
    /// <summary>Changes whenever the page's words do, so a page changed since the player last read it can be marked.</summary>
    [NoTranslate] public string revision = "";
    /// <summary>The things the page covers, and where it opens for them.</summary>
    public List<PhobosGuideCover> covers = new();
    /// <summary>The page's sections, in order; the first may have no heading (what comes before the first heading).</summary>
    public List<PhobosGuideSection> sections = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (page.NullOrEmpty()) yield return "has no page: the name links and covers use";
        if (sections.Count == 0) yield return "says nothing: it has no sections";
    }
}

/// <summary>Things a page covers: defNames or patterns with *, and the heading's anchor it opens at for them (empty: its top).</summary>
public class PhobosGuideCover
{
    [NoTranslate] public List<string> names = new();
    [NoTranslate] public string section = "";
}

/// <summary>A section of a page: its heading (rich text), its anchor, its level (2 for a main heading, 3 and deeper below it), its blocks.</summary>
public class PhobosGuideSection
{
    public string heading = "";
    [NoTranslate] public string anchor = "";
    public int level = 2;
    /// <summary>Other anchors that lead here (an older name of the heading).</summary>
    [NoTranslate] public List<string> aliases = new();
    public List<PhobosGuideBlock> blocks = new();
}

/// <summary>What a block is.</summary>
public enum PhobosGuideBlockKind
{
    Text,
    Bullets,
    Numbered,
    Table,
    Picture,
    Code,
}

/// <summary>One block of a section: a paragraph, a list, a table, a picture or code, with the links it names.</summary>
public class PhobosGuideBlock
{
    public PhobosGuideBlockKind kind;
    /// <summary>A paragraph's or code's words, or a picture's description.</summary>
    public string text = "";
    public List<PhobosGuideItem> items = new();
    public List<string> header = new();
    public List<PhobosGuideRow> rows = new();
    /// <summary>A picture's texture path, under a Textures folder, without its extension.</summary>
    [NoTranslate] public string picture = "";
    public List<PhobosGuideLink> links = new();
}

/// <summary>An item of a list, and how deep it is nested (0 at the top).</summary>
public class PhobosGuideItem
{
    public string text = "";
    public int depth;
}

/// <summary>A row of a table: its cells, and the picture shown before them.</summary>
public class PhobosGuideRow
{
    /// <summary>A texture path, as a block's picture (Framework 0.971.0). Often another mod's own texture, so it may not be there: the row then shows none.</summary>
    [NoTranslate] public string picture = "";
    public List<string> cells = new();
}

/// <summary>A link a block names: to a page of the guide (and a section on it), a section of the same page, or a web page.</summary>
public class PhobosGuideLink
{
    public string label = "";
    [NoTranslate] public string page = "";
    [NoTranslate] public string section = "";
    [NoTranslate] public string url = "";
    /// <summary>The mod that ships the linked page, by name, so a page of a mod not loaded can say which.</summary>
    public string mod = "";
}
