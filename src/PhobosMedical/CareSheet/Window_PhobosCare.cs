using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Debug;
using Phobos.Framework.Health;
using Phobos.Framework.Kit;
using Phobos.Medical.Care.Rules;
using Phobos.Triage;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Medical.Care;

/// <summary>
/// "Healthcare" on the bottom bar (SV159; "Care" until Medical 0.65.0): opens the page, and closes it when it is open. It has no tab of its own; a setting hides it.
/// </summary>
public sealed class MainButtonWorker_PhobosCare : MainButtonWorker
{
    static readonly AccessTools.FieldRef<MainButtonDef, string> ShortName = AccessTools.FieldRefAccess<MainButtonDef, string>("cachedShortenedLabelCap");
    bool named;

    public override bool Visible => TriageMod.Settings.careButton && base.Visible;

    /// <summary>On a crowded bar the game drops a long name's vowels, "Hlthcre" here. It keeps what it made, so ours is put there first.</summary>
    public override void DoButton(Rect rect)
    {
        if (!named)
        {
            ShortName(def) = "PhobosCare_TitleShort".Translate();
            named = true;
        }
        base.DoButton(rect);
    }

    public override void Activate() => Window_PhobosCare.Toggle("button");
}

/// <summary>The game's own naming window, for a group. A name another group has is refused.</summary>
public sealed class Dialog_PhobosCareName : Dialog_Rename<CareGroup>
{
    public Dialog_PhobosCareName(CareGroup group) : base(group) { }

    protected override AcceptanceReport NameIsValid(string name)
    {
        AcceptanceReport basic = base.NameIsValid(name);
        if (!basic.Accepted) return basic;
        bool taken = GameComponent_PhobosCareSheet.Current?.Table.Groups.Any(g => g != renaming && string.Equals(g.Name, name, StringComparison.CurrentCultureIgnoreCase)) == true;
        return taken ? "PhobosCare_NameTaken".Translate() : AcceptanceReport.WasAccepted;
    }

    protected override void OnRenamed(string name) => GameComponent_PhobosCareSheet.Current?.Renamed();
}

/// <summary>
/// The care sheet (SV159 in docs/development/medical/care-sheet.md): what the doctors do unasked, for everybody, on one page. It puts the game into words for
/// <see cref="CareBoard"/>, and passes what is pressed to <see cref="GameComponent_PhobosCareSheet"/>, one call each. A window, not one of the bar's own pages: while one of
/// those is open the game hides people's buttons, and a click on the map would close it and drop who is selected.
/// <para>The keyboard: Enter steps into a cell's answers and then sets one, Esc steps back and then closes; the arrows are the page's only while the mouse is over it,
/// and the map's otherwise.</para>
/// <para>Cost: nothing while shut. Open, the reading of the map on the kit's budget (<see cref="CareSurvey"/>), and the words again only after a change or a new reading.</para>
/// </summary>
public sealed class Window_PhobosCare : KitPanel
{
    enum Mode { All, Cell, Row, Pick, Tick }

    /// <summary>The title's own word and the guide's mark after it.</summary>
    const float TitleRoom = 118f;

    readonly CareBoard board = new();
    readonly CareSurvey survey = new();
    Mode mode;
    int row = -1, column = -1, focus = -1;
    CareFace? face;
    int madeAtSheet = -1, madeAtReading = -1;
    readonly List<CareRow> rows = new();
    readonly List<CareLine> shown = new();
    List<int> answers = new();
    List<CareChoice> picks = new();
    // The group being made or changed.
    List<Pawn> listed = new();
    readonly HashSet<Pawn> ticked = new();
    CareGroup? changing;
    string pickedName = "";
    Map? map;

    Window_PhobosCare()
    {
        // Enter sets an answer here.
        closeOnAccept = false;
    }

    protected override string Title => "PhobosCare_Title".Translate();
    protected override string GuideName => "care-sheet";
    protected override Vector2 WantedSize => new(1200f, 820f);
    protected override float TitleRightReserve => Mathf.Max(0f, windowRect.width - 2f * StandardMargin - TitleRoom - KitText.CloseXRoom);

