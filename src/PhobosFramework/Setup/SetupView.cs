using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Setup;

/// <summary>
/// The setup's steps and what each shows, drawn with the UI kit (Framework 0.362.0; moved here from the wizard's window in 0.682.0, the
/// welcome kit, so the main menu's window and the new colony's page draw the same questions from the same code and there is no second set
/// to keep current). The steps list on the left, then the step: a welcome, what we found (a card per mod of ours, a line per tie-in), the
/// play style, a step per topic, and a review. A new colony's page leaves out the welcome and the cards, opens on its own word, and greys
/// what needs a restart, which cannot happen part way through starting a colony. Presentation only: every change goes through
/// <see cref="SetupSession"/>.
/// </summary>
public sealed class SetupView
{
    const float StepListWidth = 210f;
    const float ColumnGap = 16f;
    const float PictureWidth = 220f;
    const float GuideButtonWidth = 240f;
    const float Gap = 10f;
    const float QuestionGap = 22f;
    const float SettingRowHeight = 28f;

    const string Welcome = "welcome";
    const string ColonyIntro = "colony";
    const string Found = "found";
    const string StyleStep = "style";
    const string Review = "review";
    const string TopicPrefix = "topic:";

    static (string Label, string Description) StyleWords(string style) => style switch
    {
        SetupRule.Gentle => ("PhobosFramework_SetupStyleGentle".Translate(), "PhobosFramework_SetupStyleGentleDesc".Translate()),
        SetupRule.Harsh => ("PhobosFramework_SetupStyleHarsh".Translate(), "PhobosFramework_SetupStyleHarshDesc".Translate()),
        _ => ("PhobosFramework_SetupStyleStandard".Translate(), "PhobosFramework_SetupStyleStandardDesc".Translate()),
    };

    static string RiskWords(string risk) => risk switch
    {
        "high" => "PhobosFramework_SetupRiskHigh".Translate(),
        "moderate" => "PhobosFramework_SetupRiskModerate".Translate(),
        _ => "PhobosFramework_SetupRiskLow".Translate(),
    };

    public readonly SetupSession Session;
    /// <summary>Drawn in a new colony's steps (<see cref="Page_PhobosColonySetup"/>) rather than the main menu's window.</summary>
    public readonly bool ForColony;
    readonly KitScroll stepScroll = new();
    readonly KitScroll contentScroll = new();
    readonly HashSet<string> detailsShown = new();
    readonly HashSet<string> tieInGroupsOpen = new();
    /// <summary>The cards whose What it does list is open (Framework 0.681.0), by defName; shut to start, as the tie-ins are.</summary>
    readonly HashSet<string> featuresOpen = new();
    string current;
    int lastIndex;

    public SetupView(SetupSession session, bool forColony = false)
    {
        Session = session;
        ForColony = forColony;
        current = forColony ? ColonyIntro : Welcome;
    }

    /// <summary>The steps as they stand: the topics come and go as answers open and close pathways.</summary>
    public List<(string Key, string Label)> Steps()
    {
        var steps = new List<(string, string)>();
        if (ForColony) steps.Add((ColonyIntro, "PhobosFramework_ColonySetupStepIntro".Translate().ToString()));
        else
        {
            steps.Add((Welcome, "PhobosFramework_SetupStepWelcome".Translate().ToString()));
            if (Session.Cards.Count > 0 || Session.TieIns.Count > 0) steps.Add((Found, "PhobosFramework_SetupStepFound".Translate().ToString()));
        }
        if (Session.AsksStyle) steps.Add((StyleStep, "PhobosFramework_SetupStepStyle".Translate().ToString()));
        foreach ((PhobosSetupTopicDef topic, _) in Session.Topics()) steps.Add((TopicPrefix + topic.defName, topic.LabelCap.ToString()));
        steps.Add((Review, "PhobosFramework_SetupStepReview".Translate().ToString()));
        return steps;
    }

    /// <summary>Where the step shown is in <see cref="Steps"/>, and how many there are.</summary>
    public (int At, int Count) Place()
    {
        List<(string Key, string Label)> steps = Steps();
        return (IndexOf(steps), steps.Count);
    }

    public bool OnFirst => Place().At == 0;
    public bool OnLast => Place() is var (at, count) && at >= count - 1;

