using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Setup;

/// <summary>One answer as the wizard offers it: from a question's XML, or one option of a short-form question's setting.</summary>
public sealed class SetupChoice
{
    public readonly string Key;
    public readonly string Label;
    public readonly string? Description;
    public readonly IReadOnlyCollection<string> Styles;
    public readonly bool Recommended;
    /// <summary>The registered settings it sets, each to a value; empty when it only leads on.</summary>
    public readonly IReadOnlyList<(SetupSetting Setting, string Value)> Sets;

    public SetupChoice(string key, string label, string? description, IReadOnlyCollection<string> styles, bool recommended,
        IReadOnlyList<(SetupSetting Setting, string Value)> sets)
    {
        Key = key;
        Label = label;
        Description = description;
        Styles = styles;
        Recommended = recommended;
        Sets = sets;
    }

    public bool LeadsOnly => Sets.Count == 0;
    public bool NeedsRestart => Sets.Any(s => s.Setting.Restart);
}

/// <summary>
/// The setup wizard's service (Framework 0.362.0; round two, the owner's cards of 10 Dec 2026; docs/development/first-load-setup-wizard.md):
/// on the main menu, once per install, and again only for what is new, changed, or brought by a mod added since; reopened from D'thorga
/// Framework's settings. It asks questions chosen by the mods it finds loaded and by the answers before them, and only drives settings that
/// already exist, through <see cref="SetupSettings"/>. The window presents; everything it changes goes through here.
/// </summary>
public static class SetupWizard
{
    static Dictionary<string, int> Seen => FrameworkMod.Settings.setupSeen;
    internal static Dictionary<string, string> Remembered => FrameworkMod.Settings.setupAnswers;

    /// <summary>The mods' cards, in order.</summary>
    public static List<PhobosSetupPageDef> Cards() =>
        DefDatabase<PhobosSetupPageDef>.AllDefsListForReading
            .OrderBy(p => p.order)
            .ThenBy(p => p.modContentPack?.loadOrder ?? int.MaxValue)
            .ToList();

    /// <summary>
    /// What a card's mod does (Framework 0.681.0, the welcome kit): every features Def naming the card, and those naming none from the card's
    /// mod when it is that mod's first card. Empty when there are none.
    /// </summary>
    public static List<PhobosSetupFeature> FeaturesOf(PhobosSetupPageDef card)
    {
        bool first = Cards().FirstOrDefault(c => c.modContentPack == card.modContentPack) == card;
        return DefDatabase<PhobosSetupFeaturesDef>.AllDefsListForReading
            .Where(f => f.card == card || (f.card == null && first && f.modContentPack != null && f.modContentPack == card.modContentPack))
            .SelectMany(f => f.features)
            .ToList();
    }

