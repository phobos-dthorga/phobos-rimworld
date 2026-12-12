using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What the move does with RimPacts' World War (MV5): the player chooses, and neither is chosen for them (the owner's card 6).</summary>
public enum WorldWarCarry
{
    /// <summary>Its blocs, members, occupied towns and kept goodwill go on in a World War of ours.</summary>
    Keep,
    /// <summary>Carried, then ended at once in a ceasefire on present lines (slice 3's card 5).</summary>
    End,
}

public static partial class RimPactsMove
{
    /// <summary>What carrying the wars did (MV4, MV5).</summary>
    public readonly record struct WarsMoved(int Wars, int Truces, int Treaties, int Occupied, int GoodwillKept, bool WorldWar, bool Ended, int ClientTownsBack);

    /// <summary>
    /// Why the wars cannot be carried now, or null (MV4): RimPacts readable, its client moved first (while RimPacts holds a client, its daily jobs
    /// would go on making that faction's treaties and ties), and not carried already.
    /// </summary>
    public static string? WarsRefusal(MoveLook look)
    {
        GameComponent_PhobosWars? store = GameComponent_PhobosWars.Current;
        return look.Problems.Count > 0 ? "PhobosRadioMove_Problems".Translate(string.Join(", ", look.Problems).Named("NAMES")).Resolve()
            : store == null ? "PhobosRadioMove_Problems".Translate(nameof(GameComponent_PhobosWars).Named("NAMES")).Resolve()
            : store.CarriedFromRimPacts ? "PhobosRadioMove_WarsCarried".Translate().Resolve()
            : look.client != null ? "PhobosRadioMove_ClientFirst".Translate(look.client.Name.Named("NAME")).Resolve()
            : look.worldWar != null && store.WorldWar != null ? "PhobosRadioMove_OursHasWorldWar".Translate().Resolve()
            : null;
    }

    /// <summary>
    /// RimPacts' wars move into ours (MV4, MV5; the owner's cards of 13 Dec 2026). Each war goes on as a war of ours from the day it began, and each
    /// live truce holds to its end; the colony's treaties go on the record (they do nothing more); alliances between other factions are the game's
    /// relations already, and stay so. Its World War is carried whole (its blocs, their names and leaders, the towns they began with, every occupied
    /// town by RimPacts' own list, and the goodwill it kept for the peace), then kept or ended as the player chose. The wars between its blocs are
    /// the World War itself, so they are not carried as wars of their own.
    /// <para>Then RimPacts' World War is left empty (not active, no sides, no occupied towns, no goodwill to give back), and the wars between its
    /// blocs leave RimPacts' list, so it never acts on them again, nor gives goodwill back a second time, before it is switched off. From then on
    /// ours says who is at war and who holds a town.</para>
    /// <para>Cost: once, when asked: RimPacts' lists, and every town once.</para>
    /// </summary>
    public static WarsMoved? MoveWars(WorldWarCarry carry, out string? refused)
    {
        MoveLook look = Look();
        refused = WarsRefusal(look);
        if (refused != null || Instance is not { } rp || GameComponent_PhobosWars.Current is not { } store) return null;
        int now = Find.TickManager.TicksGame;

        foreach (MoveTreaty treaty in look.treaties)
            store.Record(new PhobosTreatyRecord
            {
                label = treaty.label, kind = treaty.defName, faction = treaty.faction, factionName = treaty.faction?.Name ?? "",
                began = treaty.began, ends = treaty.ends, recorded = now,
            });

        PhobosWorldWar? war = look.worldWar is { } theirs ? CarryWorldWar(rp, theirs, store, now) : null;
        int wars = 0, truces = 0;
        foreach ((Faction a, Faction b, int begun) in look.wars)
        {
            if (a.defeated || b.defeated || war != null && war.Opposed(a, b)) continue;
            PhobosWar ours = store.Begin(a, b, now, "carried");
            if (begun >= 0 && begun < ours.begun) ours.begun = begun;
            wars++;
        }
        foreach ((Faction a, Faction b, int ends) in look.truces)
        {
            if (a.defeated || b.defeated || ends <= now || store.AtWar(a, b)) continue;
            store.Truce(a, b, now, ends - now);
            truces++;
        }
        store.MarkCarriedFromRimPacts();
        SetAside(rp, war);

        int back = 0;
        if (war != null && carry == WorldWarCarry.End) back = WorldWarKeeper.EndCarried(store, war);
        int occupied = look.worldWar?.OccupiedCount ?? 0, kept = look.worldWar?.goodwillKept ?? 0;
        string variant = war == null ? "none" : carry == WorldWarCarry.End ? "end" : "keep";
        if (Seen.Wants("radio.rimpacts-wars-moved", null, variant))
            Seen.Note("radio.rimpacts-wars-moved", null, wars + " wars, " + truces + " truces, " + look.treaties.Count + " treaties recorded", variant, new[]
            {
                new KeyValuePair<string, double>("wars", wars), new KeyValuePair<string, double>("truces", truces),
                new KeyValuePair<string, double>("treaties", look.treaties.Count), new KeyValuePair<string, double>("occupied", occupied),
                new KeyValuePair<string, double>("goodwill", kept), new KeyValuePair<string, double>("back", back),
            });
        return new WarsMoved(wars, truces, look.treaties.Count, occupied, kept, war != null, war != null && carry == WorldWarCarry.End, back);
    }

