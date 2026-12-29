using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Recon;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The anti-satellite missile fired at a place in orbit (Radio 0.605.0; docs/development/things-in-orbit.md, TO9 to TO13 and TO17; the owner's cards of 29
/// Dec 2026: to-warning, "You are asked, and they are called", and to-after-strike, "Its faction, and trade in orbit suffers"). The launcher
/// (<see cref="CompSatelliteMissileLauncher"/>) holds the order; what may be struck, what it costs and what follows are decided here, and what a place
/// is comes from <see cref="OrbitThings"/>.
/// <para>Whom to strike is the player's alone: nothing here ever picks a target or fires by itself. No roll: a hit is certain once a radar holds the target
/// and it is in reach. Never struck: the player's own, a place where the player has a ship or people, what a contract or a quest names, colonists adrift,
/// what would only be put back, and whatever no source speaks for.</para>
/// <para>Cost: nothing unless a launcher is selected, holds an order at such a place, or a missile lands; then one walk over the world's objects.</para>
/// </summary>
public static class OrbitStrikes
{
    /// <summary>How long a place that is not an enemy's is given to clear out, in ticks: an hour [the owner's card].</summary>
    public const int WarningTicks = GenDate.TicksPerHour;
    /// <summary>The goodwill lost with its people when a warned strike is called off [A].</summary>
    public const int CalledOffGoodwill = 10;
    /// <summary>The goodwill lost with every other faction at peace, with the harsher setting on [A].</summary>
    public const int OthersGoodwill = 5;

    /// <summary>Whether missiles may be aimed at more than satellites: the setting, and a mod in the game that puts places up there.</summary>
    public static bool On => RadioMod.Settings.missilesStrikeOrbit && OrbitThings.AnySource;

    /// <summary>Everything on the orbit layer that the colony knows of. Satellites are not on it: they stand over the ground they pass.</summary>
    public static IEnumerable<WorldObject> Known() =>
        Find.WorldObjects.AllWorldObjects.Where(static thing => OrbitThings.OnOrbitLayer(thing) && thing is not WorldObject_PhobosRadarContact
            && GameComponent_PhobosOrbitWatch.Known(thing));

    /// <summary>Whether a source says enough of it for a missile to be aimed there. A rock, or a place no source knows, is not a target.</summary>
    public static bool Target(WorldObject thing) => OrbitThings.For(thing).MayBeStruck(thing);

    public static OrbitStand Stand(WorldObject thing, out Faction? faction) => OrbitThings.For(thing).Stand(thing, out faction);

    /// <summary>Why it is never struck, or null (TO13).</summary>
    public static string? Never(WorldObject thing)
    {
        if (OrbitThings.For(thing).NeverStruck(thing) is { } why) return why;
        if (Stand(thing, out _) == OrbitStand.Ours) return "PhobosOrbitStrike_NeverOurs".Translate().Resolve();
        if (OursThere(thing)) return "PhobosOrbitStrike_NeverOursThere".Translate().Resolve();
        if (!thing.questTags.NullOrEmpty()) return "PhobosOrbitStrike_NeverQuest".Translate().Resolve();
        return null;
    }

    /// <summary>Whether a ship or anyone of the player's is there: on its own map, or on a map over the same tile.</summary>
    static bool OursThere(WorldObject thing) =>
        Find.Maps.Any(map => (map.Parent == thing || map.Tile == thing.Tile)
            && (map.Parent is { Faction.IsPlayer: true } || map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Count > 0));

    /// <summary>Whether its people are asked for an hour first: always where they are not enemies, and once where nobody has told the player whose it is.</summary>
    public static bool NeedsWarning(WorldObject thing) => Stand(thing, out _) switch
    {
        OrbitStand.Peace => true,
        // One already struck knows what is coming.
        OrbitStand.Unknown => Hits(thing) == 0,
        _ => false,
    };

    /// <summary>Whether a missile from this home can be fired at it now (TO9). The radar's view is the colony's, wherever the radar stands.</summary>
    public static OrbitAim Aim(Map from, WorldObject thing, double reachMetres)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        double angle = Vector3.Angle(Find.WorldGrid.GetTileCenter(from.Tile), OrbitThings.Direction(thing)) * Mathf.Deg2Rad;
        double slant = SpaceSightRule.SlantMetres(angle, rules.orbitPlanetRadiusMetres, OrbitThings.For(thing).HeightMetres(thing, rules));
        return OrbitStrikeRule.Aim(slant, reachMetres, OrbitThings.Eyes()?.Any(radar => OrbitThings.Sees(radar, thing, rules)) == true);
    }

    static int Hits(WorldObject thing) => GameComponent_PhobosOrbitWatch.Current?.HitsOn(OrbitThings.For(thing).Key(thing)) ?? 0;

    /// <summary>How many more hits break it up; null for one with an open map, where the burst itself does the work.</summary>
    public static int? HitsLeft(WorldObject thing)
    {
        OrbitSource source = OrbitThings.For(thing);
        if (source.OpenMap(thing) != null) return null;
        RadioRulesDef rules = RadioRulesDef.Current;
        return Math.Max(1, OrbitStrikeRule.HitsNeeded(source.SquareMetres(thing, rules), rules.orbitStrikeSquareMetresAHit) - Hits(thing));
    }

    /// <summary>What the player is told before a strike on anybody but an enemy, ending in the question (TO12).</summary>
    public static string Question(WorldObject thing)
    {
        Stand(thing, out Faction? faction);
        NamedArgument name = thing.LabelCap.Named("THING");
        var text = new StringBuilder();
        text.AppendLine((faction != null
            ? "PhobosOrbitStrike_AskHeld".Translate(name, faction.NameColored.Named("FACTION"))
            : "PhobosOrbitStrike_AskUnknown".Translate(name)).Resolve());
        text.AppendLine();
        text.AppendLine("PhobosOrbitStrike_AskWarned".Translate(WarningTicks.ToStringTicksToPeriod().Named("TIME")).Resolve());
        if (faction != null) text.AppendLine("PhobosOrbitStrike_AskWar".Translate(faction.NameColored.Named("FACTION")).Resolve());
        if (OrbitThings.For(thing).WhatFollows(thing) is { } follows) text.AppendLine("- " + follows);
        if (RadioMod.Settings.allHearOrbitStrike) text.AppendLine("PhobosOrbitStrike_AskOthers".Translate(OthersGoodwill.Named("GOODWILL")).Resolve());
        if (HitsLeft(thing) is { } hits) text.AppendLine("PhobosOrbitStrike_AskHits".Translate(hits.Named("HITS")).Resolve());
        if (faction != null) text.AppendLine("PhobosOrbitStrike_AskCallOff".Translate(CalledOffGoodwill.Named("GOODWILL")).Resolve());
        text.AppendLine();
        text.Append("PhobosOrbitStrike_AskLast".Translate(name).Resolve());
        return text.ToString();
    }

    /// <summary>The call on guard: its people have an hour to leave, and the station's log keeps the call.</summary>
    public static void CallOnGuard(WorldObject thing, Thing launcher)
    {
        string time = WarningTicks.ToStringTicksToPeriod();
        Messages.Message("PhobosOrbitStrike_Warned".Translate(thing.LabelCap.Named("THING"), time.Named("TIME")), launcher, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, "PhobosOrbitStrike_LogWarned".Translate(thing.LabelCap.Named("THING"), time.Named("TIME")).Resolve());
        if (Seen.Wants("radio.orbit-strike-warned", launcher)) Seen.Note("radio.orbit-strike-warned", launcher, thing.LabelCap, null, new[] { new KeyValuePair<string, double>("hours", WarningTicks / (double)GenDate.TicksPerHour) });
    }

    /// <summary>A warned strike is called off by the player: the threat alone costs a little goodwill, where they are still not enemies.</summary>
    public static void CalledOff(WorldObject thing, Thing launcher)
    {
        OrbitStand stand = Stand(thing, out Faction? faction);
        RadioLog.Add(RadioLogKind.World, "PhobosOrbitStrike_LogCalledOff".Translate(thing.LabelCap.Named("THING")).Resolve());
        int before = faction?.PlayerGoodwill ?? 0;
        bool charged = stand == OrbitStand.Peace && faction != null
            && Faction.OfPlayer.TryAffectGoodwillWith(faction, -CalledOffGoodwill, canSendMessage: false, canSendHostilityLetter: true);
        Messages.Message((charged
                ? "PhobosOrbitStrike_CalledOffCost".Translate(thing.LabelCap.Named("THING"), faction!.NameColored.Named("FACTION"), (before - faction.PlayerGoodwill).Named("GOODWILL"))
                : "PhobosOrbitStrike_CalledOff".Translate(thing.LabelCap.Named("THING"))).Resolve(),
            launcher, charged ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        if (charged && Seen.Wants("radio.orbit-strike-called-off", launcher))
            Seen.Note("radio.orbit-strike-called-off", launcher, faction!.Name, null, new[] { new KeyValuePair<string, double>("goodwill", faction.PlayerGoodwill - before) });
    }

    /// <summary>Why an order at it stands no longer, or null while it does. An order given with a warning stands though they become enemies: they were promised it.</summary>
    public static string? Lost(WorldObject thing, bool warned)
    {
        if (thing.Destroyed || !Find.WorldObjects.Contains(thing)) return "PhobosOrbitStrike_LostGone".Translate().Resolve();
        if (!On) return "PhobosOrbitStrike_LostOff".Translate().Resolve();
        if (!GameComponent_PhobosOrbitWatch.Known(thing)) return "PhobosOrbitStrike_LostUnknown".Translate().Resolve();
        if (Never(thing) is { } why) return why;
        if (!warned && NeedsWarning(thing)) return "PhobosOrbitStrike_LostPeace".Translate().Resolve();
        return null;
    }

    /// <summary>A missile arrives at a place in orbit: what it does, who turns on the colony for it, and the letter that says so.</summary>
    internal static void Land(SatelliteMissileShot shot)
    {
        WorldObject? thing = shot.satellite;
        string name = thing is { Destroyed: false } ? thing.LabelCap : shot.what;
        GlobalTargetInfo home = shot.from?.Parent != null ? new GlobalTargetInfo(shot.from.Parent) : GlobalTargetInfo.Invalid;
        if (thing is not { Destroyed: false } || !Find.WorldObjects.Contains(thing))
        {
            Messages.Message("PhobosOrbitStrike_FoundNothing".Translate(name.Named("THING")), home, MessageTypeDefOf.NeutralEvent, false);
            return;
        }
        // A ship of the player's may have come there while the missile climbed.
        if (Never(thing) is { } why)
        {
            Messages.Message("PhobosOrbitStrike_SteeredClear".Translate(name.Named("THING"), why.Named("REASON")), home, MessageTypeDefOf.CautionInput, false);
            return;
        }
        if (GameComponent_PhobosOrbitWatch.Current is not { } watch) return;
        OrbitSource source = OrbitThings.For(thing);
        OrbitStand stand = source.Stand(thing, out Faction? faction);
        bool peaceful = stand is OrbitStand.Peace or OrbitStand.Unknown;
        FactionRelationKind before = faction?.PlayerRelationKind ?? FactionRelationKind.Neutral;
        PlanetTile tile = thing.Tile;
        string key = source.Key(thing);
        int hits = watch.Hit(key);
        RadioRulesDef rules = RadioRulesDef.Current;
        Map? open = source.OpenMap(thing);
        int needed = OrbitStrikeRule.HitsNeeded(source.SquareMetres(thing, rules), rules.orbitStrikeSquareMetresAHit);
        bool brokeUp = open == null && hits >= needed;
        string follows = source.Struck(thing, stand, brokeUp) ?? "";

        string what;
        if (open != null)
        {
            Burst(open, rules);
            what = "PhobosOrbitStrike_HitMap".Translate(name.Named("THING")).Resolve();
        }
        else if (brokeUp)
        {
            watch.ForgetHits(key);
            source.BreakUp(thing);
            what = "PhobosOrbitStrike_BrokeUp".Translate(name.Named("THING")).Resolve();
        }
        else what = "PhobosOrbitStrike_Holds".Translate(name.Named("THING"), (needed - hits).Named("HITS")).Resolve();

        var text = new StringBuilder(what);
        if (shot.warned) text.Append("\n\n" + "PhobosOrbitStrike_HadWarning".Translate());
        if (War(faction, before) is { Length: > 0 } war) text.Append("\n\n" + war);
        if (follows.Length > 0) text.Append("\n\n" + follows);
        // Once for each place: at the first hit.
        if (peaceful && hits == 1 && RadioMod.Settings.allHearOrbitStrike && Others(faction) is { Length: > 0 } others) text.Append("\n\n" + others);
        if (faction is { IsPlayer: false })
            GameComponent_PhobosWars.Current?.NoteColonyWrong(faction, PhobosColonyWrongKind.MissileStrike, tile, Find.TickManager.TicksGame, name);
        Find.LetterStack.ReceiveLetter((brokeUp ? "PhobosOrbitStrike_BrokeUpLabel" : "PhobosOrbitStrike_HitLabel").Translate(name.Named("THING")), text.ToString(),
            peaceful ? LetterDefOf.NegativeEvent : LetterDefOf.PositiveEvent, brokeUp ? home : new GlobalTargetInfo(thing));
        RadioMod.Logger.Info($"A missile struck {name} in orbit ({stand}, {faction?.Name ?? "no faction"}): hit {hits} of {needed}, {(open != null ? "on its open map" : brokeUp ? "broken up" : "still there")}.");

        string how = open != null ? source is GravshipThreatOrbit ? "threat" : "open-map" : brokeUp ? "broken-up" : "holds";
        // Read back from the world: gone where it broke up, there where it did not, and at war with whoever held it.
        bool held = Find.WorldObjects.Contains(thing) != brokeUp && (faction == null || faction.IsPlayer || faction.HostileTo(Faction.OfPlayer));
        if (Seen.WantsResult("radio.orbit-strike", held, null, how)) Seen.Result("radio.orbit-strike", held, null, name, how);
    }

    /// <summary>One burst, at whatever stands nearest the middle of what is built there [A]: the figures are our strike missile's, for the energy is about its own (TO10).</summary>
    static void Burst(Map map, RadioRulesDef rules)
    {
        List<Building> built = map.listerBuildings.allBuildingsNonColonist.Where(static one => one.Spawned).ToList();
        IntVec3 middle = map.Center;
        if (built.Count > 0)
        {
            Vector3 mean = built.Aggregate(Vector3.zero, static (sum, one) => sum + one.DrawPos) / built.Count;
            middle = built.OrderBy(one => (one.DrawPos - mean).sqrMagnitude).First().Position;
        }
        GenExplosion.DoExplosion(middle, map, rules.orbitStrikeBurstRadius, DamageDefOf.Bomb, null, rules.orbitStrikeBurstDamage);
    }

    /// <summary>Whoever held it becomes an enemy, as when a settlement of theirs is attacked; the words for the letter.</summary>
    static string War(Faction? faction, FactionRelationKind before)
    {
        if (faction is not { IsPlayer: false } || before == FactionRelationKind.Hostile) return "";
        Faction.OfPlayer.TryAffectGoodwillWith(faction, Faction.OfPlayer.GoodwillToMakeHostile(faction), canSendMessage: false, canSendHostilityLetter: false,
            HistoryEventDefOf.AttackedSettlement);
        TaggedString text = TaggedString.Empty;
        faction.TryAppendRelationKindChangedInfo(ref text, before, faction.PlayerRelationKind);
        return text.Resolve().Trim();
    }

    /// <summary>The harsher setting (TO17, the owner's own words): every other faction at peace with the colony thinks a little less of it. The words for the letter.</summary>
    static string Others(Faction? struck)
    {
        var names = new List<string>();
        foreach (Faction faction in Find.FactionManager.AllFactionsVisible.ToList())
        {
            if (faction == struck || faction.IsPlayer || faction.defeated || faction.temporary || !faction.def.humanlikeFaction || !faction.HasGoodwill
                || faction.HostileTo(Faction.OfPlayer)) continue;
            if (Faction.OfPlayer.TryAffectGoodwillWith(faction, -OthersGoodwill, canSendMessage: false, canSendHostilityLetter: true)) names.Add(faction.NameColored.Resolve());
        }
        if (names.Count == 0) return "";
        if (Seen.Wants("radio.orbit-strike-heard", null)) Seen.Note("radio.orbit-strike-heard", null, names.ToCommaList(), null, new[] { new KeyValuePair<string, double>("factions", names.Count) });
        return "PhobosOrbitStrike_OthersHeard".Translate(names.ToCommaList(useAnd: true).Named("FACTIONS"), OthersGoodwill.Named("GOODWILL")).Resolve();
    }
}
