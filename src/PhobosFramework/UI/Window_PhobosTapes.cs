using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Tapes;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// One tape at a home, in the tapes window's list (<see cref="Window_PhobosTapes.TapesList"/>). Public so that another mod can add an order or a filter to that list
/// (<see cref="PhobosLists"/>).
/// </summary>
public sealed class TapeRow
{
    public TapeRow(TapePlace place)
    {
        Place = place;
        Tape = place.Tape;
        Where = place.Where;
        Worth = TapeWear.Worth(Tape.Key);
        Died = Tape.SpeakerDied;
        Kind = Tape.Kind?.LabelCap.ToString() ?? "";
        Line = "PhobosTapes_RowLine".Translate(Tape.ListenerName.Named("LISTENER"), Tape.SpeakerName.Named("SPEAKER"), Where.Named("WHERE"), Worth.ToStringPercent().Named("WORTH")).Resolve();
    }

    public TapePlace Place { get; }
    public PhobosTape Tape { get; }
    /// <summary>Where it is, in words.</summary>
    public string Where { get; }
    /// <summary>What a playing is worth now, 1 for fresh.</summary>
    public float Worth { get; }
    /// <summary>Whether its speaker has died.</summary>
    public bool Died { get; }
    /// <summary>Its kind's name.</summary>
    public string Kind { get; }
    /// <summary>Its second line, made once.</summary>
    public string Line { get; }
}

/// <summary>
/// The tapes at a home (Framework 0.466.0; docs/development/radio-care-mail.md, CL15): every one, wherever it is, with the shared bar to search, order and filter them. Tapes are ticked
/// here to be put in a wallet, taken out or gathered for one person, and whatever another mod adds (playing them, for one). The keyboard does all of it: Up and Down move, Space ticks,
/// and nothing needs dragging. Presentation only: <see cref="TapeArchive"/> does the filing.
/// <para>Cost: nothing while shut. Open, the home's tapes are looked up every 60 ticks and after each button, and put in order only when they or the choice changed.</para>
/// </summary>
public class Window_PhobosTapes : Window
{
    const string Key = "The tapes window";
    const int ReadTicks = 60;
    const float RowHeight = 42f, ButtonHeight = 30f, Gap = 8f;
    static readonly Color Soft = new(0.74f, 0.77f, 0.79f);

    /// <summary>The name of the list of tapes, as saves and other mods know it (<see cref="PhobosLists"/>). Its rows are <see cref="TapeRow"/>.</summary>
    public const string TapesList = "PhobosFramework.Tapes";

    readonly Map home;
    readonly List<TapeRow> tapes = new();
    readonly HashSet<PhobosTape> ticked = new();
    PhobosListBar<TapeRow>? bar;
    List<TapeAction> actions = new();
    int version, readTick = -99999, actionsFor = -1, tickedVersion, cursor;
    Vector2 scroll;
    /// <summary>The wallet it was opened from, whose tapes start ticked.</summary>
    readonly PhobosTapeWallet? from;

