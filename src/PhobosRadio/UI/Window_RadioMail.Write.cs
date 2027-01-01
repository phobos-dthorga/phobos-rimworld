using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Writing (Radio 0.144.0, a pane since 0.184.0): the places mail could go to, what can be sent there and how long it would take, and how urgent it is.</summary>
public sealed partial class Window_RadioMail
{
    const float TownHeight = 30f, KindHeight = 118f, TownsWidth = 270f;

    /// <summary>The list of what can be sent's name, as saves and other mods know it (<see cref="PhobosLists"/>); its rows are <see cref="KindRow"/>.</summary>
    public const string SendList = "PhobosRadio.Mail.Send";

    /// <param name="Bag">Nothing on the air takes it, and it could go by hand (Radio 0.197.0).</param>
    /// <param name="TakesTicks">How soon its answer would be home; <see cref="int.MaxValue"/> for never.</param>
    public sealed record KindRow(SatelliteMailDef Def, string? Refusal, string Takes, bool Bag, string? BagRefusal, int TakesTicks = int.MaxValue);

    readonly List<KindRow> kinds = new();
    PhobosListBar<KindRow>? kindsBar;
    int kindsVersion;

    PhobosListBar<KindRow> KindsBar => kindsBar ??= SendBar<KindRow>(SendList, static row => row.Def, static row => row.Refusal, static row => row.TakesTicks, () => kindsScroll = Vector2.zero);

    /// <summary>The bar over what can be sent, and over what can be asked: as listed, the quickest, the smallest or the cheapest first; what can go now, and what costs nothing.</summary>
    static PhobosListBar<T> SendBar<T>(string list, Func<T, SatelliteMailDef> def, Func<T, string?> refusal, Func<T, int> takes, Action changed)
    {
        var bar = new PhobosListBar<T>(list, new[]
        {
            ListOrder<T>.Given("listed", "PhobosRadioList_AsListed".Translate()),
            new("quickest", "PhobosRadioList_ByQuickestKind".Translate(), (a, b) => takes(a).CompareTo(takes(b))),
            new("smallest", "PhobosRadioList_BySmallest".Translate(), (a, b) => (def(a).RequestBits + def(a).ReplyBits).CompareTo(def(b).RequestBits + def(b).ReplyBits)),
            new("cheapest", "PhobosRadioList_ByCheapest".Translate(), (a, b) => (def(a).goodwillCost - def(a).goodwillGain).CompareTo(def(b).goodwillCost - def(b).goodwillGain)),
        }, changed: changed);
        var filters = new List<ListFilter<T>>();
        ListViewRule.AddPair(filters, "can", "PhobosRadioList_GroupCan".Translate(), "PhobosRadioList_CanGo".Translate(), "PhobosRadioList_CannotGo".Translate(), row => refusal(row) == null);
        ListViewRule.AddPair(filters, "cost", "PhobosRadioList_GroupCost".Translate(), "PhobosRadioList_Free".Translate(), "PhobosRadioList_Costs".Translate(), row => def(row).goodwillCost <= 0);
        bar.SetFilters(filters);
        return bar;
    }
    MapParent? place;
    /// <summary>How urgent what is sent next is: that of the letter being answered, or routine.</summary>
    MailGrade grade;
    int kindsTick = -99999;
    Vector2 townsScroll, kindsScroll;


    void ReadKinds(int now)
    {
        kindsTick = now;
        kinds.Clear();
        kindsVersion++;
        if (place != null)
            foreach (SatelliteMailDef def in SatelliteMail.KindsFor(place))
            {
                bool bag = Mailbags.Offers(def, home, place);
                int? takes = SatelliteMail.Estimate(def, home, place);
                kinds.Add(new KindRow(def, SatelliteMail.Refusal(def, home, place, takes), takes is { } ticks
                    ? "PhobosRadioMail_Takes".Translate(ticks.ToStringTicksToPeriod().Named("TIME")).Resolve() : "PhobosRadioMail_TakesNever".Translate().Resolve(), bag, bag ? Mailbags.Refusal(def, home, place) : null, takes ?? int.MaxValue));
            }
    }

