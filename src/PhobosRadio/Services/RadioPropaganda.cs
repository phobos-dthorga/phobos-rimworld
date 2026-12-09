using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Pirate and propaganda stations (Radio 0.134.0; docs/development/radio-eme-sstv-propaganda.md, PP1 to PP5; Ideology only; the owner's card of
/// 1 Dec 2026: "certainty drifts, setting on"). A faction with radio whose ideoligion is not the colony's broadcasts in the evening from its
/// settlement nearest a colony, within the rules' tiles: a hostile one a pirate station, others propaganda. Colonists in touch of another
/// ideoligion who hear it lose a little certainty, the unsure most. Jamming at a colonist's place keeps it from them; a broadcast evening of
/// our own that day drowns it out; a pirate station logged enough nights with a beam antenna is fixed, and its site can be raided to stop it.
/// <para>Cost (the record's, stated before building): once a game hour, only in the broadcast hours, with Ideology and the setting on: the
/// factions (a handful) and a walk over each home map's free colonists in touch. A station is fixed once; its site is looked at hourly.</para>
/// </summary>
public static class RadioPropaganda
{
    /// <summary>Nights each pirate faction's station was logged with a beam antenna; the sites found; factions silenced until a tick. Saved.</summary>
    private static Dictionary<Faction, int> nights = new();
    private static Dictionary<Faction, Site> sites = new();
    private static Dictionary<Faction, int> silencedUntil = new();
    private static readonly Dictionary<Faction, int> loggedDay = new();
    private static List<Faction>? keysA, keysB, keysC;
    private static List<int>? valuesA, valuesC;
    private static List<Site>? valuesB;

    public static bool On => ModsConfig.IdeologyActive && RadioMod.Settings.propagandaOnAir;

    public static void Clear()
    {
        nights = new Dictionary<Faction, int>();
        sites = new Dictionary<Faction, Site>();
        silencedUntil = new Dictionary<Faction, int>();
        loggedDay.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref nights, "PhobosRadioPropagandaNights", LookMode.Reference, LookMode.Value, ref keysA, ref valuesA);
        Scribe_Collections.Look(ref sites, "PhobosRadioPropagandaSites", LookMode.Reference, LookMode.Reference, ref keysB, ref valuesB);
        Scribe_Collections.Look(ref silencedUntil, "PhobosRadioPropagandaSilenced", LookMode.Reference, LookMode.Value, ref keysC, ref valuesC);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            nights ??= new Dictionary<Faction, int>();
            sites ??= new Dictionary<Faction, Site>();
            silencedUntil ??= new Dictionary<Faction, int>();
            nights.RemoveAll(p => p.Key == null);
            sites.RemoveAll(p => p.Key == null || p.Value == null);
            silencedUntil.RemoveAll(p => p.Key == null);
        }
    }

    /// <summary>A broadcasting faction and its station's settlement for a home map, or none.</summary>
    public readonly record struct Station(Faction Faction, Settlement Settlement, bool Pirate);

    /// <summary>The stations a home map hears now: one a faction, its settlement nearest the map within the rules' tiles.</summary>
    public static List<Station> StationsFor(Map map, RadioRulesDef rules)
    {
        var stations = new List<Station>();
        Ideo? ours = Faction.OfPlayer.ideos?.PrimaryIdeo;
        int now = Find.TickManager.TicksGame;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction.IsPlayer || faction.Hidden || faction.defeated || !SettlementRadios.HasRadio(faction)) continue;
            if (faction.ideos?.PrimaryIdeo is not { } theirs || theirs == ours) continue;
            if (silencedUntil.TryGetValue(faction, out int until) && now < until) continue;
            Settlement? nearest = null;
            float best = rules.propagandaTiles;
            foreach (Settlement settlement in Find.WorldObjects.Settlements)
            {
                if (settlement.Faction != faction || !SpacePath.InView(settlement.Tile, map.Tile)) continue;
                float tiles = SpacePath.Apart(map.Tile, settlement.Tile);
                if (tiles > best || !SettlementRadios.SendsNearby(settlement)) continue;
                best = tiles;
                nearest = settlement;
            }
            if (nearest != null) stations.Add(new Station(faction, nearest, faction.HostileTo(Faction.OfPlayer)));
        }
        return stations;
    }

    /// <summary>
    /// Where a pirate or propaganda station broadcasts (Radio 0.248.0; JAM9 in docs/development/radio-jammers.md): on the 2 m band when its town
    /// is near the home (within the rules' tiles), else on an HF band the rules list, picked by its faction (evening bands, as it broadcasts in
    /// the evening); at a place in the band seeded from the faction. Authored [A]. The check that spares a colonist reads it, so a spot jammer
    /// silences it only where its slice sits on it.
    /// </summary>
    public static (BandDef? Band, Physics.BandPlace Place) AirOf(Station station, Map map, RadioRulesDef rules)
    {
        BandDef? band = rules.callOutBand;
        // Radio 0.260.0 (radio-from-orbit.md, OH10): to a home in orbit above it, on 2 m straight up, as HF seldom gets through to it.
        bool above = SpacePath.InSpace(map.Tile) && SpacePath.InView(station.Settlement.Tile, map.Tile);
        if (!above && WorldPlaces.TilesApart(station.Settlement.Tile, map.Tile) > rules.pirateVhfTiles && rules.pirateHfBands.Count > 0)
            band = rules.pirateHfBands[(int)((uint)Gen.HashCombineInt(station.Faction.loadID, 0x41F) % (uint)rules.pirateHfBands.Count)];
        if (above && Seen.Wants("radio.pirate-orbit")) Seen.Note("radio.pirate-orbit", null, station.Settlement.LabelCap + " to " + map.Parent?.LabelCap);
        var place = Physics.BandPlace.At(Physics.BandPlace.FractionOf(BandPlaces.Seeded(station.Faction.loadID, 0x9A7), BandPlaces.Count), 1);
        // Radio 0.328.0 (EW23, slice 23): a hopping station has no place to sit a spot on. Heard as the average over the band, unless a follower
        // rides its hops: then it is under the follower's spot wherever it hops.
        if (band != null && Hops(station.Faction, rules))
            place = Jammers.RidingHops(map, station.Faction, band) is { } rider ? Physics.BandPlace.At(Physics.BandPlace.FractionOf(rider.SpotStep, BandPlaces.Count), 1)
                : Physics.BandPlace.Unknown;
        return (band, place);
    }

    /// <summary>
    /// Whether a faction's station hops across its band (Radio 0.328.0; EW23 in docs/development/electronic-warfare.md, "Slice 23 as built" in
    /// docs/development/radio-jammers.md): every faction at or above the rules' technology, and a seeded share of those one step below [A].
    /// </summary>
    public static bool Hops(Faction faction, RadioRulesDef rules)
    {
        if (faction.def.techLevel >= rules.pirateHopTech) return true;
        if (faction.def.techLevel != rules.pirateHopTech - 1) return false;
        return (uint)Gen.HashCombineInt(faction.loadID, 0x40B) % 1000u < (uint)(rules.pirateHopShareBelow * 1000f);
    }

    /// <summary>Whether the map's evening broadcast hours are on now.</summary>
    public static bool OnAirHours(Map map, RadioRulesDef rules)
    {
        int hour = GenLocalDate.HourOfDay(map);
        return hour >= rules.propagandaFromHour && hour < rules.propagandaToHour;
    }

    public static void Hourly()
    {
        LookAtSites();
        if (!On) return;
        var rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || !OnAirHours(map, rules)) continue;
            foreach (Station station in StationsFor(map, rules)) Broadcast(map, station, rules);
        }
    }

    private static void Broadcast(Map map, Station station, RadioRulesDef rules)
    {
        Ideo theirs = station.Faction.ideos.PrimaryIdeo;
        bool countered = RadioBroadcast.DoneToday(map);
        int heard = 0, jammed = 0;
        // Radio 0.248.0 (JAM9): on its own band and place, no longer always the 2 m band.
        (BandDef? airBand, Physics.BandPlace airPlace) = AirOf(station, map, rules);
        // Radio 0.325.0 (JAM10): a jammer over-printing them puts ours over theirs, which counts as the evening's counter-broadcast.
        CompJammer? printer = airBand == null ? null : Jammers.OverPrints(map, airBand, airPlace);
        if (printer != null)
        {
            countered = true;
            if (Seen.Wants("radio.over-printed", printer.parent)) Seen.Note("radio.over-printed", printer.parent, station.Faction.Name + " on " + airBand!.ShortLabel);
        }
        if (airBand != null && Seen.Wants("radio.pirate-band", null, airBand.path == BandPath.Hf ? "hf" : "vhf"))
            Seen.Note("radio.pirate-band", null, station.Faction.Name + ", " + airBand.ShortLabel + " " + BandPlaces.FrequencyText(BandPlaces.MHzOf(airBand, airPlace)),
                airBand.path == BandPath.Hf ? "hf" : "vhf");
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            // Who hears is the one rule; belief and a mental state are propaganda's own.
            if (pawn.ideo is not { } tracker || pawn.Ideo is not { } own || own == theirs || pawn.InMentalState || !RadioUsers.OnNet(pawn)) continue;
            if (JammedCalls.Jammed(map, pawn.Position, airBand, airPlace, out _))
            {
                jammed++;
                continue;
            }
            heard++;
            if (countered) continue;
            // The unsure lose the most [A]: the rules' loss an hour, half again for each step below full certainty.
            float loss = rules.propagandaCertaintyPerHour * (1.5f - tracker.Certainty);
            tracker.OffsetCertainty(-loss);
        }
        if (heard > 0) TownRadios.HeardNearby(station.Settlement);
        int day = GenDate.DaysPassed;
        if ((heard > 0 || jammed > 0) && (!loggedDay.TryGetValue(station.Faction, out int last) || last != day))
        {
            loggedDay[station.Faction] = day;
            string key = printer != null ? "PhobosRadioPropaganda_OverPrinted" : countered ? "PhobosRadioPropaganda_Countered" : station.Pirate ? "PhobosRadioPropaganda_Pirate" : "PhobosRadioPropaganda_Propaganda";
            string text = key.Translate(station.Faction.Name.Named("FACTION"), station.Settlement.LabelCap.Named("SETTLEMENT"), theirs.name.Named("IDEO"),
                (printer != null ? heard + jammed : heard).Named("HEARD"), jammed.Named("JAMMED")).Resolve();
            RadioLog.Add(RadioLogKind.World, text);
            Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
            if (Seen.Wants("radio.propaganda", null, countered ? "countered" : station.Pirate ? "pirate" : "propaganda"))
                Seen.Note("radio.propaganda", null, station.Faction.Name, countered ? "countered" : station.Pirate ? "pirate" : "propaganda",
                    new[] { new KeyValuePair<string, double>("heard", heard), new KeyValuePair<string, double>("jammed", jammed) });
            // PP5: a pirate station logged with a beam antenna on the map is closer to being fixed.
            if (station.Pirate && !sites.ContainsKey(station.Faction) && map.listerBuildings.allBuildingsColonist.Any(b => b.TryGetComp<CompYagi>() != null))
            {
                nights[station.Faction] = (nights.TryGetValue(station.Faction, out int n) ? n : 0) + 1;
                if (nights[station.Faction] >= PulsarClock.Nights(rules.propagandaFixNights)) Fix(station, rules);
            }
        }
    }

    /// <summary>The pirate station is fixed: a site near its settlement, held by its faction; taking it stops the broadcasts.</summary>
    private static void Fix(Station station, RadioRulesDef rules)
    {
        // The game's own outpost, held by the station's faction (looked up by name: there is no DefOf for it).
        if (DefDatabase<SitePartDef>.GetNamedSilentFail("Outpost") is not { } outpost) return;
        if (!TileFinder.TryFindNewSiteTile(out PlanetTile tile, station.Settlement.Tile, 2, 6)) return;
        Site site = SiteMaker.MakeSite(outpost, tile, station.Faction, threatPoints: StorytellerUtility.DefaultSiteThreatPointsNow());
        site.customLabel = "PhobosRadioPropaganda_SiteLabel".Translate(station.Faction.Name.Named("FACTION")).Resolve();
        Find.WorldObjects.Add(site);
        sites[station.Faction] = site;
        Find.LetterStack.ReceiveLetter("PhobosRadioPropaganda_FixedLabel".Translate(), "PhobosRadioPropaganda_FixedText".Translate(station.Faction.Name.Named("FACTION")),
            LetterDefOf.NeutralEvent, new LookTargets(site), station.Faction);
        if (Seen.Wants("radio.propaganda-fixed", null)) Seen.Note("radio.propaganda-fixed", null, station.Faction.Name);
    }

    /// <summary>A pirate station's site gone (taken, or left): its faction is off the air for the rules' days.</summary>
    private static void LookAtSites()
    {
        if (sites.Count == 0) return;
        foreach (var pair in sites.ToList())
        {
            if (!pair.Value.Destroyed && Find.WorldObjects.Contains(pair.Value)) continue;
            sites.Remove(pair.Key);
            nights.Remove(pair.Key);
            silencedUntil[pair.Key] = Find.TickManager.TicksGame + (int)(RadioRulesDef.Current.propagandaSilenceDays * GenDate.TicksPerDay);
            string text = "PhobosRadioPropaganda_Silenced".Translate(pair.Key.Name.Named("FACTION")).Resolve();
            RadioLog.Add(RadioLogKind.World, text);
            Messages.Message(text, MessageTypeDefOf.PositiveEvent, historical: false);
            if (Seen.Wants("radio.propaganda-silenced", null)) Seen.Note("radio.propaganda-silenced", null, pair.Key.Name);
        }
    }

    /// <summary>
    /// RN12's broadcast evening, heard by a listener of ours (PP4): their certainty rises a little, on a day a foreign station is on the air.
    /// From the broadcast's listeners.
    /// </summary>
    public static void HeardOurBroadcast(Pawn listener)
    {
        if (!On || listener.ideo is not { } tracker || listener.Ideo != Faction.OfPlayer.ideos?.PrimaryIdeo || listener.Map is not { } map) return;
        if (StationsFor(map, RadioRulesDef.Current).Count == 0) return;
        tracker.OffsetCertainty(RadioRulesDef.Current.propagandaCounterCertainty);
    }
}
