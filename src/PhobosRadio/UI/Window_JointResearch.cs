using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Research done together with a town (Radio 0.160.0; docs/development/radio-data-links.md, DL58): the towns in reach, who does their research and what each is good at
/// (0.161.0), the project under way with one of them and what it waits for, or the projects to choose from and what each would gain, and every letter that has come. Presentation only:
/// <see cref="JointResearch"/> decides and does, and <see cref="JointJourneys"/> for a round by road or by voice (0.168.0).
/// <para>Cost: nothing while shut. Open, what it shows is read again every 60 ticks; the towns, the projects and what the chosen one would gain every game hour, or
/// when something is chosen.</para>
/// </summary>
public class Window_JointResearch : KitPanel
{
    const int ReadTicks = 60, ListTicks = 2500;
    const float TownsWidth = 270f, TownHeight = 46f, ProjectHeight = 30f, LettersWidth = 230f, LetterHeight = 38f, Gap = 10f;
    static readonly Color Soft = KitColours.Quiet, Paper = new(0.925f, 0.89f, 0.80f), Ink = new(0.15f, 0.13f, 0.11f);
    static readonly Color Ours = new(0.36f, 0.62f, 0.82f), Theirs = new(0.85f, 0.68f, 0.23f);

    /// <summary>The name of the list of towns, as saves and other mods know it (<see cref="PhobosLists"/>). Its rows are <see cref="JointTownRow"/>.</summary>
    public const string TownsList = "PhobosRadio.Joint.Towns";

    readonly Map home;
    List<Settlement> towns = new();
    readonly List<JointTownRow> townRows = new();
    PhobosListBar<JointTownRow>? townsBar;
    int townRowsVersion;
    /// <summary>The towns that asked for somebody to work with on the research net.</summary>
    HashSet<Settlement> wanting = new();
    Settlement? town;
    JointResearcher? person;
    JointPartner? partner;
    List<JointChoice> choices = new();
    ResearchProjectDef? project;
    JointWorkPlan? plan;
    string? refusal;
    string wait = "", sendRefusal = "", packRefusal = "", ways = "", asks = "", helpers = "", call = "";
    JointWayDef sendWay = JointKindDefOf.PhobosRadio_RoundByMail;
    JointLetter? letter;
    int readTick = -99999, listTick = -99999;
    Vector2 townsScroll, projectsScroll, lettersScroll, textScroll;

