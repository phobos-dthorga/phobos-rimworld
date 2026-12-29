using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.WorldMap;
using Phobos.Framework.Incidents;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// News from neighbours, a raid warning (Radio 0.53.0; docs/development/radio-comms-console.md, B4; the owner's card of 27 Nov 2026, "Raid
/// warning"): when the storyteller sends raiders against a colony with an ally whose settlement its stations reach, the ally calls with a
/// warning, and the raid arrives the rules' few hours later, through the game's own incident queue. A raid a quest or the dev tools start,
/// or one already queued, is never held. Behind the setting "Allies warn of raids by radio", on by default (a benefit, no risk).
/// <para>Simplification [A]: any ally in reach warns, wherever the raiders come from. Since Radio 0.546.0 one whose town lies beside the way of raiders on foot warns
/// sooner (<see cref="RaidWarnings"/>, RH2).</para>
/// <para>Cost: one look at the incident each time the storyteller fires one; for a raid on a colony, one reach search per ally faction,
/// kept a game hour.</para>
/// </summary>
public static class RadioNews
{
    /// <summary>Holds a fresh storyteller raid back and warns of it, when an ally in reach can. True when it was held (the caller skips it).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (!RadioMod.Settings.alliesWarnOfRaids || fi?.def == null || fi.parms == null) return false;
        // One hold per raid (the owner's card of 28 Nov 2026): a raid another hold is letting go (Rimatomics fires its own as fresh) is
        // never held again.
        if (RaidHolds.Releasing) return false;
        if (fi.def.Worker is not IncidentWorker_RaidEnemy || fi.parms.forced || fi.parms.quest != null) return false;
        if (fi.parms.target is not Map map || !WorldPlaces.PlayersPlace(map)) return false;
        if (!fi.def.Worker.CanFireNow(fi.parms)) return false;
        if (WarningAlly(map) is not { } ally || !Heard(map, ally)) return false;
        RaidWarnings.Hold(fi, map, Call(map, ally, RadioRulesDef.Current.radioRaidWarningHours, passing: false));
        return true;
    }

    /// <summary>Whether anybody hears an ally's warning call: one nobody hears is missed (logged), and the raid comes as the game sends it (Radio 0.73.0, RN4b;
    /// docs/development/radio-life-on-the-air.md).</summary>
    internal static bool Heard(Map map, FactionDoctorLink ally) =>
        RadioWatch.Hear(map, ally.Faction.Name, "PhobosRadioWatch_WhatRaid".Translate().Resolve(), "raid warning", matters: true) != null;

    /// <summary>An ally's warning call (Radio 0.546.0: shared with <see cref="RaidWarnings"/>). <paramref name="passing"/>: the raiders were seen near a town of theirs.</summary>
    internal static RaidWarned Call(Map map, FactionDoctorLink ally, float hours, bool passing)
    {
        NamedArgument faction = ally.Faction.Name.Named("FACTION"), from = ally.Settlement.LabelCap.Named("SETTLEMENT"), colony = map.Parent.LabelCap.Named("COLONY");
        return new RaidWarned("ally by radio", hours, RaidTells.None, "PhobosRadioNews_RaidWarningLabel".Translate(),
            time => (passing ? "PhobosRadioNews_RaidWarningPassing".Translate(faction, from, colony, time) : "PhobosRadioNews_RaidWarning".Translate(faction, from, colony, time)).Resolve())
        {
            Noted = time =>
            {
                if (Seen.Wants("radio.raid-warning", null)) Seen.Note("radio.raid-warning", null, ally.Faction.Name + ", " + time);
            },
        };
    }

    static FactionDoctorLink? WarningAlly(Map map) => Allies(map).FirstOrDefault();

    /// <summary>Each ally with a settlement this colony's stations reach.</summary>
    internal static IEnumerable<FactionDoctorLink> Allies(Map map)
    {
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction.IsPlayer || faction.PlayerRelationKind != FactionRelationKind.Ally) continue;
            if (RadioDiplomacy.Reach(map, faction) is { } link) yield return link;
        }
    }
}

