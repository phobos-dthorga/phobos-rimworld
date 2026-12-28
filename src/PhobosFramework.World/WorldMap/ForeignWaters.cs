using System;
using System.Collections.Generic;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>The figures of a boat caught in another side's water (Framework 0.974.0). One Def; the first loaded wins.</summary>
public class PhobosForeignWaterRulesDef : PhobosRulesDef
{
    public ForeignWaterFigures figures = new();
}

/// <summary>
/// How it ended for a boat caught under in another side's water (Framework 0.974.0): whose water, which boat, how, off which town, what share of the trust lost is booked (an
/// apology halves it), and for a boat held, the port and the days. For whoever keeps a side's trust, or tells the news.
/// </summary>
public sealed record WaterWord(Faction Owner, Thing Boat, WaterEnd End, string Place, float TrustShare, string Port = "", float Days = 0);

/// <summary>
/// Another side's water, and passing through it under (Framework 0.974.0; WM21 to WM25 in docs/development/strategic-submarine-world.md): its water is the coastal water it
/// holds (<see cref="Territory"/>), and a boat under in it is in breach, unless hers has a passage treaty with it or is its ally (<see cref="Crossing.Grants"/>). It answers for
/// any side's boat. What is done about a boat is the vehicle part's, which knows how she is.
/// <para>Cost: one array read a question.</para>
/// </summary>
public static class ForeignWaters
{
    public static ForeignWaterFigures F => PhobosRulesDef.Current<PhobosForeignWaterRulesDef>().figures;

    /// <summary>Whether a boat that cannot leave, or will not, is taken in and held: the setting "Boats can be held in others' water".</summary>
    public static bool HoldsBoats => FrameworkMod.Settings.boatsHeld;

    /// <summary>How it was settled for a boat caught in another side's water.</summary>
    public static event Action<WaterWord>? Settled;

    /// <summary>Whether a side has granted another passage over its land and through its water: its ally's or a passage treaty's, and always its own.</summary>
    public static bool Grants(Faction holder, Faction? to)
    {
        if (to == null || holder == to) return true;
        if (to.IsPlayer) return Crossing.Grants(holder);
        return holder.RelationKindWith(to) == FactionRelationKind.Ally || holder.IsPlayer && GameComponent_PhobosWars.Current?.Binds(to, TreatyBinds.Passage) == true;
    }

    /// <summary>The side in whose water a boat of this side's would be in breach under this tile; null in the open sea, its own water and a friend's.</summary>
    public static Faction? ClosedTo(Faction? side, PlanetTile tile) =>
        side != null && Territory.On && Territory.HolderAt(tile) is { } holder && Find.WorldGrid[tile].WaterCovered && !Grants(holder, side) ? holder : null;

    /// <summary>
    /// Settles it: a boat of the colony's caught in their water is a wrong in their ledger for a year, which their plans of attack may name (WM25); it never adds a raid. Then
    /// tells.
    /// </summary>
    public static void Settle(WaterWord word, PlanetTile where)
    {
        if (word.End != WaterEnd.Returned && word.Boat.Faction is { IsPlayer: true })
            GameComponent_PhobosWars.Current?.NoteColonyWrong(word.Owner, PhobosColonyWrongKind.BoatInWater, where, Find.TickManager.TicksGame, word.Place);
        if (Seen.Wants("framework.foreign-water", word.Boat, word.End.ToString()))
            Seen.Note("framework.foreign-water", word.Boat, word.Owner.Name + ", off " + word.Place, word.End.ToString(),
                new[] { new KeyValuePair<string, double>("share", word.TrustShare), new KeyValuePair<string, double>("days", word.Days) });
        try
        {
            Settled?.Invoke(word);
        }
        catch (Exception error)
        {
            FrameworkMod.Logger.Error("What follows a boat caught off " + word.Place + " failed in a listener; the game carries on. " + error);
        }
    }
}
