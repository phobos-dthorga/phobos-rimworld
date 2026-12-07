using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Other factions find our jammers (Radio 0.327.0, slice 21; docs/development/radio-jammers.md, "Risk and settings" and "Slice 21 as built"),
/// behind the setting "Other factions find our jammers", on by default. A sending jammer is an emitter, and a hostile faction with a town in reach
/// and the means to listen (industrial or above [A]) takes bearings on it: once a game hour its trail grows by the jammer's loudness, and cools
/// while it is silent (<see cref="JammerHuntRule"/>). At a bearing the player is warned; at a fix the faction knows where it is for some days.
/// <para><b>The storyteller still chooses every raid</b> (the shared C# rule of 6 Dec 2026): nothing is added. A raid the storyteller sends to that
/// map by the faction that fixed it says in its letter that they came for the jammer, and the fix is spent. Bringing a raid of its own waits on the
/// owner's word (the decision card <c>jammer-found-raid</c>).</para>
/// <para><b>Reach</b>: the allies' reach (<see cref="RadioRulesDef.jammerAlliesNearTiles"/> on VHF and UHF, <see cref="RadioRulesDef.jammerAlliesHfTiles"/>
/// on HF), by the bands the jammer covers. A jammer in orbit is left out [A]. The aimed array's beam is not counted [simplification].</para>
/// <para><b>Cost</b>: once a game hour, while the setting is on, one walk of the jammers; for each of ours sending at home, one walk of the world's
/// towns. Nothing per tick.</para>
/// </summary>
public static class JammerHunters
{
    /// <summary>The hourly look, from the jammed allies' tally (it already ticks once an hour).</summary>
    internal static void Hourly(IReadOnlyList<CompJammer> jammers)
    {
        if (!RadioMod.Settings.jammersCanBeFound) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        int now = Find.TickManager.TicksGame;
        for (int i = 0; i < jammers.Count; i++)
        {
            CompJammer jammer = jammers[i];
            if (jammer.parent.Faction != Faction.OfPlayer || jammer.parent.Map is not { IsPlayerHome: true } map || !map.Tile.Valid) continue;
            if (jammer.HuntFixedUntil > 0 && now >= jammer.HuntFixedUntil) Forget(jammer);
            if (jammer.HuntFixedUntil > 0) continue;
            bool live = jammer.Live && !SpacePath.InSpace(map.Tile);
            Faction? listener = live ? Nearest(jammer, map, rules) : null;
            if (listener != null && listener != jammer.Hunter)
            {
                jammer.Hunter = listener;
                jammer.HuntTrail = 0f;
                jammer.HuntTold = false;
            }
            double loud = JammerHuntRule.Loudness(jammer.Watts, rules.jammerFoundReferenceWatts, rules.jammerFoundLeast, rules.jammerFoundMost);
            jammer.HuntTrail = (float)JammerHuntRule.Step(jammer.HuntTrail, listener != null, loud, rules.jammerFoundCoolPerHour);
            if (jammer.HuntTrail <= 0f) jammer.HuntTold = false;
            if (jammer.Hunter is not { } hunter) continue;
            switch (JammerHuntRule.Stage(jammer.HuntTrail, rules.jammerFoundBearingHours, rules.jammerFoundFixHours))
            {
                case JammerHunt.Bearing when !jammer.HuntTold:
                    jammer.HuntTold = true;
                    Messages.Message("PhobosJammer_HuntBearing".Translate(hunter.Name.Named("FACTION"), jammer.parent.LabelShort.Named("JAMMER")).Resolve(),
                        jammer.parent, MessageTypeDefOf.CautionInput, historical: true);
                    if (Seen.Wants("radio.jammer-hunted", jammer.parent, "bearing")) Seen.Note("radio.jammer-hunted", jammer.parent, hunter.Name, "bearing");
                    break;
                case JammerHunt.Fixed:
                    jammer.HuntFixedUntil = now + (int)(rules.jammerFoundKnownDays * GenDate.TicksPerDay);
                    Find.LetterStack.ReceiveLetter("PhobosJammer_HuntFixedLabel".Translate(),
                        "PhobosJammer_HuntFixed".Translate(hunter.Name.Named("FACTION"), jammer.parent.LabelShort.Named("JAMMER"),
                            rules.jammerFoundKnownDays.Named("DAYS")), LetterDefOf.ThreatSmall, jammer.parent);
                    if (Seen.Wants("radio.jammer-hunted", jammer.parent, "fixed")) Seen.Note("radio.jammer-hunted", jammer.parent, hunter.Name, "fixed");
                    break;
            }
        }
    }