    public Window_JointResearch(Map home, Settlement? town = null, ResearchProjectDef? project = null)
    {
        this.home = home;
        this.town = town;
        this.project = project;
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(980f, 760f);

    public static void Open(Map home, Settlement? town, ResearchProjectDef? project = null)
    {
        KitWindow.Open(new Window_JointResearch(home, town, project));
    }

    /// <summary>A station's own button, for a home that has no mail yet (Radio 0.168.0).</summary>
    public static Command_Action Button(Map home) => new()
    {
        defaultLabel = "PhobosRadioJoint_Button".Translate(),
        defaultDesc = "PhobosRadioJoint_ButtonTip".Translate(),
        icon = JointResearchDefOf.PhobosRadio_JointPaper.uiIcon,
        action = () => Open(home, null),
    };

    void Read()
    {
        int now = Find.TickManager.TicksGame;
        readTick = now;
        bool lists = now - listTick >= ListTicks || now < listTick;
        if (lists)
        {
            listTick = now;
            towns = JointJourneys.Towns(home).OrderByDescending(each => JointResearch.PartnerOf(each)?.project != null).ThenByDescending(each => JointResearch.PartnerOf(each) != null).ThenBy(each => each.Label).ToList();
        }
        HashSet<Settlement> before = wanting;
        wanting = towns.Where(each => JointNet.CallOf(each) != null).ToHashSet();
        // The rows are made again with the towns, or when another town calls on the research net.
        if (lists || !wanting.SetEquals(before)) ReadTownRows();
        if (town == null || town.Destroyed || !towns.Contains(town)) town = towns.FirstOrDefault();
        partner = town == null ? null : JointResearch.PartnerOf(town);
        person = town == null ? null : JointResearchers.Of(town);
        asks = partner == null ? "" : JointAsks.WaitText(partner);
        helpers = JointResearch.HelpersText(town?.Faction);
        call = JointNet.CallText(town);
        if (letter == null || partner == null || !partner.letters.Contains(letter)) letter = partner?.letters.LastOrDefault();
        if (partner?.project != null)
        {
            wait = Lines(JointInitiative.QuietText(partner), JointResearch.WaitText(partner), JointInitiative.BonusText(partner));
            sendRefusal = JointResearch.SendRefusal(partner) ?? "";
            packRefusal = JointResearch.SendRefusal(partner, JointKindDefOf.PhobosRadio_RoundByRoad) ?? "";
            sendWay = JointResearch.WayNow(partner) ?? JointResearch.UsualWay(town);
            choices.Clear();
            project = partner.project;
        }
        else if (town != null)
        {
            refusal = JointResearch.TownRefusal(home, town);
            string own = partner == null ? "" : JointResearch.ByItselfText(partner);
            wait = partner == null ? "" : Lines(JointInitiative.QuietText(partner), partner.round == null ? own : JointResearch.WaitText(partner), JointInitiative.BonusText(partner));
            if (lists || choices.Count == 0)
            {
                choices = refusal == null ? JointResearch.Choices(home, town) : new List<JointChoice>();
                if (choices.All(choice => choice.Project != project || choice.Refusal != null))
                {
                    // What they asked for on the research net, before anything else (Radio 0.176.0).
                    ResearchProjectDef? wanted = JointNet.CallOf(town)?.wanted;
                    project = (choices.FirstOrDefault(choice => choice.Refusal == null && choice.Project == wanted) ?? choices.FirstOrDefault(choice => choice.Refusal == null))?.Project;
                }
                if (Seen.On) NoteBeyond();
            }
        }
        if (lists) ReadPlan();
    }

    /// <summary>Test row 2218: at a town less advanced than the best, how many projects its list refuses as beyond it, and how many of those are beyond every town there is.</summary>
    void NoteBeyond()
    {
        if (town?.Faction is not { } faction || faction.def.techLevel >= JointResearch.BestInWorld || !Seen.Wants("radio.joint-beyond")) return;
        string beyond = "PhobosRadioJoint_BeyondThem".Translate(town.Label.Named("TOWN")).Resolve();
        List<JointChoice> refused = choices.Where(choice => choice.Refusal == beyond).ToList();
        int nobody = refused.Count(static choice => choice.Project.techLevel > JointResearch.BestInWorld);
        if (nobody > 0 && Seen.On)
            Seen.Note("radio.joint-beyond", null, town.LabelCap + ": " + refused.First(static choice => choice.Project.techLevel > JointResearch.BestInWorld).Project.label, null, new[]
            {
                new KeyValuePair<string, double>("beyondThem", refused.Count), new KeyValuePair<string, double>("beyondAll", nobody),
            });
    }

    static string Lines(params string[] lines) => string.Join("\n", lines.Where(line => line.Length > 0));

    void ReadTownRows()
    {
        townRows.Clear();
        foreach (Settlement each in towns)
        {
            JointPartner? known = JointResearch.PartnerOf(each);
            townRows.Add(new JointTownRow(each, each.Label, JointResearchers.Of(each).Name, SpacePath.Apart(home.Tile, each.Tile), known != null, known?.project != null,
                known?.Trust ?? 0f, wanting.Contains(each), JointFields.Of(each)));
        }
        townRowsVersion++;
        var filters = new List<ListFilter<JointTownRow>>();
        ListViewRule.AddPair(filters, "partner", "PhobosRadioList_GroupPartner".Translate(), "PhobosRadioList_Partner".Translate(), "PhobosRadioList_NotPartner".Translate(), static row => row.Partner);
        ListViewRule.AddPair(filters, "work", "PhobosRadioList_GroupWork".Translate(), "PhobosRadioList_Working".Translate(), "PhobosRadioList_NotWorking".Translate(), static row => row.Working);
        ListViewRule.AddPair(filters, "net", "PhobosRadioList_GroupNet".Translate(), "PhobosRadioList_Calling".Translate(), "PhobosRadioList_NotCalling".Translate(), static row => row.Calling);
        string group = "PhobosRadioList_GroupField".Translate();
        foreach (JointFieldDef field in townRows.SelectMany(static row => row.Fields).Distinct().OrderBy(static field => field.label))
            filters.Add(new ListFilter<JointTownRow>("field", group, field.defName, field.LabelCap, row => row.Fields.Contains(field)));
        TownsBar.SetFilters(filters, "field");
    }

    PhobosListBar<JointTownRow> TownsBar => townsBar ??= new PhobosListBar<JointTownRow>(TownsList, new[]
    {
        // As it always was: work in hand first, then those worked with before, each by name.
        ListOrder<JointTownRow>.Given("usual", "PhobosRadioList_WorkFirst".Translate()),
        new("name", "PhobosRadioList_ByName".Translate(), static (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase)),
        new("nearest", "PhobosRadioList_ByNearest".Translate(), static (a, b) => a.Tiles.CompareTo(b.Tiles)),
        new("trust", "PhobosRadioList_ByTrust".Translate(), static (a, b) => a.Trust.CompareTo(b.Trust), reversedFirst: true),
    }, static (row, looked) => ListViewRule.Matches(looked, row.Name, row.Researcher, row.Town.Faction?.Name), static (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase),
        () => townsScroll = Vector2.zero);

    void ReadPlan()
    {
        plan = town == null || project == null ? null : JointResearch.Plan(project, home, town);
        ways = town == null || project == null ? "" : JointJourneys.WaysText(partner, home, town, project);
    }

    void ReadAll()
    {
        listTick = -99999;
        choices.Clear();
        Read();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (!WorldPlaces.PlayersPlace(home) || !Find.Maps.Contains(home)) { Close(); return; }
        Draw(whole);
    }

    /// <summary>Its title line also holds the papers and research net buttons, so it draws it itself.</summary>
    void Draw(Rect inRect)
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= ReadTicks || now < readTick) Read();
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "PhobosRadioJoint_Title".Translate());
        var papers = new Rect(inRect.xMax - 190f, inRect.y, 150f, 30f);
        TooltipHandler.TipRegion(papers, "PhobosRadioPapers_GizmoDesc".Translate());
        if (Widgets.ButtonText(papers, "PhobosRadioPapers_Gizmo".Translate())) Window_PapersAndFolders.Open(home);
        if (JointNet.Offered(home))
        {
            var net = new Rect(papers.x - 156f, inRect.y, 150f, 30f);
            TooltipHandler.TipRegion(net, "PhobosRadioResearchNet_ButtonTip".Translate());
            if (Widgets.ButtonText(net, "PhobosRadioResearchNet_Button".Translate())) Window_ResearchNet.Open(home);
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 36f), "PhobosRadioJoint_Intro".Translate());
        var body = new Rect(inRect.x, inRect.y + 74f, inRect.width, inRect.height - 74f - CloseButSize.y - 8f);
        Towns(new Rect(body.x, body.y, TownsWidth, body.height));
        var right = new Rect(body.x + TownsWidth + Gap, body.y, body.width - TownsWidth - Gap, body.height);
        if (town == null || person == null) return;
        float y = Person(right);
        bool owed = partner?.ask != null && asks.Length > 0;
        if (owed) y = Asked(new Rect(right.x, y, right.width, 0f), partner!);
        float letters = Mathf.Max(190f, right.height * (owed ? 0.34f : 0.42f));
        var middle = new Rect(right.x, y, right.width, right.yMax - letters - Gap - y);
        if (partner?.project != null) UnderWay(middle, partner, partner.project);
        else Projects(middle);
        Letters(new Rect(right.x, right.yMax - letters, right.width, letters));
    }

    void Towns(Rect rect)
    {
        Widgets.BeginGroup(rect);
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioJoint_SectionTowns".Translate(), towns.Count.ToString());
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        if (towns.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioJoint_NoTowns".Translate());
            Widgets.EndGroup();
            return;
        }
        PhobosListBar<JointTownRow> bar = TownsBar;
        bar.Refresh(townRows, townRowsVersion);
        IReadOnlyList<JointTownRow> shown = bar.Shown;
        outer.yMin += bar.Draw(new Rect(0f, y, rect.width, 0f));
        if (shown.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
            Widgets.EndGroup();
            return;
        }
        var view = new Rect(0f, 0f, rect.width - 16f, shown.Count * TownHeight);
        Widgets.BeginScrollView(outer, ref townsScroll, view);
        int first = Mathf.Max(0, (int)(townsScroll.y / TownHeight)), last = Mathf.Min(shown.Count - 1, (int)((townsScroll.y + outer.height) / TownHeight));
        for (int i = first; i <= last; i++)
        {
            Settlement each = shown[i].Town;
            var row = new Rect(0f, i * TownHeight, view.width, TownHeight - 3f);
            JointPartner? known = JointResearch.PartnerOf(each);
            if (each == town) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            KitRows.Edge(row, known?.project != null ? PhobosWidgets.Good : known != null ? Theirs : PhobosWidgets.Off);
            if (each.Faction?.def.FactionIcon is { } icon)
            {
                GUI.color = each.Faction.Color;
                GUI.DrawTexture(new Rect(8f, row.y + 11f, 20f, 20f), icon);
                GUI.color = Color.white;
            }
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(34f, row.y + 2f, row.width - 76f, 22f), each.Label.Truncate(row.width - 78f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(34f, row.y + 23f, row.width - 40f, 18f), JointResearchers.Of(each).Name.Truncate(row.width - 42f));
            if (wanting.Contains(each))
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, Theirs)) Widgets.Label(new Rect(row.xMax - 124f, row.y + 23f, 120f, 18f), "PhobosRadioResearchNet_Tag".Translate());
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, each.Faction?.PlayerRelationKind.GetColor() ?? Color.white))
                Widgets.Label(new Rect(row.xMax - 44f, row.y + 4f, 40f, 18f), (each.Faction?.PlayerGoodwill ?? 0).ToStringWithSign());
            if (!Widgets.ButtonInvisible(row)) continue;
            town = each;
            letter = null;
            project = null;
            ReadAll();
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    /// <summary>Who they are, and how well they know the colony.</summary>
    float Person(Rect rect)
    {
        var card = new Rect(rect.x, rect.y, rect.width, 84f);
        Widgets.DrawBoxSolid(card, new Color(1f, 1f, 1f, 0.04f));
        KitRows.Edge(card, Theirs);
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft)) Widgets.Label(new Rect(card.x + 14f, card.y + 4f, card.width - 250f, 30f), person!.Name.Truncate(card.width - 252f));
        bool elder = JointJourneys.NoRadio(town);
        NamedArgument manner = (person.Manner?.label ?? "").Named("MANNER"), place = town!.Label.Named("TOWN"), faction = (town.Faction?.Name ?? "").Named("FACTION");
        string who = (elder ? "PhobosRadioJoint_WhoElder".Translate(manner, place, faction) : "PhobosRadioJoint_Who".Translate(manner, place, faction, QslCalls.Of(town).Named("CALL"))).Resolve();
        if (elder) TooltipHandler.TipRegion(new Rect(card.x, card.y, card.width - 240f, 56f), "PhobosRadioJoint_ElderTip".Translate(town.Label.Named("TOWN"), JointResearch.Figures.voiceMostWork.ToString("N0").Named("MOST")));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(card.x + 14f, card.y + 36f, card.width - 250f, 20f), who.Truncate(card.width - 252f));
        Fields(new Rect(card.x + 14f, card.y + 58f, card.width - 24f, 22f), town);
        float trust = partner?.Trust ?? 0f;
        var known = new Rect(card.xMax - 226f, card.y + 8f, 216f, 46f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight)) Widgets.Label(new Rect(known.x, known.y, known.width, 20f), JointResearch.TrustText(trust));
        KitRows.ThinBar(new Rect(known.x + 60f, known.y + 26f, known.width - 60f, 6f), trust, Theirs);
        TooltipHandler.TipRegion(known, "PhobosRadioJoint_TrustTip".Translate(JointWorkRule.Share(trust, JointResearch.Figures).ToString("P0").Named("SHARE"),
            JointWorkRule.Share(1, JointResearch.Figures).ToString("P0").Named("MOST"), JointWorkRule.Extra(true, false, JointResearch.Figures).ToString("P0").Named("FIELD"),
            (JointWorkRule.Extra(true, true, JointResearch.Figures) - JointWorkRule.Extra(true, false, JointResearch.Figures)).ToString("P0").Named("INTEREST"), (partner?.finished ?? 0).Named("FINISHED"), (partner?.rounds ?? 0).Named("ROUNDS"))
            + (helpers.Length > 0 ? "\n\n" + helpers : ""));
        return card.yMax + 8f;
    }

    /// <summary>What they have asked for, how far it is, and the two other answers to it.</summary>
    float Asked(Rect rect, JointPartner with)
    {
        const float Buttons = 160f;
        JointAsk ask = with.ask!;
        bool instead = JointAsks.CanInstead(with), offered = ask.offered, free = JointAsks.FreeToRefuse(with), check = JointInitiative.IsCheck(ask);
        float wide = rect.width - Buttons - 34f, high;
        using (new TextBlock(GameFont.Small)) high = Text.CalcHeight(asks, wide);
        var card = new Rect(rect.x, rect.y, rect.width, Mathf.Max(instead || offered ? 66f : 40f, high + 24f));
        Widgets.DrawBoxSolid(card, new Color(1f, 1f, 1f, 0.04f));
        KitRows.Edge(card, with.Owes ? PhobosWidgets.Caution : Theirs);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(card.x + 14f, card.y + 6f, wide, high), asks);
        KitRows.ThinBar(new Rect(card.x + 14f, card.y + high + 11f, wide, 5f), ask.Part, Theirs);
        TooltipHandler.TipRegion(new Rect(card.x, card.y, wide + 14f, card.height), (offered ? check ? "PhobosRadioJoint_CheckTip" : "PhobosRadioJoint_OfferTip"
            : with.Owes ? "PhobosRadioJoint_AskHoldsTip" : ask.first ? "PhobosRadioJoint_FavourTip" : "PhobosRadioJoint_AskPatientTip").Translate(with.researcher.Named("RESEARCHER")));
        var no = new Rect(card.xMax - Buttons - 8f, card.yMax - 34f, Buttons, 28f);
        TooltipHandler.TipRegion(no, check ? "PhobosRadioJoint_CheckNoTip".Translate() : free ? "PhobosRadioJoint_OfferNoTip".Translate()
            : "PhobosRadioJoint_RefuseTip".Translate(RadioRulesDef.Current.jointAskRefusedGoodwill.Named("GOODWILL")));
        if (Widgets.ButtonText(no, (check ? "PhobosRadioJoint_CheckNo" : free ? "PhobosRadioJoint_OfferNo" : "PhobosRadioJoint_Refuse").Translate()))
        {
            if (free)
            {
                JointAsks.Refuse(with);
                ReadAll();
                return card.yMax + 8f;
            }
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioJoint_RefuseSure".Translate(with.researcher.Named("RESEARCHER"), RadioRulesDef.Current.jointAskRefusedGoodwill.Named("GOODWILL")), () =>
            {
                JointAsks.Refuse(with);
                ReadAll();
            }, destructive: true));
        }
        if (offered)
        {
            if (Widgets.ButtonText(new Rect(no.x, card.y + 4f, Buttons, 28f), (check ? "PhobosRadioJoint_CheckYes" : "PhobosRadioJoint_OfferYes").Translate()))
            {
                JointInitiative.Accept(with);
                ReadAll();
            }
        }
        else if (instead)
        {
            var bench = new Rect(no.x, card.y + 4f, Buttons, 28f);
            TooltipHandler.TipRegion(bench, "PhobosRadioJoint_InsteadTip".Translate(JointResearch.HoursText(with.HomeMap, with.lastAbout, ask.points * (1f - ask.Part)).Named("HOURS")));
            if (Widgets.ButtonText(bench, "PhobosRadioJoint_Instead".Translate()))
            {
                JointAsks.Instead(with);
                ReadAll();
            }
        }
        return card.yMax + 8f;
    }

    /// <summary>What the town is good at, the field it is taken up with now in the warm colour.</summary>
    static void Fields(Rect rect, Settlement of)
    {
        JointFieldDef? interest = JointFields.InterestOf(of);
        float x = rect.x;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft))
        {
            string lead = "PhobosRadioJoint_GoodAtLead".Translate().Resolve();
            Widgets.Label(new Rect(x, rect.y, rect.width, rect.height), lead);
            x += Text.CalcSize(lead).x + 8f;
        }
        foreach (JointFieldDef field in JointFields.Of(of))
        {
            using var block = new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, field == interest ? Theirs : Color.white);
            string name = field.LabelCap;
            float wide = Text.CalcSize(name).x + 24f;
            if (x + wide > rect.xMax) break;
            var spot = new Rect(x, rect.y, wide, rect.height);
            Icon(new Rect(x, rect.y + 2f, 18f, 18f), field, 1f);
            Widgets.Label(new Rect(x + 22f, rect.y, wide - 20f, rect.height), name);
            TooltipHandler.TipRegion(spot, field.description + (field == interest ? "\n\n" + "PhobosRadioJoint_InterestTip".Translate().Resolve() : ""));
            x += wide + 12f;
        }
    }

    static void Icon(Rect rect, JointFieldDef? field, float strength)
    {
        if (field?.Icon is not { } icon) return;
        Color was = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, strength);
        GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
        GUI.color = was;
    }

    void Projects(Rect rect)
    {
        Widgets.BeginGroup(rect);
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioJoint_SectionProjects".Translate(), choices.Count.ToString());
        if (wait.Length > 0)
        {
            // What they asked for, going by itself: by road only when the player says so, and then it can be called off.
            bool packs = partner != null && JointResearch.ByItself(partner), stops = partner != null && partner.round is { Own: true } && JointJourneys.CanCallOff(partner);
            float beside = packs || stops ? 152f : 0f, high = PhobosWidgets.WrappedLine(6f, y, rect.width - 12f - beside, wait);
            var button = new Rect(rect.width - 148f, y, 144f, 30f);
            if (packs)
            {
                TooltipHandler.TipRegion(button, "PhobosRadioJoint_OwnPackTip".Translate(partner!.townName.Named("TOWN")));
                if (Widgets.ButtonText(button, "PhobosRadioJoint_Pack".Translate()))
                {
                    JointResearch.PackByItself(partner);
                    ReadAll();
                }
            }
            else if (stops)
            {
                TooltipHandler.TipRegion(button, "PhobosRadioJoint_OwnCallOffTip".Translate());
                if (Widgets.ButtonText(button, "PhobosRadioJoint_CallOff".Translate()))
                {
                    JointJourneys.CallOff(partner!);
                    ReadAll();
                }
            }
            y += Mathf.Max(high, beside > 0f ? 32f : 0f) + 4f;
        }
        if (partner is { held: >= 1f }) y += PhobosWidgets.WrappedLine(6f, y, rect.width - 12f, "PhobosRadioJoint_Held".Translate(partner.held.ToString("N0").Named("POINTS")).Resolve()) + 4f;
        if (call.Length > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Theirs)) y += PhobosWidgets.WrappedLine(6f, y, rect.width - 12f, call) + 4f;
        if (refusal != null || choices.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, PhobosWidgets.Caution))
                Widgets.Label(new Rect(6f, y, rect.width - 12f, rect.height - y), refusal ?? "PhobosRadioJoint_NoProjects".Translate().Resolve());
            Widgets.EndGroup();
            return;
        }
        const float Foot = 62f;
        var outer = new Rect(0f, y, rect.width, rect.height - y - Foot);
        var view = new Rect(0f, 0f, rect.width - 16f, choices.Count * ProjectHeight);
        Widgets.BeginScrollView(outer, ref projectsScroll, view);
        int first = Mathf.Max(0, (int)(projectsScroll.y / ProjectHeight)), last = Mathf.Min(choices.Count - 1, (int)((projectsScroll.y + outer.height) / ProjectHeight));
        for (int i = first; i <= last; i++)
        {
            JointChoice choice = choices[i];
            var row = new Rect(0f, i * ProjectHeight, view.width, ProjectHeight - 2f);
            if (choice.Project == project) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            if (choice.GoodAt && choice.Refusal == null) KitRows.Edge(row, Theirs);
            Icon(new Rect(8f, row.y + 4f, 20f, 20f), choice.Field, choice.GoodAt ? 1f : 0.35f);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, choice.Refusal == null ? Color.white : PhobosWidgets.Off))
                Widgets.Label(new Rect(34f, row.y, row.width * 0.5f - 26f, row.height), choice.Project.LabelCap.ToString().Truncate(row.width * 0.5f - 30f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, Soft))
                Widgets.Label(new Rect(row.width * 0.5f + 8f, row.y, row.width * 0.5f - 16f, row.height), (choice.Refusal ?? CostText(choice.Project)).Truncate(row.width * 0.5f - 18f));
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, (choice.Refusal ?? choice.Project.description) + "\n\n" + FieldText(choice));
            if (!Widgets.ButtonInvisible(row) || choice.Refusal != null) continue;
            project = choice.Project;
            ReadPlan();
        }
        Widgets.EndScrollView();
        if (project != null)
        {
            var foot = new Rect(0f, rect.height - Foot + 6f, rect.width, Foot - 6f);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(6f, foot.y, rect.width - 180f, foot.height), PlanText(project));
            TooltipHandler.TipRegion(new Rect(6f, foot.y, rect.width - 180f, foot.height), ways);
            if (Widgets.ButtonText(new Rect(foot.xMax - 162f, foot.y + 10f, 160f, 34f), "PhobosRadioJoint_Start".Translate()))
            {
                JointResearch.Start(project, home, town!);
                ReadAll();
            }
        }
        Widgets.EndGroup();
    }

    string FieldText(JointChoice choice) => (choice.Field == null ? "PhobosRadioJoint_FieldNone".Translate().Resolve()
        : (choice.GoodAt ? "PhobosRadioJoint_FieldGood" : "PhobosRadioJoint_FieldOther").Translate(choice.Field.label.Named("FIELD"), person!.Name.Named("RESEARCHER"),
            JointFields.ExtraFor(town, choice.Project).ToString("P0").Named("EXTRA")).Resolve()) + StretchText(choice.Project);

    /// <summary>For a project above every town in the world: that this researcher stretches to help, and for how much less (Radio 0.382.0).</summary>
    string StretchText(ResearchProjectDef of) => JointResearch.StretchOf(town, of) is var part && part < 1f
        ? "\n\n" + "PhobosRadioJoint_Stretches".Translate(person!.Name.Named("RESEARCHER"), part.ToString("P0").Named("PART")).Resolve() : "";

    static string CostText(ResearchProjectDef project) =>
        "PhobosRadioJoint_Cost".Translate(Find.ResearchManager.GetProgress(project).ToString("N0").Named("DONE"), project.Cost.ToString("N0").Named("COST")).Resolve();

    /// <summary>What a project would gain, said before it is begun.</summary>
    string PlanText(ResearchProjectDef of)
    {
        if (plan is not { } would) return "PhobosRadioJoint_PlanNobody".Translate(of.label.Named("PROJECT")).Resolve();
        if (would.Rounds == 0) return "PhobosRadioJoint_PlanNone".Translate(of.label.Named("PROJECT")).Resolve();
        string Days(double hours) => ((int)(hours * GenDate.TicksPerHour)).ToStringTicksToPeriod();
        return "PhobosRadioJoint_Plan".Translate(of.label.Named("PROJECT"), Days(would.HoursAlone).Named("ALONE"), Days(would.HoursTogether).Named("TOGETHER"),
            would.Rounds.Named("ROUNDS"), would.PartnerPoints.ToString("N0").Named("POINTS"), RadioRulesDef.Current.jointBenchHoursADay.ToString("0.#").Named("HOURS")).Resolve();
    }

    void UnderWay(Rect rect, JointPartner with, ResearchProjectDef on)
    {
        Widgets.BeginGroup(rect);
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioJoint_SectionUnderWay".Translate(on.LabelCap.Named("PROJECT")));
        float progress = Find.ResearchManager.GetProgress(on), cost = Mathf.Max(1f, on.Cost);
        // Two colours on one bar: the colony's own, and what the town has added.
        var bar = new Rect(6f, y + 4f, rect.width - 12f, 14f);
        Widgets.DrawBoxSolid(bar, new Color(0f, 0f, 0f, 0.35f));
        float own = Mathf.Clamp01((progress - with.given) / cost), theirs = Mathf.Clamp01(with.given / cost);
        Widgets.DrawBoxSolid(new Rect(bar.x, bar.y, bar.width * own, bar.height), Ours);
        Widgets.DrawBoxSolid(new Rect(bar.x + bar.width * own, bar.y, bar.width * theirs, bar.height), Theirs);
        TooltipHandler.TipRegion(bar, "PhobosRadioJoint_BarTip".Translate((progress - with.given).ToString("N0").Named("OURS"), with.given.ToString("N0").Named("THEIRS"), cost.ToString("N0").Named("COST")));
        y = bar.yMax + 6f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
            Widgets.Label(new Rect(6f, y, rect.width - 12f, 20f), "PhobosRadioJoint_BarTip".Translate((progress - with.given).ToString("N0").Named("OURS"), with.given.ToString("N0").Named("THEIRS"), cost.ToString("N0").Named("COST")));
        y += 24f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            float high = Text.CalcHeight(wait, rect.width - 12f);
            Widgets.Label(new Rect(6f, y, rect.width - 12f, high), wait);
            y += high + 4f;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
        {
            JointWayDef usual = JointResearch.UsualWay(town);
            NamedArgument work = with.work.ToString("N0").Named("WORK"), least = JointResearch.LeastWork(on, usual).ToString("N0").Named("LEAST");
            string gathered = (usual.Worker.MostWork == null
                ? "PhobosRadioJoint_Gathered".Translate(work, RadioData.Size(JointWorkRule.Kilobytes(JointResearch.NextWork(with, usual), JointResearch.Figures) * 8000.0).Named("SIZE"), least)
                : "PhobosRadioJoint_GatheredVoice".Translate(work, least, JointResearch.Figures.voiceMostWork.ToString("N0").Named("MOST"))).Resolve();
            Widgets.Label(new Rect(6f, y, rect.width - 12f, 20f), gathered);
            y += 20f;
            float way = Text.CalcHeight(ways, rect.width - 12f);
            Widgets.Label(new Rect(6f, y, rect.width - 12f, way), ways);
            TooltipHandler.TipRegion(new Rect(6f, y, rect.width - 12f, way), PlanText(on));
            y += way;
            if (with.held >= 1f)
            {
                Widgets.Label(new Rect(6f, y, rect.width - 12f, 20f), "PhobosRadioJoint_Held".Translate(with.held.ToString("N0").Named("POINTS")));
                y += 20f;
            }
            float plans = Text.CalcHeight(PlanText(on), rect.width - 12f);
            if (y + plans < rect.height - 40f) Widgets.Label(new Rect(6f, y, rect.width - 12f, plans), PlanText(on));
        }
        const float Wide = 144f, Step = Wide + 6f;
        float foot = rect.height - 34f;
        bool itself = with.sendsItself;
        Widgets.CheckboxLabeled(new Rect(6f, foot + 4f, rect.width - 3f * Step - 12f, 24f), "PhobosRadioJoint_SendsItself".Translate(), ref itself);
        TooltipHandler.TipRegion(new Rect(6f, foot, rect.width - 3f * Step - 12f, 30f), "PhobosRadioJoint_SendsItselfTip".Translate());
        if (itself != with.sendsItself) JointResearch.SetSendsItself(with, itself);
        var pack = new Rect(rect.width - 2f * Step, foot, Wide, 32f);
        if (JointJourneys.CanCallOff(with))
        {
            TooltipHandler.TipRegion(pack, "PhobosRadioJoint_CallOffTip".Translate());
            if (Widgets.ButtonText(pack, "PhobosRadioJoint_CallOff".Translate()))
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioJoint_CallOffSure".Translate(with.researcher.Named("RESEARCHER")), () =>
                {
                    JointJourneys.CallOff(with);
                    ReadAll();
                }, destructive: true));
        }
        else
        {
            SendButton(new Rect(rect.width - 3f * Step, foot, Wide, 32f), "PhobosRadioJoint_SendNow".Translate(), sendRefusal,
                sendWay.Worker.SendTip(with.researcher, with.townName), with, sendWay);
            // Ways that another mod adds and that are the player's to choose stand in a menu with the case for the road.
            if (ChosenWays.Count > 1) OtherWays(pack, with);
            else SendButton(pack, "PhobosRadioJoint_Pack".Translate(), packRefusal, JointKindDefOf.PhobosRadio_RoundByRoad.Worker.SendTip(with.researcher, with.townName), with, JointKindDefOf.PhobosRadio_RoundByRoad);
        }
        var leave = new Rect(rect.width - Step, foot, Wide, 32f);
        TooltipHandler.TipRegion(leave, "PhobosRadioJoint_LetGoTip".Translate());
        if (Widgets.ButtonText(leave, "PhobosRadioJoint_LetGoButton".Translate()))
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioJoint_LetGoSure".Translate(on.label.Named("PROJECT"), with.researcher.Named("RESEARCHER")), () =>
            {
                JointResearch.LetGo(with);
                ReadAll();
            }, destructive: true));
        Widgets.EndGroup();
    }

    static List<JointWayDef>? chosenWays;
    /// <summary>The ways a round never goes by itself, which the player chooses.</summary>
    static List<JointWayDef> ChosenWays => chosenWays ??= JointWayDef.InOrder.Where(static way => !way.byItself).ToList();

    void OtherWays(Rect rect, JointPartner with)
    {
        if (!Widgets.ButtonText(rect, "PhobosRadioJoint_OtherWays".Translate())) return;
        Find.WindowStack.Add(new FloatMenu(ChosenWays.Select(way => JointResearch.SendRefusal(with, way) is { } why
            ? new FloatMenuOption(way.LabelCap + ": " + why, null)
            : new FloatMenuOption(way.LabelCap, () =>
            {
                JointResearch.Send(with, way);
                ReadAll();
            })).ToList()));
    }

    void SendButton(Rect rect, string label, string refusal, string tip, JointPartner with, JointWayDef way)
    {
        TooltipHandler.TipRegion(rect, refusal.Length > 0 ? refusal : tip);
        if (!Widgets.ButtonText(rect, label, active: refusal.Length == 0) || refusal.Length > 0) return;
        JointResearch.Send(with, way);
        ReadAll();
    }

    void Letters(Rect rect)
    {
        Widgets.BeginGroup(rect);
        int count = partner?.letters.Count ?? 0;
        float y = KitRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, "PhobosRadioJoint_SectionLetters".Translate(person!.Name.Named("RESEARCHER")), count.ToString());
        if (partner == null || count == 0 || letter == null)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(6f, y + 4f, rect.width - 12f, 40f), "PhobosRadioJoint_NoLetters".Translate());
            Widgets.EndGroup();
            return;
        }
        var outer = new Rect(0f, y, LettersWidth, rect.height - y);
        var view = new Rect(0f, 0f, LettersWidth - 16f, count * LetterHeight);
        Widgets.BeginScrollView(outer, ref lettersScroll, view);
        for (int i = 0; i < count; i++)
        {
            // The newest first.
            JointLetter each = partner.letters[count - 1 - i];
            var row = new Rect(0f, i * LetterHeight, view.width, LetterHeight - 2f);
            if (each == letter) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(6f, row.y + 1f, row.width - 8f, 20f), each.about.Truncate(row.width - 10f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
                Widgets.Label(new Rect(6f, row.y + 19f, row.width - 8f, 18f), GenDate.DateShortStringAt(each.at, Find.WorldGrid.LongLatOf(home.Tile)));
            if (!Widgets.ButtonInvisible(row)) continue;
            letter = each;
            textScroll = Vector2.zero;
        }
        Widgets.EndScrollView();
        // The letter itself, on paper, signed.
        var sheet = new Rect(LettersWidth + 6f, y, rect.width - LettersWidth - 6f, rect.height - y);
        Widgets.DrawBoxSolid(sheet, Paper);
        var inside = sheet.ContractedBy(12f, 8f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Ink))
        {
            float high = Text.CalcHeight(letter.text, inside.width - 18f);
            var page = new Rect(0f, 0f, inside.width - 18f, high + 40f);
            Widgets.BeginScrollView(inside, ref textScroll, page);
            GUI.color = Ink;
            Widgets.Label(new Rect(0f, 0f, page.width, high), letter.text);
            PenSignature.Draw(new Rect(page.width - 130f, high + 4f, 120f, 30f), partner.researcher, Ink);
            Widgets.EndScrollView();
        }
        Widgets.EndGroup();
    }
}

