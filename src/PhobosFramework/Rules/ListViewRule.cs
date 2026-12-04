using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One way a list can be put in order (Framework 0.464.0; docs/development/radio-mail.md, "Lists that can be searched, ordered and filtered").</summary>
public sealed class ListOrder<T>
{
    /// <param name="key">Its saved name: never translated, never changed once a save may hold it.</param>
    /// <param name="label">What the player reads.</param>
    /// <param name="compare">Which of two rows comes first.</param>
    /// <param name="reversedFirst">Whether it starts the other way round, as a date does that shows the newest first.</param>
    public ListOrder(string key, string label, Comparison<T> compare, bool reversedFirst = false)
    {
        Key = key;
        Label = label;
        Compare = compare;
        ReversedFirst = reversedFirst;
    }

    public string Key { get; }
    public string Label { get; }
    public Comparison<T> Compare { get; }
    public bool ReversedFirst { get; }

    /// <summary>Whether it is the order the rows are given in, and no sorting of its own: turned round, the last given comes first.</summary>
    public bool AsGiven { get; private init; }

    /// <summary>The order a list's rows are given in: how a list looked before it could be put in order, kept as its first choice.</summary>
    public static ListOrder<T> Given(string key, string label) => new(key, label, static (_, _) => 0) { AsGiven = true };
}

/// <summary>One thing the player can tick to see only some rows. Those of one group widen each other; groups narrow each other.</summary>
public sealed class ListFilter<T>
{
    /// <param name="group">Its group's saved name.</param>
    /// <param name="groupLabel">The group's heading, as the player reads it.</param>
    /// <param name="key">Its own saved name within the group.</param>
    /// <param name="label">What the player reads.</param>
    /// <param name="passes">Whether a row is one of these.</param>
    public ListFilter(string group, string groupLabel, string key, string label, Func<T, bool> passes)
    {
        Group = group;
        GroupLabel = groupLabel;
        Key = key;
        Label = label;
        Passes = passes;
        Id = ListViewRule.IdOf(group, key);
    }

    public string Group { get; }
    public string GroupLabel { get; }
    public string Key { get; }
    public string Label { get; }
    public Func<T, bool> Passes { get; }

    /// <summary>How a save names it.</summary>
    public string Id { get; }
}

/// <summary>What the player chose for one list: its order, which way round, and what is ticked. Kept in the save by whoever owns it.</summary>
public sealed class ListChoice
{
    readonly HashSet<string> ticked = new(StringComparer.Ordinal);

    /// <summary>The chosen order's key, or empty for the list's first.</summary>
    public string Order { get; private set; } = "";

    /// <summary>Whether the player turned the order round from how it starts.</summary>
    public bool Turned { get; private set; }

    public IReadOnlyCollection<string> Ticked => ticked;

    /// <summary>Goes up with every change, so a list knows to be worked out again.</summary>
    public int Version { get; private set; }

    public bool IsTicked(string id) => ticked.Contains(id);

    public bool Any => ticked.Count > 0;

    /// <summary>Whether it is as a list starts: nothing to save.</summary>
    public bool Untouched => Order.Length == 0 && !Turned && ticked.Count == 0;

    public void SetOrder(string key, bool turned)
    {
        if (Order == key && Turned == turned) return;
        Order = key;
        Turned = turned;
        Version++;
    }

    public void Tick(string id, bool on)
    {
        if (on ? ticked.Add(id) : ticked.Remove(id)) Version++;
    }

    public void Clear()
    {
        if (ticked.Count == 0) return;
        ticked.Clear();
        Version++;
    }

    /// <summary>Drops what is ticked in a group and no longer on offer there, as a faction that is gone. Returns how many went.</summary>
    public int Prune(string group, ICollection<string> offered)
    {
        string start = ListViewRule.IdOf(group, "");
        int gone = ticked.RemoveWhere(id => id.StartsWith(start, StringComparison.Ordinal) && !offered.Contains(id));
        if (gone > 0) Version++;
        return gone;
    }