    /// <summary>The tie-ins whose every other mod is loaded, by our mod's load order.</summary>
    public static List<PhobosTieInDef> TieIns() =>
        DefDatabase<PhobosTieInDef>.AllDefsListForReading
            .Where(t => t.packageIds.All(OptionalMods.IsActive))
            .OrderBy(t => t.modContentPack?.loadOrder ?? int.MaxValue)
            .ThenBy(t => TieInName(t), StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>The other mods a tie-in names, as the player knows them.</summary>
    public static string TieInName(PhobosTieInDef tieIn) =>
        !tieIn.label.NullOrEmpty() ? tieIn.LabelCap.ToString() : string.Join(" + ", tieIn.packageIds.Select(OptionalMods.NameOf));

    /// <summary>Every question, in the wizard's order: by topic, then by its place in the topic, then by mod.</summary>
    public static List<PhobosSetupQuestionDef> Questions() =>
        DefDatabase<PhobosSetupQuestionDef>.AllDefsListForReading
            .Where(q => q.topic != null)
            .OrderBy(q => q.topic!.order)
            .ThenBy(q => q.topic!.defName, StringComparer.Ordinal)
            .ThenBy(q => q.order)
            .ThenBy(q => q.modContentPack?.loadOrder ?? int.MaxValue)
            .ThenBy(q => q.defName, StringComparer.Ordinal)
            .ToList();

    /// <summary>Whether the mods loaded let it be asked.</summary>
    public static bool ModsAllow(PhobosSetupQuestionDef question) =>
        SetupRule.ModsAllow(question.whenMods, question.whenAnyMod, question.unlessMods, OptionalMods.IsActive);

    internal static IReadOnlyList<(string Question, IReadOnlyCollection<string> Answers)> When(PhobosSetupQuestionDef question) =>
        question.whenAnswers.Select(w => (w.question, (IReadOnlyCollection<string>)w.answers)).ToList();

    /// <summary>
    /// Its answers as they can be offered now: a short form's setting's options, or the XML's answers with only the settings that are
    /// registered. An answer whose every setting is missing (its mod is not loaded) is left out; fewer than two left means it is not asked.
    /// </summary>
    public static List<SetupChoice> ChoicesOf(PhobosSetupQuestionDef question)
    {
        var choices = new List<SetupChoice>();
        if (question.setting is { } id)
        {
            if (SetupSettings.Get(id) is not { } setting) return choices;
            foreach (string option in setting.Options)
            {
                var styles = new List<string>();
                if (Same(option, question.gentle)) styles.Add(SetupRule.Gentle);
                if (Same(option, setting.Default)) styles.Add(SetupRule.Standard);
                if (Same(option, question.harsh)) styles.Add(SetupRule.Harsh);
                choices.Add(new SetupChoice(option, setting.OptionLabel(option), null, styles, Same(option, setting.Default),
                    new[] { (setting, option) }));
            }
            return choices;
        }
        foreach (SetupAnswer answer in question.answers)
        {
            var sets = answer.sets.Select(v => (Setting: SetupSettings.Get(v.setting), v.value)).Where(v => v.Setting != null)
                .Select(v => (v.Setting!, v.value)).ToList();
            if (answer.sets.Count > 0 && sets.Count == 0) continue;
            choices.Add(new SetupChoice(answer.key, answer.label.CapitalizeFirst(), answer.description, answer.styles, answer.recommended, sets));
        }
        return choices.Count >= 2 ? choices : new List<SetupChoice>();
    }

    static bool Same(string a, string? b) => b != null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    internal static bool Due(Def def, int version) => SetupRule.Due(Seen, def.defName, version);

    /// <summary>
    /// At start-up, when the main menu queue reaches it (Framework 0.692.0, <see cref="SetupWizardMenuWindow"/>): the wizard when anything
    /// is new to the player, else null. A game started straight into a save waits for the next start.
    /// </summary>
    public static Dialog_PhobosSetup? MakeIfDue()
    {
        var session = new SetupSession(everything: false);
        if (!session.HasAnything) return null;
        Note("opened", () => session.FirstTime ? "first time" : "new questions or mods");
        return new Dialog_PhobosSetup(session);
    }

    /// <summary>From D'thorga Framework's settings: everything, at any time.</summary>
    public static void OpenAll()
    {
        Find.WindowStack.Add(new Dialog_PhobosSetup(new SetupSession(everything: true)));
        Note("opened", () => "from the settings");
    }

    /// <summary>
    /// Once Defs are loaded: logs each broken pathway (a question waiting on one asked after it, or on an answer it lacks), since such a
    /// question would never be asked. Short-form questions' answers are known only once their settings are registered, which is so by now.
    /// </summary>
    public static void CheckPathways()
    {
        List<PhobosSetupQuestionDef> questions = Questions();
        foreach (string error in SetupRule.PathwayErrors(questions.Select(q => (q.defName, (IReadOnlyCollection<string>)q.AnswerKeys(), When(q))).ToList()))
            FrameworkMod.Logger.Error("setup wizard: " + error);
    }

    internal static void MarkSeen(IEnumerable<(string DefName, int Version)> things)
    {
        foreach ((string defName, int version) in things) Seen[defName] = version;
        LoadedModManager.GetMod<FrameworkMod>()?.WriteSettings();
    }

    /// <summary>The seen-in-play note, one per case: opened, length (the short way or every question), preset (a play style or an answer), finished, skipped. Its text is built only when wanted.</summary>
    internal static void Note(string variant, Func<string> what)
    {
        if (Phobos.Framework.Seen.Wants("framework.setup-wizard", variant: variant)) Phobos.Framework.Seen.Note("framework.setup-wizard", what: what(), variant: variant);
    }
}

/// <summary>
/// One showing of the wizard: what it shows, each setting's value when it opened, the answer chosen to each question, and what finishing
/// or skipping does with them. A question shown for the first time, its settings still at their defaults, takes the play style's answer at once, so the player sees what the
/// style chose and Finish keeps it; a question that drops off the pathway gives its settings back.
/// </summary>
public sealed class SetupSession
{
    /// <summary>Opened from the settings window: every card, tie-in and question, not only what is new.</summary>
    public readonly bool Everything;
    /// <summary>
    /// Shown in a new colony's steps (Framework 0.682.0, the welcome kit): nothing that needs a restart is set, by the player, the play style
    /// or a first showing, since the game cannot restart part way through starting a colony. Such answers stay in view, greyed.
    /// </summary>
    public readonly bool NoRestart;
    /// <summary>The first showing on this install: nothing was seen before.</summary>
    public readonly bool FirstTime;
    public readonly List<PhobosSetupPageDef> Cards;
    public readonly List<PhobosTieInDef> TieIns;
    /// <summary>How many mods are loaded, ours and everyone's, and how many of them are ours, for the welcome.</summary>
    public readonly int ModCount;
    public readonly int OurModCount;
    public string Style { get; private set; }