    static GameComponent_PhobosCareSheet Sheet => GameComponent_PhobosCareSheet.Current!;

    /// <summary>Opens it, or closes it when it is open.</summary>
    public static void Toggle(string from)
    {
        if (Find.WindowStack.WindowOfType<Window_PhobosCare>() is { } open) open.Close();
        else Open(from);
    }

    /// <summary><paramref name="from"/> says where from, for the seen-in-play note.</summary>
    public static void Open(string from)
    {
        if (GameComponent_PhobosCareSheet.Current == null) return;
        Open(new Window_PhobosCare());
        if (Seen.Wants("medical.care-open", null, from)) Seen.Note("medical.care-open", null, "opened from the " + from, from);
    }

    /// <summary>From the settings, which stand over everything: they save themselves and close first.</summary>
    public static void OpenOverSettings()
    {
        Find.WindowStack.TryRemove(typeof(Dialog_ModSettings));
        Find.WindowStack.TryRemove(typeof(Dialog_Options));
        Open("settings");
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        // The arrows are the page's while the mouse is over it, and move the map otherwise.
        preventCameraMotion = windowRect.Contains(Verse.UI.MousePositionOnUIInverted);
    }

    public override void OnCancelKeyPressed()
    {
        Event.current?.Use();
        if (focus >= 0) focus = -1;
        else if (mode == Mode.Tick && changing == null) To(Mode.Pick);
        else if (mode == Mode.Tick || mode == Mode.Pick) To(row >= 0 ? Mode.Row : Mode.All);
        else if (mode != Mode.All)
        {
            row = column = -1;
            To(Mode.All);
        }
        else Close();
        face = null;
    }

    void To(Mode next)
    {
        mode = next;
        focus = -1;
        face = null;
        if (next == Mode.Row) column = -1;
        board.ToTop();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        Map? now = Find.CurrentMap;
        if (now == null || GameComponent_PhobosCareSheet.Current == null)
        {
            KitText.Empty(body, "PhobosCare_NoMap".Translate());
            return;
        }
        if (now != map)
        {
            map = now;
            if (mode is Mode.Pick or Mode.Tick) To(Mode.All);
            face = null;
        }
        if (Sheet.Revision != madeAtSheet) survey.Afresh();
        if (Event.current.type == EventType.Repaint) survey.Run(now);
        if (face == null || Sheet.Revision != madeAtSheet || survey.Revision != madeAtReading)
        {
            madeAtSheet = Sheet.Revision;
            madeAtReading = survey.Revision;
            using (PhobosTiming.Measure("care sheet words")) face = Face(now);
        }
        if (Event.current.type == EventType.KeyDown && Mouse.IsOver(whole)) Key(Event.current.keyCode);
        var top = new Rect(whole.x + TitleRoom, whole.y, whole.width - TitleRoom - KitText.CloseXRoom, KitText.TitleHeight);
        CareFace drawn = face ?? Face(now);
        board.DrawTop(top, drawn, Did);
        board.Draw(body, drawn, Did);
    }

    // The keyboard.

    void Key(KeyCode key)
    {
        if (mode is Mode.Pick or Mode.Tick) return;
        int across = CareSheet.Orders.Count;
        switch (key)
        {
            case KeyCode.UpArrow or KeyCode.DownArrow:
                int step = key == KeyCode.UpArrow ? -1 : 1;
                if (focus >= 0) focus = Mathf.Clamp(focus + step, 0, answers.Count - 1);
                else Choose(row < 0 ? 0 : Mathf.Clamp(row + step, 0, rows.Count - 1), Mathf.Max(0, column));
                break;
            case KeyCode.LeftArrow or KeyCode.RightArrow:
                if (focus < 0) Choose(Mathf.Max(0, row), Mathf.Clamp(column + (key == KeyCode.LeftArrow ? -1 : 1), 0, across - 1));
                break;
            case KeyCode.Return or KeyCode.KeypadEnter:
                if (mode != Mode.Cell) return;
                if (focus < 0) focus = Mathf.Max(0, answers.IndexOf(Own(rows[row], CareSheet.Orders[column])));
                else
                {
                    Set(focus);
                    focus = -1;
                }
                break;
            default:
                return;
        }
        face = null;
        Event.current.Use();
    }

