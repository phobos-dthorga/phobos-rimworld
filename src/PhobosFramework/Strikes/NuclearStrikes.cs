using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Framework.Work;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Strikes;

/// <summary>
/// A nuclear warhead of ours coming down on an open map (Framework 0.757.0; docs/development/strategic-submarine-tubes.md, TB9d; the owner's card
/// tb-warhead-next, "We make variants of all of these?"): the flash and its sound, D'thorga's strike (<see cref="NuclearStrikeWork"/>) at the map's
/// middle, its pulse told as every nuclear burst's is (<see cref="NuclearBursts"/>, so the map's radios go off the air), and our fallout on the
/// ground (<see cref="FalloutFields"/>). Open maps within the blast's <see cref="PhobosNuclearBlast.neighbourTiles"/> of the target, whether or not
/// the target's own map is open, take its heat and fallout drifting in (Framework 0.765.0; the owner's card tb-nuclear-neighbours, "Heat and
/// drifting fallout on open neighbouring maps too"), as InterRim Ballistic Missile's warheads do. The player's choices come from
/// <see cref="OptionsSource"/>.
/// </summary>
public static class NuclearStrikes
{
    /// <summary>
    /// Where a warhead of ours takes the player's choices (shelter, fires, fallout and the rest). D'thorga Patches' InterRim Ballistic Missile
    /// tie-in sets it to its own settings while it is loaded, so one set of choices serves both; otherwise the defaults (the owner's choice, card
    /// tb-nuclear-settings).
    /// </summary>
    public static Func<NuclearStrikeOptions>? OptionsSource;

    public static NuclearStrikeOptions Options()
    {
        try
        {
            if (OptionsSource?.Invoke() is { } options) return options;
        }
        catch (Exception error)
        {
            FrameworkMod.Logger.Warn("A strike's settings could not be read; using the defaults. " + error.Message);
        }
        return NuclearStrikeOptions.Defaults();
    }

    /// <summary>Strikes <paramref name="map"/> at its middle with <paramref name="blast"/>; <paramref name="weapon"/> names the missile in the
    /// damage and the log.</summary>
    public static void Strike(Map map, PhobosNuclearBlast blast, ThingDef? weapon, string label)
    {
        NuclearStrikeOptions options = Options();
        PhobosNuclearStrikeRulesDef rules = PhobosNuclearStrikeRulesDef.Rules;
        bool watching = Find.CurrentMap == map;
        // The flash: white while the fireball and blast are dealt with, as InterRim Ballistic Missile's strike does, only for a player watching.
        if (watching) ScreenFader.SetColor(Color.white);
        DamageDefOf.Bomb.soundExplosion?.PlayOneShotOnCamera(map);
        FrameWorkQueue.Enqueue(new NuclearStrikeWork(map, blast, rules, options, full: true, isTarget: watching, null, label, weapon,
            blast.coreDamage, blast.armourPenetration, penetratesRoof: false));
        NuclearBursts.Tell(map, map.Center, label);
        bool fallout = options.fallout && options.radiation && blast.fallout && !(map.Tile.Valid && map.Tile.LayerDef is { isSpace: true });
        if (fallout) FalloutFields.Lay(map, rules.falloutGraysPerHour, map.Center, rules.falloutPattern, blast.fireballRadius, label);
        FrameworkMod.Logger.Info($"A nuclear warhead ({label}) burst over {map.Parent?.Label ?? "a map"}: fireball {blast.fireballRadius}, blast "
            + $"{blast.blastRadius}, reach {blast.reach} cells; fallout {(fallout ? "laid" : "none")}; options: shelter {options.shelter}, fires {options.fires}"
            + (OptionsSource != null ? " (D'thorga Patches' settings)" : " (defaults)") + ".");
        if (Seen.Wants("framework.nuclear-strike", null, "on a map"))
            Seen.Note("framework.nuclear-strike", null, label + (fallout ? ", fallout laid" : ", no fallout"), "on a map",
                new[] { new KeyValuePair<string, double>("reach", blast.reach) });
    }

    /// <summary>
    /// The strike's heat, at the rules' neighbour distance, and its fallout drifting in from the target's side, on every open map other than
    /// <paramref name="struck"/> within the blast's neighbour tiles of <paramref name="target"/>. Gives how many maps it reached.
    /// </summary>
    public static int StrikeNeighbours(PlanetTile target, Map? struck, PhobosNuclearBlast blast, ThingDef? weapon, string label)
    {
        if (blast.neighbourTiles <= 0 || !target.Valid) return 0;
        List<Map> near = Find.Maps.Where(map => map != struck && map.Tile.Valid && map.Tile != target
            && WorldPlaces.TilesApart(map.Tile, target) <= blast.neighbourTiles + WorldPlaces.TouchingSlack).ToList();
        if (near.Count == 0) return 0;
        NuclearStrikeOptions options = Options();
        PhobosNuclearStrikeRulesDef rules = PhobosNuclearStrikeRulesDef.Rules;
        foreach (Map map in near)
        {
            FrameWorkQueue.Enqueue(new NuclearStrikeWork(map, blast, rules, options, full: false, isTarget: false, null, label, weapon,
                blast.coreDamage, blast.armourPenetration, penetratesRoof: false));
            bool fallout = options.fallout && options.radiation && blast.fallout && WorldPlaces.OnSurface(map.Tile);
            if (fallout) FalloutFields.DriftIn(map, rules.falloutGraysPerHour * rules.neighbourFalloutShare, target, rules.falloutPattern, label);
            FrameworkMod.Logger.Info($"A nuclear warhead ({label}) burst {WorldPlaces.TilesApart(map.Tile, target):0.#} tiles from "
                + $"{map.Parent?.Label ?? "a map"}: its heat at {rules.neighbourDistance} cells; fallout {(fallout ? "drifting in" : "none")}.");
            if (Seen.Wants("framework.nuclear-strike", null, "neighbour"))
                Seen.Note("framework.nuclear-strike", null, (map.Parent?.Label ?? "a map") + (fallout ? ", fallout drifting in" : ", no fallout"), "neighbour",
                    new[] { new KeyValuePair<string, double>("tiles", WorldPlaces.TilesApart(map.Tile, target)) });
        }
        return near.Count;
    }
}
