using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class from every Phobos.Framework.* namespace.
namespace Phobos.Framework.Interface;

/// <summary>
/// What the player chose for each list of ours, kept with the game (Framework 0.464.0; docs/development/radio-mail.md, "Lists that can be searched, ordered and
/// filtered"): a list's order, which way round, and what is ticked. With the game and not the settings, because a tick may name one colony's own faction or town.
/// A list left as it starts saves nothing. Nothing here runs on a tick.
/// </summary>
public sealed class GameComponent_PhobosListViews : GameComponent
{
    readonly Dictionary<string, ListChoice> choices = new();
    List<SavedListChoice>? saved;

    public GameComponent_PhobosListViews(Game game) { }

    internal ListChoice Of(string list)
    {
        if (!choices.TryGetValue(list, out ListChoice? choice)) choices[list] = choice = new ListChoice();
        return choice;
    }

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            saved = new List<SavedListChoice>();
            foreach (KeyValuePair<string, ListChoice> each in choices)
                if (!each.Value.Untouched) saved.Add(new SavedListChoice { list = each.Key, order = each.Value.Order, turned = each.Value.Turned, ticked = new List<string>(each.Value.Ticked) });
        }
        Scribe_Collections.Look(ref saved, "PhobosLists_Choices", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            choices.Clear();
            foreach (SavedListChoice each in saved ?? new List<SavedListChoice>())
                if (each?.list is { Length: > 0 } list) Of(list).Load(each.order, each.turned, each.ticked);
        }
        if (Scribe.mode != LoadSaveMode.LoadingVars) saved = null;
    }
}

/// <summary>One list's choice, as a save holds it.</summary>
public sealed class SavedListChoice : IExposable
{
    public string? list, order;
    public bool turned;
    public List<string>? ticked;

    public void ExposeData()
    {
        Scribe_Values.Look(ref list, "PhobosList_Name");
        Scribe_Values.Look(ref order, "PhobosList_Order");
        Scribe_Values.Look(ref turned, "PhobosList_Turned");
        Scribe_Collections.Look(ref ticked, "PhobosList_Ticked", LookMode.Value);
    }
}

/// <summary>
/// The lists of ours that share one bar, by name (Framework 0.464.0): what the player chose for each, and the orders and filters another mod adds to one.
/// A list's name and the type of its rows are part of what other mods may rely on (docs/modding/stability.md), and each is listed in docs/modding/mail-and-data.md.
/// </summary>
public static class PhobosLists
{
    static class Added<T>
    {
        internal static readonly Dictionary<string, List<ListOrder<T>>> Orders = new();
        internal static readonly Dictionary<string, List<ListFilter<T>>> Filters = new();
    }

    /// <summary>The choice kept for a list in the game in play; one of its own, kept nowhere, where there is no game.</summary>
    public static ListChoice ChoiceOf(string list) => RememberedPart.Of<GameComponent_PhobosListViews>(Current.Game)?.Of(list) ?? new ListChoice();

    /// <summary>Adds an order to a named list, for a mod: once, at start-up. <typeparamref name="T"/> must be the type of that list's rows.</summary>
    public static void AddOrder<T>(string list, ListOrder<T> order)
    {
        if (!Added<T>.Orders.TryGetValue(list, out List<ListOrder<T>>? orders)) Added<T>.Orders[list] = orders = new List<ListOrder<T>>();
        orders.RemoveAll(each => each.Key == order.Key);
        orders.Add(order);
    }

    /// <summary>Adds something to tick to a named list, for a mod: once, at start-up. <typeparamref name="T"/> must be the type of that list's rows.</summary>
    public static void AddFilter<T>(string list, ListFilter<T> filter)
    {
        if (!Added<T>.Filters.TryGetValue(list, out List<ListFilter<T>>? filters)) Added<T>.Filters[list] = filters = new List<ListFilter<T>>();
        filters.RemoveAll(each => each.Id == filter.Id);
        filters.Add(filter);
    }

    internal static IReadOnlyList<ListOrder<T>> OrdersAddedTo<T>(string list) =>
        Added<T>.Orders.TryGetValue(list, out List<ListOrder<T>>? orders) ? orders : Array.Empty<ListOrder<T>>();

