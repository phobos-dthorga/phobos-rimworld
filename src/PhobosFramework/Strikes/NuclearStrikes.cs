using System;
using Phobos.Framework.Health;
using Phobos.Framework.Work;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Strikes;

/// <summary>
/// A nuclear warhead of ours coming down on an open map (Framework 0.757.0; docs/development/strategic-submarine-tubes.md, TB9d; the owner's card
/// tb-warhead-next, "We make variants of all of these?"): the flash and its sound, D'thorga's strike (<see cref="NuclearStrikeWork"/>) at the map's
/// middle, its pulse told as every nuclear burst's is (<see cref="NuclearBursts"/>, so the map's radios go off the air), and our fallout on the
/// ground (<see cref="FalloutFields"/>). Only the struck map is hit: a neighbouring map is not, as InterRim Ballistic Missile's larger warheads
/// reach (agent's choice). The player's choices come from <see cref="OptionsSource"/>.
/// </summary>
public static class NuclearStrikes
{
    /// <summary>
    /// Where a warhead of ours takes the player's choices (shelter, fires, fallout and the rest). D'thorga Patches' InterRim Ballistic Missile
    /// tie-in sets it to its own settings while it is loaded, so one set of choices serves both; otherwise the defaults (agent's choice, card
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
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("reach", blast.reach) });
    }
}