    readonly List<PhobosSetupQuestionDef> askable;
    readonly Dictionary<string, List<SetupChoice>> choices = new();
    readonly Dictionary<string, string> before = new();
    readonly Dictionary<string, string?> opening = new();
    readonly Dictionary<string, string?> chosen = new();
    readonly HashSet<string> byHand = new();
    readonly HashSet<string> applied = new();
    /// <summary>What this session last set each setting to (Framework 0.688.4): putting back returns only a setting that still holds it, so a change
    /// made in the settings window while the page waited is kept.</summary>
    readonly Dictionary<string, string> setHere = new();
    List<PhobosSetupQuestionDef> onPathway = new();

    /// <summary>The start every package ID of ours has (PhobosDthorga.Radio and the like).</summary>
    const string OurPackagePrefix = "PhobosDthorga.";

    public SetupSession(bool everything, bool noRestart = false)
    {
        Everything = everything;
        NoRestart = noRestart;
        FirstTime = FrameworkMod.Settings.setupSeen.Count == 0;
        Full = everything && !noRestart;
        Style = SetupRule.Styles.Contains(FrameworkMod.Settings.setupStyle) ? FrameworkMod.Settings.setupStyle : SetupRule.Standard;
        ModCount = LoadedModManager.RunningModsListForReading.Count;
        OurModCount = LoadedModManager.RunningModsListForReading.Count(m => m.PackageId.StartsWith(OurPackagePrefix, StringComparison.OrdinalIgnoreCase));
        Cards = SetupWizard.Cards().Where(c => everything || SetupWizard.Due(c, c.version)).ToList();
        TieIns = SetupWizard.TieIns().Where(t => everything || SetupWizard.Due(t, 1)).ToList();
        foreach (SetupSetting setting in SetupSettings.All) before[setting.Id] = setting.Current;
        askable = new List<PhobosSetupQuestionDef>();
        foreach (PhobosSetupQuestionDef question in SetupWizard.Questions())
        {
            List<SetupChoice> offered = SetupWizard.ChoicesOf(question);
            if (offered.Count < 2) continue;
            askable.Add(question);
            choices[question.defName] = offered;
            opening[question.defName] = chosen[question.defName] = Opening(question, offered);
        }
        Refresh();
    }