    /// <summary>
    /// RimPacts' World War as one of ours (MV5, WR8): its blocs as RimPacts drew them, with the towns each began with by RimPacts' own count; every
    /// occupied town by RimPacts' list; and its kept goodwill, pair by pair, for our peace to give back. Its relations are already set, so ours sets
    /// none. Its fronts begin to be measured from today: RimPacts' scores and timers are not carried (MV4).
    /// </summary>
    static PhobosWorldWar? CarryWorldWar(object rp, MoveWorldWar theirs, GameComponent_PhobosWars store, int now)
    {
        PhobosBloc first = Bloc(theirs.firstName, theirs.firstLeader, theirs.first, Ints(rp, "wwTotalIds1"));
        PhobosBloc second = Bloc(theirs.secondName, theirs.secondLeader, theirs.second, Ints(rp, "wwTotalIds2"));
        if (first.leader == null || second.leader == null) return null;
        if (store.BeginWorldWar(first, second, theirs.begun >= 0 && theirs.begun <= now ? theirs.begun : now, "carried") is not { } war) return null;
        war.lastMoved = now;
        foreach (RimPactsOccupation.Occupied town in RimPactsOccupation.All()) store.Occupy(town.Town, town.Occupier);
        List<int> a = Ints(rp, "wwRelA"), b = Ints(rp, "wwRelB"), before = Ints(rp, "wwRelPrev"), kinds = Ints(rp, "wwRelPrevKind");
        var factions = Find.FactionManager.AllFactionsListForReading.ToDictionary(static f => f.loadID);
        for (int i = 0; i < a.Count && i < b.Count && i < before.Count; i++)
        {
            if (!factions.TryGetValue(a[i], out Faction? x) || !factions.TryGetValue(b[i], out Faction? y)) continue;
            // RimPacts keeps the standing as the game's own numbers (0 hostile, 1 neutral, 2 ally); where it kept none, neutral, and the game's
            // thresholds decide from the goodwill.
            var kind = i < kinds.Count && kinds[i] is >= 0 and <= 2 ? (FactionRelationKind)kinds[i] : FactionRelationKind.Neutral;
            war.before.Add(new PhobosGoodwillBefore(x, y, before[i], kind));
        }
        return war;
    }

    /// <summary>A bloc as RimPacts drew it, led by its core faction; its starting towns as RimPacts counted them, or those its members hold now.</summary>
    static PhobosBloc Bloc(string name, Faction? leader, List<Faction> members, List<int> startingTowns)
    {
        leader ??= members.FirstOrDefault();
        if (leader == null) return new PhobosBloc { name = name };
        PhobosBloc bloc = PhobosBloc.Form(name, leader, members);
        if (startingTowns.Count > 0) bloc.startingTowns = startingTowns.Distinct().ToList();
        return bloc;
    }

    static List<int> Ints(object rp, string field) =>
        AccessTools.Field(rp.GetType(), field)?.GetValue(rp) is IEnumerable<int> values ? values.ToList() : new List<int>();

    /// <summary>
    /// RimPacts' World War left empty, and the wars between its blocs gone from its list (MV5): it is no longer active, has no sides or occupied
    /// towns, and has no goodwill left to give back, so its own end can never come and undo ours. Nothing else of RimPacts is touched; its marks on
    /// people are taken off last (MV6).
    /// </summary>
    static void SetAside(object rp, PhobosWorldWar? war)
    {
        if (war == null) return;
        System.Type type = rp.GetType();
        if (AccessTools.Field(type, "wars")?.GetValue(rp) is IList pairs)
            for (int i = pairs.Count - 1; i >= 0; i--)
                if (pairs[i] is { } pair && AccessTools.Field(pair.GetType(), "a")?.GetValue(pair) is Faction a
                    && AccessTools.Field(pair.GetType(), "b")?.GetValue(pair) is Faction b && war.Opposed(a, b))
                    pairs.RemoveAt(i);
        foreach (string list in new[] { "wwRelA", "wwRelB", "wwRelPrev", "wwRelPrevKind" })
            (AccessTools.Field(type, list)?.GetValue(rp) as IList)?.Clear();
        (AccessTools.Field(type, "wwSideByFaction")?.GetValue(rp) as IDictionary)?.Clear();
        RimPactsOccupation.ClearAll();
        AccessTools.Field(type, "wwActive")?.SetValue(rp, false);
    }
}