    void Write(Rect rect)
    {
        Widgets.BeginGroup(rect);
        try
        {
            float y = 0f;
            if (refusal != null)
                using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, PhobosWidgets.Caution))
                {
                    float high = Text.CalcHeight(refusal, rect.width - 12f);
                    Widgets.Label(new Rect(6f, 0f, rect.width - 12f, high), refusal);
                    y = high + 6f;
                }
            float away = RoadList(new Rect(0f, y, TownsWidth, rect.height - y));
            Towns(new Rect(0f, y + away, TownsWidth, rect.height - y - away));
            var desk = new Rect(TownsWidth + 10f, y, rect.width - TownsWidth - 10f, rect.height - y);
            if (roadKey != null && roadPage is { } page) RoadDesk(desk, page);
            else Kinds(desk);
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    /// <summary>The list of towns' name, as saves and other mods know it (<see cref="PhobosLists"/>); its rows are <see cref="MailTownRow"/>.</summary>
    public const string TownsList = "PhobosRadio.Mail.Towns";

    /// <summary>How long a frame may spend on how soon each town would answer, in milliseconds: a few towns a frame, so a long list never stops the game.</summary>
    const float QuickBudgetMs = 1.5f;
    const string QuickOrder = "quickest", NearOrder = "nearest", WrittenOrder = "written";

    static readonly System.Diagnostics.Stopwatch quickWatch = new();

    readonly List<MailTownRow> townRows = new();
    readonly Func<MailTownRow, bool> isChosen;
    PhobosListBar<MailTownRow>? townsBar;
    SatelliteMailDef? quickKind;
    Map? townRowsHome;
    MapParent? chosenShown;
    string figuresFor = "";
    int townRowsVersion, townsStars = -1, quickAt, quickIdleFrom = -99999;
    bool quickChanged;
    float quickShownAt;

    PhobosListBar<MailTownRow> TownsBar => townsBar ??= new PhobosListBar<MailTownRow>(TownsList, new ListOrder<MailTownRow>[]
        {
            new("name", "PhobosRadioList_ByName".Translate(), static (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase)),
            new(NearOrder, "PhobosRadioList_ByNearest".Translate(), static (a, b) => a.Tiles.CompareTo(b.Tiles)),
            new("goodwill", "PhobosRadioList_ByGoodwill".Translate(), static (a, b) => a.Goodwill.CompareTo(b.Goodwill), reversedFirst: true),
            new("faction", "PhobosRadioList_ByFaction".Translate(), static (a, b) => string.Compare(a.Faction, b.Faction, StringComparison.CurrentCultureIgnoreCase)),
            new(WrittenOrder, "PhobosRadioList_ByWritten".Translate(), static (a, b) => a.WrittenAt.CompareTo(b.WrittenAt), reversedFirst: true),
            // One not yet worked out counts as never, and moves up as its answer comes.
            new(QuickOrder, "PhobosRadioList_ByQuickest".Translate(), static (a, b) => (a.Takes ?? int.MaxValue).CompareTo(b.Takes ?? int.MaxValue)),
        },
        static (row, looked) => ListViewRule.Matches(looked, row.Name, row.Faction),
        static (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase),
        () => townsScroll = Vector2.zero);

    void WriteTo(MapParent to, MailGrade urgent)
    {
        (place, roadKey) = (to, null);
        grade = urgent;
        pane = Pane.Write;
        kindsTick = readTick = -99999;
        ShowChosenTown();
    }

    /// <summary>Scrolls the list of towns to the one chosen.</summary>
    void ShowChosenTown()
    {
        if (place == null) return;
        RefreshTowns();
        int row = places.IndexOf(place) is >= 0 and var own && own < homes ? own : -1;
        if (row < 0)
        {
            IReadOnlyList<MailTownRow> shown = TownsBar.Shown;
            for (int i = 0; i < shown.Count && row < 0; i++)
                if (shown[i].Town == place) row = homes + i;
        }
        if (row >= 0) townsScroll.y = Mathf.Max(0f, (row - 3) * TownHeight);
    }