    /// <summary>The answer a question shows when the wizard opens: the one remembered, if its settings still hold; else the one they match.</summary>
    static string? Opening(PhobosSetupQuestionDef question, List<SetupChoice> offered)
    {
        if (SetupWizard.Remembered.TryGetValue(question.defName, out string? key) && offered.FirstOrDefault(c => c.Key == key) is { } remembered
            && (remembered.LeadsOnly || Holds(remembered)))
            return remembered.Key;
        int at = Matching(offered);
        return at >= 0 ? offered[at].Key : null;
    }

    static bool Holds(SetupChoice choice) => choice.Sets.All(s => string.Equals(s.Setting.Current, s.Value, StringComparison.OrdinalIgnoreCase));

    static int Matching(List<SetupChoice> offered)
    {
        var sets = offered.Select(c => (IReadOnlyList<(string, string)>)c.Sets.Select(s => (s.Setting.Id, s.Value)).ToList()).ToList();
        return SetupRule.MatchingPreset(sets, id => SetupSettings.Get(id)?.Current);
    }

    /// <summary>Whether there is anything to show: when opened by itself at start-up, nothing new means it stays shut.</summary>
    public bool HasAnything => Cards.Count > 0 || TieIns.Count > 0 || Asked.Any();

    /// <summary>The play style is asked the first time and whenever the player opens the wizard themselves.</summary>
    public bool AsksStyle => FirstTime || Everything;

    bool Due(PhobosSetupQuestionDef question) => SetupWizard.Due(question, question.version);

    /// <summary>
    /// Every question rather than the main ones (slice wz-s1, the owner's card of 31 Dec 2026, "Short or full"). The first showing and a new
    /// colony's steps start short; opened from the settings window, it starts full, since a player who goes looking wants all of it.
    /// </summary>
    public bool Full { get; private set; }

    /// <summary>
    /// Only the main questions are put: never after an update, when the few that are new are all asked, nor where none of the mods loaded
    /// has a main one, which would leave nothing to ask.
    /// </summary>
    bool ShortWay => AsksStyle && !Full && onPathway.Any(q => q.main && (Everything || Due(q)));

    /// <summary>The questions put to the player now: on the pathway, new to them unless they asked for everything, and the main ones only on the short way.</summary>
    public IEnumerable<PhobosSetupQuestionDef> Asked => onPathway.Where(q => SetupRule.Put(Everything, Due(q), ShortWay, q.main));

    /// <summary>How many questions the short way leaves to the play style.</summary>
    public int LeftToStyle => ShortWay ? onPathway.Count(q => (Everything || Due(q)) && !q.main) : 0;

    /// <summary>How many questions each way puts, for the choice between them: the main ones, and all of them.</summary>
    public (int Main, int All) Lengths()
    {
        List<PhobosSetupQuestionDef> all = onPathway.Where(q => Everything || Due(q)).ToList();
        return (all.Count(q => q.main), all.Count);
    }

    /// <summary>The player picks how much to choose; no answer changes with it, only which questions are put.</summary>
    public void SetFull(bool full)
    {
        if (Full == full) return;
        Full = full;
        SetupWizard.Note("length", () => full ? "every question" : "the main questions");
    }

    /// <summary>The topics with a question put to the player, in order, each with its questions.</summary>
    public List<(PhobosSetupTopicDef Topic, List<PhobosSetupQuestionDef> Questions)> Topics() =>
        Asked.GroupBy(q => q.topic!).Select(g => (g.Key, g.ToList())).ToList();

    public IReadOnlyList<SetupChoice> ChoicesOf(PhobosSetupQuestionDef question) =>
        choices.TryGetValue(question.defName, out List<SetupChoice>? offered) ? offered : Array.Empty<SetupChoice>();

    /// <summary>The answer the question shows: for one that leads on, the answer chosen; otherwise the one its settings hold now, or null
    /// for the player's own mix.</summary>
    public string? ChosenOf(PhobosSetupQuestionDef question)
    {
        if (!chosen.TryGetValue(question.defName, out string? key) || key == null) return null;
        List<SetupChoice> offered = choices[question.defName];
        SetupChoice? choice = offered.FirstOrDefault(c => c.Key == key);
        if (choice == null) return null;
        if (choice.LeadsOnly || Holds(choice)) return key;
        int at = Matching(offered);
        return at >= 0 ? offered[at].Key : null;
    }