    internal static IReadOnlyList<ListFilter<T>> FiltersAddedTo<T>(string list) =>
        Added<T>.Filters.TryGetValue(list, out List<ListFilter<T>>? filters) ? filters : Array.Empty<ListFilter<T>>();
}

/// <summary>
/// The bar over a list of ours (Framework 0.464.0): a search box, a button for the order with one to turn it round, a Filter button that opens tick boxes in their
/// groups, and what is ticked as tags that a click removes. A list says only which orders and filters it has; this draws them, remembers the choice with the game
/// (<see cref="PhobosLists"/>) and gives back the rows to draw. Presentation only: it changes what is shown, never what is there.
/// <para>A forgotten tick can never hide a row unnoticed: the bar says how many are hidden, with one press to show them all.</para>
/// <para>Cost: the rows are worked out only when they, the search or the choice changed (<see cref="ListView{T}"/>); the bar's own words are made again only then
/// too. Each frame it draws a few boxes and labels.</para>
/// </summary>
public sealed class PhobosListBar<T>
{
    public const float RowHigh = 22f, Gap = 4f;
    const float TagHigh = 18f, TurnWide = 22f;

    static readonly Color TagFill = new(0.20f, 0.24f, 0.28f), TagInk = new(0.86f, 0.88f, 0.90f), Soft = new(0.74f, 0.77f, 0.79f);

    readonly string list;
    readonly List<ListOrder<T>> orders = new();
    readonly Func<T, string, bool>? matches;
    readonly Comparison<T>? second;
    readonly Action? changed;
    readonly QuickSearchWidget? search;
    readonly List<ListFilter<T>> offered = new();
    readonly List<(ListFilter<T> filter, string text, float wide)> tags = new();
    ListView<T>? view;
    Game? game;
    int wordsVersion = -1, tagsFilters = -1, filtersVersion;
    string orderWords = "", filterWords = "", hiddenWords = "";
    float orderWide, filterWide, hiddenWide, showWide;
    int hiddenShown = -1;

    /// <param name="list">The list's name, as saves and other mods know it. Never changed once released.</param>
    /// <param name="orders">Its orders; the first is how it starts.</param>
    /// <param name="matches">Whether a row holds what is looked for; null for a list with no search box.</param>
    /// <param name="second">The fixed order of rows the chosen order calls equal.</param>
    /// <param name="changed">Called when the player changes the search, the order or a tick: to put a scroll back at the top.</param>
    public PhobosListBar(string list, IReadOnlyList<ListOrder<T>> orders, Func<T, string, bool>? matches = null, Comparison<T>? second = null, Action? changed = null)
    {
        this.list = list;
        this.orders.AddRange(orders);
        this.orders.AddRange(PhobosLists.OrdersAddedTo<T>(list));
        this.matches = matches;
        this.second = second;
        this.changed = changed;
        if (matches != null) search = new QuickSearchWidget();
    }

    ListView<T> View
    {
        get
        {
            // The choice is the game's: a tab that outlives a game takes up the next one's.
            if (view != null && game == Current.Game) return view;
            game = Current.Game;
            view = new ListView<T>(PhobosLists.ChoiceOf(list), orders, matches, second);
            view.SetFilters(offered);
            wordsVersion = -1;
            return view;
        }
    }

    /// <summary>The rows to draw, in order, as they were at the last <see cref="Refresh"/>.</summary>
    public IReadOnlyList<T> Shown => View.Shown;

    /// <summary>How many rows what is ticked keeps out of sight.</summary>
    public int Hidden => View.Hidden;

    /// <summary>What is being looked for, or empty.</summary>
    public string Looked => search?.filter.Text ?? "";

    /// <summary>Whether anything narrows the list: a search or a tick.</summary>
    public bool Narrowed => Looked.Length > 0 || View.Choice.Any;

    /// <summary>The order in use, by its key: for a list whose order costs something to work out, and is only worked out while chosen.</summary>
    public string OrderKey => View.Order.Key;