    int IndexOf(List<(string Key, string Label)> steps)
    {
        int at = steps.FindIndex(s => s.Key == current);
        if (at < 0)
        {
            // Its topic has left the pathway: stay at the same place in the list.
            at = Mathf.Clamp(lastIndex, 0, steps.Count - 1);
            current = steps[at].Key;
        }
        lastIndex = at;
        return at;
    }

    /// <summary>Shows the step at <paramref name="index"/>, as a click on the step list does.</summary>
    public void GoTo(int index)
    {
        List<(string Key, string Label)> steps = Steps();
        index = Mathf.Clamp(index, 0, steps.Count - 1);
        current = steps[index].Key;
        lastIndex = index;
        contentScroll.ToTop();
        SoundDefOf.Click.PlayOneShotOnCamera();
    }

    public void Next() => GoTo(Place().At + 1);
    public void Back() => GoTo(Place().At - 1);

    /// <summary>The steps down the left of <paramref name="rect"/> and the step shown beside them.</summary>
    public void Draw(Rect rect)
    {
        List<(string Key, string Label)> steps = Steps();
        int at = IndexOf(steps);
        int clicked = KitSteps.List(new Rect(rect.x, rect.y, StepListWidth, rect.height), steps.Select(s => s.Label).ToList(), at, stepScroll);
        if (clicked >= 0) GoTo(clicked);
        DrawContent(new Rect(rect.x + StepListWidth + ColumnGap, rect.y, rect.width - StepListWidth - ColumnGap, rect.height));
    }

    void DrawContent(Rect rect)
    {
        Rect view = contentScroll.Begin(rect);
        float y = 0f;
        float width = view.width - 4f;
        if (current == Welcome) y = DrawWelcome(width, y);
        else if (current == ColonyIntro) y = DrawColonyIntro(width, y);
        else if (current == Found) y = DrawFound(width, y);
        else if (current == StyleStep) y = DrawStyle(width, y);
        else if (current == Review) y = DrawReview(width, y);
        else if (Session.Topics().FirstOrDefault(t => TopicPrefix + t.Topic.defName == current) is { Topic: not null } topic)
            y = DrawTopic(width, y, topic.Topic, topic.Questions);
        contentScroll.End(y + Gap);
    }

    static float Label(float x, float y, float width, string text, GameFont font = GameFont.Small)
    {
        using (new TextBlock(font, TextAnchor.UpperLeft))
        {
            float height = Text.CalcHeight(text, width);
            Widgets.Label(new Rect(x, y, width, height), text);
            return y + height;
        }
    }

    static float Heading(float width, float y, string text) => KitText.Title(new Rect(0f, y, width, KitText.TitleHeight), text).y;

    float DrawWelcome(float width, float y)
    {
        y = Heading(width, y, "PhobosFramework_SetupWelcomeTitle".Translate());
        string text = Session.Everything ? "PhobosFramework_SetupWelcomeEverything".Translate()
            : Session.FirstTime ? "PhobosFramework_SetupWelcome".Translate() : "PhobosFramework_SetupWelcomeAgain".Translate();
        y = Label(0f, y, width, text) + Gap;
        y += KitText.Quiet(new Rect(0f, y, width, 40f), "PhobosFramework_SetupModsFound".Translate(Session.ModCount.Named("COUNT"), Session.OurModCount.Named("OURS"),
            SetupWizard.TieIns().Count.Named("TIEINS")));
        return y;
    }

    /// <summary>A new colony's first step: what these settings are, and that they hold for every colony, not this one alone.</summary>
    float DrawColonyIntro(float width, float y)
    {
        y = Heading(width, y, "PhobosFramework_ColonySetupIntroTitle".Translate());
        y = Label(0f, y, width, "PhobosFramework_ColonySetupIntro".Translate()) + Gap;
        y += KitText.Quiet(new Rect(0f, y, width, 60f), "PhobosFramework_ColonySetupIntroQuiet".Translate());
        return y;
    }