    /// <summary>The player picks an answer: its settings are set, and the pathway is worked out again.</summary>
    public void Choose(PhobosSetupQuestionDef question, SetupChoice choice)
    {
        if (!Allowed(choice)) return;
        byHand.Add(question.defName);
        Apply(question, choice);
        SetupWizard.Note("preset", () => question.defName + ": " + choice.Key);
        Refresh();
    }

    /// <summary>The player sets one of an answer's settings by itself: the question shows the answer that now matches, or their own mix.</summary>
    public void SetOne(PhobosSetupQuestionDef question, SetupSetting setting, string key)
    {
        if (NoRestart && setting.Restart) return;
        Put(setting, key);
        byHand.Add(question.defName);
        applied.Add(question.defName);
        chosen[question.defName] = ChosenOf(question);
        Refresh();
    }

    /// <summary>The player picks a play style: every question they have not answered themselves takes the style's answer.</summary>
    public void SetStyle(string style)
    {
        if (!SetupRule.Styles.Contains(style)) return;
        Style = style;
        foreach (PhobosSetupQuestionDef question in onPathway.ToList())
            if (!byHand.Contains(question.defName) && StyleChoice(question) is { } choice) Apply(question, choice);
        SetupWizard.Note("preset", () => "style " + style);
        Refresh();
    }

    SetupChoice? StyleChoice(PhobosSetupQuestionDef question)
    {
        List<SetupChoice> offered = choices[question.defName];
        string? key = SetupRule.StyleAnswer(offered.Select(c => (c.Key, c.Styles, c.Recommended)).ToList(), Style);
        SetupChoice? found = offered.FirstOrDefault(c => c.Key == key);
        return found != null && Allowed(found) ? found : null;
    }

    /// <summary>Whether this answer may be set now: always, except one needing a restart in a new colony's steps.</summary>
    public bool Allowed(SetupChoice choice) => !NoRestart || !choice.NeedsRestart;

    /// <summary>Whether every setting the question's answers set is still at its default.</summary>
    bool AtDefaults(PhobosSetupQuestionDef question) =>
        choices[question.defName].SelectMany(c => c.Sets).All(s => string.Equals(s.Setting.Current, s.Setting.Default, StringComparison.OrdinalIgnoreCase));

    void Apply(PhobosSetupQuestionDef question, SetupChoice choice)
    {
        chosen[question.defName] = choice.Key;
        foreach ((SetupSetting setting, string value) in choice.Sets) Put(setting, value);
        applied.Add(question.defName);
    }

    /// <summary>
    /// Works out the pathway again: a question new to the player, its settings still at their defaults, takes the style's answer the first time it is on the pathway (one asked
    /// again at a new version keeps the answer it had); a question
    /// that has dropped off gives back what it set, unless a question still on the pathway set the same.
    /// </summary>
    void Refresh()
    {
        for (int pass = 0; pass <= askable.Count; pass++)
        {
            List<string> shown = SetupRule.Shown(askable.Select(q => (q.defName, SetupWizard.ModsAllow(q), SetupWizard.When(q))).ToList(),
                id => chosen.TryGetValue(id, out string? key) ? key : null);
            var shownSet = new HashSet<string>(shown);
            onPathway = askable.Where(q => shownSet.Contains(q.defName)).ToList();
            bool changed = false;
            foreach (PhobosSetupQuestionDef question in onPathway)
            {
                if (applied.Contains(question.defName) || byHand.Contains(question.defName) || !Due(question)) continue;
                // Asked again at a new version: an answer the player gave before stands, rather than the style's.
                if (FrameworkMod.Settings.setupSeen.ContainsKey(question.defName) && opening[question.defName] != null) continue;
                // A setting the player has already moved off its default (in the settings window, or the first wizard) stands too: the
                // style fills only what nobody has chosen yet. Pressing a style on its step still sets them all (SetStyle).
                if (!AtDefaults(question)) continue;
                if (StyleChoice(question) is not { } choice) continue;
                Apply(question, choice);
                changed = true;
            }
            foreach (PhobosSetupQuestionDef question in askable.Where(q => !shownSet.Contains(q.defName) && applied.Contains(q.defName)).ToList())
            {
                GiveBack(question, shownSet);
                changed = true;
            }
            if (!changed) return;
        }
    }