    /// <summary>For loading: what a save held, taken as it is.</summary>
    public void Load(string? order, bool turned, IEnumerable<string>? ids)
    {
        Order = order ?? "";
        Turned = turned;
        ticked.Clear();
        if (ids != null)
            foreach (string id in ids)
                if (!string.IsNullOrEmpty(id)) ticked.Add(id);
        Version++;
    }
}

/// <summary>
/// One list as the player sees it: the rows that pass what is ticked and what is looked for, in the chosen order. Game-free.
/// <para>Cost: <see cref="Refresh"/> does nothing unless the rows, the search, the choice or the filters on offer changed since it last ran
/// (<see cref="TimesWorked"/> counts the times it did, for the tests that hold it to that). A caller asks it once a frame and pays a few comparisons.</para>
/// </summary>
public sealed class ListView<T>
{
    readonly List<T> shown = new();
    readonly List<Row> rows = new();
    readonly List<List<ListFilter<T>>> active = new();
    readonly IReadOnlyList<ListOrder<T>> orders;
    readonly Func<T, string, bool>? matches;
    readonly Comparison<T>? second;
    IReadOnlyList<ListFilter<T>> filters = Array.Empty<ListFilter<T>>();
    int rowsVersion, choiceVersion, filtersVersion, workedFilters;
    string searched = "";
    bool known;

    readonly record struct Row(T Item, int Index);

    /// <param name="choice">What the player chose; shared with whoever saves it.</param>
    /// <param name="orders">The orders on offer; the first is how the list starts.</param>
    /// <param name="matches">Whether a row holds what is looked for, or null for a list with no search.</param>
    /// <param name="second">The fixed order of rows the chosen order calls equal, so nothing jumps about; after it, rows keep the order they were given in.</param>
    public ListView(ListChoice choice, IReadOnlyList<ListOrder<T>> orders, Func<T, string, bool>? matches = null, Comparison<T>? second = null)
    {
        if (orders.Count == 0) throw new ArgumentException("A list needs one order at least.", nameof(orders));
        Choice = choice;
        this.orders = orders;
        this.matches = matches;
        this.second = second;
    }

    public ListChoice Choice { get; }

    public IReadOnlyList<ListOrder<T>> Orders => orders;

    public IReadOnlyList<ListFilter<T>> Filters => filters;

    /// <summary>The rows to draw, in order.</summary>
    public IReadOnlyList<T> Shown => shown;

    /// <summary>How many rows what is ticked keeps out of sight. What the search leaves out is not counted: the search box says so itself.</summary>
    public int Hidden { get; private set; }

    /// <summary>How often the list was worked out again.</summary>
    public int TimesWorked { get; private set; }

    /// <summary>The order in use: the one chosen, or the first where the chosen one is no longer on offer.</summary>
    public ListOrder<T> Order
    {
        get
        {
            foreach (ListOrder<T> order in orders)
                if (order.Key == Choice.Order) return order;
            return orders[0];
        }
    }

    /// <summary>Whether the rows run backwards by the order's own comparison: as it starts, turned round if the player turned it.</summary>
    public bool Backwards => Order.ReversedFirst != Choice.Turned;

    /// <summary>The filters on offer, which may change with what the list holds (the factions there are, the senders who wrote).</summary>
    public void SetFilters(IReadOnlyList<ListFilter<T>> offered)
    {
        filters = offered;
        filtersVersion++;
    }

    /// <summary>Has the list worked out again at the next <see cref="Refresh"/>, whatever its versions say.</summary>
    public void Stale() => known = false;