    void Choose(int newRow, int newColumn)
    {
        (row, column) = (newRow, newColumn);
        board.Show(row, CareBoard.RowHeight * 5f);
        To(Mode.Cell);
    }

    // What is pressed.

    void Did(CareAct act, int a, int b)
    {
        face = null;
        switch (act)
        {
            case CareAct.Cell: Choose(a, b); break;
            case CareAct.CellMenu:
                Choose(a, b);
                Menu();
                break;
            case CareAct.Row:
                row = a;
                To(Mode.Row);
                break;
            case CareAct.Answer: Set(a); break;
            case CareAct.Line when shown[a].Pressed is { } pressed: pressed(); break;
            case CareAct.Line: Select(shown[a].People, "line"); break;
            case CareAct.SelectPeople: Select(survey.Last?.PeopleOf(rows[row].Key) ?? new List<Pawn>(), "row"); break;
            case CareAct.NewGroup:
                picks = CareChooser.Offered(map!);
                To(Mode.Pick);
                break;
            case CareAct.Undo:
                Sheet.Undo();
                (row, column) = (-1, -1);
                To(Mode.All);
                break;
            case CareAct.Pick:
                (listed, changing, pickedName) = (picks[a].People, null, picks[a].Name);
                ticked.Clear();
                ticked.UnionWith(listed);
                To(Mode.Tick);
                break;
            case CareAct.ChangePeople:
                changing = rows[row].Group;
                listed = CareChooser.Everyone(map!);
                ticked.Clear();
                ticked.UnionWith(listed.Where(p => CareSheet.PutIn(p) == changing));
                To(Mode.Tick);
                break;
            case CareAct.Tick:
                if (!ticked.Remove(listed[a])) ticked.Add(listed[a]);
                break;
            case CareAct.Done: Done(); break;
            case CareAct.Back:
                if (mode == Mode.Tick && changing == null) To(Mode.Pick);
                else To(row >= 0 && row < rows.Count ? Mode.Row : Mode.All);
                break;
            case CareAct.Rename: Find.WindowStack.Add(new Dialog_PhobosCareName(rows[row].Group!)); break;
            case CareAct.Sooner or CareAct.Later:
                int by = act == CareAct.Sooner ? -1 : 1;
                Sheet.Move(rows[row].Group!, by, "PhobosCare_DidMove".Translate(rows[row].Group!.Name.Named("GROUP")).Resolve());
                row += by;
                break;
            case CareAct.Remove:
                Sheet.Remove(rows[row].Group!, "PhobosCare_DidRemove".Translate(rows[row].Group!.Name.Named("GROUP")).Resolve());
                row = -1;
                To(Mode.All);
                break;
        }
    }

    void Menu()
    {
        // The rows and answers of the cell just chosen are made with its words.
        Face(map!);
        PhobosCareOrderDef order = CareSheet.Orders[column];
        Find.WindowStack.Add(new FloatMenu(answers.Select((answer, i) => new FloatMenuOption(AnswerWords(rows[row], order, answer), () => { Set(i); face = null; })).ToList()));
    }

    void Set(int place)
    {
        CareRow at = rows[row];
        PhobosCareOrderDef order = CareSheet.Orders[column];
        string what = "PhobosCare_CellTitle".Translate(NameOf(at).Named("WHO"), order.label.Named("ORDER")).Resolve();
        if (at.Group != null) Sheet.SetCell(at.Group, order, answers[place], what);
        else Sheet.SetCell(at.Standing, order, answers[place], what);
    }