    /// <summary>
    /// What can be ticked, which may change with what the list holds. Another mod's filters for this list are added after them. A group named in
    /// <paramref name="mayGo"/> loses the ticks that are no longer on offer in it, as for a faction that is gone.
    /// </summary>
    public void SetFilters(IEnumerable<ListFilter<T>> own, params string[] mayGo)
    {
        offered.Clear();
        offered.AddRange(own);
        offered.AddRange(PhobosLists.FiltersAddedTo<T>(list));
        filtersVersion++;
        ListView<T> shown = View;
        shown.SetFilters(offered);
        if (mayGo.Length == 0) return;
        var ids = new HashSet<string>();
        foreach (ListFilter<T> filter in offered) ids.Add(filter.Id);
        foreach (string group in mayGo) shown.Choice.Prune(group, ids);
    }

    /// <summary>Works the rows out if they, the search or the choice changed; true when it did. <paramref name="always"/> names rows shown whatever narrows the list.</summary>
    public bool Refresh(IReadOnlyList<T> all, int version, Func<T, bool>? always = null)
    {
        bool worked = View.Refresh(all, version, Looked, always);
        if (worked && search != null) search.noResultsMatched = View.Shown.Count == 0 && Looked.Length > 0;
        return worked;
    }

    /// <summary>Has the rows worked out again at the next <see cref="Refresh"/>: for a list whose rows changed with no version to show it.</summary>
    public void Stale() => View.Stale();

    /// <summary>Empties the search box.</summary>
    public void ResetSearch() => search?.Reset();

    /// <summary>How high the bar is at this width, tags and all.</summary>
    public float Height(float width)
    {
        Words();
        float high = RowHigh + Gap;
        if (search != null) high += QuickSearchWidget.WidgetHeight + Gap;
        return high + TagRows(width) * (TagHigh + 3f);
    }

    /// <summary>Draws the bar from the top of <paramref name="rect"/>, as wide as it is, and returns how high it was.</summary>
    public float Draw(Rect rect)
    {
        ListView<T> shown = View;
        ListChoice choice = shown.Choice;
        Words();
        float y = rect.y;
        if (search != null)
        {
            search.OnGUI(new Rect(rect.x, y, rect.width, QuickSearchWidget.WidgetHeight), changed);
            y += QuickSearchWidget.WidgetHeight + Gap;
        }
        float x = rect.x;
        if (orders.Count > 1)
        {
            var order = new Rect(x, y, Mathf.Min(orderWide, rect.width * 0.5f), RowHigh);
            if (Button(order, orderWords, "PhobosList_OrderTip".Translate()))
            {
                var options = new List<FloatMenuOption>();
                foreach (ListOrder<T> each in orders)
                {
                    ListOrder<T> picked = each;
                    options.Add(new FloatMenuOption(each.Label, () => { choice.SetOrder(picked.Key, false); changed?.Invoke(); }));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
            x = order.xMax + 3f;
        }
        var turn = new Rect(x, y, TurnWide, RowHigh);
        Widgets.DrawHighlightIfMouseover(turn);
        GUI.DrawTexture(turn.ContractedBy(3f), shown.Backwards ? TexButton.ReorderDown : TexButton.ReorderUp, ScaleMode.ScaleToFit);
        TooltipHandler.TipRegion(turn, "PhobosList_TurnTip".Translate());
        if (Widgets.ButtonInvisible(turn))
        {
            choice.SetOrder(shown.Order.Key, !choice.Turned);
            changed?.Invoke();
        }
        x = turn.xMax + 6f;
        if (offered.Count > 0)
        {
            var filter = new Rect(x, y, filterWide, RowHigh);
            if (Button(filter, filterWords, "PhobosList_FilterTip".Translate(), choice.Any))
                Find.WindowStack.Add(new Window_PhobosListFilter(choice, Groups(), changed));
            x = filter.xMax + 6f;
        }
        if (shown.Hidden > 0 && rect.xMax - x > showWide + 4f)
        {
            // What is hidden is said, with one press to see it all: a tick made long ago hides nothing unnoticed.
            var show = new Rect(rect.xMax - showWide, y, showWide, RowHigh);
            if (Button(show, "PhobosList_ShowAll".Translate(), "PhobosList_ShowAllTip".Translate()))
            {
                choice.Clear();
                changed?.Invoke();
            }
            if (show.x - x > hiddenWide + 4f)
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, PhobosWidgets.Caution))
                    Widgets.Label(new Rect(x, y, show.x - x - 5f, RowHigh), hiddenWords);
        }
        y += RowHigh + Gap;
        if (tags.Count > 0) y = Tags(new Rect(rect.x, y, rect.width, 0f), choice);
        return y - rect.y;
    }