    /// <summary>
    /// Works the list out, if anything it depends on changed. <paramref name="always"/> names rows shown whatever is ticked, as a letter opened from an alert;
    /// a search still narrows them, as the search box is there to see. True when it was worked out again.
    /// </summary>
    public bool Refresh(IReadOnlyList<T> all, int version, string search = "", Func<T, bool>? always = null)
    {
        if (known && version == rowsVersion && Choice.Version == choiceVersion && filtersVersion == workedFilters && search == searched) return false;
        known = true;
        (rowsVersion, choiceVersion, workedFilters, searched) = (version, Choice.Version, filtersVersion, search);
        TimesWorked++;
        rows.Clear();
        // What is ticked, in its groups, found once for all the rows: a long list of filters with one tick costs a row one question.
        ListViewRule.Active(filters, Choice, active);
        int hidden = 0;
        for (int i = 0; i < all.Count; i++)
        {
            T item = all[i];
            if (active.Count > 0 && !(always?.Invoke(item) ?? false) && !ListViewRule.Passes(item, active)) { hidden++; continue; }
            if (search.Length > 0 && matches != null && !matches(item, search)) continue;
            rows.Add(new Row(item, i));
        }
        Hidden = hidden;
        ListOrder<T> order = Order;
        Comparison<T> first = order.Compare;
        bool backwards = Backwards, given = order.AsGiven;
        rows.Sort((a, b) =>
        {
            if (given) return backwards ? b.Index.CompareTo(a.Index) : a.Index.CompareTo(b.Index);
            int by = first(a.Item, b.Item);
            if (by != 0) return backwards ? -by : by;
            if (second != null && (by = second(a.Item, b.Item)) != 0) return by;
            return a.Index.CompareTo(b.Index);
        });
        shown.Clear();
        foreach (Row row in rows) shown.Add(row.Item);
        rows.Clear();
        return true;
    }
}

/// <summary>
/// The rules every list of ours shares (Framework 0.464.0): what a search finds and which rows pass what is ticked. Game-free.
/// </summary>
public static class ListViewRule
{
    /// <summary>How a save names one tick: its group, a stroke, its key.</summary>
    public static string IdOf(string group, string key) => group + "/" + key;

    /// <summary>Whether every word looked for is somewhere in what is given, large and small letters alike, in any order.</summary>
    public static bool Matches(string looked, params string?[] texts)
    {
        foreach (string word in looked.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            bool found = false;
            foreach (string? text in texts)
                if (text != null && text.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0) { found = true; break; }
            if (!found) return false;
        }
        return true;
    }

    /// <summary>
    /// Whether a row passes what is ticked: in each group with a tick, it must be one of the ticked; a group with none ticked lets every row by.
    /// So ticks in one group widen (allies or neutral), and groups narrow (allies, and holding the code book).
    /// </summary>
    public static bool Passes<T>(T row, IReadOnlyList<ListFilter<T>> filters, ListChoice choice)
    {
        if (!choice.Any) return true;
        var groups = new List<List<ListFilter<T>>>();
        Active(filters, choice, groups);
        return Passes(row, groups);
    }

    /// <summary>The filters that are ticked and on offer, gathered by group into <paramref name="groups"/>. A tick for something no longer on offer is in none.</summary>
    public static void Active<T>(IReadOnlyList<ListFilter<T>> filters, ListChoice choice, List<List<ListFilter<T>>> groups)
    {
        groups.Clear();
        if (!choice.Any) return;
        foreach (ListFilter<T> filter in filters)
        {
            if (!choice.IsTicked(filter.Id)) continue;
            List<ListFilter<T>>? group = null;
            foreach (List<ListFilter<T>> each in groups)
                if (each[0].Group == filter.Group) { group = each; break; }
            if (group == null) groups.Add(group = new List<ListFilter<T>>());
            group.Add(filter);
        }
    }

    /// <summary>Whether a row is one of the ticked in every group that has a tick.</summary>
    public static bool Passes<T>(T row, List<List<ListFilter<T>>> groups)
    {
        foreach (List<ListFilter<T>> group in groups)
        {
            bool passes = false;
            foreach (ListFilter<T> filter in group)
                if (filter.Passes(row)) { passes = true; break; }
            if (!passes) return false;
        }
        return true;
    }

