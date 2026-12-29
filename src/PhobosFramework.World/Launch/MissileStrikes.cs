using System;
using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using Phobos.Framework.Strikes;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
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
    /// <summary>A high burst went off above the place (Framework 0.751.0): no blast, but its pulse.</summary>
    HighBurst,
    /// <summary>No map was open, and a nuclear warhead destroyed the town (Framework 0.765.0, by the player's setting).</summary>
    TownDestroyed,
    /// <summary>No map was open, and a nuclear warhead left the town a ruin (Framework 0.765.0, by the player's setting).</summary>
    TownRuined,
    /// <summary>A decoy came down, carrying nothing (Framework 0.766.0, TB19).</summary>
    Decoy,
}

/// <summary>
/// What a missile of ours does as it arrives (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB6 to TB9). On an open map its
/// warhead bursts at the map's middle (TB7) by its kind (Framework 0.751.0, TB9): a plain blast, stopped by thick rock roof as the game stops a
/// falling shell (the cross-map rules, 5); a penetrator, which goes through the roof and bursts below; submunitions, small blasts over a ring by
/// <see cref="WarheadRule.Spread"/>, each stopped by thick roof where it falls; or a high burst, which hurts nobody but sends its pulse through
/// <see cref="NuclearBursts"/> and <see cref="SkyBlackouts"/>; or our own nuclear warhead (Framework 0.757.0, TB9d), D'thorga's strike through
/// <see cref="NuclearStrikes"/>, which no roof stops. With no map open a town takes it by sums on its record (the owner's card, SB49):
/// its people killed are a loss of the Framework's town losses, and <see cref="StruckTown"/> tells the Radio Framework, whose town remembers it.
/// A nuclear warhead's town goes by the player's setting (Framework 0.765.0, the owner's card tb-nuclear-town): it stands with those losses,
/// is destroyed, or is left a ruin (<see cref="NuclearTowns"/>); and open maps beside the target take its heat and fallout
/// (<see cref="NuclearStrikes.StrikeNeighbours"/>, the owner's card tb-nuclear-neighbours).
/// <para>A strike on a faction not at war with the colony makes it hostile as it lands (the owner's card tb-fire-at-whom, Framework 0.751.0),
/// as the game's own attack on a settlement does: the game's goodwill, with its "attacked settlement" history event. Since Framework 0.973.0 only
/// where they lay it to the colony (<see cref="StrikeBlame"/>, the owner's card wm-laid-to). Every end is told by
/// letter, and never by showing what the colony could not see (the cross-map rules, 6).</para>
/// </summary>
public static class MissileStrikes
{
    /// <summary>A town with no map open was struck, and lost this many of its people.</summary>
    public static event Action<Settlement, WorldObject_PhobosMissile, int>? StruckTown;
    /// <summary>A town lost people to a strike that left it standing: the Framework's world part keeps the town's losses (its TownLosses), and sets this as
    /// it starts (Framework 0.957.0), so the launch kit names nothing of the world's towns.</summary>
    public static Action<Settlement, int>? TownLost;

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
        Faction? struckFaction = parent?.Faction;
        FactionRelationKind before = struckFaction is { IsPlayer: false } ? struckFaction.PlayerRelationKind : FactionRelationKind.Hostile;
        string label = missile.Load?.label ?? "missile";
        StrikeEnd end;
        int people = 0, townGone = -1;
        // By what they know as it lands: what the strike itself destroys, a radar's keepers among them, changes nothing of it.
        LaidTo laid = StrikeBlame.Of(missile, struckFaction);
        bool ours = missile.Faction is { IsPlayer: true } && laid != LaidTo.Nobody;
        TaggedString more = TaggedString.Empty;
        Map? struckMap = parent is { HasMap: true } ? parent.Map : null;
        if (figures.warhead == WarheadKind.Decoy)
        {
            // It carries nothing: no blast, no loss on a town's record and no war, but some goodwill (the owner's card tb-decoy-war).
            end = StrikeEnd.Decoy;
            if (ours) more = DecoyGoodwill(struckFaction, before, figures.goodwillLost);
        }
        else if (struckMap != null)
        {
            end = OnMap(struckMap, figures, missile.Load, label);
        }
        else if (Find.WorldObjects.SettlementAt(missile.To) is { } town)
        {
            people = figures.peopleKilled;
            StruckTown?.Invoke(town, missile, people);
            NuclearTownEnd ending = figures.warhead == WarheadKind.Nuclear ? FrameworkMod.Settings.nuclearTown : NuclearTownEnd.HeavyLosses;
            if (ending == NuclearTownEnd.HeavyLosses)
            {
                if (people > 0) TownLost?.Invoke(town, people);
                end = figures.warhead == WarheadKind.HighBurst ? StrikeEnd.HighBurst : StrikeEnd.BySums;
            }
            else
            {
                townGone = town.ID;
                more = NuclearTowns.End(town, ours, ending == NuclearTownEnd.Ruin, missile.Load, label);
                end = ending == NuclearTownEnd.Ruin ? StrikeEnd.TownRuined : StrikeEnd.TownDestroyed;
            }
            if (figures.warhead == WarheadKind.Nuclear && Seen.Wants("framework.nuclear-strike", null, "by sums"))
                Seen.Note("framework.nuclear-strike", null, missile.ToName + ", " + ending, "by sums", new[] { new KeyValuePair<string, double>("people", people) });
        }
        else
        {
            end = StrikeEnd.Nothing;
        }
        if (figures.warhead == WarheadKind.Nuclear && PhobosNuclearBlast.Of(missile.Load) is { } nuclear
            && NuclearStrikes.StrikeNeighbours(missile.To, struckMap, nuclear, missile.Load, label) is var neighbours and > 0)
            more += "\n\n" + "PhobosMissile_NeighboursStruck".Translate(neighbours.Named("COUNT"));
        bool nuclearLoad = figures.warhead is WarheadKind.Nuclear or WarheadKind.HighBurst;
        // Kept over the world, and what it lays on the farms downwind (WM37): a high burst makes no fallout to speak of. Before the sky is told of, so it is kept once.
        if (nuclearLoad) WorldFallout.Note(missile.To, struckFaction, fallout: figures.warhead == WarheadKind.Nuclear, missile.ToName);
        if (figures.warhead == WarheadKind.Nuclear && WorldFallout.Words(missile.To) is { RawText.Length: > 0 } drift) more += "\n\n" + drift;
        if (figures.warhead == WarheadKind.HighBurst) SkyBlackouts.Tell(missile.To, PhobosSkyBlackout.Of(missile.Load), label);
        bool struck = end is not (StrikeEnd.Nothing or StrikeEnd.Decoy);
        TaggedString war = struck ? StrikeBlame.Words(missile, struckFaction, laid) + (ours ? StartWar(struckFaction, before) : TaggedString.Empty) : TaggedString.Empty;
        if (end == StrikeEnd.Decoy && Seen.Wants("framework.missile-decoy", null, "arrived"))
            Seen.Note("framework.missile-decoy", null, missile.ToName, "arrived");
        Tell(missile, end, parent, people, war + more);
        FrameworkMod.Logger.Info($"A missile ({missile.Load?.defName}) arrived at {missile.ToName}: {end}" + (people > 0 ? $", {people} killed by sums." : "."));
        if (Seen.Wants("framework.missile-strike", null, end.ToString()))
            Seen.Note("framework.missile-strike", null, missile.ToName, end.ToString(),
                new[] { new KeyValuePair<string, double>("km", missile.GroundKm), new KeyValuePair<string, double>("people", people) });
        if (end != StrikeEnd.Decoy) StrikeBlame.Settle(new StrikeAnswer(missile, struck ? struckFaction : null, laid, nuclearLoad, townGone, missile.ToName));
    }

    /// <summary>The warhead on an open map, at its middle.</summary>
    static StrikeEnd OnMap(Map map, PhobosLaunchLoadExtension figures, ThingDef? load, string label)
    {
        IntVec3 centre = map.Center;
        if (figures.warhead != WarheadKind.Blast && Seen.Wants("framework.missile-warhead", null, figures.warhead.ToString()))
            Seen.Note("framework.missile-warhead", null, label, figures.warhead.ToString(),
                new[] { new KeyValuePair<string, double>("bomblets", figures.warhead == WarheadKind.Submunitions ? figures.submunitions : 0) });
        switch (figures.warhead)
        {
            case WarheadKind.HighBurst:
                NuclearBursts.Tell(map, centre, label);
                return StrikeEnd.HighBurst;
            case WarheadKind.Penetrator:
                Burst(map, centre, figures);
                return StrikeEnd.OnMap;
            case WarheadKind.Nuclear:
                // A ground burst: its fireball takes every roof over it, mountain or not, so it is never stopped on the mountain.
                if (PhobosNuclearBlast.Of(load) is not { } blast)
                {
                    FrameworkMod.Logger.Warn($"A nuclear warhead ({load?.defName ?? "none"}) has no PhobosNuclearBlast on its Def; it does nothing.");
                    return StrikeEnd.Nothing;
                }
                NuclearStrikes.Strike(map, blast, load, label);
                return StrikeEnd.OnMap;
            case WarheadKind.Submunitions:
                int burst = 0;
                foreach ((double x, double z) in WarheadRule.Spread(figures.submunitions, figures.spreadRadius))
                {
                    IntVec3 cell = centre + new IntVec3(Mathf.RoundToInt((float)x), 0, Mathf.RoundToInt((float)z));
                    if (!cell.InBounds(map) || cell.GetRoof(map) is { isThickRoof: true }) continue;
                    Burst(map, cell, figures);
                    burst++;
                }
                return burst > 0 ? StrikeEnd.OnMap : StrikeEnd.OnMountain;
            default:
                if (centre.GetRoof(map) is { isThickRoof: true }) return StrikeEnd.OnMountain;
                Burst(map, centre, figures);
                return StrikeEnd.OnMap;
        }
    }

    static void Burst(Map map, IntVec3 cell, PhobosLaunchLoadExtension figures) =>
        GenExplosion.DoExplosion(cell, map, figures.blastRadius, figures.BlastDamage, null, figures.blastDamage);

    /// <summary>Makes a faction not at war with the colony hostile, as the game does when its settlement is attacked; the words for the letter.</summary>
    static TaggedString StartWar(Faction? faction, FactionRelationKind before)
    {
        if (faction is not { IsPlayer: false } || before == FactionRelationKind.Hostile) return TaggedString.Empty;
        Faction.OfPlayer.TryAffectGoodwillWith(faction, Faction.OfPlayer.GoodwillToMakeHostile(faction), canSendMessage: false, canSendHostilityLetter: false,
            HistoryEventDefOf.AttackedSettlement);
        TaggedString text = TaggedString.Empty;
        faction.TryAppendRelationKindChangedInfo(ref text, before, faction.PlayerRelationKind);
        FrameworkMod.Logger.Info($"Our missile struck {faction.Name}, who were {before}: now {faction.PlayerRelationKind}.");
        if (Seen.Wants("framework.missile-act-of-war", null)) Seen.Note("framework.missile-act-of-war", null, faction.Name, before.ToString());
        return text;
    }

    /// <summary>Our decoy came down on a faction not at war with us: the goodwill it costs, by the game's own goodwill, and the words for the
    /// letter. Enough lost goodwill can still turn them hostile, as the game's goodwill always does.</summary>
    static TaggedString DecoyGoodwill(Faction? faction, FactionRelationKind before, int lost)
    {
        if (lost <= 0 || faction is not { IsPlayer: false } || before == FactionRelationKind.Hostile) return TaggedString.Empty;
        if (!Faction.OfPlayer.TryAffectGoodwillWith(faction, -lost, canSendMessage: false, canSendHostilityLetter: false)) return TaggedString.Empty;
        TaggedString text = "\n\n" + "PhobosMissile_DecoyGoodwill".Translate(faction.Name.Named("FACTION"), lost.Named("COUNT"));
        faction.TryAppendRelationKindChangedInfo(ref text, before, faction.PlayerRelationKind);
        if (Seen.Wants("framework.missile-decoy", null, "goodwill"))
            Seen.Note("framework.missile-decoy", null, faction.Name, "goodwill", new[] { new KeyValuePair<string, double>("goodwill", lost) });
        return text;
    }

    /// <summary>A missile defence stopped it before it arrived.</summary>
    public static void Stopped(WorldObject_PhobosMissile missile, string by)
    {
        MissileDefence.TellStopped(missile.ToName, by, new GlobalTargetInfo(missile.To), missile.HostileToPlayer);
        if (Seen.Wants("framework.missile-stopped", null)) Seen.Note("framework.missile-stopped", null, missile.ToName, by);
        // A decoy met (TB24 counts it as a warhead): the letter is the same, since nobody at the battery could tell it from one.
        if (missile.Figures is { warhead: WarheadKind.Decoy } && Seen.Wants("framework.missile-decoy", null, "stopped"))
            Seen.Note("framework.missile-decoy", null, missile.ToName + ", " + by, "stopped");
    }

    static void Tell(WorldObject_PhobosMissile missile, StrikeEnd end, MapParent? parent, int people, TaggedString war)
    {
        bool theirs = missile.HostileToPlayer;
        bool home = parent is { Faction: { IsPlayer: true } };
        NamedArgument place = missile.ToName.Named("PLACE");
        TaggedString text = end switch
        {
            StrikeEnd.OnMap => (theirs ? "PhobosMissile_StruckUs" : "PhobosMissile_StruckMap").Translate(place),
            StrikeEnd.OnMountain => "PhobosMissile_OnMountain".Translate(place),
            StrikeEnd.BySums => "PhobosMissile_StruckTown".Translate(place, people.Named("COUNT")),
            StrikeEnd.HighBurst => "PhobosMissile_HighBurst".Translate(place),
            StrikeEnd.TownDestroyed => "PhobosMissile_TownDestroyed".Translate(place),
            StrikeEnd.TownRuined => "PhobosMissile_TownRuined".Translate(place),
            StrikeEnd.Decoy => (theirs ? "PhobosMissile_DecoyTheirs" : "PhobosMissile_DecoyOurs").Translate(place),
            _ => "PhobosMissile_StruckNothing".Translate(place),
        };
        text += war;
        LetterDef kind = theirs && home && end == StrikeEnd.OnMap ? LetterDefOf.ThreatBig : LetterDefOf.NeutralEvent;
        Find.LetterStack.ReceiveLetter("PhobosMissile_ArrivedLabel".Translate(place), text, kind,
            parent is { HasMap: true, Destroyed: false } ? new GlobalTargetInfo(parent.Map.Center, parent.Map) : new GlobalTargetInfo(missile.To));
    }
}
