using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.News;

/// <summary>
/// One piece of a mod's news, shown in D'thorga Framework's news window (Framework 0.610.0; docs/modding/news.md,
/// docs/development/mod-news.md). Any mod writes its own in XML, with no code: <c>label</c> is the headline, <c>description</c> an optional
/// opening paragraph, and <c>sections</c> what follows. Major news opens by itself on the main menu, once, the first time the game starts with
/// it; minor news waits in the news archive (D'thorga Framework's settings, "Read the news"). Every text is translated with DefInjected, as any
/// Def's are.
/// </summary>
public class PhobosNewsDef : Def
{
    /// <summary>The version of the mod it is about ("0.610.0"), shown under the headline; news of a mod shows newest first by it.</summary>
    [NoTranslate] public string? version;
    /// <summary>The day it is from, as written ("2026-12-11" is clearest in every language), shown beside the version.</summary>
    [NoTranslate] public string? date;
    /// <summary>Whether it opens by itself at the main menu (true), or only waits in the archive (false).</summary>
    public bool major = true;
    /// <summary>Raise it when the news says something new, so players who read it before see it again (1).</summary>
    public int revision = 1;
    /// <summary>A picture across the top, as a texture path under your mod's Textures folder; without one, your mod's preview picture.</summary>
    [NoTranslate] public string? banner;
    /// <summary>The headed parts of the news, in order.</summary>
    public List<PhobosNewsSection> sections = new();
    /// <summary>
    /// Headed parts for other modders (Framework 0.681.0, the welcome kit): shown on the window's For modders tab, which appears only when
    /// a piece of news has some. The welcome kit's generator fills it from a changelog's For modders sections.
    /// </summary>
    public List<PhobosNewsSection> modderSections = new();
    /// <summary>Buttons in the window's top line that open a page in the browser: your mod's Workshop page, its source, its guide.</summary>
    public List<PhobosNewsLink> links = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (label.NullOrEmpty()) yield return "has no label: the headline the news window shows";
        if (description.NullOrEmpty() && sections.Count == 0 && modderSections.Count == 0) yield return "says nothing: give it a description or a section";
        if (revision < 1) yield return "has a revision below 1";
        foreach (string error in SectionErrors(sections, "section")) yield return error;
        foreach (string error in SectionErrors(modderSections, "modder section")) yield return error;
        foreach (PhobosNewsLink link in links)
        {
            if (link.label.NullOrEmpty()) yield return "has a link with no label";
            if (!PhobosNewsLink.IsWebAddress(link.url)) yield return "has a link that is not an http or https address: " + (link.url ?? "(none)");
        }
    }

    static IEnumerable<string> SectionErrors(List<PhobosNewsSection> list, string kind)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i].text.NullOrEmpty() && list[i].lines.Count == 0)
                yield return kind + " " + i + " (" + (list[i].heading ?? "no heading") + ") has no text and no lines";
    }
}

/// <summary>A headed part of a piece of news: an optional heading, a paragraph, and lines shown as a list, each optional but not both.</summary>
public class PhobosNewsSection
{
    [MustTranslate] public string? heading;
    [MustTranslate] public string? text;
    [MustTranslate] public List<string> lines = new();
}

/// <summary>A button that opens a web page. Ludeon's EULA forbids calls to action of any kind in a mod, donation links among them.</summary>
public class PhobosNewsLink
{
    [MustTranslate] public string? label;
    [NoTranslate] public string? url;

    /// <summary>Whether it is an address the browser may open: http or https only, never a file or a program.</summary>
    public static bool IsWebAddress(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