    void Done()
    {
        List<Pawn> alive = listed.Where(p => !p.Dead && !p.Destroyed).ToList();
        ticked.RemoveWhere(p => p.Dead || p.Destroyed);
        CareGroup group;
        if (changing != null)
        {
            group = changing;
            Sheet.SetPeople(group, alive, ticked, "PhobosCare_DidPeople".Translate(group.Name.Named("GROUP")).Resolve());
        }
        else
        {
            string name = Unused(pickedName);
            group = Sheet.NewGroup(name, ticked.ToList(), "PhobosCare_DidNew".Translate(name.Named("GROUP")).Resolve());
        }
        Messages.Message("PhobosCare_MessageGroup".Translate(group.Name.Named("GROUP"), ticked.Count.Named("COUNT")), MessageTypeDefOf.SilentInput, historical: false);
        row = Sheet.Table.PlaceOf(group);
        To(Mode.Row);
    }

    static string Unused(string name)
    {
        List<CareGroup> groups = Sheet.Table.Groups;
        string tried = name;
        for (int i = 2; groups.Any(g => string.Equals(g.Name, tried, StringComparison.CurrentCultureIgnoreCase)); i++) tried = name + " " + i;
        return tried;
    }

    static void Select(IReadOnlyList<Pawn> people, string variant)
    {
        List<Pawn> here = people.Where(p => p.Spawned && !p.Dead && p.Map == Find.CurrentMap).ToList();
        if (here.Count == 0) return;
        if (WorldRendererUtility.WorldSelected) CameraJumper.TryHideWorld();
        Find.Selector.ClearSelection();
        for (int i = 0; i < here.Count; i++) Find.Selector.Select(here[i], playSound: i == 0);
        CameraJumper.TryJump(here[0]);
        if (!Seen.On) return;
        int selected = here.Count(Find.Selector.IsSelected);
        bool held = selected == here.Count;
        if (Seen.WantsResult("medical.care-select", held, here[0], variant)) Seen.Result("medical.care-select", held, here[0], null, variant,
            new[] { new KeyValuePair<string, double>("selected", selected), new KeyValuePair<string, double>("people", here.Count) });
    }

    // The words.

    static string NameOf(CareStanding standing) => standing switch
    {
        CareStanding.Staying => "PhobosCare_Staying".Translate(),
        CareStanding.Slave => "PhobosTriage_GroupSlaves".Translate(),
        CareStanding.Prisoner => "PhobosTriage_GroupPrisoners".Translate(),
        CareStanding.Guest => "PhobosTriage_GroupGuests".Translate(),
        _ => "PhobosTriage_GroupColonists".Translate(),
    };

    static string NameOf(CareRow at) => at.Group?.Name ?? NameOf(at.Standing);

    /// <summary>What was chosen in a cell itself: for a group, perhaps nothing.</summary>
    static int Own(CareRow at, PhobosCareOrderDef order) => at.Group != null ? CareSheet.CellOf(at.Group, order) : CareSheet.CellOf(at.Standing, order);

    /// <summary>The standing everybody in a group shares, or null where they do not. A group with nobody here reads as colonists.</summary>
    CareStanding? Shared(CareGroup group)
    {
        IReadOnlyList<Pawn>? people = survey.Last?.PeopleOf(group.Number);
        if (people == null || people.Count == 0) return CareStanding.Colonist;
        CareStanding? first = CareSheet.StandingOf(people[0]);
        return people.All(p => CareSheet.StandingOf(p) == first) ? first : null;
    }

    /// <summary>An answer in words, one that leaves it to the people's own rows among them.</summary>
    string AnswerWords(CareRow at, PhobosCareOrderDef order, int answer)
    {
        if (answer != CareAnswerRule.Unset) return order.AnswerLabel(answer);
        return Shared(at.Group!) switch
        {
            CareStanding.Slave => "PhobosCare_AsSlaves".Translate(order.AnswerLabel(CareSheet.CellOf(CareStanding.Slave, order)).Named("ANSWER")),
            CareStanding.Colonist => "PhobosCare_AsColonists".Translate(order.AnswerLabel(CareSheet.CellOf(CareStanding.Colonist, order)).Named("ANSWER")),
            _ => "PhobosCare_AsOwnRows".Translate(),
        };
    }

