using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Phobos.Framework.Emitters;
using Phobos.Framework.Incidents;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A raid's own radio net, and what our jamming does to it (Radio 0.335.0; docs/development/npc-radios.md, NR1 to NR5, the first slice; VR6 in
/// docs/development/vehicleraid-tie-in.md; the owner's card of 8 Dec 2026: held longer, vehicles fall behind, our jammer deafens us, chatter, and "NPCs should
/// carry their own (vehicular) radios, manpacks, etc. too, perhaps in relation to our living towns system").
/// <list type="bullet">
/// <item>NR1: a raid's net works the bands of its home town's radios (LR1, <see cref="TownRadios.PartsOf"/>): its vehicles' sets and manpacks are the town's
/// kit, as one figure [A]. A raid with no home, or a town with nothing that sends, carries the rules' call-out band.</item>
/// <item>NR2: our aircraft jamming over the tile they come through (EW3, EW10) drowns their net on the bands it covers. Every band drowned: they stop to
/// regroup, a hold of its own in the one chain of holds (<see cref="TryHold"/>). Some: they move to what is left, and a watcher hears it.</item>
/// <item>NR3: our own jammer at home drowns our listening as well; the overheard raiders' check says so instead of keeping quiet.</item>
/// <item>NR5: our map's jammers covering every band of theirs where they come in: VehicleRaid's vehicles wait behind their people
/// (<see cref="RaidVehiclesBehind"/>).</item>
/// </list>
/// A ground jammer at home does not reach a convoy some tiles out (labelled: their own short links are far stronger there), so only a jammer over them slows
/// them on the way. Nothing here cancels, resizes or swaps a raid: the storyteller's choices stay its own.
/// <para>Cost: once per raid, its town's parts and the few jammers over one tile; when it arrives, one noise lookup per band.</para>
/// </summary>
public static class RaidNets
{
    static readonly List<Emitter> overhead = new();
    static readonly ConditionalWeakTable<IncidentParms, object> told = new();

    /// <summary>The bands a raid's net works: its home town's, else the call-out band.</summary>
    public static List<BandDef> BandsOf(IncidentParms parms)
    {
        var bands = new List<BandDef>();
        foreach (PhobosTownRadioPartDef part in PartsOf(parms))
            foreach (BandDef band in part.bands)
                if (!band.Microwave && !bands.Contains(band)) bands.Add(band);
        // Radio 0.546.0 (RH16): with nothing but HF at home, they still talk to one another on the call-out band.
        if (!bands.Exists(static band => band.path != BandPath.Hf) && RadioRulesDef.Current.callOutBand is { } callOut) bands.Add(callOut);
        return bands;
    }

    /// <summary>What of its home town's radios a raid has with it: what sends, and for people on foot nothing meant for aircraft or boats (Radio 0.546.0, RH16).</summary>
    static IEnumerable<PhobosTownRadioPartDef> PartsOf(IncidentParms parms)
    {
        if (RaidHomes.For(parms) is not { } home) return Enumerable.Empty<PhobosTownRadioPartDef>();
        bool onFoot = parms.raidArrivalMode is { walkIn: true };
        return TownRadios.PartsOf(home).Where(part => !part.receiveOnly && (part.onFoot || !onFoot));
    }

    /// <summary>
    /// The set a raid on foot talks by, for whoever listens (Radio 0.546.0; docs/development/raid-warnings.md, RH16): the rules' field set, on the bands its home town
    /// works, so the net overheard is the net that is jammed. <paramref name="hf"/>: its HF set instead, heard by the sky from no known distance, or null where the town has none.
    /// Both are as strong as a hand-held [A].
    /// </summary>
    internal static RadioEndpoint? SetOf(IncidentParms parms, bool hf)
    {
        if (RadioRulesDef.Current.fieldSet is not { } fieldSet) return null;
        List<PhobosTownRadioPartDef> parts = PartsOf(parms).Where(part => hf ? part.bands.Exists(static band => band.path == BandPath.Hf) : part.Near).ToList();
        return parts.Count > 0 ? TownRadios.Make(fieldSet, parts, people: -1) : hf ? null : SettlementRadios.EndFor(fieldSet);
    }

    /// <summary>Of these bands, those our jammers flying over the tile drown now.</summary>
    static List<BandDef> DrownedOver(PlanetTile tile, List<BandDef> bands)
    {
        var drowned = new List<BandDef>();
        overhead.Clear();
        RadioJamming.Overhead(tile, overhead);
        foreach (Emitter jammer in overhead)
        {
            if (jammer.faction != Faction.OfPlayer) continue;
            IReadOnlyList<BandDef>? covered = RadioJamming.BandsIn(jammer.mhz);
            foreach (BandDef band in bands)
                if ((covered == null || covered.Contains(band)) && !drowned.Contains(band)) drowned.Add(band);
        }
        overhead.Clear();
        return drowned;
    }