    static bool Button(Rect rect, string label, string tip, bool lit = false)
    {
        bool pressed = PhobosRows.Toggle(rect, label, lit, tip);
        return pressed || (lit && Widgets.ButtonInvisible(rect));
    }

    /// <summary>The bar's own words, made again only when what they say changed.</summary>
    void Words()
    {
        ListView<T> shown = View;
        int version = shown.Choice.Version;
        if (wordsVersion != version || tagsFilters != filtersVersion)
        {
            (wordsVersion, tagsFilters) = (version, filtersVersion);
            orderWords = "PhobosList_Order".Translate(shown.Order.Label.Named("ORDER")).Resolve();
            int ticked = 0;
            tags.Clear();
            using (new TextBlock(GameFont.Tiny))
            {
                foreach (ListFilter<T> filter in ListViewRule.TickedOf(offered, shown.Choice))
                {
                    ticked++;
                    string text = "PhobosList_Tag".Translate(filter.Label.Named("LABEL")).Resolve();
                    tags.Add((filter, text, Text.CalcSize(text).x + 12f));
                }
                filterWords = ticked > 0 ? "PhobosList_FilterCount".Translate(ticked.Named("COUNT")).Resolve() : "PhobosList_Filter".Translate().Resolve();
                orderWide = Text.CalcSize(orderWords).x + 16f;
                filterWide = Text.CalcSize(filterWords).x + 18f;
                showWide = Text.CalcSize("PhobosList_ShowAll".Translate()).x + 16f;
            }
            hiddenShown = -1;
        }
        if (hiddenShown == shown.Hidden) return;
        hiddenShown = shown.Hidden;
        hiddenWords = "PhobosList_Hidden".Translate(hiddenShown.ToString("N0").Named("COUNT")).Resolve();
        using (new TextBlock(GameFont.Tiny)) hiddenWide = Text.CalcSize(hiddenWords).x;
    }

    int TagRows(float width)
    {
        if (tags.Count == 0) return 0;
        int rows = 1;
        float x = 0f;
        foreach ((ListFilter<T> _, string _, float wide) in tags)
        {
            if (x > 0f && x + wide > width) { rows++; x = 0f; }
            x += wide + 4f;
        }
        return rows;
    }

    float Tags(Rect rect, ListChoice choice)
    {
        float x = rect.x, y = rect.y;
        string? unticked = null;
        foreach ((ListFilter<T> filter, string text, float wide) in tags)
        {
            if (x > rect.x && x + wide > rect.xMax) { x = rect.x; y += TagHigh + 3f; }
            var tag = new Rect(x, y, wide, TagHigh);
            Widgets.DrawBoxSolid(tag, TagFill);
            Widgets.DrawHighlightIfMouseover(tag);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, TagInk)) Widgets.Label(tag, text);
            if (Mouse.IsOver(tag)) TooltipHandler.TipRegion(tag, "PhobosList_TagTip".Translate(filter.GroupLabel.Named("GROUP"), filter.Label.Named("LABEL")));
            if (Widgets.ButtonInvisible(tag)) unticked = filter.Id;
            x += wide + 4f;
        }
        if (unticked != null)
        {
            choice.Tick(unticked, false);
            changed?.Invoke();
        }
        return y + TagHigh + 3f;
    }

    List<Window_PhobosListFilter.Group> Groups()
    {
        var groups = new List<Window_PhobosListFilter.Group>();
        foreach (ListFilter<T> filter in offered)
        {
            Window_PhobosListFilter.Group? group = groups.Find(each => each.Key == filter.Group);
            if (group == null) groups.Add(group = new Window_PhobosListFilter.Group(filter.Group, filter.GroupLabel));
            group.Items.Add((filter.Id, filter.Label));
        }
        return groups;
    }
}

