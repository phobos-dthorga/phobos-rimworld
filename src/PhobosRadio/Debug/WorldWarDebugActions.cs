using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// Dev actions for World Wars of ours (Radio 0.422.0; client-states-wars-diplomacy.md, WW1, WW3, WW8), to try them in a game without RimPacts. These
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

    [DebugAction(Category, "Wars: what our war list holds", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void ShowList()
    {
        if (GameComponent_PhobosWars.Current is not { } store) return;
        var text = new StringBuilder();
        text.Append(WorldWarKeeper.StandsDown ? "RimPacts is active, so ours stands down. " : "")
            .Append(store.Keeping ? "Our list says who is at war. " : "Our list is not in use yet: being hostile is being at war. ");
        if (store.WorldWar is { } war)
            text.Append("World War since tick ").Append(war.begun).Append(": ").Append(Describe(war.first)).Append(" against ").Append(Describe(war.second))
                .Append("; ").Append(war.occupiers.Count).Append(" towns occupied, ").Append(war.before.Count).Append(" pairs' goodwill kept. ");
        foreach (PhobosWar each in store.Wars)
            text.Append(each.a?.Name).Append(" and ").Append(each.b?.Name).Append(each.Fought ? ": at war" : ": truce until tick " + each.truceEnds).Append(". ");
        Say(text.ToString().TrimEnd());
    }
}
