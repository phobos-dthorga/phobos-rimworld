using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Guide;

/// <summary>
/// The in-game guide's service (Framework 0.718.0; docs/development/in-game-guide.md): the pages loaded, which page a thing opens, what the
/// player has read, and which pages cover something in the colony now. The window presents; what it changes goes through here. What is read
/// is kept in the Framework's settings, never in a save, so it holds across every colony and the mod stays safe to remove.
/// </summary>
public static class ModGuide
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Guide");

    static List<PhobosGuideDef>? pages;
    static Dictionary<string, PhobosGuideDef>? byPage;
    static List<GuideCover>? covers;
    static Dictionary<string, List<ThingDef>>? thingsOfPage;
    static readonly Dictionary<PhobosGuideDef, string> words = new();
    static readonly Dictionary<Def, GuidePlace?> places = new();

    // The pages and what is worked out from them are kept by Def: after a change of language the Defs are new, so all of it is let go (G11).
    static ModGuide() => Defs.DefReloads.Cleared += Forget;

    static void Forget()
    {
        pages = null;
        byPage = null;
        covers = null;
        thingsOfPage = null;
        words.Clear();
        places.Clear();
    }

    static Dictionary<string, string> Read => FrameworkMod.Settings.guideRead;

    /// <summary>Every page, in the guide's order (its index), mod by mod in load order where two mods' pages share a place.</summary>
    public static List<PhobosGuideDef> Pages => pages ??= DefDatabase<PhobosGuideDef>.AllDefsListForReading
        .OrderBy(p => p.order).ThenBy(p => p.modContentPack?.loadOrder ?? int.MaxValue).ThenBy(p => p.page).ToList();

    /// <summary>The page named <paramref name="page"/> ("radar"), or null when no loaded mod ships it.</summary>
    public static PhobosGuideDef? Page(string? page)
    {
        if (page.NullOrEmpty()) return null;
        byPage ??= Pages.GroupBy(p => p.page).ToDictionary(g => g.Key, g => g.First());
        return byPage.TryGetValue(page!, out PhobosGuideDef? found) ? found : null;
    }

    /// <summary>The mod a page comes with, by name.</summary>
    public static string ModName(PhobosGuideDef page) => page.modContentPack?.Name ?? "";

    static List<GuideCover> Covers => covers ??= Pages
        .SelectMany(p => p.covers.SelectMany(c => c.names.Select(n => new GuideCover(p.page, p.order, n, c.section ?? "")))).ToList();

    /// <summary>Where the guide opens for a Def, or null when no page covers it.</summary>
    public static GuidePlace? PlaceFor(Def def) => GuideRule.PlaceFor(Covers, def.defName);

    /// <summary>
    /// <see cref="PlaceFor"/>, worked out once for each Def and kept (Framework 0.870.0), for what is drawn every frame: a machine's main button and
    /// the info card. Null for no Def, or one no page covers.
    /// </summary>
    public static GuidePlace? PlaceOf(Def? def)
    {
        if (def == null) return null;
        if (!places.TryGetValue(def, out GuidePlace? place)) places[def] = place = PlaceFor(def);
        return place;
    }

    /// <summary>The first page a mod brings, in the guide's order, or null when it brings none.</summary>
    public static PhobosGuideDef? FirstPageOf(ModContentPack? mod) => mod == null ? null : Pages.FirstOrDefault(p => p.modContentPack == mod);

    /// <summary>How a covers line names a window: "window " and the name the window gives (IG16).</summary>
    public const string WindowPrefix = "window ";

    /// <summary>
    /// Where the guide opens for a window of the UI kit that gives <paramref name="name"/> (Framework 0.869.0; IG16): the page and section of
    /// the covers line that names it, <c>window NAME</c>. With no name, or no loaded page that names it, its page is null.
    /// </summary>
    public static GuidePlaceOfWindow PlaceForWindow(string? name) =>
        !name.NullOrEmpty() && GuideRule.PlaceFor(Covers, WindowPrefix + name) is { } place && Page(place.Page) != null
            ? new GuidePlaceOfWindow(place.Page, place.Section) : default;

    /// <summary>The Def a thing is read as: what a blueprint or frame will become, what a packed-up thing holds, else its own.</summary>
    public static Def DefOf(Thing thing)
    {
        if (thing is MinifiedThing { InnerThing: { } inner }) return inner.def;
        if (thing.def.entityDefToBuild is { } built) return built;
        return thing.def;
    }

    /// <summary>Whether the player read this page before, and it has changed since.</summary>
    public static bool ChangedSinceRead(PhobosGuideDef page) =>
        GuideRule.ChangedSinceRead(Read.TryGetValue(page.page, out string? at) ? at : null, page.revision);

    /// <summary>Remembers the page as read at its revision.</summary>
    public static void MarkRead(PhobosGuideDef page)
    {
        GuideLessons.PageRead(page.page);
        if (Read.TryGetValue(page.page, out string? at) && at == page.revision) return;
        Read[page.page] = page.revision;
        LoadedModManager.GetMod<FrameworkMod>()?.WriteSettings();
    }

    /// <summary>
    /// The pages that cover something of the player's in the colony now: a building, item or vehicle on a home map. Worked out when asked
    /// (the window asks once when it opens), never on a tick.
    /// </summary>
    public static HashSet<string> InColony()
    {
        var found = new HashSet<string>();
        if (Current.Game == null) return found;
        thingsOfPage ??= MatchThings();
        foreach (Map map in Find.Maps.Where(m => m.IsPlayerHome))
            foreach (KeyValuePair<string, List<ThingDef>> page in thingsOfPage)
                if (!found.Contains(page.Key) && page.Value.Any(def => map.listerThings.ThingsOfDef(def).Any(Ours)))
                    found.Add(page.Key);
        return found;
    }

    static bool Ours(Thing thing) => thing.Faction == null || thing.Faction == Faction.OfPlayer;

    static Dictionary<string, List<ThingDef>> MatchThings()
    {
        var result = new Dictionary<string, List<ThingDef>>();
        List<GuideCover> all = Covers;
        if (all.Count == 0) return result;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            if (GuideRule.PlaceFor(all, def.defName) is { } place)
            {
                if (!result.TryGetValue(place.Page, out List<ThingDef>? list)) result[place.Page] = list = new List<ThingDef>();
                list.Add(def);
            }
        if (Logger.DebugEnabled) Logger.Debug("Guide covers " + result.Sum(p => p.Value.Count) + " things over " + result.Count + " pages.");
        return result;
    }

    static readonly Regex Tags = new("<[^>]+>");

    /// <summary>A page's words for a search, made once: its title, lead and every text, plain.</summary>
    public static string WordsOf(PhobosGuideDef page)
    {
        if (words.TryGetValue(page, out string? found)) return found;
        var all = new List<string> { page.label ?? "", page.description ?? "" };
        foreach (PhobosGuideSection section in page.sections)
        {
            all.Add(section.heading);
            foreach (PhobosGuideBlock block in section.blocks)
            {
                all.Add(block.text);
                all.AddRange(block.items.Select(i => i.text));
                all.AddRange(block.header);
                all.AddRange(block.rows.SelectMany(r => r.cells));
            }
        }
        return words[page] = Tags.Replace(string.Join(" ", all), "");
    }

    /// <summary>
    /// Opens the guide at a page and section, or at its list with no page. <paramref name="from"/> names the way in, for the seen-in-play note:
    /// the bottom bar, a button's corner, the info card, the news, a setup card or the first-steps letter.
    /// </summary>
    public static void Open(string? page = null, string? section = null, string? notice = null, string? from = null, string? what = null)
    {
        Kit.KitWindow.Open(new Window_PhobosGuide(Page(page), section, notice));
        if (from != null && Seen.Wants("framework.guide-door", null, variant: from)) Seen.Note("framework.guide-door", null, what ?? page ?? "its list", from);
    }

    /// <summary>The bottom bar's button (IG17): closes the guide when it is open, else opens it as the key does.</summary>
    public static void Toggle()
    {
        if (Find.WindowStack.TryRemove(typeof(Window_PhobosGuide))) return;
        OpenForSelection("bar");
    }

    /// <summary>
    /// Says once, for the player and not for each colony, that the guide is there (IG20). What was said is kept in the Framework's settings. A
    /// game started for one of the tools' runs neither says it nor counts it as said.
    /// </summary>
    public static bool SayOnceWaiting => !FrameworkMod.Settings.guideSaid && !Runs.GameRuns.StartedForARun() && Pages.Count > 0;

    /// <summary>The one message (IG20), and the note that it was said.</summary>
    public static void SayOnce()
    {
        FrameworkMod.Settings.guideSaid = true;
        LoadedModManager.GetMod<FrameworkMod>()?.WriteSettings();
        string words = GuideMark.Key is { } key ? "PhobosGuide_SaidOnce".Translate(key.Named("KEY")) : "PhobosGuide_SaidOnceNoKey".Translate();
        Messages.Message(words, MessageTypeDefOf.NeutralEvent);
        Seen.Note("framework.guide-said-once");
    }

    /// <summary>
    /// The guide key: opens the page of the thing selected, at its section. With nothing selected, the guide opens at its list; with something
    /// no page covers, the list says so, naming it.
    /// </summary>
    public static void OpenForSelection(string? from = null)
    {
        Thing? thing = Find.Selector?.SingleSelectedThing ?? Find.Selector?.SelectedObjectsListForReading.OfType<Thing>().FirstOrDefault();
        if (thing == null)
        {
            Open(from: from);
            return;
        }
        Def def = DefOf(thing);
        if (PlaceFor(def) is { } place && Page(place.Page) != null)
        {
            Open(place.Page, place.Section, from: from, what: def.defName);
            return;
        }
        Open(notice: "PhobosGuide_NotCovered".Translate(def.LabelCap.Named("THING")), from: from, what: def.defName);
    }
}

/// <summary>The answer of <see cref="ModGuide.PlaceForWindow"/>: a window's page and section, or a null page where no page names the window.</summary>
public readonly record struct GuidePlaceOfWindow(string? Page, string? Section);