    /// <summary>
    /// The towns as rows, made when the list of places is read (every game hour, or when something changed): what each is called, how far it is, how it stands with the
    /// colony, and whether it holds a code book or the colony's mail. How soon each would answer is kept from the rows before, for the same home.
    /// </summary>
    void ReadTowns()
    {
        Dictionary<Settlement, MailTownRow>? before = null;
        if (townRowsHome == home && townRows.Count > 0)
        {
            before = new Dictionary<Settlement, MailTownRow>();
            foreach (MailTownRow row in townRows) before[row.Town] = row;
        }
        townRowsHome = home;
        townRows.Clear();
        for (int i = homes; i < places.Count; i++)
        {
            if (places[i] is not Settlement town) continue;
            var row = new MailTownRow(town, SpacePath.Apart(home.Tile, town.Tile), CodeBooks.Between(home.Parent, town), MailPlaces.Holders.Contains(town));
            if (before != null && before.TryGetValue(town, out MailTownRow? old)) (row.Takes, row.TakesTick) = (old.Takes, old.TakesTick);
            townRows.Add(row);
        }
        townRowsVersion++;
        quickIdleFrom = -99999;
        var filters = new List<ListFilter<MailTownRow>>();
        string group = "PhobosRadioList_GroupStar".Translate();
        filters.Add(new("star", group, "starred", "PhobosRadioList_Starred".Translate(), static row => row.Starred));
        filters.Add(new("star", group, "plain", "PhobosRadioList_NotStarred".Translate(), static row => !row.Starred));
        group = "PhobosRadioList_GroupStanding".Translate();
        filters.Add(new("standing", group, "ally", "PhobosRadioList_Ally".Translate(), static row => row.Ally));
        filters.Add(new("standing", group, "neutral", "PhobosRadioList_Neutral".Translate(), static row => !row.Ally));
        group = "PhobosRadioList_GroupBook".Translate();
        filters.Add(new("book", group, "has", "PhobosRadioList_HasBook".Translate(), static row => row.CodeBook));
        filters.Add(new("book", group, "none", "PhobosRadioList_NoBook".Translate(), static row => !row.CodeBook));
        group = "PhobosRadioList_GroupHolds".Translate();
        filters.Add(new("holds", group, "holds", "PhobosRadioList_Holds".Translate(), static row => row.Holds));
        filters.Add(new("holds", group, "not", "PhobosRadioList_HoldsNot".Translate(), static row => !row.Holds));
        group = "PhobosRadioList_GroupFaction".Translate();
        // Every faction that could be in the list, in reach just now or not: a tick stays through an hour when its towns cannot be reached, and goes with the faction.
        foreach (Faction each in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (each.IsPlayer || each.Hidden || !FactionDoctors.Talks(each)) continue;
            Faction faction = each;
            filters.Add(new("faction", group, "Faction_" + faction.loadID, faction.Name, row => row.Town.Faction == faction));
        }
        TownsBar.SetFilters(filters, "faction");
    }

    void RefreshTowns()
    {
        PhobosListBar<MailTownRow> bar = TownsBar;
        if (chosenShown != place || townsStars != MailTowns.Version)
        {
            (chosenShown, townsStars) = (place, MailTowns.Version);
            bar.Stale();
        }
        // The town chosen is shown whatever is ticked, so it is never written to out of sight.
        if (!bar.Refresh(townRows, townRowsVersion, place == null ? null : isChosen) && figuresFor == bar.OrderKey) return;
        figuresFor = bar.OrderKey;
        foreach (MailTownRow row in townRows) row.Figure = null;
    }