    float DrawFound(float width, float y)
    {
        y = Heading(width, y, "PhobosFramework_SetupFoundTitle".Translate());
        if (Session.Cards.Count > 0)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosFramework_SetupFoundOurs".Translate(), Session.Cards.Count.ToString());
            foreach (PhobosSetupPageDef card in Session.Cards) y = DrawCard(width, y, card) + Gap;
        }
        if (Session.TieIns.Count > 0)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosFramework_SetupFoundTieIns".Translate(), Session.TieIns.Count.ToString());
            y += KitText.Quiet(new Rect(0f, y, width, 40f), "PhobosFramework_SetupFoundTieInsText".Translate()) + 4f;
            int row = 0;
            foreach (IGrouping<string, PhobosTieInDef> group in Session.TieIns.GroupBy(t => t.modContentPack?.Name ?? ""))
            {
                bool open = tieInGroupsOpen.Contains(group.Key);
                var bar = new Rect(0f, y, width, KitRows.SectionHeight);
                y = KitRows.SectionBar(y, width, null, (open ? "- " : "+ ") + group.Key, group.Count().ToString());
                TooltipHandler.TipRegion(bar, "PhobosFramework_SetupFoundFoldDesc".Translate());
                if (Widgets.ButtonInvisible(bar))
                {
                    if (open) tieInGroupsOpen.Remove(group.Key);
                    else tieInGroupsOpen.Add(group.Key);
                }
                if (!open) continue;
                foreach (PhobosTieInDef tieIn in group) y = DrawTieIn(width, y, tieIn, row++);
                y += 4f;
            }
        }
        return y;
    }

    /// <summary>A mod's card: its preview beside its title, what it does, and a button for its guide; then, folded, its list of features.</summary>
    float DrawCard(float width, float y, PhobosSetupPageDef card)
    {
        float bottom = DrawCardTop(width, y, card);
        List<PhobosSetupFeature> features = SetupWizard.FeaturesOf(card);
        return features.Count == 0 ? bottom : DrawFeatures(width, bottom + 4f, card, features);
    }

    /// <summary>The folded list of what a card's mod does (Framework 0.681.0, the welcome kit), grouped as its Workshop page groups them.</summary>
    float DrawFeatures(float width, float y, PhobosSetupPageDef card, List<PhobosSetupFeature> features)
    {
        bool open = featuresOpen.Contains(card.defName);
        var bar = new Rect(0f, y, width, KitRows.SectionHeight);
        y = KitRows.SectionBar(y, width, null, (open ? "- " : "+ ") + "PhobosFramework_SetupFeatures".Translate(), features.Count.ToString());
        TooltipHandler.TipRegion(bar, "PhobosFramework_SetupFeaturesDesc".Translate(card.LabelCap.Named("MOD")));
        if (Widgets.ButtonInvisible(bar))
        {
            if (open) featuresOpen.Remove(card.defName);
            else
            {
                featuresOpen.Add(card.defName);
                if (Seen.Wants("framework.setup-features"))
                    Seen.Note("framework.setup-features", null, card.defName, values: new[] { new KeyValuePair<string, double>("features", features.Count) });
            }
        }
        if (!open) return y;
        string? group = null;
        foreach (PhobosSetupFeature feature in features)
        {
            if (!feature.group.NullOrEmpty() && feature.group != group)
            {
                group = feature.group;
                y += 4f;
                y += KitText.Quiet(new Rect(0f, y, width, 24f), group!);
            }
            string line = feature.text.NullOrEmpty() ? "<b>" + feature.label + "</b>" : "<b>" + feature.label + "</b>: " + feature.text;
            Widgets.Label(new Rect(4f, y, 14f, 24f), "•");
            y = Label(18f, y, width - 18f, line) + 2f;
        }
        return y + 4f;
    }

    static float DrawCardTop(float width, float y, PhobosSetupPageDef card)
    {
        Texture2D? picture = card.modContentPack?.ModMetaData?.PreviewImage;
        float textX = picture != null ? PictureWidth + ColumnGap : 0f;
        float textWidth = width - textX;
        float top = y;
        float pictureHeight = picture != null ? PictureWidth * picture.height / Mathf.Max(1f, picture.width) : 0f;
        if (picture != null) Widgets.DrawTextureFitted(new Rect(0f, y, PictureWidth, pictureHeight), picture, 1f);
        float textY = Label(textX, y, textWidth, "<b>" + card.LabelCap + "</b>");
        textY = Label(textX, textY + 2f, textWidth, card.description ?? "") + 6f;
        // Framework 0.870.0 (IG8): the guide in the game, at the card's page; where that page stays on the web, at the guide's list, with the web's button too.
        string? page = GuideRule.PageOfAddress(card.guideUrl);
        bool inGame = Guide.ModGuide.Page(page) != null;
        if (Guide.ModGuide.Pages.Count > 0)
        {
            var guide = new Rect(textX, textY, Mathf.Min(GuideButtonWidth, textWidth), 30f);
            Guide.GuideMark.TipOn(guide);
            if (KitButtons.Act(guide, "PhobosGuide_Read".Translate(), null)) Guide.ModGuide.Open(inGame ? page : null, from: "setup", what: card.defName);
            textY += 30f;
        }
        if (!inGame && card.guideUrl is { Length: > 0 } url)
        {
            if (Guide.ModGuide.Pages.Count > 0) textY += 4f;
            if (KitButtons.Act(new Rect(textX, textY, Mathf.Min(GuideButtonWidth, textWidth), 30f), "PhobosFramework_SetupGuide".Translate(), null,
                    "PhobosFramework_SetupGuideDesc".Translate()))
                Application.OpenURL(url);
            textY += 30f;
        }
        return Mathf.Max(top + pictureHeight, textY);
    }

    static float DrawTieIn(float width, float y, PhobosTieInDef tieIn, int index)
    {
        float right = 0f;
        string? mark = tieIn.standsDown ? "PhobosFramework_SetupFoundStandsDown".Translate().ToString() : null;
        if (mark != null)
        {
            using (new TextBlock(GameFont.Tiny)) right = Text.CalcSize(mark).x + 16f;
        }
        string text = "<b>" + SetupWizard.TieInName(tieIn) + "</b>: " + tieIn.description;
        float height;
        using (new TextBlock(GameFont.Small)) height = Mathf.Max(KitRows.PillHeight + 8f, Text.CalcHeight(text, width - 16f - right) + 6f);
        var row = new Rect(0f, y, width, height);
        KitRows.Row(row, index);
        Label(8f, y + 3f, width - 16f - right, text);
        if (mark != null)
        {
            KitRows.Pill(new Rect(width - right, y + 4f, right - 6f, KitRows.PillHeight), mark, KitColours.Quiet);
            TooltipHandler.TipRegion(row, "PhobosFramework_SetupFoundStandsDownDesc".Translate());
        }
        return y + height;
    }

    float DrawStyle(float width, float y)
    {
        y = Heading(width, y, "PhobosFramework_SetupStyleTitle".Translate());
        y = Label(0f, y, width, "PhobosFramework_SetupStyleText".Translate()) + Gap;
        foreach (string style in SetupRule.Styles)
        {
            (string label, string text) = StyleWords(style);
            float height = KitChoice.HeightOf(width, text);
            List<KitMark>? marks = style == SetupRule.Standard ? new List<KitMark> { new("PhobosFramework_SetupMarkRecommended".Translate(), KitColours.Good) } : null;
            if (KitChoice.Card(new Rect(0f, y, width, height), label, text, Session.Style == style, marks)) Session.SetStyle(style);
            y += height + 6f;
        }
        return DrawLength(width, y + Gap);
    }

    /// <summary>The main questions or every one (slice wz-s1). Left out where there is nothing between them, as with one small mod.</summary>
    float DrawLength(float width, float y)
    {
        (int main, int all) = Session.Lengths();
        if (main == all || main == 0) return y;
        y = Heading(width, y, "PhobosFramework_SetupLengthTitle".Translate());
        foreach (bool full in new[] { false, true })
        {
            string label = full ? "PhobosFramework_SetupLengthFull".Translate(all.Named("COUNT")) : "PhobosFramework_SetupLengthShort".Translate(main.Named("COUNT"));
            string text = full ? "PhobosFramework_SetupLengthFullDesc".Translate() : "PhobosFramework_SetupLengthShortDesc".Translate();
            float height = KitChoice.HeightOf(width, text);
            if (KitChoice.Card(new Rect(0f, y, width, height), label, text, Session.Full == full)) Session.SetFull(full);
            y += height + 6f;
        }
        return y;
    }

    float DrawTopic(float width, float y, PhobosSetupTopicDef topic, List<PhobosSetupQuestionDef> questions)
    {
        y = Heading(width, y, topic.LabelCap);
        if (!topic.description.NullOrEmpty()) y += KitText.Quiet(new Rect(0f, y, width, 60f), topic.description) + Gap;
        foreach (PhobosSetupQuestionDef question in questions) y = DrawQuestion(width, y, question) + QuestionGap;
        return y;
    }

    /// <summary>Why an answer cannot be picked here: one that needs a restart, in a new colony's steps; else none.</summary>
    string? Refused(SetupChoice choice) => !Session.Allowed(choice) ? "PhobosFramework_ColonySetupNeedsRestart".Translate().ToString() : null;

    float DrawQuestion(float width, float y, PhobosSetupQuestionDef question)
    {
        IReadOnlyList<SetupChoice> choices = Session.ChoicesOf(question);
        y = Label(0f, y, width, "<b>" + question.LabelCap + "</b>", GameFont.Medium) + 2f;
        float x = 0f;
        if (question.modContentPack != null)
        {
            string from = "PhobosFramework_SetupFrom".Translate(question.modContentPack.Name.Named("MOD"));
            x += KitRows.Tag(x, y, from) + 6f;
        }
        if (question.risk is { } risk)
        {
            float wide = KitRows.Pill(x, y, RiskWords(risk), RiskColour(risk));
            TooltipHandler.TipRegion(new Rect(x, y, wide, KitRows.PillHeight), "PhobosFramework_SetupRiskDesc".Translate());
            x += wide + 6f;
        }
        if (choices.Any(c => c.NeedsRestart)) KitRows.Pill(x, y, "PhobosFramework_SetupMarkRestart".Translate(), KitColours.Caution);
        y += KitRows.PillHeight + 4f;
        if (!question.description.NullOrEmpty()) y += KitText.Quiet(new Rect(0f, y, width, 80f), question.description) + 6f;

        string? chosen = Session.ChosenOf(question);
        // A refused answer needs its reason beside it, which only a card has room for.
        bool cards = choices.Any(c => !c.Description.NullOrEmpty() || c.Sets.Count > 1 || Refused(c) != null);
        if (cards)
        {
            foreach (SetupChoice choice in choices)
            {
                float height = KitChoice.HeightOf(width, choice.Description);
                if (KitChoice.Card(new Rect(0f, y, width, height), choice.Label, choice.Description, choice.Key == chosen, Marks(choice), refused: Refused(choice)))
                    Session.Choose(question, choice);
                y += height + 4f;
            }
        }
        else
        {
            List<string> labels = choices.Select(c => c.Recommended ? c.Label + " " + "PhobosFramework_SetupRecommended".Translate().ToString() : c.Label).ToList();
            float height = KitChoice.StripHeight(width, labels);
            int picked = KitChoice.Strip(new Rect(0f, y, width, height), labels, choices.ToList().FindIndex(c => c.Key == chosen),
                choices.Select(c => c.Sets.Count == 1 ? c.Sets[0].Setting.Tip : null).ToList());
            if (picked >= 0) Session.Choose(question, choices[picked]);
            y += height + 4f;
        }
        if (chosen == null && choices.All(c => !c.LeadsOnly))
            y += KitText.Quiet(new Rect(0f, y, width, 30f), "PhobosFramework_SetupOwnMix".Translate()) + 4f;
        if (cards && choices.Any(c => c.Sets.Count > 1)) y = DrawEachSetting(width, y, question, choices);
        return y;
    }

    static List<KitMark>? Marks(SetupChoice choice)
    {
        if (!choice.Recommended && !choice.NeedsRestart) return null;
        var marks = new List<KitMark>();
        if (choice.Recommended) marks.Add(new KitMark("PhobosFramework_SetupMarkRecommended".Translate(), KitColours.Good));
        if (choice.NeedsRestart) marks.Add(new KitMark("PhobosFramework_SetupMarkRestart".Translate(), KitColours.Caution));
        return marks;
    }

    static Color RiskColour(string risk) => risk == "high" ? KitColours.Bad : risk == "moderate" ? KitColours.Caution : KitColours.Quiet;

    /// <summary>Under an answer that sets several settings, each of them on request, so the player can choose them one by one.</summary>
    float DrawEachSetting(float width, float y, PhobosSetupQuestionDef question, IReadOnlyList<SetupChoice> choices)
    {
        bool open = detailsShown.Contains(question.defName);
        var toggle = new Rect(0f, y, 260f, 24f);
        if (KitRows.Switch(toggle, "PhobosFramework_SetupShowEach".Translate(), open, "PhobosFramework_SetupShowEachDesc".Translate()))
        {
            if (open) detailsShown.Remove(question.defName);
            else detailsShown.Add(question.defName);
        }
        y += toggle.height + 4f;
        if (!open) return y;
        List<SetupSetting> settings = choices.SelectMany(c => c.Sets.Select(s => s.Setting)).Distinct().ToList();
        for (int i = 0; i < settings.Count; i++)
        {
            SetupSetting setting = settings[i];
            var row = new Rect(0f, y, width, SettingRowHeight);
            KitRows.Row(row, i);
            string label = setting.Restart ? setting.Label + "  " + "PhobosFramework_SettingsNeedsRestart".Translate().Colorize(KitColours.Quiet) : setting.Label;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(row.x + 8f, row.y, row.width * 0.55f - 8f, row.height), label.Truncate(row.width * 0.55f - 8f));
            if (setting.Tip is { } tip) TooltipHandler.TipRegion(row, tip);
            var value = new Rect(row.x + row.width * 0.55f, row.y + 2f, row.width * 0.45f - 4f, row.height - 4f);
            if (Session.NoRestart && setting.Restart) KitButtons.Reason(value, "PhobosFramework_ColonySetupNeedsRestart".Translate());
            else if (setting.IsTick)
            {
                bool on = setting.Current == "true";
                if (KitRows.Switch(value, (on ? "PhobosFramework_SetupOn" : "PhobosFramework_SetupOff").Translate(), on))
                    Session.SetOne(question, setting, on ? "false" : "true");
            }
            else if (Widgets.ButtonText(value, setting.OptionLabel(setting.Current)))
            {
                var menu = setting.Options.Select(key => new FloatMenuOption(setting.OptionLabel(key), () => Session.SetOne(question, setting, key))).ToList();
                Find.WindowStack.Add(new FloatMenu(menu));
            }
            y += SettingRowHeight;
        }
        return y + 4f;
    }

    float DrawReview(float width, float y)
    {
        y = Heading(width, y, "PhobosFramework_SetupFinishTitle".Translate());
        if (Session.LeftToStyle is var left && left > 0)
        {
            y = Label(0f, y, width, "PhobosFramework_SetupLeftToStyle".Translate(left.Named("COUNT"), StyleWords(Session.Style).Label.Named("STYLE"))) + 6f;
            if (KitButtons.Act(new Rect(0f, y, Mathf.Min(GuideButtonWidth, width), 30f), "PhobosFramework_SetupOpenRest".Translate(), null,
                    "PhobosFramework_SetupOpenRestDesc".Translate()))
            {
                Session.SetFull(true);
                GoTo(Steps().FindIndex(s => s.Key.StartsWith(TopicPrefix)));
                return y;
            }
            y += 30f + Gap;
        }
        List<(SetupSetting Setting, string Was, string Now)> changes = Session.Changes();
        if (changes.Count == 0) y = Label(0f, y, width, "PhobosFramework_SetupNoChanges".Translate()) + Gap;
        else
        {
            y = KitRows.SectionBar(y, width, null, "PhobosFramework_SetupChanged".Translate(), changes.Count.ToString());
            for (int i = 0; i < changes.Count; i++)
            {
                (SetupSetting setting, string was, string now) = changes[i];
                string line = "PhobosFramework_SetupChange".Translate(setting.Label.Named("SETTING"), setting.OptionLabel(was).Named("WAS"),
                    setting.OptionLabel(now).Named("NOW"));
                float height;
                using (new TextBlock(GameFont.Small)) height = Mathf.Max(SettingRowHeight, Text.CalcHeight(line, width - 16f) + 6f);
                var row = new Rect(0f, y, width, height);
                KitRows.Row(row, i);
                if (setting.Restart) KitRows.Edge(row, KitColours.Caution);
                Label(10f, y + 4f, width - 16f, line);
                y += height;
            }
            if (changes.Any(c => c.Setting.Restart))
            {
                y += 6f;
                using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Caution)) y = Label(0f, y, width, "PhobosFramework_SetupRestartNote".Translate());
            }
            y += Gap;
        }
        y += KitText.Quiet(new Rect(0f, y, width, 60f), (ForColony ? "PhobosFramework_ColonySetupFinishText" : "PhobosFramework_SetupFinishText").Translate()) + 6f;
        // The guide, where a player's next question is answered (slice wz-s1, WZ10): its button on the bottom bar, and its key as they have it bound.
        if (Guide.ModGuide.Pages.Count > 0)
            y += KitText.Quiet(new Rect(0f, y, width, 60f), Guide.GuideMark.Key is { } key
                ? "PhobosFramework_SetupGuideWhereKey".Translate(key.Named("KEY")) : "PhobosFramework_SetupGuideWhere".Translate());
        return y;
    }
}