    /// <summary>
    /// Holds a fresh raid whose net our aircraft overhead drown on every band it has (NR2): they stop to regroup. True when it was held (the caller skips it).
    /// Some bands drowned: not held, and they are heard moving to the rest, once.
    /// </summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (!RadioMod.Settings.jammingReachesRadios || RaidHolds.Releasing || fi?.def == null || fi.parms == null || !EmitterList.AnyOverhead) return false;
        if (fi.def.Worker is not IncidentWorker_RaidEnemy || fi.parms.forced || fi.parms.quest != null) return false;
        if (fi.parms.target is not Map map || !map.IsPlayerHome || fi.parms.faction is not { } faction || !SettlementRadios.KeepsRadio(faction)) return false;
        RadioRulesDef rules = RadioRulesDef.Current;
        float bearing = RadarWarning.BearingOf(map, fi.parms, out _);
        PlanetTile tile = map.Tile;
        for (int step = 0; step < Mathf.RoundToInt(rules.overheardRaidTiles); step++)
        {
            PlanetTile next = RadarWarning.StepAlong(map.Tile, tile, bearing);
            if (!next.Valid) break;
            tile = next;
        }
        if (tile == map.Tile || Drowned(fi.parms, map, faction, tile) is not { } jammed) return false;
        RaidWarnings.Hold(fi, map, jammed);
        return true;
    }

    /// <summary>
    /// What our aircraft over this tile do to a raid's net there: a hold where every band of it is drowned, else null. Some bands drowned: they are heard moving to
    /// the rest, told once. Shared by a raid with no way by land (<see cref="TryHold"/>) and one on its way on foot (<see cref="RaidWarnings"/>, RH5).
    /// </summary>
    internal static RaidWarned? Drowned(IncidentParms parms, Map map, Faction faction, PlanetTile tile)
    {
        if (!RadioMod.Settings.jammingReachesRadios || !EmitterList.AnyOverhead || !SettlementRadios.KeepsRadio(faction)) return null;
        List<BandDef> bands = BandsOf(parms);
        List<BandDef> drowned = DrownedOver(tile, bands);
        if (drowned.Count == 0) return null;
        string town = RaidHomes.For(parms)?.LabelCap ?? faction.Name;
        if (drowned.Count < bands.Count)
        {
            if (told.TryGetValue(parms, out _)) return null;
            told.Add(parms, parms);
            string left = Jammers.BandNames(bands.Where(band => !drowned.Contains(band)));
            Messages.Message("PhobosRaidNet_Switched".Translate(faction.Name.Named("FACTION"), town.Named("TOWN"), Jammers.BandNames(drowned).Named("FROM"),
                left.Named("TO")), new LookTargets(map.Parent), MessageTypeDefOf.NeutralEvent);
            if (Seen.Wants("radio.raid-net-switched", null)) Seen.Note("radio.raid-net-switched", null, faction.Name + ": " + left);
            return null;
        }
        float hours = RadioRulesDef.Current.jammedRaidHoldHours;
        string bandNames = Jammers.BandNames(drowned);
        return new RaidWarned("jamming", hours, RaidTells.Whose | RaidTells.Side, "PhobosRaidNet_JammedLabel".Translate(),
            time => "PhobosRaidNet_JammedText".Translate(faction.Name.Named("FACTION"), town.Named("TOWN"), bandNames.Named("BANDS"),
                RadarWarning.CompassOf(RadarWarning.BearingOf(map, parms, out _)).Named("BEARING"), time, map.Parent.LabelCap.Named("COLONY")).Resolve())
        {
            Noted = _ =>
            {
                if (Seen.Wants("radio.raid-net-jammed", null))
                    Seen.Note("radio.raid-net-jammed", null, faction.Name + ", " + bandNames, null, new[] { new KeyValuePair<string, double>("hours", hours) });
            },
        };
    }

    /// <summary>
    /// Our listening drowned by our own jamming (NR3): someone on watch is told once, so a jammer's cost is seen. Called by the overheard raiders' check when
    /// no station of ours heard their net and jamming at our end held a link back.
    /// </summary>
    internal static void Deafened(IncidentParms parms, Map map)
    {
        if (told.TryGetValue(parms, out _) || RadioWatch.Reaches(map, matters: true) is not { } listener) return;
        told.Add(parms, parms);
        Messages.Message("PhobosRaidNet_Deafened".Translate(listener.LabelShort.Named("LISTENER"), map.Parent.LabelCap.Named("COLONY")),
            new LookTargets(map.Parent), MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.raid-net-deafened", listener)) Seen.Note("radio.raid-net-deafened", listener, map.Parent.LabelCap);
    }

    /// <summary>
    /// A raid arrives (NR5): where our map's jammers drown every band of its net at the place it comes in, any VehicleRaid vehicles it brings wait behind
    /// their people for the rules' hours.
    /// </summary>
    internal static void Arrived(IncidentParms parms)
    {
        if (!RadioMod.Settings.jammingReachesRadios || !RadioJamming.Any || parms?.target is not Map map || !map.IsPlayerHome
            || parms.faction is not { IsPlayer: false } faction || !RaidVehicles.MayBring(faction) || !parms.spawnCenter.IsValid) return;
        foreach (BandDef band in BandsOf(parms))
            if (!JammedCalls.Jammed(map, parms.spawnCenter, band, default, out _)) return;
        RaidVehiclesBehind.Hold(map, faction, Mathf.RoundToInt(RadioRulesDef.Current.vehiclesBehindHours * GenDate.TicksPerHour));
    }
}

/// <summary>A raid's arrival, for its vehicles under our jamming (Radio 0.335.0, NR5): a postfix that only reads, once the raid's place is chosen.</summary>
[HarmonyPatch(typeof(IncidentWorker_Raid), nameof(IncidentWorker_Raid.TryGenerateRaidInfo))]
internal static class Patch_IncidentWorker_Raid_TryGenerateRaidInfo_RaidNets
{
    static void Postfix(bool __result, IncidentParms parms, bool debugTest)
    {
        if (__result && !debugTest) RaidNets.Arrived(parms);
    }
}