    /// <summary>
    /// Adds the two sides of one question as a group of two: its "yes" and its "no". Ticking one shows only that side; ticking both, or neither, shows all.
    /// Their saved keys are "yes" and "no".
    /// </summary>
    public static void AddPair<T>(List<ListFilter<T>> to, string group, string groupLabel, string yesLabel, string noLabel, Func<T, bool> test)
    {
        to.Add(new ListFilter<T>(group, groupLabel, "yes", yesLabel, test));
        to.Add(new ListFilter<T>(group, groupLabel, "no", noLabel, row => !test(row)));
    }

    /// <summary>The ticked filters that are on offer, in the order they are offered: what the bar shows as tags.</summary>
    public static List<ListFilter<T>> TickedOf<T>(IReadOnlyList<ListFilter<T>> filters, ListChoice choice)
    {
        var ticked = new List<ListFilter<T>>();
        foreach (ListFilter<T> filter in filters)
            if (choice.IsTicked(filter.Id)) ticked.Add(filter);
        return ticked;
    }
}

/// <summary>
/// The rows the player has ticked to do one thing to many (Framework 0.464.0): by their own numbers, so a list made afresh keeps its ticks. Game-free.
/// </summary>
public sealed class ListTicks<TKey> where TKey : notnull
{
    readonly HashSet<TKey> ticked = new();
    bool hasAnchor;
    TKey anchor = default!;

    public int Count => ticked.Count;

    public bool Has(TKey key) => ticked.Contains(key);

    public IReadOnlyCollection<TKey> All => ticked;

    /// <summary>Ticks or unticks one row, and remembers it as where a run of rows starts.</summary>
    public void Set(TKey key, bool on)
    {
        if (on) ticked.Add(key); else ticked.Remove(key);
        (anchor, hasAnchor) = (key, true);
    }

    /// <summary>
    /// Ticks every row from the one last ticked by itself to this one, as they are shown: Shift with a click. With nothing ticked before, or the earlier
    /// row no longer shown, only this one.
    /// </summary>
    public void Through(IReadOnlyList<TKey> shown, TKey to)
    {
        int end = IndexOf(shown, to), start = hasAnchor ? IndexOf(shown, anchor) : -1;
        if (end < 0) return;
        if (start < 0) start = end;
        for (int i = Math.Min(start, end); i <= Math.Max(start, end); i++) ticked.Add(shown[i]);
    }

    /// <summary>Ticks every row shown, or unticks them all.</summary>
    public void SetAll(IReadOnlyList<TKey> shown, bool on)
    {
        ticked.Clear();
        if (on)
            foreach (TKey key in shown) ticked.Add(key);
        hasAnchor = false;
    }

    /// <summary>Whether every row shown is ticked, and there is one at least.</summary>
    public bool AllOf(IReadOnlyList<TKey> shown)
    {
        if (shown.Count == 0) return false;
        foreach (TKey key in shown)
            if (!ticked.Contains(key)) return false;
        return true;
    }

    /// <summary>Drops every tick on a row that is not shown, so nothing out of sight is ever acted on. Returns how many went.</summary>
    public int KeepOnly(IReadOnlyList<TKey> shown)
    {
        if (ticked.Count == 0) return 0;
        var there = new HashSet<TKey>(shown);
        int gone = ticked.RemoveWhere(key => !there.Contains(key));
        if (hasAnchor && !there.Contains(anchor)) hasAnchor = false;
        return gone;
    }

    public void Clear()
    {
        ticked.Clear();
        hasAnchor = false;
    }

    static int IndexOf(IReadOnlyList<TKey> shown, TKey key)
    {
        var same = EqualityComparer<TKey>.Default;
        for (int i = 0; i < shown.Count; i++)
            if (same.Equals(shown[i], key)) return i;
        return -1;
    }
}