    /// <summary>
    /// How soon each town would answer the smallest thing that can be sent: worked out only while the list is in that order, a few towns each frame under
    /// <see cref="QuickBudgetMs"/>, and again for a town once its answer is a game hour old. The list is put in order again a few times a second while answers come.
    /// </summary>
    void WorkQuickest()
    {
        int now = Find.TickManager.TicksGame;
        if (townRows.Count == 0 || now - quickIdleFrom < KindsTicks && now >= quickIdleFrom) return;
        quickKind ??= SatelliteMail.Kinds.Where(static kind => !kind.betweenHomes && !kind.fromItsOwnWindow && !kind.asked).OrderBy(static kind => kind.RequestBits + kind.ReplyBits).FirstOrDefault();
        if (quickKind == null) return;
        quickWatch.Restart();
        int done = 0, looked = 0;
        while (looked < townRows.Count && SliceBudgetRule.MayContinue(quickWatch.Elapsed.TotalMilliseconds, QuickBudgetMs, done, 1))
        {
            quickAt = (quickAt + 1) % townRows.Count;
            MailTownRow row = townRows[quickAt];
            looked++;
            if (now - row.TakesTick < TownsTicks && now >= row.TakesTick) continue;
            (row.Takes, row.TakesTick, row.Figure) = (SatelliteMail.Estimate(quickKind, home, row.Town) ?? int.MaxValue, now, null);
            done++;
        }
        if (done > 0) quickChanged = true;
        // Every town has a fresh answer: nothing more to do until one is old.
        else if (looked >= townRows.Count) quickIdleFrom = now;
        if (!quickChanged || done > 0 && Time.realtimeSinceStartup - quickShownAt < 0.3f) return;
        (quickChanged, quickShownAt) = (false, Time.realtimeSinceStartup);
        TownsBar.Stale();
    }

    /// <summary>The figure at a row's right: what the list is in order by, where that is a figure, and otherwise how the town stands with the colony.</summary>
    string FigureOf(MailTownRow row, string order)
    {
        if (row.Figure != null) return row.Figure;
        int now = Find.TickManager.TicksGame;
        return row.Figure = order switch
        {
            NearOrder => "PhobosRadioList_Tiles".Translate(row.Tiles.ToString("N0").Named("TILES")),
            WrittenOrder => row.WrittenAt > 0 ? Mathf.Max(0, now - row.WrittenAt).ToStringTicksToPeriod(allowSeconds: false, shortForm: true) : "-",
            QuickOrder => row.Takes is not { } takes ? "..." : takes == int.MaxValue ? "PhobosRadioList_Never".Translate() : takes.ToStringTicksToPeriod(allowSeconds: false, shortForm: true),
            _ => row.Goodwill.ToStringWithSign(),
        };
    }