    /// <summary>Why a cell does nothing now, or null.</summary>
    string? Barred(CareRow at, PhobosCareOrderDef order)
    {
        // A group whose people go by different rows is left to each of them.
        CareStanding? standing = at.Group != null ? Shared(at.Group) : at.Standing;
        return order.Worker.Barred(other =>
        {
            int own = Own(at, other);
            return own != CareAnswerRule.Unset ? own : CareSheet.CellOf(standing ?? CareStanding.Colonist, other);
        });
    }

    static string WaitWords(int count) => count == 1 ? "PhobosCare_WaitsOne".Translate() : "PhobosCare_WaitsMany".Translate(count.Named("COUNT"));

    CareFace Face(Map on)
    {
        CareReading? reading = survey.Last;
        IReadOnlyList<PhobosCareOrderDef> orders = CareSheet.Orders;
        rows.Clear();
        foreach (CareGroup group in Sheet.Table.Groups) rows.Add(new CareRow(group, CareStanding.Colonist));
        foreach (CareStanding standing in (CareStanding[])Enum.GetValues(typeof(CareStanding))) rows.Add(new CareRow(null, standing));
        if (row >= rows.Count) (row, column, mode) = (-1, -1, mode is Mode.Cell or Mode.Row ? Mode.All : mode);

        var news = new List<string>();
        var columns = new List<CareColumnFace>();
        int need = 0;
        for (int i = 0; i < orders.Count; i++)
        {
            columns.Add(new CareColumnFace(orders[i].LabelCap, Stands(orders[i], reading, news), orders[i].description));
            if (reading != null) need += CareReading.Count(reading.Lines(orders[i]), CareState.NeedsYou);
        }
        if (need > 0) news.Add(need == 1 ? "PhobosCare_NeedsOne".Translate() : "PhobosCare_NeedsMany".Translate(need.Named("COUNT")));
        bool off = !TriageMod.Settings.enabled;
        if (off) news.Insert(0, "PhobosCare_Off".Translate("PhobosTriage_SettingEnabled".Translate().Named("SETTING")));

        var made = new CareFace(columns, rows.Select(at => RowFace(at, orders, reading)).ToList())
        {
            Read = reading == null ? "PhobosCare_Reading".Translate(on.Parent.LabelCap.Named("MAP")).Resolve()
                : "PhobosCare_Read".Translate(on.Parent.LabelCap.Named("MAP"), reading.Hour.Named("HOUR")).Resolve(),
            Undo = Sheet.UndoLabel,
            News = news.Count > 0 ? string.Join(" ", news) : reading == null ? "" : "PhobosCare_NeedsNone".Translate().Resolve(),
            NewsNeedsYou = news.Count > 0,
            Row = row, Column = mode == Mode.Cell ? column : -1, Focus = focus,
        };
        shown.Clear();
        switch (mode)
        {
            case Mode.Pick:
                return made with { Picks = picks.Select((pick, i) => new CareButtonFace(pick.Label, CareAct.Pick, i)).ToList() };
            case Mode.Tick:
                return made with { Chosen = TickHead(), Ticks = listed.Select(TickFace).ToList() };
            case Mode.Cell:
                PhobosCareOrderDef order = orders[column];
                shown.AddRange(reading?.Lines(rows[row].Key, order) ?? Array.Empty<CareLine>());
                made = made with { Chosen = CellHead(rows[row], order, reading), Lines = LineFaces(false), Nobody = Nobody(order, reading), ListTitle = order.Worker.ListKey?.Translate().Resolve() };
                break;
            case Mode.Row:
                for (int i = 0; reading != null && i < orders.Count; i++) shown.AddRange(reading.Lines(rows[row].Key, orders[i]));
                made = made with { Chosen = RowHead(rows[row], reading), Lines = LineFaces(true), Nobody = Nobody(null, reading) };
                break;
            default:
                for (int i = 0; reading != null && i < orders.Count; i++) shown.AddRange(reading.Lines(orders[i]));
                made = made with { Lines = LineFaces(true), Nobody = Nobody(null, reading) };
                break;
        }
        return made;
    }