/// <summary>
/// The tick boxes a list's Filter button opens (Framework 0.464.0), in their groups, as the game's own: a box can be pressed and dragged across others to tick or
/// untick them all. It changes the list's choice as the player ticks; the list behind shows it at once. Shuts on a click outside it, or with Enter or Escape.
/// </summary>
public sealed class Window_PhobosListFilter : KitDialog
{
    public sealed class Group
    {
        public readonly string Key, Label;
        public readonly List<(string id, string label)> Items = new();

        public Group(string key, string label)
        {
            Key = key;
            Label = label;
        }
    }

    const float RowHigh = 26f, HeadHigh = 24f, Wide = 320f, FootHigh = 38f;

    readonly ListChoice choice;
    readonly List<Group> groups;
    readonly Action? changed;
    readonly Vector2 at;
    Vector2 scroll;

    public Window_PhobosListFilter(ListChoice choice, List<Group> groups, Action? changed)
    {
        this.choice = choice;
        this.groups = groups;
        this.changed = changed;
        at = Verse.UI.MousePositionOnUIInverted;
        // The kit's one exception for this dialog: it drops down at the mouse as the game's menus do, so it neither pauses nor blocks the map.
        absorbInputAroundWindow = false;
        forcePause = false;
        preventCameraMotion = false;
        draggable = true;
    }

    float ContentHigh
    {
        get
        {
            float high = 0f;
            foreach (Group group in groups) high += HeadHigh + group.Items.Count * RowHigh + 6f;
            return high;
        }
    }

    protected override Vector2 WantedSize => new(Wide, Mathf.Min(ContentHigh + FootHigh + KitText.TitleHeight + KitText.TitleGap + Margin * 2f, Verse.UI.screenHeight * 0.7f));

    protected override void SetInitialSizeAndPosition()
    {
        Vector2 size = InitialSize;
        windowRect = new Rect(Mathf.Clamp(at.x - 20f, 0f, Verse.UI.screenWidth - size.x), Mathf.Clamp(at.y + 14f, 0f, Verse.UI.screenHeight - size.y), size.x, size.y);
    }

    protected override string Title => "PhobosList_FilterTitle".Translate();

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        var foot = new Rect(inRect.x, inRect.yMax - FootHigh + 6f, inRect.width, FootHigh - 6f);
        var outer = new Rect(inRect.x, inRect.y, inRect.width, foot.y - inRect.y - 6f);
        var view = new Rect(0f, 0f, outer.width - 16f, ContentHigh);
        Widgets.BeginScrollView(outer, ref scroll, view);
        float y = 0f;
        foreach (Group group in groups)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, KitColours.Quiet))
                Widgets.Label(new Rect(0f, y, view.width, HeadHigh - 4f), group.Label.ToUpper());
            y += HeadHigh;
            foreach ((string id, string label) in group.Items)
            {
                bool on = choice.IsTicked(id), was = on;
                // The game's own box: pressed on one and dragged over the others, it ticks or unticks them all.
                Widgets.CheckboxLabeled(new Rect(4f, y, view.width - 8f, RowHigh - 2f), label, ref on, placeCheckboxNearText: false, paintable: true);
                if (on != was)
                {
                    choice.Tick(id, on);
                    changed?.Invoke();
                }
                y += RowHigh;
            }
            y += 6f;
        }
        Widgets.EndScrollView();
        if (Widgets.ButtonText(new Rect(foot.x, foot.y, 130f, foot.height), "PhobosList_Untick".Translate(), active: choice.Any) && choice.Any)
        {
            choice.Clear();
            changed?.Invoke();
        }
        if (Widgets.ButtonText(new Rect(foot.xMax - 110f, foot.y, 110f, foot.height), "CloseButton".Translate())) Close();
    }
}