    void GiveBack(PhobosSetupQuestionDef question, HashSet<string> shown)
    {
        var stillSet = new HashSet<string>(askable.Where(q => shown.Contains(q.defName) && applied.Contains(q.defName))
            .SelectMany(q => choices[q.defName].Where(c => c.Key == chosen[q.defName]).SelectMany(c => c.Sets.Select(s => s.Setting.Id))));
        foreach (SetupChoice choice in choices[question.defName])
        foreach ((SetupSetting setting, _) in choice.Sets)
            if (!stillSet.Contains(setting.Id) && before.TryGetValue(setting.Id, out string? was)) Put(setting, was);
        applied.Remove(question.defName);
        byHand.Remove(question.defName);
        chosen[question.defName] = opening[question.defName];
    }

    /// <summary>What changed since the wizard opened: the setting, its value then and now.</summary>
    public List<(SetupSetting Setting, string Was, string Now)> Changes() =>
        before.Select(b => (Setting: SetupSettings.Get(b.Key), Was: b.Value))
            .Where(c => c.Setting != null && !string.Equals(c.Setting.Current, c.Was, StringComparison.OrdinalIgnoreCase))
            .Select(c => (c.Setting!, c.Was, c.Setting!.Current))
            .ToList();

    /// <summary>Whether its window shows the mods' cards and tie-ins ("What we found"); a new colony's page does not, so they are not marked seen there.</summary>
    public bool CardsShown { get; init; } = true;

    IEnumerable<(string, int)> Shown() =>
        (CardsShown ? Cards.Select(c => (c.defName, c.version)).Concat(TieIns.Select(t => (t.defName, 1))) : Enumerable.Empty<(string, int)>())
            .Concat(onPathway.Select(q => (q.defName, q.version)));

    /// <summary>Keeps the choices: writes each mod's settings file, remembers the answers and the style, marks what was shown as seen, and
    /// asks for a restart when a choice needs one.</summary>
    public void Finish()
    {
        List<(SetupSetting Setting, string Was, string Now)> changes = Changes();
        foreach (Mod owner in changes.Select(c => c.Setting.Owner).Distinct()) owner.WriteSettings();
        foreach (PhobosSetupQuestionDef question in onPathway)
            if (chosen.TryGetValue(question.defName, out string? key) && key != null) SetupWizard.Remembered[question.defName] = key;
        FrameworkMod.Settings.setupStyle = Style;
        SetupWizard.MarkSeen(Shown());
        SetupWizard.Note("finished", () => changes.Count + " change(s)");
        Kit.KitRestart.Ask(changes.Where(c => c.Setting.Restart).Select(c => c.Setting.Label));
    }

    /// <summary>Skips: every setting goes back to what it was when the wizard opened, and what was shown counts as seen.</summary>
    public void Skip()
    {
        PutBack();
        SetupWizard.MarkSeen(Shown());
        SetupWizard.Note("skipped", () => Asked.Count() + " question(s)");
    }

    /// <summary>Puts every setting back as it was when the wizard opened, and nothing else: nothing is written, remembered or marked
    /// seen, so the wizard opens as before next time. The picture run's way out (<see cref="SetupPictures"/>).</summary>
    public void Discard() => PutBack();

    void Put(SetupSetting setting, string value)
    {
        setting.Set(value);
        setHere[setting.Id] = setting.Current;
    }

    /// <summary>Each setting this session set goes back to what it was when it opened, unless it has been set elsewhere since.</summary>
    void PutBack()
    {
        foreach (KeyValuePair<string, string> was in before)
            if (setHere.TryGetValue(was.Key, out string? mine) && SetupSettings.Get(was.Key) is { } setting
                && string.Equals(setting.Current, mine, StringComparison.OrdinalIgnoreCase))
                setting.Set(was.Value);
        setHere.Clear();
    }
}