    /// <param name="from">Where in the list it begins: past the colony's own homes, where only a town will do.</param>
    void Towns(Rect rect, int from = 0)
    {
        Widgets.BeginGroup(rect);
        PhobosListBar<MailTownRow> bar = TownsBar;
        string order = bar.OrderKey;
        if (order == QuickOrder && Event.current.type == EventType.Repaint) WorkQuickest();
        RefreshTowns();
        IReadOnlyList<MailTownRow> shown = bar.Shown;
        int ours = from == 0 ? homes : 0, count = ours + shown.Count;
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioMail_SectionTowns".Translate(), count.ToString());
        if (townRows.Count > 0) y += bar.Draw(new Rect(0f, y, rect.width, 0f));
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        if (count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), (townRows.Count > 0 ? "PhobosRadioList_NoneShown" : "PhobosRadioMail_NoTowns").Translate());
            Widgets.EndGroup();
            return;
        }
        var view = new Rect(0f, 0f, rect.width - 16f, count * TownHeight);
        Widgets.BeginScrollView(outer, ref townsScroll, view);
        int first = Mathf.Max(0, (int)(townsScroll.y / TownHeight)), last = Mathf.Min(count - 1, (int)((townsScroll.y + outer.height) / TownHeight));
        for (int i = first; i <= last; i++)
        {
            var row = new Rect(0f, i * TownHeight, view.width, TownHeight - 2f);
            MapParent each = i < ours ? places[i] : shown[i - ours].Town;
            if (each == place && (roadKey == null || from > 0)) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            bool starPressed = false;
            if (i < ours) HomeRow(row, each);
            else starPressed = TownRow(row, shown[i - ours], order);
            if (starPressed)
            {
                MailTowns.SetStarred(each, !MailTowns.Starred(each));
                break;
            }
            if (!Widgets.ButtonInvisible(row)) continue;
            (place, roadKey) = (each, null);
            kindsTick = asksTick = readTick = -99999;
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    static void HomeRow(Rect row, MapParent each)
    {
        if (each.ExpandingIcon is { } icon)
        {
            GUI.color = each.ExpandingIconColor;
            GUI.DrawTexture(new Rect(4f, row.y + 4f, 20f, 20f), icon);
            GUI.color = Color.white;
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(30f, row.y, row.width - 76f, row.height), each.LabelCap.Truncate(row.width - 78f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, PhobosWidgets.Good))
            Widgets.Label(new Rect(row.xMax - 46f, row.y, 42f, row.height), "PhobosRadioHomes_Ours".Translate());
        if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, "PhobosRadioHomes_HomeTip".Translate(each.LabelCap.Named("HOME")));
    }

    /// <summary>One town: its faction's sign, its name, its star and its figure. True when the star was pressed.</summary>
    bool TownRow(Rect row, MailTownRow town, string order)
    {
        const float FigureWide = 52f, StarSize = 16f;
        Faction? faction = town.Town.Faction;
        if (faction?.def.FactionIcon is { } icon)
        {
            GUI.color = faction.Color;
            GUI.DrawTexture(new Rect(4f, row.y + 4f, 20f, 20f), icon);
            GUI.color = Color.white;
        }
        float nameWide = row.width - 30f - FigureWide - StarSize - 12f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            town.NameCut ??= town.Name.Truncate(nameWide);
            Widgets.Label(new Rect(30f, row.y, nameWide, row.height), town.NameCut);
        }
        var star = new Rect(row.xMax - FigureWide - StarSize - 8f, row.y + (row.height - StarSize) / 2f, StarSize, StarSize);
        bool starred = town.Starred, overStar = Mouse.IsOver(star);
        GUI.color = starred ? PhobosMarks.StarLit : overStar ? Color.white : PhobosMarks.StarDim;
        GUI.DrawTexture(star, PhobosMarks.Star);
        GUI.color = Color.white;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, faction?.PlayerRelationKind.GetColor() ?? Color.white))
            Widgets.Label(new Rect(row.xMax - FigureWide - 4f, row.y, FigureWide, row.height), FigureOf(town, order));
        if (overStar) TooltipHandler.TipRegion(star, (starred ? "PhobosRadioList_StarOffTip" : "PhobosRadioList_StarOnTip").Translate());
        else if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, "PhobosRadioMail_TownTip".Translate(town.Town.LabelCap.Named("TOWN"), town.Faction.Named("FACTION"), town.Goodwill.ToStringWithSign().Named("GOODWILL")));
        return Widgets.ButtonInvisible(star);
    }

    void Kinds(Rect rect)
    {
        Widgets.BeginGroup(rect);
        bool joint = JointResearch.Offered;
        float y = KitRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, place == null ? "PhobosRadioMail_SectionSend".Translate().Resolve()
            : "PhobosRadioMail_SectionSendTo".Translate(place.LabelCap.Named("TOWN")).Resolve(), rightReserve: joint ? 160f : 0f);
        // Radio 0.160.0: research together with a town has a window of its own, opened at the town chosen here.
        if (joint)
        {
            var open = new Rect(rect.width - 154f, 1f, 150f, 23f);
            if (Widgets.ButtonText(open, "PhobosRadioJoint_Button".Translate())) Window_JointResearch.Open(home, place as Settlement);
            TooltipHandler.TipRegion(open, "PhobosRadioJoint_ButtonTip".Translate());
        }
        if (place != null) y = Grades(y);
        PhobosListBar<KindRow> bar = KindsBar;
        bar.Refresh(kinds, kindsVersion);
        IReadOnlyList<KindRow> shown = bar.Shown;
        if (kinds.Count > 1) y += bar.Draw(new Rect(0f, y, rect.width, 0f));
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        if (shown.Count == 0 && kinds.Count > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
        var view = new Rect(0f, 0f, rect.width - 16f, shown.Count * KindHeight);
        Widgets.BeginScrollView(outer, ref kindsScroll, view);
        for (int i = 0; i < shown.Count && place != null; i++)
        {
            KindRow kind = shown[i];
            var row = new Rect(0f, i * KindHeight, view.width, KindHeight - 6f);
            Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
            GUI.DrawTexture(new Rect(8f, row.y + 8f, 34f, 34f), kind.Def.Icon, ScaleMode.ScaleToFit);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(50f, row.y + 4f, 200f, 24f), "<b>" + kind.Def.LabelCap + "</b>");
            if (kind.Def.qualities.Count > 0) QualityButton(new Rect(256f, row.y + 4f, Mathf.Min(150f, row.width - 360f), 22f), kind.Def, place);
            float x = 50f;
            void Pill(string text, Color colour) => x += KitRows.Pill(x, row.yMax - KitRows.PillHeight - 5f, text, colour) + 5f;
            Pill(SatelliteMail.SizesText(SatelliteMail.ThereBits(kind.Def), SatelliteMail.BackBits(kind.Def)), SkyArc.DownColour);
            Pill(kind.Takes, Soft);
            if (kind.Def.goodwillGain > 0) Pill("PhobosRadioMail_PillGoodwill".Translate(kind.Def.goodwillGain.ToStringWithSign().Named("GOODWILL")).Resolve(), PhobosWidgets.Good);
            if (kind.Def.goodwillCost > 0) Pill("PhobosRadioMail_PillGoodwill".Translate((-kind.Def.goodwillCost).ToStringWithSign().Named("GOODWILL")).Resolve(), PhobosWidgets.Caution);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(50f, row.y + 27f, row.width - 160f, 62f), kind.Def.description);
            var button = new Rect(row.xMax - 96f, row.y + 8f, 88f, 30f);
            if (Widgets.ButtonText(button, "PhobosRadioMail_Send".Translate(), active: kind.Refusal == null) && kind.Refusal == null)
            {
                Send(kind.Def, place);
                break;
            }
            TooltipHandler.TipRegion(kind.Refusal == null ? row : button, kind.Refusal ?? kind.Def.description);
            if (!kind.Bag || !BagButton(new Rect(row.xMax - 96f, row.y + 43f, 88f, 30f), place, kind.BagRefusal)) continue;
            Pack(kind.Def, place);
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    /// <summary>How good a copy is sent (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF6): each choice with its size, its way and when it would be there.</summary>
    void QualityButton(Rect rect, SatelliteMailDef def, MapParent far)
    {
        TooltipHandler.TipRegion(rect, "PhobosRadioQuality_Tip".Translate());
        if (!Widgets.ButtonText(rect, "PhobosRadioQuality_Button".Translate(SatelliteMail.QualityWord(SatelliteMail.QualityOf(def)).Named("QUALITY")))) return;
        Find.WindowStack.Add(new FloatMenu(SatelliteMail.QualitiesOf(def).Select(quality => new FloatMenuOption(SatelliteMail.QualityText(def, quality, home, far), () =>
        {
            SatelliteMail.ChooseQuality(def, quality);
            kindsTick = -99999;
        })).ToList()));
    }

    /// <summary>How urgent it is, as four toggles with a word each. Returns the y below them.</summary>
    float Grades(float y)
    {
        float x;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            string label = "PhobosRadioPost_HowUrgent".Translate().Resolve();
            x = Text.CalcSize(label).x + 14f;
            Widgets.Label(new Rect(4f, y, x, 24f), label);
        }
        foreach (MailGrade each in GradeSteps)
        {
            var box = new Rect(x, y, 92f, 24f);
            if (KitRows.Toggle(box, GradeText(each), grade == each, "PhobosRadioPost_HowUrgentTip".Translate().Resolve())) grade = each;
            Widgets.DrawBoxSolid(new Rect(box.x, box.yMax - 3f, box.width, 3f), GradeColour(each));
            x += 96f;
        }
        // Radio 0.197.0 (ML28): whether anybody on the way could read it.
        if (place != null)
        {
            bool closed = CodeBooks.Between(home.Parent, place);
            var pill = new Rect(x + 8f, y, 0f, 24f);
            pill.width = KitRows.Pill(pill.x, y + (24f - KitRows.PillHeight) / 2f, (closed ? "PhobosRadioSeal_PillSealed" : "PhobosRadioSeal_PillPlain").Translate().Resolve(), closed ? PhobosWidgets.Good : Soft);
            TooltipHandler.TipRegion(pill, (closed ? "PhobosRadioSeal_PillSealedTip" : "PhobosRadioSeal_PillPlainTip").Translate(place.LabelCap.Named("PLACE")).Resolve());
        }
        return y + 32f;
    }

    /// <summary>The button that sends something by hand instead (ML13), with why not.</summary>
    static bool BagButton(Rect rect, MapParent far, string? why)
    {
        TooltipHandler.TipRegion(rect, why ?? (SatelliteMail.OwnHome(far) ? "PhobosRadioBag_ButtonHomeTip" : "PhobosRadioBag_ButtonTip").Translate(far.LabelCap.Named("PLACE")).Resolve());
        return Widgets.ButtonText(rect, "PhobosRadioBag_Button".Translate(), active: why == null) && why == null;
    }

    void Pack(SatelliteMailDef def, MapParent far) => Choose(def, thing => Mailbags.PackFor(def, home, far, thing));

    static readonly MailGrade[] GradeSteps = { MailGrade.Routine, MailGrade.Priority, MailGrade.Immediate, MailGrade.Flash };

    /// <summary>Sends it; where its kind sends a thing, the things there are come up to choose from first.</summary>
    void Send(SatelliteMailDef def, MapParent far) => Choose(def, thing => SatelliteMail.Send(def, home, far, thing, grade));

    void Choose(SatelliteMailDef def, Action<Thing?> then)
    {
        if (def.Worker.Choices(home) is not { } choices)
        {
            then(null);
            ReadAll();
            return;
        }
        if (choices.Count == 0) return;
        Find.WindowStack.Add(new FloatMenu(choices.Select(choice => new FloatMenuOption(choice.Label, () =>
        {
            then(choice.Thing);
            ReadAll();
        }, choice.Thing, Color.white)).ToList()));
    }
}

