using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The war engine's first part (Radio 0.422.0; docs/development/client-states-wars-diplomacy.md, WW1, WW3, WW8, WW10): begins and ends a World War of
/// ours on D'thorga Framework's saved list (<see cref="GameComponent_PhobosWars"/>). Fronts, weariness and peace terms (WW5 to WW7) and how a war grows
/// into a World War (WW4) come after it. <b>It stands down while RimPacts is active</b>: one system at a time, so ours never runs a war while
/// RimPacts runs one.
/// <para>Cost: nothing ticks; relations are set once at each end of a war (about 150 pairs for 17 factions).</para>
/// </summary>
public static class WorldWarKeeper
{
    internal static WorldWarFigures F => RadioRulesDef.Current.worldWar;

    /// <summary>Whether ours stands down: RimPacts is active, and keeps the world's wars itself.</summary>
    public static bool StandsDown => ClientStates.RimPactsActive;

    static GameComponent_PhobosWars? Store => StandsDown ? null : GameComponent_PhobosWars.Current;

    /// <summary>The World War of ours being fought, or null.</summary>
    public static PhobosWorldWar? Fought => Store?.WorldWar;

    /// <summary>
    /// Two blocs drawn from the world's own ties round two leaders (WW3): each leader with every faction allied to it and not to the other. A faction
    /// allied to both, or to neither, stays out. Where the colony joins a side, its client states join with it (WW10).
    /// </summary>
    public static (PhobosBloc first, PhobosBloc second) DrawBlocs(Faction leaderA, Faction leaderB, string nameA, string nameB)
    {
        var a = new List<Faction>();
        var b = new List<Faction>();
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction == leaderA || faction == leaderB || faction.defeated || faction.Hidden || ClientStates.Of(faction) != null) continue;
            bool withA = Allied(faction, leaderA), withB = Allied(faction, leaderB);
            if (withA && !withB) a.Add(faction);
            else if (withB && !withA) b.Add(faction);
        }
        Faction? player = Faction.OfPlayerSilentFail;
        List<Faction>? colonySide = player == null ? null : a.Contains(player) || leaderA == player ? a : b.Contains(player) || leaderB == player ? b : null;
        if (colonySide != null)
            foreach (ClientState client in ClientStates.All)
                if (client.faction is { defeated: false } faction && !colonySide.Contains(faction)) colonySide.Add(faction);
        return (PhobosBloc.Form(nameA, leaderA, a), PhobosBloc.Form(nameB, leaderB, b));
    }

    static bool Allied(Faction faction, Faction leader) => faction.RelationKindWith(leader) == FactionRelationKind.Ally;

    /// <summary>
    /// Begins a World War of ours between two blocs and sets their relations once (WW8): hostile across, friendly within, each pair's figure before
    /// kept for the peace. Null where ours stands down, or one is already fought.
    /// </summary>
    public static PhobosWorldWar? Begin(PhobosBloc first, PhobosBloc second, string cause)
    {
        if (Store is not { } store || store.BeginWorldWar(first, second, Find.TickManager.TicksGame, cause) is not { } war) return null;
        WarRelations.Begin(war, F, OwnTies);
        return war;
    }

    /// <summary>
    /// Ends the World War of ours with no terms, giving back each pair's goodwill from before it (WW8). The peace with terms is WW7's, built next; until
    /// then this is the dev action's. How many pairs were given back, or -1 with no war of ours.
    /// </summary>
    public static int EndWithoutTerms()
    {
        if (Store is not { WorldWar: { } war } store) return -1;
        int restored = WarRelations.Restore(war);
        store.EndWorldWar();
        return restored;
    }

    /// <summary>A client and the colony, its patron, keep the ties that are their own: the war never sets them (WW10).</summary>
    static bool OwnTies(Faction a, Faction b) => a.IsPlayer && ClientStates.Of(b) != null || b.IsPlayer && ClientStates.Of(a) != null;
}
