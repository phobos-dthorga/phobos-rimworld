using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.News;

/// <summary>
/// The news window's service (Framework 0.610.0; docs/development/mod-news.md): at start-up it works out which news opens by itself, shows it on
/// the main menu once the setup wizard is out of the way, remembers what the player has read, and opens the archive from D'thorga Framework's
/// settings. The window presents; everything it changes goes through here. What is read is kept in the Framework's settings, never in a save,
/// so it holds across every colony.
/// </summary>
public static class ModNews
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "News");

    /// <summary>The news to show once the main menu is clear, worked out at start-up; null when there is none, or once shown.</summary>
    static List<PhobosNewsDef>? waiting;

    static readonly Dictionary<PhobosNewsDef, Texture2D?> banners = new();

    static Dictionary<string, int> Read => FrameworkMod.Settings.newsSeen;

    /// <summary>A Def as the rule reads it.</summary>
    public static NewsItem ItemOf(PhobosNewsDef news) =>
        new(news.defName, news.modContentPack?.PackageId ?? "", news.modContentPack?.loadOrder ?? int.MaxValue, news.version, news.revision, news.major);

    /// <summary>
    /// At start-up, before the setup wizard looks: counts as read what the rule says need not be shown (a new mod's older news), and keeps
    /// the rest for <see cref="ShowWaiting"/>. A game started for one of the tools' runs shows nothing, and counts nothing as read.
    /// </summary>
    public static void AtStartup()
    {
        if (StartedForARun()) return;
        List<PhobosNewsDef> all = DefDatabase<PhobosNewsDef>.AllDefsListForReading;
        if (all.Count == 0) return;
        NewsPlan plan = NewsRule.AtStartup(Read, all.Select(ItemOf));
        foreach (NewsItem quiet in plan.Quiet) Read[quiet.Name] = quiet.Revision;
        if (plan.Quiet.Count > 0) LoadedModManager.GetMod<FrameworkMod>()?.WriteSettings();
        if (Logger.DebugEnabled) Logger.Debug("News at start-up: " + plan.Show.Count + " to show, " + plan.Quiet.Count + " counted as read.");
        if (!FrameworkMod.Settings.showNews || plan.Show.Count == 0) return;
        var byName = all.ToDictionary(n => n.defName);
        waiting = plan.Show.Select(i => byName[i.Name]).ToList();
    }

    /// <summary>
    /// Opens the news worked out at start-up, on the main menu, unless the setup wizard is open: it calls here again as it closes. A game
    /// started straight into a save keeps it for the next start.
    /// </summary>
    public static void ShowWaiting()
    {
        if (waiting == null || waiting.Count == 0) return;
        if (Current.ProgramState != ProgramState.Entry || Find.WindowStack == null) return;
        if (Find.WindowStack.IsOpen<Setup.Dialog_PhobosSetup>()) return;
        List<PhobosNewsDef> shown = waiting;
        waiting = null;
        Kit.KitWindow.Open(new Window_PhobosNews(shown, archive: false));
        if (Seen.Wants("framework.news", variant: "opened")) Seen.Note("framework.news", what: string.Join(", ", shown.Select(n => n.defName)), variant: "opened");
    }

    /// <summary>Every piece of news, mod by mod in the load order and each mod's newest first: the archive.</summary>
    public static List<PhobosNewsDef> Archive()
    {
        List<PhobosNewsDef> all = DefDatabase<PhobosNewsDef>.AllDefsListForReading;
        var byName = all.ToDictionary(n => n.defName);
        return NewsRule.Archive(all.Select(ItemOf)).Select(i => byName[i.Name]).ToList();
    }

    /// <summary>From D'thorga Framework's settings: every piece of news, at any time.</summary>
    public static void OpenArchive()
    {
        Kit.KitWindow.Open(new Window_PhobosNews(Archive(), archive: true));
        if (Seen.Wants("framework.news", variant: "archive")) Seen.Note("framework.news", what: "the archive", variant: "archive");
    }

    /// <summary>
    /// Remembers that the player has had this piece of news on screen, at its revision. Not in a game started for one of the tools' runs: GR3's
    /// screens run opens the archive on the owner's own settings, and must not count their news as read.
    /// </summary>
    public static void MarkRead(PhobosNewsDef news)
    {
        if (StartedForARun()) return;
        if (Read.TryGetValue(news.defName, out int at) && at >= news.revision) return;
        Read[news.defName] = news.revision;
        LoadedModManager.GetMod<FrameworkMod>()?.WriteSettings();
    }

    /// <summary>The mod a piece of news belongs to, by its name.</summary>
    public static string ModName(PhobosNewsDef news) => news.modContentPack?.Name ?? "";

    /// <summary>The picture across the top: the news's own banner, else its mod's preview, else none. A banner that cannot be found is said once.</summary>
    public static Texture2D? BannerOf(PhobosNewsDef news)
    {
        if (banners.TryGetValue(news, out Texture2D? known)) return known;
        Texture2D? banner = null;
        if (news.banner is { Length: > 0 } path)
        {
            banner = ContentFinder<Texture2D>.Get(path, reportFailure: false);
            if (banner == null) Logger.Warn("The news " + news.defName + " names a banner, " + path + ", that its mod's Textures folder does not have; its mod's preview is shown instead.");
        }
        banner ??= news.modContentPack?.ModMetaData?.PreviewImage;
        banners[news] = banner;
        return banner;
    }

    /// <summary>Opens a link's page in the browser: only an http or https address, which the Def's load check already holds it to.</summary>
    public static void Open(PhobosNewsLink link)
    {
        if (!PhobosNewsLink.IsWebAddress(link.url)) return;
        Application.OpenURL(link.url);
    }

    /// <summary>Whether the game was started for one of the tools' runs, which want the main menu to themselves.</summary>
    static bool StartedForARun() =>
        GenCommandLine.TryGetCommandLineArg(Runs.GameRuns.Argument, out _)
        || GenCommandLine.TryGetCommandLineArg(Kit.KitPictures.Argument, out _)
        || GenCommandLine.TryGetCommandLineArg(Setup.SetupPictures.Argument, out _);
}
