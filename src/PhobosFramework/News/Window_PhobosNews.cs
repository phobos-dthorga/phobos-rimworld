using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Framework.News;

/// <summary>
/// The news window (Framework 0.610.0; docs/development/mod-news.md): one piece of news to a page, a picture across the top, the mod's name
/// with its links beside it, the headline with its version and day, then its headed sections; Previous and Next at the foot, each greyed with its
/// reason at the ends. In the archive, a button lists every piece to go straight to one. A page counts as read once it is on screen. A click
/// outside does not close it, so news is not lost to a stray click on the main menu; its close X does.
/// </summary>
public sealed class Window_PhobosNews : KitDialog
{
    const float MostBannerHeight = 230f;
    const float FootHeight = 32f;
    const float FootButtonWidth = 130f;
    const float LinkButtonWidth = 120f;
    const float Gap = 8f;
    const float BulletIndent = 18f;

    readonly List<PhobosNewsDef> pages;
    readonly bool archive;
    readonly KitScroll scroll = new();
    int at;

    public Window_PhobosNews(List<PhobosNewsDef> pages, bool archive)
    {
        this.pages = pages;
        this.archive = archive;
        closeOnClickedOutside = false;
        GoTo(0);
    }

    protected override Vector2 WantedSize => new(860f, 900f);

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (pages.Count == 0)
        {
            KitText.Empty(body, "PhobosNews_None".Translate());
            return;
        }
        PhobosNewsDef news = pages[at];
        float y = body.y;
        // The close X sits at the window's top right: the picture, or the name line when there is no picture, leaves room for it.
        float closeRoom = KitText.CloseXRoom;
        if (ModNews.BannerOf(news) is { } banner)
        {
            float height = Mathf.Min(MostBannerHeight, body.width * banner.height / Mathf.Max(1f, banner.width));
            Widgets.DrawTextureFitted(new Rect(body.x, y, body.width - closeRoom, height), banner, 1f);
            y += height + Gap;
            closeRoom = 0f;
        }

