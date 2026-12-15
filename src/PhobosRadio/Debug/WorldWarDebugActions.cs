using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// Dev actions for World Wars of ours (Radio 0.422.0, 0.425.0; client-states-wars-diplomacy.md, WW1, WW3, WW5 to WW8), to try them in a game without RimPacts. These
/// change the game: save first. Each refuses while RimPacts is active, as the war engine stands down then.
/// </summary>
public static class WorldWarDebugActions
{
    const string Category = "Phobos Radio";

    static void Say(string text)
    {
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        Log.Message("[D'thorga Radio] " + text);
    }

    static bool Refused()
    {
        if (WorldWarKeeper.StandsDown) { Say("RimPacts is active and keeps the world's wars itself, so ours stands down: nothing changed."); return true; }
        return false;
    }

    static IEnumerable<Faction> Leaders() => Find.FactionManager.AllFactionsListForReading.Where(static f => !f.defeated && !f.Hidden && f.HasGoodwill);

    /// <summary>A test World War round two leaders picked in turn; each bloc draws in the factions allied to its leader alone.</summary>
    [DebugAction(Category, "Wars: begin a World War round two leaders (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void BeginWorldWar()
    {
        if (Refused()) return;
        if (WorldWarKeeper.Fought != null) { Say("A World War of ours is already fought: end it first."); return; }
        Pick("first", first => Pick("second", second => Begin(first, second), except: first));
    }

    static void Pick(string which, System.Action<Faction> then, Faction? except = null)
    {
        var options = Leaders().Where(f => f != except).Select(f => new DebugMenuOption(f.Name + " (" + which + " bloc's leader)", DebugMenuOptionMode.Action, () => then(f))).ToList();
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    static void Begin(Faction first, Faction second)
    {
        (PhobosBloc a, PhobosBloc b) = WorldWarKeeper.DrawBlocs(first, second, "The " + first.Name + " bloc", "The " + second.Name + " bloc");
        if (WorldWarKeeper.Begin(a, b, "test") is not { } war) { Say("No World War began: one is already fought, or ours stands down."); return; }
        Say("A World War of ours began: " + Describe(war.first) + " against " + Describe(war.second) + ". " + war.before.Count
            + " pairs' goodwill was set and kept for the peace.");
    }

    static string Describe(PhobosBloc bloc) => bloc.name + " (" + bloc.members.Count + " factions, " + bloc.startingTowns.Count + " towns)";

    [DebugAction(Category, "Wars: end the World War now, without terms (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void EndWorldWar()
    {
        if (Refused()) return;
        int restored = WorldWarKeeper.EndWithoutTerms();
        Say(restored < 0 ? "No World War of ours is fought: nothing changed." : "The World War of ours ended; " + restored + " pairs had their goodwill from before it given back.");
    }

    [DebugAction(Category, "Wars: weigh a quadrum of the World War now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void TurnNow()
    {
        if (Refused()) return;
        int held = WorldWarKeeper.Current?.occupiers.Count ?? 0;
        if (!WorldWarKeeper.TurnNow()) { Say("No World War of ours is fought: nothing changed."); return; }
        PhobosWorldWar? war = WorldWarKeeper.Current;
        Say(war == null || !war.Fought ? "The quadrum was weighed, and the war ended: see the letter."
            : "The quadrum was weighed: " + war.occupiers.Count + " towns are occupied now (" + held + " before).");
    }

    [DebugAction(Category, "Wars: end the World War now with its terms (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void EndWithTerms()
    {
        if (Refused()) return;
        if (WorldWarKeeper.Fought is not { } war) { Say("No World War of ours is fought: nothing changed."); return; }
        var options = new List<DebugMenuOption>
        {
            new(war.first.name + " wins", DebugMenuOptionMode.Action, () => WorldWarKeeper.EndNow(WorldWarEnd.FirstWins)),
            new(war.second.name + " wins", DebugMenuOptionMode.Action, () => WorldWarKeeper.EndNow(WorldWarEnd.SecondWins)),
            new("A ceasefire on present lines", DebugMenuOptionMode.Action, () => WorldWarKeeper.EndNow(WorldWarEnd.Ceasefire)),
        };
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    /// <summary>A town of the other bloc held by the colony, as if it had won it on the town's map, to try the peace's window.</summary>
    [DebugAction(Category, "Wars: let the colony hold an enemy town (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void HoldTown()
    {
        if (Refused()) return;
        if (WorldWarKeeper.ColonySide == null) { Say("No World War of ours is fought with the colony in a bloc: nothing changed."); return; }
        var options = Find.WorldObjects.Settlements.Where(WorldWarKeeper.MayHold).OrderBy(static t => t.Label)
            .Select(static town => new DebugMenuOption(town.Label + " (" + TownHolders.Of(town)?.Name + ")", DebugMenuOptionMode.Action, () => WorldWarKeeper.Hold(town))).ToList();
        if (options.Count == 0) { Say("No town of the other bloc can be held."); return; }
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    /// <summary>The quadrum's look for a war to grow into a World War, now and whatever the setting (WW4).</summary>
    [DebugAction(Category, "Wars: look for a war to grow into a World War now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void GrowNow()
    {
        if (Refused()) return;
        if (WorldWarKeeper.Current != null) { Say("A World War of ours is already fought or waiting on its towns: nothing changed."); return; }
        if (WorldWarKeeper.Prelude is { } before) { Say("A World War already looms, round " + before.a?.Name + " and " + before.b?.Name + ": nothing changed."); return; }
        Say(WorldWarKeeper.GrowNow() && WorldWarKeeper.Prelude is { } prelude
            ? "A World War looms, round " + prelude.a?.Name + " and " + prelude.b?.Name + ": see the letter."
            : "No war draws in more than " + ((float)Phobos.Radio.RadioRulesDef.Current.worldWar.worldShare).ToStringPercent() + " of the world's towns: nothing changed.");
    }

    /// <summary>The looming World War's prelude ends now (WW4, WW9).</summary>
    [DebugAction(Category, "Wars: end the World War's prelude now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void EndPreludeNow()
    {
        if (Refused()) return;
        Say(WorldWarKeeper.EndPreludeNow() ? (WorldWarKeeper.Fought != null ? "The World War began: see the letter." : "The prelude ended, and the war did not come: see the letter.")
            : "No World War looms: nothing changed.");
    }

    /// <summary>
    /// Every pair of neighbours' tension and its parts, written to the log one line a pair, the tensest first (WA1), to set beside the scratch run of
    /// 13 Dec 2026 (client-states-wars-diplomacy.md, "Tried on the owner's world"). Changes nothing.
    /// </summary>
    [DebugAction(Category, "Wars: show tension between neighbours", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void ShowTension()
    {
        if (Refused()) return;
        IReadOnlyList<WarTension> pairs = WarTensions.Now;
        int ticks = Find.TickManager.TicksGame;
        foreach (WarTension pair in pairs)
            Log.Message("[D'thorga Radio] Tension " + pair.Tension.ToString("0.000") + ": " + pair.a.Name + " / " + pair.b.Name
                + (pair.Colony ? " (the colony)" : "") + "; border " + pair.parts.Border.ToString("0.000") + " (" + (pair.facingA + pair.facingB) + " facing" + (pair.edges >= 0 ? ", " + pair.edges + " edges of border" : "") + ")"
                + ", hunger " + pair.parts.Hunger.ToString("0.000") + " (" + pair.hardA.ToString("0.00") + " beside " + pair.hardB.ToString("0.00") + ")"
                + ", losses " + pair.parts.Losses.ToString("0.000") + " (" + pair.lostByA.ToString("0.0") + " and " + pair.lostByB.ToString("0.0") + " lost)"
                + ", faith " + pair.parts.Faith.ToString("0.000") + ", goodwill " + pair.parts.Goodwill.ToString("0.000") + " (" + pair.goodwill + ")"
                + "; stronger " + pair.Stronger.Name + ", hope " + (System.Math.Max(pair.strengthA, pair.strengthB) / System.Math.Max(1e-9, System.Math.Min(pair.strengthA, pair.strengthB))).ToString("0.00")
                + "; over " + pair.parts.Cause + "; war: " + WarTensions.StandingOf(pair) + ".");
        int past = pairs.Count(pair => WarTensionRule.PastHalf(pair.Tension, WarTensions.F));
        int ready = pairs.Count(pair => WarTensions.StandingOf(pair) == WarStanding.WouldBegin);
        Say(pairs.Count + " pairs of neighbours meet; " + past + " are past half; " + ready + " would go to war at the line of " + WarTensions.Line.ToString("0.##")
            + ". Each pair's parts are in the log (tick " + ticks + ").");
    }

    /// <summary>
    /// The quadrum's measure of tension now (WA1, WA2, WA3): goodwill falls for pairs past half, a newly past pair is told, and each pair past the line
    /// whose stronger side has hope goes to war.
    /// </summary>
    [DebugAction(Category, "Wars: measure tension now and begin wars, as at a quadrum's turn (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void MeasureTension()
    {
        if (Refused()) return;
        int losses = GameComponent_PhobosWars.Current?.Losses.Count ?? 0;
        int fought = GameComponent_PhobosWars.Current?.Wars.Count(static war => war.Fought) ?? 0;
        if (!WarTensions.TurnNow()) { Say("Tension was not measured: nothing changed."); return; }
        int past = WarTensions.Now.Count(pair => WarTensionRule.PastHalf(pair.Tension, WarTensions.F));
        int foughtNow = GameComponent_PhobosWars.Current?.Wars.Count(static war => war.Fought) ?? 0;
        Say("Tension measured: " + WarTensions.Now.Count + " pairs meet, " + past + " past half; wars fought on our list: " + foughtNow + " (" + fought
            + " before); old losses on the ledger: " + (GameComponent_PhobosWars.Current?.Losses.Count ?? 0) + " (" + losses + " before).");
    }

    /// <summary>A quadrum of the wars on our list now (WA4, WA5): each war's fronts weighed, falls made, sieges counted.</summary>
    [DebugAction(Category, "Wars: weigh a quadrum of the wars on our list now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void WeighListedWars()
    {
        if (Refused()) return;
        int fought = GameComponent_PhobosWars.Current?.Wars.Count(static war => war.Fought) ?? 0;
        int fell = WarFronts.TurnNow();
        int sieges = GameComponent_PhobosWarEngine.Current?.sieges.Count ?? 0;
        Say(fell < 0 ? "The wars on our list were not weighed: nothing changed."
            : fought + " wars on our list weighed: " + fell + " towns changed hands; " + sieges + " towns held pressed or cut off.");
    }

    /// <summary>A quadrum's weariness and peace for the wars on our list now (WA6): each side measured, and each war that is over ended with its terms.</summary>
    [DebugAction(Category, "Wars: weigh weariness and make peace now, as at a quadrum's turn (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void WeighPeace()
    {
        if (Refused()) return;
        int fought = WarPeace.Stands().Count;
        int ended = WarPeace.TurnNow();
        Say(ended < 0 ? "Weariness was not weighed: nothing changed."
            : fought + " wars between two factions weighed: " + ended + " ended with their terms. Each side's run of hard times moved on by a quadrum.");
    }

    /// <summary>Ends a war on our list now (WA6), picked with how it ends: one side asks the other for peace, or both stop where they stand.</summary>
    [DebugAction(Category, "Wars: end a war now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void EndWar()
    {
        if (Refused()) return;
        List<WarStand> stands = WarPeace.Stands();
        if (stands.Count == 0) { Say("No war between two factions is fought on our list (the colony's own wars end at the radio desk): nothing changed."); return; }
        var options = stands.Select(stand => new DebugMenuOption(stand.war.a?.Name + " and " + stand.war.b?.Name, DebugMenuOptionMode.Action, () => PickEnd(stand.war))).ToList();
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    static void PickEnd(PhobosWar war)
    {
        void End(WorldWarEnd end)
        {
            Say(WarPeace.EndNow(war, end) ? "The war between " + war.a?.Name + " and " + war.b?.Name + " ended (" + end + "), with its terms: see the war news."
                : "That war could not be ended here: nothing changed.");
        }
        var options = new List<DebugMenuOption>
        {
            new(war.b?.Name + " asks for peace (" + war.a?.Name + " sets the terms)", DebugMenuOptionMode.Action, () => End(WorldWarEnd.FirstWins)),
            new(war.a?.Name + " asks for peace (" + war.b?.Name + " sets the terms)", DebugMenuOptionMode.Action, () => End(WorldWarEnd.SecondWins)),
            new("Both stop where they stand (each keeps what it holds)", DebugMenuOptionMode.Action, () => End(WorldWarEnd.Ceasefire)),
        };
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    static string Describe(WarStand stand) =>
        "lost " + stand.a.Weariness.Lost.ToString("P0") + " and " + stand.b.Weariness.Lost.ToString("P0") + " of their own towns, hard times "
        + stand.a.Weariness.HardRun + " and " + stand.b.Weariness.HardRun + " quadrums, fronts still " + stand.stillQuadrums + " quadrums"
        + (stand.a.CauseAnswered || stand.b.CauseAnswered ? ", the starter's cause answered" : "")
        + (stand.way == PeaceWay.None ? "; not ending" : "; ends at the next turn: " + stand.end + ", " + WarTensionRule.PeaceWord(stand.way));

    [DebugAction(Category, "Wars: what our war list holds", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void ShowList()
    {
        if (GameComponent_PhobosWars.Current is not { } store) return;
        var text = new StringBuilder();
        text.Append(WorldWarKeeper.StandsDown ? "RimPacts is active, so ours stands down. " : "")
            .Append(store.Keeping ? "Our list says who is at war. " : "Our list is not in use yet: being hostile is being at war. ");
        if (WorldWarKeeper.Prelude is { } prelude)
            text.Append("A World War looms round ").Append(prelude.a?.Name).Append(" and ").Append(prelude.b?.Name).Append(", to begin at tick ").Append(prelude.ends)
                .Append(prelude.colony switch { 1 or 2 => "; the colony joins side " + prelude.colony + ". ", -1 => "; the colony stays out. ", _ => "; the colony has not answered. " });
        if (store.WorldWar is { Fought: false } peace)
            text.Append("World War at peace since tick ").Append(peace.peaceMade).Append(" (").Append(peace.end).Append("); ")
                .Append(WorldWarKeeper.Waiting().Count).Append(" towns wait on the colony's word. ");
        else if (store.WorldWar is { } war)
            text.Append("World War since tick ").Append(war.begun).Append(": ").Append(Describe(war.first)).Append(" against ").Append(Describe(war.second))
                .Append("; ").Append(war.occupiers.Count).Append(" towns occupied, ").Append(war.before.Count).Append(" pairs' goodwill kept. ");
        Dictionary<PhobosWar, WarStand> stands = WarPeace.Stands().ToDictionary(static stand => stand.war);
        foreach (PhobosWar each in store.Wars)
        {
            text.Append(each.a?.Name).Append(" and ").Append(each.b?.Name).Append(each.Fought ? ": at war" : ": truce until tick " + each.truceEnds);
            if (each.Fought) text.Append(", ").Append(each.occupiers.Count).Append(" towns occupied");
            if (each.WithColony) text.Append(", score ").Append(each.score.ToString("+0;-0;0"));
            if (stands.TryGetValue(each, out WarStand? stand)) text.Append(", ").Append(Describe(stand));
            text.Append(". ");
        }
        Say(text.ToString().TrimEnd());
    }

    // ---- The colony's own wars (WA7 to WA9, Radio 0.468.0) ----

    static IEnumerable<Faction> Foes() => Find.FactionManager.AllFactionsListForReading.Where(ColonyWars.MayBeFoe);

    static void PickFoe(System.Func<Faction, bool> may, System.Action<Faction> then)
    {
        var options = Foes().Where(may).Select(f => new DebugMenuOption(f.Name, DebugMenuOptionMode.Action, () => then(f))).ToList();
        if (options.Count == 0) { Say("No faction fits: nothing changed."); return; }
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    /// <summary>A raid by a faction noted now, so the colony has a cause, and the colony declares on it at once, with no desk or courier.</summary>
    [DebugAction(Category, "Wars: the colony declares war on a faction, with a cause given (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void ColonyDeclares()
    {
        if (Refused()) return;
        PickFoe(f => ColonyWars.WarWith(f) == null, foe =>
        {
            ColonyWars.WrongNow(foe);
            if (ColonyWars.DeclareRefusal(foe) is { } no) { Say("A raid by " + foe.Name + " was noted, but the colony may not declare: " + no); return; }
            Say(ColonyWars.Declare(foe) is { } why ? "A raid by " + foe.Name + " was noted; the declaration was not sent: " + why
                : "A raid by " + foe.Name + " was noted, and the declaration is on its way (by radio from the desk, or by courier).");
        });
    }

    [DebugAction(Category, "Wars: a faction declares war on the colony now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void FoeDeclares()
    {
        if (Refused()) return;
        PickFoe(f => ColonyWars.WarWith(f) == null, foe => Say(ColonyWars.FoeDeclaresNow(foe) ? foe.Name + " declared war on the colony." : foe.Name + " could not declare: nothing changed."));
    }

    [DebugAction(Category, "Wars: move a colony war's score by 10 (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void ScoreUp() => MoveScore(10);

    [DebugAction(Category, "Wars: move a colony war's score by -10 (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void ScoreDown() => MoveScore(-10);

    static void MoveScore(int by)
    {
        if (Refused()) return;
        PickFoe(f => ColonyWars.WarWith(f) != null, foe =>
        {
            PhobosWar war = ColonyWars.WarWith(foe)!;
            ColonyWars.MoveScore(war, by);
            Say("The war with " + foe.Name + " now stands at " + war.score.ToString("+0;-0;0") + ".");
        });
    }

    [DebugAction(Category, "Wars: the colony asks a foe for peace now, answered at once (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void AskPeaceNow()
    {
        if (Refused()) return;
        PickFoe(f => ColonyWars.WarWith(f) != null, foe => Say(ColonyWars.AnswerNow(foe) ? foe.Name + " answered: see the notice." : "The colony is not at war with " + foe.Name + "."));
    }
    [DebugAction(Category, "Wars: weigh the colony's clients for its wars now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void WeighClientsNow()
    {
        if (Refused()) return;
        if (GameComponent_PhobosWars.Current is not { } store) return;
        var lines = new System.Collections.Generic.List<string>();
        foreach (PhobosWar war in store.Wars.Where(static w => w.Fought && w.WithColony))
        {
            ClientWars.Weigh(war);
            foreach (ClientState client in ClientStates.All)
                lines.Add((war.Foe?.Name ?? "?") + ": " + client.Name + " " + ClientWars.AnswerOf(client, war) + ", loyalty " + client.loyalty.ToString("0")
                    + (war.joined.Contains(client.faction!) ? " (fighting)" : ""));
        }
        Say(lines.Count == 0 ? "The colony fights no war of ours, or has no client states." : string.Join("\n", lines));
    }
}