    static readonly CareState[] ListOrder = { CareState.NeedsYou, CareState.Waits, CareState.InHand, CareState.LeftOut };

    List<CareLineFace> LineFaces(bool withOrder)
    {
        List<CareLine> sorted = shown.OrderBy(line => Array.IndexOf(ListOrder, line.State)).ThenByDescending(line => line.Count).ToList();
        shown.Clear();
        shown.AddRange(sorted);
        return sorted.Select(line => new CareLineFace(line.State, line.Count, line.Why, withOrder ? line.Order.LabelCap.Resolve() : null, line.Pressed != null)).ToList();
    }

    static string Nobody(PhobosCareOrderDef? order, CareReading? reading) =>
        reading == null ? "PhobosCare_Counting".Translate()
        // Waiting for a part is not counted yet, and an empty list must not say that nobody does.
        : order != null && !order.countsWaiting ? "PhobosCare_NotCounted".Translate()
        : (order?.Worker.NobodyKey ?? "PhobosCare_Nobody").Translate();

    /// <summary>What stands in a column's head; what is short of its item goes to the news.</summary>
    static string? Stands(PhobosCareOrderDef order, CareReading? reading, List<string> news)
    {
        if (!order.countsWaiting) return null;
        if (reading == null) return "PhobosCare_Counting".Translate();
        int waits = CareReading.Waiting(reading.Lines(order));
        string words = waits == 0 ? "PhobosCare_WaitsNone".Translate() : WaitWords(waits);
        if (order.Worker.OneItem is not { } item || !reading.Free.TryGetValue(order, out int free)) return words;
        int shortOf = CareAnswerRule.ShortOf(waits, free);
        if (shortOf > 0) news.Add("PhobosCare_ShortOf".Translate(shortOf.Named("COUNT"), (shortOf == 1 ? item.label : Find.ActiveLanguageWorker.Pluralize(item.label, shortOf)).Named("ITEM")));
        return "PhobosCare_StandsStock".Translate(words.Named("WAITS"), free.Named("COUNT"));
    }

    CareRowFace RowFace(CareRow at, IReadOnlyList<PhobosCareOrderDef> orders, CareReading? reading)
    {
        int here = reading?.PeopleOf(at.Key).Count ?? 0, away = 0;
        if (at.Group != null) reading?.Away.TryGetValue(at.Group.Number, out away);
        string count = reading == null ? "" : away > 0 ? "PhobosCare_CountAway".Translate(here.Named("COUNT"), away.Named("AWAY")) : here.ToString();
        return new CareRowFace(NameOf(at), count, at.Group != null, orders.Select(order =>
        {
            int own = Own(at, order);
            string? barred = Barred(at, order);
            IReadOnlyList<CareLine>? lines = reading?.Lines(at.Key, order);
            int waits = lines == null ? 0 : CareReading.Waiting(lines);
            return new CareCellFace(barred ?? AnswerWords(at, order, own), barred != null || own == CareAnswerRule.Unset, waits == 0 ? null : WaitWords(waits),
                lines != null && CareReading.Count(lines, CareState.NeedsYou) > 0);
        }).ToList());
    }