/// <summary>
/// One town in the mail window's list of towns (Radio 0.219.0): the rows of <see cref="Window_RadioMail.TownsList"/>, for the orders and filters of ours and of other
/// mods (<see cref="PhobosLists"/>). Made when the list is read, so an order or a filter asks nothing of the game while it sorts.
/// </summary>
public sealed class MailTownRow
{
    internal int TakesTick = -99999;
    internal string? Figure, NameCut;

    public MailTownRow(Settlement town, float tiles, bool codeBook, bool holds)
    {
        Town = town;
        Name = town.Label;
        Faction = town.Faction?.Name ?? "";
        Tiles = tiles;
        Goodwill = town.Faction?.PlayerGoodwill ?? 0;
        Ally = town.Faction?.PlayerRelationKind == FactionRelationKind.Ally;
        CodeBook = codeBook;
        Holds = holds;
    }

    public Settlement Town { get; }
    public string Name { get; }
    /// <summary>Its faction's name; "" with none.</summary>
    public string Faction { get; }
    /// <summary>How far it is from the home whose desk this is, in tiles.</summary>
    public float Tiles { get; }
    public int Goodwill { get; }
    public bool Ally { get; }
    /// <summary>Whether the home and it share a code book, so that mail between them is sealed.</summary>
    public bool CodeBook { get; }
    /// <summary>Whether it is one of the places that hold the colony's mail on its way.</summary>
    public bool Holds { get; }
    /// <summary>Whether the player has marked it with a star.</summary>
    public bool Starred => MailTowns.Starred(Town);
    /// <summary>When the colony last sent something there, in game ticks; 0 for never.</summary>
    public int WrittenAt => MailTowns.WrittenAt(Town) ?? 0;
    /// <summary>How soon the smallest thing sent there would be answered, in ticks: null while that is not worked out, <see cref="int.MaxValue"/> for never.</summary>
    public int? Takes { get; internal set; }
}