    Window_PhobosTapes(Map home, PhobosTapeWallet? from)
    {
        this.home = home;
        this.from = from;
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(760f, 680f);

    public static void Open(Map home, PhobosTapeWallet? from = null)
    {
        Find.WindowStack.TryRemove(typeof(Window_PhobosTapes), doCloseSound: false);
        Find.WindowStack.Add(new Window_PhobosTapes(home, from));
    }

    void Read()
    {
        bool first = readTick < 0;
        readTick = Find.TickManager.TicksGame;
        tapes.Clear();
        foreach (TapePlace place in TapeArchive.At(home)) tapes.Add(new TapeRow(place));
        if (first && from != null) ticked.UnionWith(from.Tapes);
        if (ticked.RemoveWhere(tape => !tapes.Any(row => row.Tape == tape)) > 0) tickedVersion++;
        version++;
        Bar.SetFilters(Filters(), "speaker", "listener", "kind");
    }

    PhobosListBar<TapeRow> Bar => bar ??= new PhobosListBar<TapeRow>(TapesList, new[]
    {
        new ListOrder<TapeRow>("listener", "PhobosTapes_ByListener".Translate(), static (a, b) => string.Compare(a.Tape.ListenerName, b.Tape.ListenerName, StringComparison.CurrentCultureIgnoreCase)),
        new("speaker", "PhobosTapes_BySpeaker".Translate(), static (a, b) => string.Compare(a.Tape.SpeakerName, b.Tape.SpeakerName, StringComparison.CurrentCultureIgnoreCase)),
        new("fresh", "PhobosTapes_ByFreshness".Translate(), static (a, b) => b.Worth.CompareTo(a.Worth)),
        new("date", "PhobosTapes_ByDate".Translate(), static (a, b) => b.Tape.MadeAt.CompareTo(a.Tape.MadeAt)),
        new("where", "PhobosTapes_ByWhere".Translate(), static (a, b) => string.Compare(a.Where, b.Where, StringComparison.CurrentCultureIgnoreCase)),
    }, static (row, looked) => ListViewRule.Matches(looked, row.Tape.Title, row.Tape.ListenerName, row.Tape.SpeakerName, row.Where, row.Kind),
        static (a, b) => a.Tape.thingIDNumber.CompareTo(b.Tape.thingIDNumber), () => { scroll = Vector2.zero; cursor = 0; });

    /// <summary>What can be ticked: voice or pictures, whether the speaker has died, where it is, and the speakers, listeners and kinds the home's tapes have now.</summary>
    List<ListFilter<TapeRow>> Filters()
    {
        var filters = new List<ListFilter<TapeRow>>();
        ListViewRule.AddPair(filters, "form", "PhobosTapes_GroupForm".Translate(), "PhobosTapes_FormPictures".Translate(), "PhobosTapes_FormVoice".Translate(), static row => row.Tape.Pictures);
        ListViewRule.AddPair(filters, "died", "PhobosTapes_GroupDied".Translate(), "PhobosTapes_SpeakerDied".Translate(), "PhobosTapes_SpeakerAlive".Translate(), static row => row.Died);
        string where = "PhobosTapes_GroupWhere".Translate();
        filters.Add(new ListFilter<TapeRow>("where", where, "wallet", "PhobosTapes_InWallet".Translate(), static row => row.Place.Wallet != null));
        filters.Add(new ListFilter<TapeRow>("where", where, "shelf", "PhobosTapes_OnShelf".Translate(), static row => row.Place.Wallet == null && row.Place.Shelf != null));
        filters.Add(new ListFilter<TapeRow>("where", where, "about", "PhobosTapes_LyingAbout".Translate(), static row => row.Place.Wallet == null && row.Place.Shelf == null));
        void Each(string group, string label, Func<TapeRow, string> of)
        {
            foreach (string name in tapes.Select(of).Where(static name => name.Length > 0).Distinct().OrderBy(static name => name, StringComparer.CurrentCultureIgnoreCase))
                filters.Add(new ListFilter<TapeRow>(group, label, name, name, row => of(row) == name));
        }
        Each("listener", "PhobosTapes_GroupListener".Translate(), static row => row.Tape.ListenerName);
        Each("speaker", "PhobosTapes_GroupSpeaker".Translate(), static row => row.Tape.SpeakerName);
        Each("kind", "PhobosTapes_GroupKind".Translate(), static row => row.Kind);
        return filters;
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!Find.Maps.Contains(home)) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect inRect)
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= ReadTicks || now < readTick) Read();
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "PhobosTapes_Title".Translate());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 36f), "PhobosTapes_Intro".Translate());
        float y = inRect.y + 74f;
        PhobosListBar<TapeRow> list = Bar;
        if (list.Refresh(tapes, version) && ticked.RemoveWhere(tape => !list.Shown.Any(row => row.Tape == tape)) > 0) tickedVersion++;
        IReadOnlyList<TapeRow> shown = list.Shown;
        cursor = shown.Count == 0 ? 0 : Mathf.Clamp(cursor, 0, shown.Count - 1);
        Keys(shown);
        float footHigh = Foot(inRect, shown, measureOnly: true);
        var body = new Rect(inRect.x, y, inRect.width, inRect.yMax - y - CloseButSize.y - 8f - footHigh - Gap);
        if (tapes.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Soft)) Widgets.Label(body.ContractedBy(6f), "PhobosTapes_None".Translate());
            return;
        }
        body.yMin += list.Draw(new Rect(body.x, body.y, body.width, 0f));
        if (shown.Count == 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(body.ContractedBy(6f), "PhobosTapes_NoneShown".Translate());
        var view = new Rect(0f, 0f, body.width - 16f, shown.Count * RowHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        for (int i = 0; i < shown.Count; i++)
        {
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight - 2f);
            if (row.yMax < scroll.y || row.y > scroll.y + body.height) continue;
            Row(row, shown[i], i);
        }
        Widgets.EndScrollView();
        Foot(inRect, shown, measureOnly: false);
    }

    /// <summary>Up and Down move the marked row, Space ticks it, and Home and End go to either end. Left alone while the search box has the keyboard.</summary>
    void Keys(IReadOnlyList<TapeRow> shown)
    {
        if (Event.current.type != EventType.KeyDown || GUIUtility.keyboardControl != 0 || shown.Count == 0) return;
        int before = cursor;
        switch (Event.current.keyCode)
        {
            case KeyCode.DownArrow: cursor = Mathf.Min(cursor + 1, shown.Count - 1); break;
            case KeyCode.UpArrow: cursor = Mathf.Max(cursor - 1, 0); break;
            case KeyCode.Home: cursor = 0; break;
            case KeyCode.End: cursor = shown.Count - 1; break;
            case KeyCode.Space: Tick(shown[cursor].Tape); break;
            default: return;
        }
        Event.current.Use();
        if (cursor == before) return;
        // The marked row is kept in sight.
        float top = cursor * RowHeight, shownHigh = Mathf.Max(RowHeight, windowRect.height - 320f);
        if (top < scroll.y) scroll.y = top;
        else if (top + RowHeight > scroll.y + shownHigh) scroll.y = top + RowHeight - shownHigh;
    }

    void Tick(PhobosTape tape)
    {
        if (!ticked.Remove(tape)) ticked.Add(tape);
        tickedVersion++;
    }

    void Row(Rect row, TapeRow tape, int index)
    {
        if (index == cursor) Widgets.DrawHighlightSelected(row);
        Widgets.DrawHighlightIfMouseover(row);
        PhobosRows.Edge(row, tape.Tape.DrawColor);
        bool tick = ticked.Contains(tape.Tape), was = tick;
        // The game's own painting: press on one box and go over the others to tick or untick them too.
        Widgets.Checkbox(new Vector2(10f, row.y + 8f), ref tick, 24f, paintable: true);
        if (tick != was) Tick(tape.Tape);
        var words = new Rect(42f, row.y, row.width - 46f, row.height);
        float pill = 0f;
        if (tape.Tape.Pictures) pill = 74f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(words.x, words.y + 1f, words.width - pill, 22f), tape.Tape.Title.Truncate(words.width - pill - 4f));
        if (tape.Tape.Pictures) PhobosRows.Pill(new Rect(words.xMax - 70f, words.y + 3f, 68f, 18f), "PhobosTapes_PillPictures".Translate(), PhobosWidgets.Good);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, tape.Died ? PhobosWidgets.Caution : Soft)) Widgets.Label(new Rect(words.x, words.y + 21f, words.width, 18f), tape.Line.Truncate(words.width - 4f));
        if (Mouse.IsOver(words))
            TooltipHandler.TipRegion(words, tape.Tape.FlavorUI + (tape.Died ? "\n\n" + "PhobosTapes_DiedTip".Translate(tape.Tape.SpeakerName.Named("SPEAKER")).Resolve() : ""));
        if (!Widgets.ButtonInvisible(words)) return;
        cursor = index;
        if (tape.Place.At is { } at) CameraJumper.TryJumpAndSelect(at);
    }

    /// <summary>The buttons under the list, in rows of three: the filing, then whatever other mods added for what is ticked. Its height.</summary>
    float Foot(Rect inRect, IReadOnlyList<TapeRow> shown, bool measureOnly)
    {
        if (actionsFor != tickedVersion + version * 7919)
        {
            actionsFor = tickedVersion + version * 7919;
            actions = Own(shown).Concat(PhobosTapes.ActionsFor(home, tapes.Where(row => ticked.Contains(row.Tape)).Select(static row => row.Place).ToList())).ToList();
        }
        const int Across = 3;
        int rows = (actions.Count + Across - 1) / Across;
        float high = rows * (ButtonHeight + 4f);
        if (measureOnly) return high;
        float wide = (inRect.width - (Across - 1) * Gap) / Across, top = inRect.yMax - CloseButSize.y - 8f - high;
        for (int i = 0; i < actions.Count; i++)
        {
            TapeAction action = actions[i];
            var button = new Rect(inRect.x + (i % Across) * (wide + Gap), top + (i / Across) * (ButtonHeight + 4f), wide, ButtonHeight);
            bool can = action.Refusal == null;
            if (Widgets.ButtonText(button, action.Label.Truncate(wide - 12f), active: can) && can)
            {
                action.Do();
                Read();
                tickedVersion++;
            }
            string? tip = action.Refusal ?? action.Tip;
            if (tip != null) TooltipHandler.TipRegion(button, tip);
        }
        return high;
    }

    /// <summary>A shelf or a recorder in a menu: what it is, whose bedroom or what room it is in, and how full it is.</summary>
    static string KeeperLine(Building_PhobosTapeShelf keeper)
    {
        string room = keeper.GetRoom() is { ProperRoom: true, PsychologicallyOutdoors: false } inside ? inside.GetRoomRoleLabel().CapitalizeFirst() : "PhobosTapes_Outside".Translate().Resolve();
        return "PhobosTapes_KeeperLine".Translate(keeper.LabelCap.Named("SHELF"), room.Named("PLACE"), keeper.HeldBooks.Count.Named("COUNT"), keeper.MaximumBooks.Named("ROOM")).Resolve();
    }

    /// <summary>The Framework's own buttons: into a new wallet, into one there is, out of wallets, all of one person's together, and a wallet's name.</summary>
    IEnumerable<TapeAction> Own(IReadOnlyList<TapeRow> shown)
    {
        List<TapeRow> picked = tapes.Where(row => ticked.Contains(row.Tape)).ToList();
        List<PhobosTape> chosen = picked.Select(static row => row.Tape).ToList();
        int count = chosen.Count;
        yield return new TapeAction("PhobosTapes_NewWallet".Translate(count.Named("COUNT")), count >= 2 ? null : "PhobosTapes_TickTwo".Translate().Resolve(), () =>
        {
            TapeArchive.PutTogether(chosen, null);
            ticked.Clear();
        }, "PhobosTapes_NewWalletTip".Translate());
        List<PhobosTapeWallet> wallets = TapeArchive.Wallets(home).Where(static wallet => BookHolders.InPlace(wallet)).OrderBy(static wallet => wallet.RenamableLabel).ToList();
        yield return new TapeAction("PhobosTapes_IntoWallet".Translate(count.Named("COUNT")),
            count == 0 ? "PhobosTapes_TickOne".Translate().Resolve() : wallets.Count == 0 ? "PhobosTapes_NoWallet".Translate().Resolve() : null,
            () => Find.WindowStack.Add(new FloatMenu(wallets.Select(wallet => new FloatMenuOption(wallet.RenamableLabel.CapitalizeFirst() + " (" + wallet.Tapes.Count + " / " + wallet.Holds + ")", () =>
            {
                TapeArchive.PutTogether(chosen, wallet);
                ticked.Clear();
                Read();
                tickedVersion++;
            })).ToList())));
        List<IGrouping<PhobosTapeWallet, TapeRow>> inside = picked.Where(static row => row.Place.Wallet != null).GroupBy(static row => row.Place.Wallet!).ToList();
        yield return new TapeAction("PhobosTapes_TakeOut".Translate(inside.Sum(static each => each.Count()).Named("COUNT")), inside.Count > 0 ? null : "PhobosTapes_TickInWallet".Translate().Resolve(), () =>
        {
            foreach (IGrouping<PhobosTapeWallet, TapeRow> each in inside) TapeArchive.TakeOut(each.Key, each.Select(static row => row.Tape).ToList());
            ticked.Clear();
        });
        List<Building_PhobosTapeShelf> keepers = TapeArchive.Keepers(home);
        yield return new TapeAction("PhobosTapes_PutIn".Translate(count.Named("COUNT")),
            count == 0 ? "PhobosTapes_TickOne".Translate().Resolve() : keepers.Count == 0 ? "PhobosTapes_NoKeeper".Translate().Resolve() : null,
            () => Find.WindowStack.Add(new FloatMenu(keepers.Select(keeper => new FloatMenuOption(KeeperLine(keeper), () =>
            {
                TapeArchive.PutIn(chosen, keeper);
                ticked.Clear();
                tickedVersion++;
            }, MenuOptionPriority.Default, _ => TargetHighlighter.Highlight(keeper))).ToList())), "PhobosTapes_PutInTip".Translate());
        List<TapePlace> standing = picked.Where(static row => row.Place.Wallet == null && row.Place.Shelf != null).Select(static row => row.Place).ToList();
        yield return new TapeAction("PhobosTapes_TakeDown".Translate(standing.Count.Named("COUNT")), standing.Count > 0 ? null : "PhobosTapes_TickOnShelf".Translate().Resolve(), () =>
        {
            foreach (TapePlace place in standing) BookHolders.TakeDown(place.Tape, place.Shelf!);
            ticked.Clear();
        }, "PhobosTapes_TakeDownTip".Translate());
        List<(string Id, string Name, int Count)> people = tapes.Where(static row => row.Tape.ListenerId.Length > 0).GroupBy(static row => row.Tape.ListenerId)
            .Select(static each => (each.Key, each.First().Tape.ListenerName, each.Count())).Where(static each => each.Item3 >= 2).OrderBy(static each => each.Item2).ToList();
        yield return new TapeAction("PhobosTapes_Gather".Translate(), people.Count > 0 ? null : "PhobosTapes_NobodyToGather".Translate().Resolve(),
            () => Find.WindowStack.Add(new FloatMenu(people.Select(person => new FloatMenuOption("PhobosTapes_GatherFor".Translate(person.Name.Named("NAME"), person.Count.Named("COUNT")), () =>
            {
                TapeArchive.GatherFor(person.Id, home);
                Read();
                tickedVersion++;
            })).ToList())), "PhobosTapes_GatherTip".Translate());
        yield return new TapeAction("PhobosTapes_Rename".Translate(), wallets.Count > 0 ? null : "PhobosTapes_NoWallet".Translate().Resolve(),
            () => Find.WindowStack.Add(new FloatMenu(wallets.Select(wallet => new FloatMenuOption(wallet.RenamableLabel.CapitalizeFirst(), () => Find.WindowStack.Add(new Dialog_RenameTapeWallet(wallet)))).ToList())));
    }
}

public class Dialog_RenameTapeWallet : Dialog_Rename<PhobosTapeWallet>
{
    public Dialog_RenameTapeWallet(PhobosTapeWallet wallet) : base(wallet) { }

    protected override int MaxNameLength => 60;
    /// <summary>An empty name gives it back its own.</summary>
    protected override AcceptanceReport NameIsValid(string name) => true;
}