        // The mod's name, centred, with the links at the right of the same line.
        float linksWidth = news.links.Count * (LinkButtonWidth + 4f) + closeRoom;
        var nameLine = new Rect(body.x, y, body.width - closeRoom, KitText.TitleHeight);
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter))
            Widgets.Label(new Rect(nameLine.x + linksWidth, nameLine.y, nameLine.width - 2f * linksWidth, nameLine.height),
                ModNews.ModName(news).Truncate(nameLine.width - 2f * linksWidth));
        float x = nameLine.xMax;
        foreach (PhobosNewsLink link in news.links)
        {
            x -= LinkButtonWidth;
            if (KitButtons.Act(new Rect(x, nameLine.y + 3f, LinkButtonWidth, nameLine.height - 6f), link.label ?? "", null,
                    "PhobosNews_LinkDesc".Translate(link.url.Named("URL"))))
                ModNews.Open(link);
            x -= 4f;
        }
        y += KitText.TitleHeight;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, KitColours.Quiet))
            Widgets.Label(new Rect(body.x, y, body.width, 24f), VersionLine(news));
        y += 26f;
        Widgets.DrawLineHorizontal(body.x, y, body.width);
        y += Gap;

        // Framework 0.681.0 (the welcome kit): a For modders tab, only on a page that has modder sections.
        bool forModders = false;
        if (news.modderSections.Count > 0)
        {
            forModders = KitViews.Strip(new Rect(body.x, y, body.width, KitViews.Height), ViewStrip, Views()) == ModdersView;
            y += KitViews.Height + Gap;
            // Behind Seen.Wants, as this runs every frame the window is open (fault-read of 16 Dec 2026, G12).
            if (forModders && Seen.Wants("framework.news-for-modders", null)) Seen.Note("framework.news-for-modders", null, news.defName);
        }
        if (Seen.Wants("framework.news-from-changelog", null) && news.defName.StartsWith(GeneratedPrefix, StringComparison.Ordinal))
            Seen.Note("framework.news-from-changelog", null, news.defName);

        var foot = new Rect(body.x, body.yMax - FootHeight, body.width, FootHeight);
        DrawPage(new Rect(body.x, y, body.width, foot.y - Gap - y), news, forModders);
        DrawFoot(foot);
    }

    const string ViewStrip = "framework.news";
    /// <summary>The defName every page the welcome kit makes from a changelog starts with (PhobosWorkshopNews_Mod_version).</summary>
    const string GeneratedPrefix = "PhobosWorkshopNews_";
    const string PlayersView = "players";
    const string ModdersView = "modders";

    // The two views, made once rather than every frame (G12); made again after a change of language, which reloads the Defs and the words.
    static List<KitView>? views;

    static Window_PhobosNews() => Defs.DefReloads.Cleared += static () => views = null;

    static List<KitView> Views() => views ??= new List<KitView>
    {
        new KitView(PlayersView, "PhobosNews_ViewPlayers".Translate(), "PhobosNews_ViewPlayersDesc".Translate()),
        new KitView(ModdersView, "PhobosNews_ViewModders".Translate(), "PhobosNews_ViewModdersDesc".Translate()),
    };

    static string VersionLine(PhobosNewsDef news)
    {
        bool hasVersion = !news.version.NullOrEmpty();
        bool hasDate = !news.date.NullOrEmpty();
        if (hasVersion && hasDate) return "PhobosNews_VersionDate".Translate(news.version.Named("VERSION"), news.date.Named("DATE"));
        if (hasVersion) return "PhobosNews_Version".Translate(news.version.Named("VERSION"));
        return hasDate ? news.date! : "";
    }

    void DrawPage(Rect rect, PhobosNewsDef news, bool forModders)
    {
        Rect view = scroll.Begin(rect);
        float y = 0f;
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft))
            y = Label(0f, y, view.width, news.LabelCap) + Gap;
        if (!forModders && !news.description.NullOrEmpty()) y = Label(0f, y, view.width, news.description) + Gap;
        foreach (PhobosNewsSection section in forModders ? news.modderSections : news.sections)
        {
            y += Gap;
            if (!section.heading.NullOrEmpty())
            {
                using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft))
                    y = Label(0f, y, view.width, section.heading!);
                Widgets.DrawLineHorizontal(0f, y + 2f, view.width);
                y += Gap;
            }
            if (!section.text.NullOrEmpty()) y = Label(0f, y, view.width, section.text!) + 4f;
            foreach (string line in section.lines)
            {
                Widgets.Label(new Rect(4f, y, BulletIndent, 24f), "•");
                y = Label(BulletIndent, y, view.width - BulletIndent, line) + 2f;
            }
        }
        scroll.End(y + Gap);
    }

    /// <summary>A wrapped label; returns the line under it.</summary>
    static float Label(float x, float y, float width, string text)
    {
        float height = Text.CalcHeight(text, width);
        Widgets.Label(new Rect(x, y, width, height), text);
        return y + height;
    }

    void DrawFoot(Rect foot)
    {
        var next = new Rect(foot.xMax - FootButtonWidth, foot.y, FootButtonWidth, foot.height);
        var back = new Rect(next.x - FootButtonWidth - Gap, foot.y, FootButtonWidth, foot.height);
        bool first = at == 0;
        bool last = at == pages.Count - 1;
        if (KitButtons.Act(back, "PhobosNews_Previous".Translate(), first ? "PhobosNews_IsFirst".Translate().ToString() : null)) GoTo(at - 1);
        if (KitButtons.Act(next, "PhobosNews_Next".Translate(), last ? "PhobosNews_IsLast".Translate().ToString() : null)) GoTo(at + 1);

        float left = foot.x;
        if (archive)
        {
            var all = new Rect(left, foot.y, FootButtonWidth, foot.height);
            if (KitButtons.Act(all, "PhobosNews_All".Translate(), null, "PhobosNews_AllDesc".Translate())) ListAll();
            left = all.xMax + Gap;
        }
        // Framework 0.870.0 (IG8): the guide, at the first page of the mod this news is about.
        if (Guide.ModGuide.Pages.Count > 0)
        {
            var guide = new Rect(left, foot.y, FootButtonWidth, foot.height);
            Guide.GuideMark.TipOn(guide);
            if (KitButtons.Act(guide, "PhobosGuide_Read".Translate(), null)) Guide.ModGuide.Open(Guide.ModGuide.FirstPageOf(pages[at].modContentPack)?.page, from: "news");
            left = guide.xMax + Gap;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, KitColours.Quiet))
            Widgets.Label(new Rect(left, foot.y, back.x - Gap - left, foot.height),
                "PhobosNews_PageOf".Translate((at + 1).Named("PAGE"), pages.Count.Named("COUNT")));
    }

    void ListAll()
    {
        var options = pages.Select((news, i) => new FloatMenuOption(
            "PhobosNews_AllEntry".Translate(ModNews.ModName(news).Named("MOD"), news.LabelCap.Named("HEADLINE"), VersionLine(news).Named("VERSION")),
            () => GoTo(i))).ToList();
        Find.WindowStack.Add(new FloatMenu(options));
    }

    void GoTo(int page)
    {
        if (pages.Count == 0) return;
        at = Mathf.Clamp(page, 0, pages.Count - 1);
        scroll.ToTop();
        ModNews.MarkRead(pages[at]);
    }
}
