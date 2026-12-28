using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Who holds a town now, apart from who owns it (Framework 0.635.0; docs/development/client-states-wars-diplomacy.md, WW2). In a World War a captured
/// town keeps its owner: RimPacts writes the occupier into a list of its own (<c>wwOccupier</c>, a town's world-object ID to the occupier's faction load
/// ID) and builds the town's map for the occupier. So "who has this town now" is the occupier where there is one, and the owner otherwise.
/// <para><b>The one reader of RimPacts' list</b> (the code guard <c>town-holder</c>): RimPacts is optional, so it is read by name, and anything of ours that
/// needs the list asks here. Without RimPacts, the occupations of a World War of ours come from <see cref="GameComponent_PhobosWars"/>, and so they do
/// once the move off RimPacts has carried its World War into ours (Framework 0.658.0, MV5), even while RimPacts is still loaded.</para>
/// <para>Cost: a dictionary look-up per question; the RimPacts component is found once per world.</para>
/// </summary>
public static class TownHolders
{
    const string ComponentTypeName = "RimPacts.WorldComponent_RimPacts";
    const string LedgerField = "wwOccupier";

    static World? world;
    static WorldComponent? component;
    static System.Reflection.FieldInfo? ledgerField;
    static bool failed;

    /// <summary>Whether RimPacts is loaded and its list of occupied towns can be read.</summary>
    public static bool RimPactsReadable => RimPactsLedger(out _) != null;

    /// <summary>The faction that holds a town against its owner, or null where nobody does.</summary>
    public static Faction? OccupierOf(Settlement town)
    {
        Faction? occupier;
        GameComponent_PhobosWars? ours = GameComponent_PhobosWars.Current;
        if (ours?.CarriedFromRimPacts != true && RimPactsLedger(out _) is { } ledger)
            occupier = ledger.TryGetValue(town.ID, out int id) && id != 0 ? FactionByLoadId(id) : null;
        else occupier = ours?.OccupierOf(town);  // ours where RimPacts' cannot be read, or once the move carried it: one system at a time
        return occupier == town.Faction ? null : occupier;
    }

    /// <summary>Who has the town now: its occupier, or else its owner.</summary>
    public static Faction? Of(Settlement town) => OccupierOf(town) ?? town.Faction;

    /// <summary>Who has the town now, unless that is the player's own faction: then its owner, since the colony keeps no economy or voice of a town it holds.</summary>
    public static Faction? OfOthers(Settlement town) => OccupierOf(town) is { IsPlayer: false } occupier ? occupier : town.Faction;

    /// <summary>Whether a town is held by a faction other than its owner.</summary>
    public static bool Occupied(Settlement town) => OccupierOf(town) != null;

    /// <summary>
    /// RimPacts' list of occupied towns, live (a write changes RimPacts' own state), and the component it lives on; null without RimPacts, or when its shape
    /// has changed (said once in the log).
    /// </summary>
    public static Dictionary<int, int>? RimPactsLedger(out WorldComponent? found)
    {
        found = null;
        if (failed || Find.World is not { } now || OptionalMods.TypeNamed(ComponentTypeName) is not { } type) return null;
        if (now != world)
        {
            world = now;
            component = now.components.FirstOrDefault(each => type.IsInstanceOfType(each));
        }
        if (component == null) return null;
        if (ledgerField == null)
        {
            if (AccessTools.Field(type, LedgerField) is not { } field || field.FieldType != typeof(Dictionary<int, int>))
            {
                failed = true;
                FrameworkMod.Logger.Warn("RimPacts' list of occupied towns has changed shape, so each town counts as held by its owner.");
                return null;
            }
            ledgerField = field;
        }
        found = component;
        return ledgerField.GetValue(component) as Dictionary<int, int>;
    }

    static Faction? FactionByLoadId(int id)
    {
        List<Faction> all = Find.FactionManager.AllFactionsListForReading;
        for (int i = 0; i < all.Count; i++)
            if (all[i].loadID == id) return all[i];
        return null;
    }
}