    CareChosenFace CellHead(CareRow at, PhobosCareOrderDef order, CareReading? reading)
    {
        answers = Enumerable.Range(0, order.answerKeys.Count).ToList();
        if (at.Group != null) answers.Insert(0, CareAnswerRule.Unset);
        int own = Own(at, order);
        int hinted = focus >= 0 && focus < answers.Count ? answers[focus] : own;
        string? hint = hinted == CareAnswerRule.Unset ? "PhobosCare_UnsetHint".Translate().Resolve() : hinted < order.hintKeys.Count ? order.hintKeys[hinted].Translate().Resolve() : null;
        if (hint != null && reading != null && hinted != CareAnswerRule.Unset && order.Worker.HintFor(hinted, reading.PeopleOf(at.Key)) is { } more) hint += " " + more;
        return new CareChosenFace("PhobosCare_CellTitle".Translate(NameOf(at).Named("WHO"), order.label.Named("ORDER")).Resolve(), null,
            answers.Select(answer => new CareAnswerFace(AnswerWords(at, order, answer), answer == own)).ToList(), hint,
            Barred(at, order) is { } barred ? "PhobosCare_BarredNow".Translate(barred.Named("WHY")).Resolve() : null);
    }

    CareChosenFace RowHead(CareRow at, CareReading? reading)
    {
        int here = reading?.PeopleOf(at.Key).Count ?? 0;
        var buttons = new List<CareButtonFace> { new("PhobosCare_SelectPeople".Translate(), CareAct.SelectPeople, Refused: here == 0 ? "PhobosCare_NobodyHere".Translate().Resolve() : null) };
        if (at.Group is { } group)
        {
            int place = Sheet.Table.PlaceOf(group), last = Sheet.Table.Groups.Count - 1;
            buttons.Add(new CareButtonFace("PhobosCare_ChangePeople".Translate(), CareAct.ChangePeople));
            buttons.Add(new CareButtonFace("PhobosCare_Sooner".Translate(), CareAct.Sooner, Refused: place == 0 ? "PhobosCare_AlreadyFirst".Translate().Resolve() : null));
            buttons.Add(new CareButtonFace("PhobosCare_Later".Translate(), CareAct.Later, Refused: place == last ? "PhobosCare_AlreadyLast".Translate().Resolve() : null));
            buttons.Add(new CareButtonFace("PhobosCare_Rename".Translate(), CareAct.Rename));
            buttons.Add(new CareButtonFace("PhobosCare_Remove".Translate(), CareAct.Remove, Tip: "PhobosCare_RemoveTip".Translate().Resolve()));
        }
        return new CareChosenFace(NameOf(at), here.ToString(), Hint: RowHint(at), Buttons: buttons);
    }

    static string RowHint(CareRow at) => at.Group != null ? "PhobosCare_HintGroup".Translate() : at.Standing switch
    {
        CareStanding.Staying => "PhobosCare_HintStaying".Translate(),
        CareStanding.Slave => "PhobosCare_HintSlave".Translate(),
        CareStanding.Prisoner => "PhobosCare_HintPrisoner".Translate(),
        CareStanding.Guest => "PhobosCare_HintGuest".Translate(),
        _ => "PhobosCare_HintColonist".Translate(),
    };

    CareChosenFace TickHead() => new(
        (changing != null ? "PhobosCare_TickChange".Translate(changing.Name.Named("GROUP")) : "PhobosCare_TickNew".Translate(pickedName.Named("GROUP"))).Resolve(), ticked.Count.ToString(),
        Buttons: new[]
        {
            new CareButtonFace((changing != null ? "PhobosCare_Done" : "PhobosCare_Make").Translate(), CareAct.Done,
                Refused: changing == null && ticked.Count == 0 ? "PhobosCare_NobodyTicked".Translate().Resolve() : null),
            new CareButtonFace("PhobosCare_Back".Translate(), CareAct.Back),
        });

    CareTickFace TickFace(Pawn pawn)
    {
        CareGroup? other = CareSheet.PutIn(pawn);
        string? note = other != null && other != changing ? "PhobosCare_FromGroup".Translate(other.Name.Named("GROUP")).Resolve()
            : CareSheet.StandingOf(pawn) == CareStanding.Slave ? "PhobosCare_NoteSlave".Translate().Resolve() : null;
        return new CareTickFace(pawn.LabelShortCap, ticked.Contains(pawn), note);
    }
}