/// <summary>
/// One town in the joint research window's list (<see cref="Window_JointResearch.TownsList"/>). Public so that another mod can add an order or a filter to that list
/// (<see cref="PhobosLists"/>); its figures are read once, when the list is.
/// </summary>
public sealed class JointTownRow
{
    public JointTownRow(Settlement town, string name, string researcher, float tiles, bool partner, bool working, float trust, bool calling, IReadOnlyList<JointFieldDef> fields) =>
        (Town, Name, Researcher, Tiles, Partner, Working, Trust, Calling, Fields) = (town, name, researcher, tiles, partner, working, trust, calling, fields);

    /// <summary>The town.</summary>
    public Settlement Town { get; }

    /// <summary>Its name.</summary>
    public string Name { get; }

    /// <summary>Who does its research.</summary>
    public string Researcher { get; }

    /// <summary>How far it is from the home, in world tiles.</summary>
    public float Tiles { get; }

    /// <summary>Whether you have worked with it before.</summary>
    public bool Partner { get; }

    /// <summary>Whether a project is under way with it now.</summary>
    public bool Working { get; }

    /// <summary>How far its researcher trusts you, from 0 to 1; 0 before any work together.</summary>
    public float Trust { get; }

    /// <summary>Whether it is asking for somebody on the research net.</summary>
    public bool Calling { get; }

    /// <summary>The fields it is good at.</summary>
    public IReadOnlyList<JointFieldDef> Fields { get; }
}