/// <summary>
/// The raid warning's hook (Radio 0.53.0): a prefix on <see cref="Storyteller.TryFire"/>, where the storyteller fires an incident. It is the
/// radio's first Harmony patch. It skips the original when it holds a raid back, which queues the same raid a few hours later instead, so
/// every other mod's patches on the raid still run when it fires. Reason for skipping, recorded in docs/development/radio-comms-console.md:
/// the game has no other point at which a raid can be held without firing it. Only Vanilla Expanded Framework also patches this method (a
/// prefix that may skip it); when it has skipped it, this does nothing. A queued firing, and every incident that is not a fresh
/// storyteller raid on a colony, pass straight through.
/// <para>Radio 0.594.1 (docs/development/hard-burn-review-2026-12-29.md, HB1): Hard Burn patches this method too. It turns a fresh raid aimed at a
/// ship in space into a ship contact, but only while nobody has skipped the raid, and never when the raid comes from the queue. Had this prefix
/// held such a raid first, it would have landed later as an ordinary raid. So this prefix is ordered after Hard Burn's: Hard Burn takes its raid
/// first, and a raid it leaves is held as before. The order does nothing while Hard Burn is absent.</para>
/// </summary>
[HarmonyPatch(typeof(Storyteller), nameof(Storyteller.TryFire))]
internal static class Patch_Storyteller_TryFire_RaidWarning
{
    /// <summary>The Harmony id Hard Burn applies its patches under (read in its version 1.0.2, 29 Dec 2026).</summary>
    const string HardBurnHarmonyId = "cjessop.hardburn";

    [HarmonyAfter(HardBurnHarmonyId)]
    static bool Prefix(FiringIncident fi, bool queued, ref bool __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            // Another mod took the incident first. A fresh raid on a home is worth a note: with Hard Burn it is the raid become a ship contact (HB1).
            if (!queued && fi?.def == IncidentDefOf.RaidEnemy && fi.parms?.target is Map home && home.IsPlayerHome)
            {
                string where = home.Biome is { inVacuum: true } ? "in space" : "on the ground";
                if (Seen.Wants("radio.raid-taken-first", null, where)) Seen.Note("radio.raid-taken-first", null, fi.parms.faction?.Name ?? "no faction chosen", where);
            }
            return true;
        }
        if (queued)
        {
            // Radio 0.339.0 (NR9, slice 1a): a trader caravan held for its call comes in where the colony's answer asked.
            if (fi?.def?.Worker is IncidentWorker_TraderCaravanArrival && fi.parms != null) TraderCalls.Arriving(fi.parms, storyteller: true);
            return true;
        }
        // Radio 0.232.0 (LM11): the raid warnings have the game choose a raid's faction, plan and way in early; a raid none of them holds
        // goes on with those choices put back, as it came, so other mods do not take it for a scripted raid.
        RaidChoices before = RaidChoices.Of(fi.parms);
        // A radar's warning first (Radio 0.74.0, RD7), then the raiders' own radios overheard (Radio 0.82.0, RN30), then an ally's, then
        // (Radio 0.81.0, RN45) word of mouth from travellers or a town the radio does not reach: one hold per raid, whichever gives it. Last,
        // an incident that is no raid, heard of first on the radio (Radio 0.82.0, RN28 and RN29), and a trade ship heard coming (Radio 0.182.0, SG14).
        // Last of all, a land trader caravan that calls ahead (Radio 0.339.0, NR9).
        // What falls from the sky, and a flare, while a huge telescope watches (Radio 0.193.0, HT10 and HT16).
        // A town that trusts the colony by letter sends word too (Radio 0.268.0, MA14), after an ally's and before word of mouth.
        // Radio 0.335.0 (NR2, VR6): first, a raid whose net our aircraft overhead drown stops to regroup.
        // Radio 0.546.0 (slice fa-s10): a raid that walks in by land from its town is asked of every source at once, and the longest warning holds it
        // (docs/development/raid-warnings.md). The six holds after it are then only for the raids that do not.
        if (!RaidWarnings.TryHold(fi, out bool walks)
            && (walks || !RaidNets.TryHold(fi) && !RadarWarning.TryHold(fi) && !RadioOverheardRaiders.TryHold(fi) && !RadioNews.TryHold(fi) && !TownPost.TryHold(fi) && !RadioWordOfMouthWarning.TryHold(fi))
            && !SkyRocks.TryHoldFlare(fi) && !RadioForewarnings.TryHold(fi) && !OrbitShips.TryHold(fi) && !SkyRocks.TryHold(fi) && !TraderCalls.TryHold(fi))
        {
            before.PutBack(fi.parms);
            return true;
        }
        __result = true;
        return false;
    }
}
