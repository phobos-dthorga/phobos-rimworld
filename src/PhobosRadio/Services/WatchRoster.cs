using System.Collections.Generic;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Radio and radar watch that run themselves (Radio 0.126.0; docs/development/radio-everyday-and-radar.md, RE7 and RR1). Once per colonist,
/// remembered in the save so an untick stays, Radio watch and Radar watch are ticked at the lowest priority for every free colonist able
/// to do them: the colony's desks and scopes are kept by whoever has nothing better to do. At night a night owl with the work takes the
/// watch over the others.
/// <para>Cost (the record's, stated before building): once a game hour, a walk over the home maps' free colonists, setting priorities only
/// for those not yet seen. The night rule, when a colonist asks for watch work: one walk over the map's free colonists for an awake night
/// owl with the work, kept 250 ticks a map.</para>
/// </summary>
public static class WatchRoster
{
    /// <summary>The colonists whose watch work has been ticked once (or looked at and left, if they cannot do it). Saved.</summary>
    private static HashSet<Pawn> seen = new();
    private static readonly Dictionary<(Map, WorkTypeDef), (int Tick, bool Owl)> owlKept = new();
    private static WorkTypeDef? radarWork;
    private static bool radarLooked;
    private static TraitDef? nightOwl;
    private static bool owlLooked;

    /// <summary>Radar watch, when the radar's Defs have loaded (they load with its pictures), else null.</summary>
    public static WorkTypeDef? RadarWork
    {
        get
        {
            if (!radarLooked)
            {
                radarWork = DefDatabase<WorkTypeDef>.GetNamedSilentFail("PhobosRadio_RadarWatch");
                radarLooked = true;
            }
            return radarWork;
        }
    }

    private static TraitDef? NightOwl
    {
        get
        {
            if (!owlLooked)
            {
                nightOwl = DefDatabase<TraitDef>.GetNamedSilentFail("NightOwl");
                owlLooked = true;
            }
            return nightOwl;
        }
    }

    public static void Clear()
    {
        seen = new HashSet<Pawn>();
        owlKept.Clear();
    }

    public static void ExposeData()
    {
        // With minds that can be kept, somebody dead who is kept stays in it: their watch stays as the player left it.
        bool kept = Persons.Answerer != null;
        if (kept && Scribe.mode == LoadSaveMode.Saving) seen.RemoveWhere(static pawn => (pawn.Dead || pawn.Destroyed) && !Persons.SavesDead(pawn));
        Scribe_Collections.Look(ref seen, kept, "PhobosRadioWatchRosterSeen", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            seen ??= new HashSet<Pawn>();
            seen.RemoveWhere(pawn => pawn == null);
        }
    }

    /// <summary>Once a game hour: newly met colonists get the watch works ticked at the lowest priority, with the setting on.</summary>
    public static void Hourly()
    {
        if (!RadioMod.Settings.watchForEveryone) return;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                // A body somebody only borrows has its work from them, and gives it back: what the player unticked would come home ticked.
                if (seen.Contains(pawn) || Persons.Of(pawn) != Persons.SettledOf(pawn) || pawn.workSettings is not { EverWork: true } work) continue;
                seen.Add(pawn);
                bool ticked = Tick(pawn, work, RadioWatch.WatchWork);
                if (RadarWork is { } radar) ticked |= Tick(pawn, work, radar);
                if (ticked && Seen.Wants("radio.watch-roster", pawn)) Seen.Note("radio.watch-roster", pawn);
            }
        }
        if (seen.Count > 512) seen.RemoveWhere(pawn => pawn.Dead || pawn.Destroyed);
    }

    /// <summary>Somebody lives in another body now, and has their work with them: a watch the player unticked stays unticked.</summary>
    internal static void Follow(PersonMove move)
    {
        if (move.Displaced != PersonTable.Nobody && seen.Contains(move.To)) Persons.KeepPlace(move.Displaced, Place);
        Persons.Change(seen, move);
        if (Persons.TakePlace(move.Person, Place)) seen.Add(move.To);
    }

    /// <summary>What the Framework keeps for somebody who has lost their body: that they were seen to already.</summary>
    private const string Place = "radio.watch";

    private static bool Tick(Pawn pawn, Pawn_WorkSettings work, WorkTypeDef type)
    {
        if (pawn.WorkTypeIsDisabled(type) || work.GetPriority(type) > 0) return false;
        work.SetPriority(type, Pawn_WorkSettings.LowestPriority);
        return true;
    }

    /// <summary>Whether it is night on this map by the rules' hours (the night company's).</summary>
    public static bool Night(Map map) => NightHour(GenLocalDate.HourOfDay(map));

    /// <summary>Whether it is night at a world tile by the rules' hours (Radio 0.127.0: a caravan's campfire).</summary>
    public static bool NightAt(RimWorld.Planet.PlanetTile tile) =>
        tile.Valid && NightHour(GenDate.HourOfDay(Find.TickManager.TicksAbs, Find.WorldGrid.LongLatOf(tile).x));

    private static bool NightHour(int hour)
    {
        var rules = RadioRulesDef.Current;
        return rules.talkNightFrom > rules.talkNightTo ? hour >= rules.talkNightFrom || hour < rules.talkNightTo
            : hour >= rules.talkNightFrom && hour < rules.talkNightTo;
    }

    /// <summary>
    /// Whether this colonist should leave the night's watch to a night owl: it is night, they are no night owl, and an awake night owl on the
    /// map, up and free, has the same work ticked.
    /// </summary>
    public static bool LeaveToNightOwl(Pawn pawn, WorkTypeDef work)
    {
        if (NightOwl is not { } owl || pawn.Map is not { } map || !Night(map) || pawn.story?.traits?.HasTrait(owl) == true) return false;
        int now = Find.TickManager.TicksGame;
        if (owlKept.TryGetValue((map, work), out var kept) && now - kept.Tick < 250 && now >= kept.Tick) return kept.Owl;
        bool found = false;
        foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
        {
            // Up and free to keep the watch: able to use a radio and hear it (the one rule), not drafted.
            if (other == pawn || !RadioUsers.Able(other, talk: false) || other.Drafted) continue;
            if (other.story?.traits?.HasTrait(owl) != true || other.workSettings is not { } settings || !settings.WorkIsActive(work)) continue;
            found = true;
            break;
        }
        if (owlKept.Count > 32) owlKept.Clear();
        owlKept[(map, work)] = (now, found);
        return found;
    }
}