    /// <summary>The nearest hostile faction with a town in reach of what this jammer covers and the means to listen; null when none.</summary>
    static Faction? Nearest(CompJammer jammer, Map map, RadioRulesDef rules)
    {
        bool hf = false, near = false;
        foreach (BandDef band in Jammers.Covered(jammer))
        {
            if (band.path == BandPath.Hf) hf = true;
            else near = true;
        }
        float reach = hf ? System.Math.Max(rules.jammerAlliesHfTiles, rules.jammerAlliesNearTiles) : near ? rules.jammerAlliesNearTiles : 0f;
        Faction? best = null;
        float bestTiles = float.MaxValue;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { } faction || faction.IsPlayer || faction.Hidden || !faction.HostileTo(Faction.OfPlayer)) continue;
            if (faction.def.techLevel < rules.jammerFoundLeastTech) continue;
            float tiles = WorldPlaces.TilesApart(map.Tile, town.Tile);
            if (tiles > reach || tiles >= bestTiles) continue;
            best = faction;
            bestTiles = tiles;
        }
        return best;
    }

    static void Forget(CompJammer jammer)
    {
        jammer.HuntFixedUntil = 0;
        jammer.HuntTrail = 0f;
        jammer.HuntTold = false;
        jammer.Hunter = null;
    }

    /// <summary>
    /// The raid letter's line when a raid the storyteller sends to a map comes from a faction that has fixed a jammer there; the fix is spent.
    /// Null for every other raid.
    /// </summary>
    internal static string? LetterLine(IncidentParms parms)
    {
        if (!RadioMod.Settings.jammersCanBeFound || parms.target is not Map map || parms.faction is not { } faction) return null;
        foreach (CompJammer jammer in Jammers.All)
        {
            if (jammer.parent.Map != map || jammer.Hunter != faction || jammer.HuntFixedUntil <= 0) continue;
            string line = "PhobosJammer_HuntRaid".Translate(faction.Name.Named("FACTION"), jammer.parent.LabelShort.Named("JAMMER")).Resolve();
            if (Seen.Wants("radio.jammer-hunted", jammer.parent, "raid")) Seen.Note("radio.jammer-hunted", jammer.parent, faction.Name, "raid");
            Forget(jammer);
            return line;
        }
        return null;
    }

    /// <summary>The inspect pane's line: who has a bearing or a fix on it. Null when nobody has.</summary>
    internal static string? InspectLine(CompJammer jammer)
    {
        if (!RadioMod.Settings.jammersCanBeFound || jammer.Hunter is not { } hunter) return null;
        if (jammer.HuntFixedUntil > 0) return "PhobosJammer_HuntKnown".Translate(hunter.Name.Named("FACTION")).Resolve();
        return jammer.HuntTold ? "PhobosJammer_HuntBearingNow".Translate(hunter.Name.Named("FACTION")).Resolve() : null;
    }
}

/// <summary>
/// One line at the end of the enemy raid's letter when the raiders came for a jammer they found (Radio 0.327.0, slice 21). A postfix that adds a line
/// and changes nothing about the raid; the letter has no extension point for it, as the Framework's raid-home line (LM1) found.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_JammerHunters
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null || JammerHunters.LetterLine(parms) is not { } line) return;
        __result += "\n\n" + line;
    }
}
