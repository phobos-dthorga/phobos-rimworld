using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// RimPacts' World War occupation, read by name (RimPacts is optional, so nothing here references it). In a World War RimPacts never moves a
/// captured town's owner: it writes the winner into its own ledger (<c>wwOccupier</c>, a town's world-object ID to the occupier's faction
/// load ID) and builds the town's map for the occupier, so the garrison there is the occupier's.
/// <para>
/// Why it is here (12 Dec 2026): the owner's client town Toxo, of the Ryūmon Protectorate, was occupied by The Cannibal Lineup and could not be
/// freed in play. RimPacts' patch on the game's defeat check counts no town as beaten while its owner is friendly to the player, and its
/// order to the puppet to attack refuses a town the puppet already owns. The dev action <c>ClientStateDebugActions.FreeOccupiedTown</c> uses
/// <see cref="Free"/> to hand such a town back. The move off RimPacts (docs/development/client-states-wars-diplomacy.md, MV rows) reads the
/// ledger through <see cref="All"/> rather than a second reader.
/// </para>
/// Services decide; nothing here draws or words a message.
/// </summary>
public static class RimPactsOccupation
{
    /// <summary>RimPacts' counter that tells its own caches the ledger changed; it raises it whenever it writes the ledger.</summary>
    const string LedgerVersionField = "wwCountVer";

    /// <summary>RimPacts' world-map paint of who holds each town, redrawn when marked.</summary>
    const string OverlayRedraw = "RimPacts.WorldWarOverlay:MarkDirty";

    /// <summary>How long the handed-back garrison waits before it would assault, were its faction ever hostile: the game's own figure for a town's garrison.</summary>
    const int GarrisonDelayBeforeAssault = 25000;

    /// <summary>A town RimPacts marks occupied: its owner as the game holds it, and the faction RimPacts says holds it.</summary>
    public readonly record struct Occupied(Settlement Town, Faction? Owner, Faction Occupier);

    /// <summary>What handing a town back did: whether the ledger mark was cleared, and on the town's map, if one is open, what changed hands.</summary>
    public readonly record struct Freed(bool MarkCleared, int People, int Guarding, int Things);

    /// <summary>Whether RimPacts is loaded and its ledger can be read.</summary>
    public static bool Readable => Ledger(out _) != null;

    /// <summary>Every town RimPacts marks occupied by a faction other than its owner, by name.</summary>
    public static List<Occupied> All()
    {
        var found = new List<Occupied>();
        if (Ledger(out _) is not { Count: > 0 } ledger) return found;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (ledger.TryGetValue(town.ID, out int id) && id != 0 && FactionByLoadId(id) is { } occupier && occupier != town.Faction)
                found.Add(new Occupied(town, town.Faction, occupier));
        return found.OrderBy(static each => each.Town.Label).ToList();
    }

    /// <summary>The faction RimPacts says holds <paramref name="town"/>, or null when it marks none (or RimPacts is not loaded).</summary>
    public static Faction? OccupierOf(Settlement town) =>
        Ledger(out _) is { } ledger && ledger.TryGetValue(town.ID, out int id) && id != 0 ? FactionByLoadId(id) : null;

    /// <summary>
    /// Hands <paramref name="town"/> back to its owner: clears RimPacts' occupation mark, and on the town's map, if one is open, gives the owner
    /// the occupier's people (not prisoners or guests of anyone) and things there, and sets the people who can fight to guard the town as
    /// a garrison does. Scores and capture counts in RimPacts' World War are left as they are.
    /// </summary>
    public static Freed Free(Settlement town)
    {
        if (Ledger(out WorldComponent? component) is not { } ledger || !ledger.TryGetValue(town.ID, out int id)) return default;
        Faction? occupier = FactionByLoadId(id);
        ledger.Remove(town.ID);
        Changed(component);

        if (town.Map is not { } map || town.Faction is not { } owner || occupier == null || occupier == owner) return new Freed(true, 0, 0, 0);
        List<Pawn> people = map.mapPawns.AllPawns.Where(pawn => pawn.Faction == occupier && !pawn.Dead && pawn.HostFaction == null && !pawn.IsPrisoner).ToList();
        foreach (Pawn pawn in people) pawn.SetFaction(owner);
        List<Thing> things = map.listerThings.AllThings.Where(thing => thing is not Pawn && thing is not Corpse && thing.Faction == occupier).ToList();
        foreach (Thing thing in things) thing.SetFaction(owner);
        List<Pawn> guards = people.Where(static pawn => pawn.Spawned && !pawn.Downed && pawn.RaceProps.Humanlike).ToList();
        if (guards.Count > 0) LordMaker.MakeNewLord(owner, new LordJob_DefendBase(owner, map.Center, GarrisonDelayBeforeAssault), map, guards);
        return new Freed(true, people.Count, guards.Count, things.Count);
    }

    /// <summary>
    /// Empties RimPacts' ledger (the move off RimPacts, MV5, once ours holds its occupations, so RimPacts never acts on them again while it is still
    /// loaded). Towns' maps are left as they are. How many marks it held.
    /// </summary>
    internal static int ClearAll()
    {
        if (Ledger(out WorldComponent? component) is not { } ledger) return 0;
        int marks = ledger.Count;
        ledger.Clear();
        Changed(component);
        return marks;
    }

    /// <summary>Tells RimPacts its ledger changed, as it does itself: its counter raised, and its map paint redrawn.</summary>
    static void Changed(WorldComponent? component)
    {
        if (component != null && AccessTools.Field(component.GetType(), LedgerVersionField) is { } version && version.GetValue(component) is int count)
            version.SetValue(component, count + 1);
        AccessTools.Method(OverlayRedraw)?.Invoke(null, null);
    }

    /// <summary>RimPacts' ledger, live (writes change RimPacts' own state), or null without RimPacts or when its shape has changed: read by the Framework's one reader.</summary>
    static Dictionary<int, int>? Ledger(out WorldComponent? component) => TownHolders.RimPactsLedger(out component);

    static Faction? FactionByLoadId(int id) => Find.FactionManager.AllFactionsListForReading.FirstOrDefault(faction => faction.loadID == id);
}
