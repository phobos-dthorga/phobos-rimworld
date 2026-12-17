using System;
using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>How a missile's arrival ended (Framework 0.747.0), for its letter and its seen-in-play note.</summary>
public enum StrikeEnd
{
    /// <summary>Its warhead burst on an open map.</summary>
    OnMap,
    /// <summary>It came down on thick rock roof and burst on the mountain: nothing below was hurt.</summary>
    OnMountain,
    /// <summary>No map was open: a town's record took it, by sums.</summary>
    BySums,
    /// <summary>Nothing was there to strike.</summary>
    Nothing,
}

/// <summary>
/// What a missile of ours does as it arrives (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB6 to TB8). On an open map its
/// warhead bursts at the map's middle (TB7), with the game's own explosion, unless thick rock roof is over that cell: then it bursts on the
/// mountain, as the game stops a falling shell there (the cross-map rules, 5). With no map open a town takes it by sums on its record (the
/// owner's card, SB49): its people killed are a loss of the Framework's town losses, and <see cref="StruckTown"/> tells the Radio Framework, whose
/// town remembers it. Every end is told by letter, and never by showing what the colony could not see (the cross-map rules, 6).
/// </summary>
public static class MissileStrikes
{
    /// <summary>A town with no map open was struck, and lost this many of its people.</summary>
    public static event Action<Settlement, WorldObject_PhobosMissile, int>? StruckTown;

    /// <summary>The missile has arrived: strike, and tell.</summary>
    public static void Arrive(WorldObject_PhobosMissile missile)
    {
        PhobosLaunchLoadExtension? figures = missile.Figures;
        if (figures == null)
        {
            FrameworkMod.Logger.Warn($"A missile arrived at {missile.ToName} with no load figures ({missile.Load?.defName ?? "none"}); it does nothing.");
            return;
        }
        MapParent? parent = Find.WorldObjects.MapParentAt(missile.To);
        StrikeEnd end;
        int people = 0;
        if (parent is { HasMap: true } && parent.Map is { } map)
        {
            IntVec3 cell = map.Center;
            if (cell.GetRoof(map) is { isThickRoof: true })
            {
                end = StrikeEnd.OnMountain;
            }
            else
            {
                GenExplosion.DoExplosion(cell, map, figures.blastRadius, figures.BlastDamage, null, figures.blastDamage);
                end = StrikeEnd.OnMap;
            }
        }
        else if (Find.WorldObjects.SettlementAt(missile.To) is { } town)
        {
            people = figures.peopleKilled;
            TownLosses.Struck(town, people);
            StruckTown?.Invoke(town, missile, people);
            end = StrikeEnd.BySums;
        }
        else
        {
            end = StrikeEnd.Nothing;
        }
        Tell(missile, end, parent, people);
        FrameworkMod.Logger.Info($"A missile ({missile.Load?.defName}) arrived at {missile.ToName}: {end}" + (people > 0 ? $", {people} killed by sums." : "."));
        if (Seen.Wants("framework.missile-strike", null, end.ToString()))
            Seen.Note("framework.missile-strike", null, missile.ToName, end.ToString(),
                new[] { new KeyValuePair<string, double>("km", missile.GroundKm), new KeyValuePair<string, double>("people", people) });
    }

    /// <summary>A missile defence stopped it before it arrived.</summary>
    public static void Stopped(WorldObject_PhobosMissile missile, string by)
    {
        bool theirs = missile.HostileToPlayer;
        Find.LetterStack.ReceiveLetter(
            "PhobosMissile_StoppedLabel".Translate(),
            (theirs ? "PhobosMissile_StoppedTheirs" : "PhobosMissile_StoppedOurs").Translate(missile.ToName.Named("PLACE"), by.Named("BY")),
            theirs ? LetterDefOf.PositiveEvent : LetterDefOf.NegativeEvent, new GlobalTargetInfo(missile.To));
        FrameworkMod.Logger.Info($"A missile bound for {missile.ToName} was stopped by {by}.");
        if (Seen.Wants("framework.missile-stopped", null)) Seen.Note("framework.missile-stopped", null, missile.ToName, by);
    }

    static void Tell(WorldObject_PhobosMissile missile, StrikeEnd end, MapParent? parent, int people)
    {
        bool theirs = missile.HostileToPlayer;
        bool home = parent is { Faction: { IsPlayer: true } };
        NamedArgument place = missile.ToName.Named("PLACE");
        string text = end switch
        {
            StrikeEnd.OnMap => (theirs ? "PhobosMissile_StruckUs" : "PhobosMissile_StruckMap").Translate(place),
            StrikeEnd.OnMountain => "PhobosMissile_OnMountain".Translate(place),
            StrikeEnd.BySums => "PhobosMissile_StruckTown".Translate(place, people.Named("COUNT")),
            _ => "PhobosMissile_StruckNothing".Translate(place),
        };
        LetterDef kind = theirs && home && end == StrikeEnd.OnMap ? LetterDefOf.ThreatBig : LetterDefOf.NeutralEvent;
        Find.LetterStack.ReceiveLetter("PhobosMissile_ArrivedLabel".Translate(place), text, kind,
            parent is { HasMap: true } ? new GlobalTargetInfo(parent.Map.Center, parent.Map) : new GlobalTargetInfo(missile.To));
    }
}
