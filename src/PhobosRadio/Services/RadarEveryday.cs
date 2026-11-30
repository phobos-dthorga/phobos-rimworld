using System.Collections.Generic;
using Phobos.Radio.Physics;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The last track (Radio 0.128.0; docs/development/radio-everyday-and-radar.md, RR5): on a home map with a working radar, something falling
/// alone (a pod crash, a ship chunk, a supply pod; not a raid's many pods) is followed down, and where it landed goes in the Log and a
/// message. A colonist downed where it fell is called in as a call for help, so the standing order sends help.
/// <para>Cost (the record's, stated before building): every 250 ticks a home map with a working radar, the game's lists of falling things
/// (a handful of Defs, almost always empty); a landing, one look for a downed person near it.</para>
/// </summary>
public static class RadarLastTrack
{
    private static readonly Dictionary<Thing, (Map Map, IntVec3 Cell, string Label)> tracked = new();
    private static readonly List<Thing> landed = new();

    public static void Clear() => tracked.Clear();

    /// <summary>From the radar warnings' look, every 250 ticks.</summary>
    public static void Look()
    {
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.GetComponent<MapComponent_PhobosRadar>() is not { } picture || picture.WorkingRadarCount == 0) continue;
            foreach (ThingDef def in MapComponent_PhobosRadar.FallingThingDefs)
                foreach (Thing thing in map.listerThings.ThingsOfDef(def))
                    tracked[thing] = (map, thing.Position, thing.LabelShortCap);
        }
        if (tracked.Count == 0) return;
        landed.Clear();
        foreach (var pair in tracked)
            if (!pair.Key.Spawned) landed.Add(pair.Key);
        if (landed.Count == 0) return;
        // One at a time is a crash or a lone pod; several in one look are a raid's, which the radar's call on the net covers.
        var byMap = landed.GroupBy(thing => tracked[thing].Map).ToList();
        foreach (var group in byMap)
        {
            if (group.Count() == 1) Landed(group.Key, tracked[group.First()].Cell, tracked[group.First()].Label);
        }
        foreach (Thing thing in landed) tracked.Remove(thing);
    }

    private static void Landed(Map map, IntVec3 cell, string label)
    {
        string side = RadarWarning.CompassOf((float)SightingRule.Bearing(cell.x - map.Center.x, cell.z - map.Center.z));
        string text = "PhobosRadarTrack_Landed".Translate(label.Named("THING"), side.Named("SIDE")).Resolve();
        RadioLog.Add(RadioLogKind.Urgent, text);
        Messages.Message(text, new LookTargets(new TargetInfo(cell, map)), MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.last-track", null)) Seen.Note("radio.last-track", null, label);
        // A colonist of ours downed where it fell: a call for help, as one alone would make.
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (!pawn.Downed || !pawn.Position.InHorDistOf(cell, 6f)) continue;
            RadioUrgent.CallNow(pawn);
            break;
        }
    }
}

/// <summary>
/// "Turkey!" (Radio 0.128.0; RR10): a green radar operator (the rules' skill or less) on watch now and then logs a flock of birds as a contact,
/// then corrects it. At most once a game day a map. Flavour, agent-authored, for the owner's review.
/// <para>Cost: once a game hour a home map, one walk over the colonists for someone at a scope.</para>
/// </summary>
public static class RadarTurkey
{
    private static readonly Dictionary<Map, int> lastDay = new();

    public static void Clear() => lastDay.Clear();

    public static void Hourly()
    {
        var rules = RadioRulesDef.Current;
        int day = GenDate.DaysPassed;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || (lastDay.TryGetValue(map, out int last) && last == day)) continue;
            if (RadarOnTheNet.AtScope(map) is not { } green || (green.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0) > rules.turkeySkill) continue;
            if (!Rand.Chance(rules.turkeyChancePerHour)) continue;
            lastDay[map] = day;
            Say(green);
        }
    }

    public static void Say(Pawn green)
    {
        int bearing = Rand.RangeInclusive(0, 35) * 10;
        string text = "PhobosRadarTurkey_Log".Translate(RadioOperators.Name(green).Named("NAME"), bearing.ToString("000").Named("BEARING")).Resolve();
        RadioLog.Add(RadioLogKind.Talk, text);
        Messages.Message(text, new LookTargets(green), MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.turkey", green)) Seen.Note("radio.turkey", green);
    }
}
