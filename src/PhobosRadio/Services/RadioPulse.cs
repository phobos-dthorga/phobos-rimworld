using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Framework.Items;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How a radio thing is exposed to a nuclear pulse, which sets its odds and how long it stays off the air.</summary>
public enum PulseExposure
{
    /// <summary>A station, amplifier, radar or jammer: a long antenna, a feed line and the mains.</summary>
    Station,
    /// <summary>A vehicle's radio, while its engine runs (PU5).</summary>
    Vehicle,
    /// <summary>A hand-held worn or carried: a short whip and a battery.</summary>
    Carried,
}

/// <summary>Something besides the colony's buildings and people that a pulse reaches on a map: a tie-in's vehicles (PU5).</summary>
public interface IRadioPulseTaker
{
    IEnumerable<Thing> Exposed(Map map);

    /// <summary>Whether this thing carries a radio of the taker's (UA33, Radio 0.366.0): the game's EMP trips it as it would a radio comp.</summary>
    bool Carries(Thing thing) => false;

    /// <summary>The colony's radio things aloft on the world within <paramref name="tiles"/> of a burst (UA33, Radio 0.366.0): each with how many
    /// tiles away it is, and whether someone aboard can switch its sets off and on again.</summary>
    IEnumerable<(Thing Thing, double Tiles, bool Crewed)> Aloft(PlanetTile tile, double tiles) => Enumerable.Empty<(Thing, double, bool)>();

    /// <summary>Told when one of its things is tripped, so what it keeps about that thing's links is let go at once.</summary>
    void Tripped(Thing thing) { }
}

/// <summary>
/// A nuclear burst's pulse against the colony's radios, and its towns' and relays' (Radio 0.300.0; docs/development/nuclear-pulse-and-radio.md,
/// the map slice PU1, PU2, PU3, PU5, PU7 and PU20, and the world slice PU12, PU13 and PU17; the owner, 7 Dec 2026: "outcomes that disable things
/// temporarily, not destroy what the player has earned", and the cards: "a reset job, or by itself after a day", "honest", towns spared by LR5
/// "silenced too, for a few days at most").
/// <para><b>Nothing is broken.</b> A tripped set is off the air (<see cref="RadioFlare.PowerOf"/> answers None) until a colonist resets it, or by
/// itself after a day; a hand-held is switched off and on by whoever carries it within the hour. An unplugged station is off the air by the
/// player's choice and cannot be tripped. A town knocked out is a <see cref="TownDown"/> mended as any other; a relay is back after a day, or at
/// once when a caravan there resets it.</para>
/// <para>Who is hit [authored, after the coupling the sources describe: the pulse gets in through long conductors]: each exposed thing once per
/// burst, by its exposure's odds, falling from the burst to the map's far side. The game's EMP on a radio thing (IRBM's tactical warheads, an
/// EMP grenade) counts as the same trip, never a second one (PU7).</para>
/// <para>Aircraft in flight (UA33, Radio 0.366.0): over a struck map's tile, or within a large burst's knocked-out reach, the colony's aircraft are
/// tripped as running vehicles; a crew aboard has them back within the hour, a crewless one within a day, its lost-link procedure flying it meanwhile.</para>
/// <para>Cost: per burst, one pass over the colony's buildings and colonists on that map, the towns and relays on the world, and the world's
/// objects for the colony's aircraft in flight. While anything is
/// out, a dictionary look for each power question about a radio, and a pass over the few out things four times an hour; with nothing out, a count
/// read.</para>
/// </summary>
public static class RadioPulse
{
    // ---- Figures [authored] ----

    /// <summary>The odds of a trip right at the burst, and at the map's far side, for a station; the others take their share of these.</summary>
    const float OddsAtBurst = 0.95f, OddsAtFarSide = 0.5f;
    const float VehicleShare = 0.6f, CarriedShare = 0.15f;
    /// <summary>How long a set stays off the air with nobody to reset it; a hand-held's carrier switches it off and on within the hour.</summary>
    const int OutTicks = GenDate.TicksPerDay, CarriedOutTicks = GenDate.TicksPerHour;
    /// <summary>Of a darkened sky's reach, the share within which towns and relays are knocked out; the rest only see the flash (PU13).</summary>
    const float KnockedOutShare = 0.25f;
    /// <summary>Days a town is silent: most right under the burst, least at the edge of the reach; a town LR5 spares, at most these.</summary>
    const int TownDaysMost = 4, TownDaysLeast = 1, TownDaysSpared = 3;

    static Dictionary<Thing, int> things = new();
    static Dictionary<WorldObject, int> places = new();
    static HashSet<Thing> unplugged = new();
    static readonly List<IRadioPulseTaker> takers = new();
    static bool listening;

    public static void Register(IRadioPulseTaker taker)
    {
        if (!takers.Contains(taker)) takers.Add(taker);
    }

    /// <summary>Starts listening for bursts, once (from the mod's start).</summary>
    public static void Listen()
    {
        if (listening) return;
        listening = true;
        NuclearBursts.Happened += OnMap;
        SkyBlackouts.Happened += OnWorld;
    }

    public static void Clear()
    {
        things = new Dictionary<Thing, int>();
        places = new Dictionary<WorldObject, int>();
        unplugged = new HashSet<Thing>();
    }

    // ---- What other code asks ----

    /// <summary>Whether a radio thing is off the air: tripped by a pulse, or unplugged by the player.</summary>
    public static bool OffAir(Thing thing) => Tripped(thing) || unplugged.Count != 0 && unplugged.Contains(thing);

    /// <summary>Whether a radio thing was tripped by a pulse and not back yet.</summary>
    public static bool Tripped(Thing thing) => things.Count != 0 && things.ContainsKey(thing);

    /// <summary>Whether a relay on the world (its <see cref="RelayNode.Owner"/>) is knocked out.</summary>
    public static bool PlaceOut(object owner) => places.Count != 0 && owner is WorldObject place && places.ContainsKey(place);

    public static bool Unplugged(Thing thing) => unplugged.Count != 0 && unplugged.Contains(thing);

    /// <summary>The tick a tripped thing is back on the air by itself, or null when it is not tripped (UA33: a flight's own line).</summary>
    public static int? BackAt(Thing thing) => things.Count != 0 && things.TryGetValue(thing, out int until) ? until : null;

    /// <summary>The tripped things a colonist could reset on this map: spawned, the colony's.</summary>
    public static IEnumerable<Thing> ToReset(Map map)
    {
        if (things.Count == 0) yield break;
        foreach (Thing thing in things.Keys)
        {
            if (thing.Spawned && thing.Map == map && thing.Faction == Faction.OfPlayer) yield return thing;
        }
    }

    // ---- The map (PU1, PU5, PU7, PU20) ----

    static void OnMap(Map map, IntVec3 centre, string source)
    {
        if (Current.ProgramState != ProgramState.Playing) return;
        float far = Mathf.Max(1f, new Vector2(map.Size.x, map.Size.z).magnitude);
        var tripped = new List<(Thing Thing, PulseExposure How)>();
        int spared = 0;
        foreach ((Thing thing, PulseExposure how) in Exposed(map))
        {
            // One knock per burst, and none on top of the game's EMP from the same one (PU7).
            if (Tripped(thing)) continue;
            if (Unplugged(thing))
            {
                spared++;
                continue;
            }
            float odds = Share(how) * Mathf.Lerp(OddsAtBurst, OddsAtFarSide, Mathf.Clamp01((thing.PositionHeld - centre).LengthHorizontal / far));
            if (!Rand.Chance(odds)) continue;
            Trip(thing, how);
            tripped.Add((thing, how));
        }
        RadioMod.Logger.Info("A nuclear burst's pulse (" + source + ") on " + (map.Parent?.Label ?? "a map") + ": " + tripped.Count + " radio things tripped, "
            + spared + " spared as unplugged.");
        if (map.Parent is Settlement town && TownRadios.MayChange(town)) KnockOut(town, TownDaysMost);
        foreach (WorldObject relay in RelaysAt(map.Tile, 0)) places[relay] = Find.TickManager.TicksGame + OutTicks;
        // UA33: the colony's aircraft flying over the struck map's tile, as close to the burst as anything on it.
        TripAloft(map.Tile, 0, 0);
        if (map.IsPlayerHome && (tripped.Count > 0 || spared > 0)) Letter(map, tripped, spared);
    }

    static float Share(PulseExposure how) => how switch
    {
        PulseExposure.Vehicle => VehicleShare,
        PulseExposure.Carried => CarriedShare,
        _ => 1f,
    };

    /// <summary>The colony's radio things on a map, each with how it is exposed.</summary>
    static IEnumerable<(Thing, PulseExposure)> Exposed(Map map)
    {
        foreach (Building building in map.listerBuildings.allBuildingsColonist.ToList())
        {
            if (IsKit(building)) yield return (building, PulseExposure.Station);
        }
        var found = new List<CompRadio>();
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned.ToList())
        {
            found.Clear();
            PawnGear.CompsOn(pawn, found);
            foreach (CompRadio radio in found)
            {
                if (!radio.Props.isStation) yield return (radio.parent, PulseExposure.Carried);
            }
        }
        foreach (IRadioPulseTaker taker in takers)
        {
            foreach (Thing thing in taker.Exposed(map)) yield return (thing, PulseExposure.Vehicle);
        }
    }

    /// <summary>A building that is radio kit: a radio, an amplifier, a radar or a jammer.</summary>
    static bool IsKit(Thing thing) => thing is ThingWithComps with && (with.GetComp<CompRadio>() != null || with.GetComp<CompAmplifier>() != null
        || with.GetComp<CompRadar>() != null || with.GetComp<CompJammer>() != null);

    static void Trip(Thing thing, PulseExposure how, bool crewed = false)
    {
        // UA33: a crew in flight switches the sets off and on again within the hour, as a hand-held's carrier does [A].
        things[thing] = Find.TickManager.TicksGame + (how == PulseExposure.Carried || crewed ? CarriedOutTicks : OutTicks);
        if (thing.MapHeld is { } map) RadioNet.For(map).MarkDirty();
        foreach (IRadioPulseTaker taker in takers) taker.Tripped(thing);
        if (Seen.Wants("radio.pulse-trip", thing, how.ToString())) Seen.Note("radio.pulse-trip", thing, thing.LabelShort, how.ToString());
    }

    /// <summary>
    /// The game's EMP struck a thing (PU7): a radio building or vehicle of the colony is tripped, and a colonist's hand-helds, as a burst's
    /// pulse would; once only, and never an unplugged station.
    /// </summary>
    public static void Struck(Thing victim)
    {
        if (Current.ProgramState != ProgramState.Playing || victim.Faction != Faction.OfPlayer) return;
        if (victim is Pawn pawn && pawn.RaceProps.Humanlike)
        {
            var found = new List<CompRadio>();
            PawnGear.CompsOn(pawn, found);
            foreach (CompRadio radio in found)
            {
                if (!radio.Props.isStation && !Tripped(radio.parent)) Trip(radio.parent, PulseExposure.Carried);
            }
            return;
        }
        if (Tripped(victim) || Unplugged(victim)) return;
        // UA33: or a radio only a tie-in knows of, such as a vehicle's dual-band set.
        if (victim is Pawn carrier && (carrier.GetComp<CompRadio>() != null || takers.Exists(taker => taker.Carries(carrier)))) Trip(victim, PulseExposure.Vehicle);
        else if (victim is Building && IsKit(victim)) Trip(victim, PulseExposure.Station);
        else return;
        if (Seen.Wants("radio.pulse-emp", victim)) Seen.Note("radio.pulse-emp", victim, victim.LabelShort);
    }

    /// <summary>The letter after a burst (PU20): what is off the air, why, and how it comes back.</summary>
    static void Letter(Map map, List<(Thing Thing, PulseExposure How)> tripped, int spared)
    {
        int carried = tripped.Count(each => each.How == PulseExposure.Carried);
        List<string> sets = tripped.Where(each => each.How != PulseExposure.Carried).Select(each => each.Thing.LabelShortCap).ToList();
        string list = sets.Count == 0 ? "PhobosRadioPulse_None".Translate().Resolve() : sets.Take(12).ToLineList("  - ");
        if (sets.Count > 12) list += "\n  - " + "PhobosRadioPulse_More".Translate((sets.Count - 12).Named("COUNT")).Resolve();
        string text = "PhobosRadioPulse_Text".Translate(map.Parent.LabelCap.Named("PLACE"), list.Named("LIST"), carried.Named("CARRIED")).Resolve();
        if (spared > 0) text += "\n\n" + "PhobosRadioPulse_Spared".Translate(spared.Named("COUNT")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioPulse_Label".Translate(), text, LetterDefOf.NegativeEvent,
            new LookTargets(tripped.Where(each => each.Thing.Spawned).Select(each => each.Thing).Take(12)));
        if (Seen.Wants("radio.pulse-letter", null)) Seen.Note("radio.pulse-letter", null, tripped.Count + " tripped, " + spared + " spared");
    }

    // ---- Back on the air (PU2) ----

    /// <summary>A colonist reset a tripped set: back at once.</summary>
    public static void Reset(Thing thing, Pawn by)
    {
        if (!things.Remove(thing)) return;
        if (thing.MapHeld is { } map) RadioNet.For(map).MarkDirty();
        Messages.Message("PhobosRadioPulse_ResetDone".Translate(by.LabelShort.Named("NAME"), thing.LabelShort.Named("SET")), thing, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.pulse-back", thing, "reset")) Seen.Note("radio.pulse-back", thing, thing.LabelShort, "reset");
    }

    /// <summary>Four times an hour: what is due comes back by itself, and what is gone is let go.</summary>
    public static void Tick()
    {
        if (things.Count == 0 && places.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        var back = things.Where(each => each.Value <= now || each.Key.Destroyed).Select(each => each.Key).ToList();
        var maps = new Dictionary<Map, int>();
        foreach (Thing thing in back)
        {
            things.Remove(thing);
            if (thing.Destroyed || thing.MapHeld is not { } map) continue;
            RadioNet.For(map).MarkDirty();
            if (thing.Faction == Faction.OfPlayer && !(thing.ParentHolder is Pawn_ApparelTracker or Pawn_InventoryTracker)) maps[map] = maps.GetValueOrDefault(map) + 1;
            if (Seen.Wants("radio.pulse-back", thing, "itself")) Seen.Note("radio.pulse-back", thing, thing.LabelShort, "itself");
        }
        foreach ((Map map, int count) in maps)
            Messages.Message("PhobosRadioPulse_BackByItself".Translate(count.Named("COUNT"), map.Parent.LabelCap.Named("PLACE")), MessageTypeDefOf.PositiveEvent, historical: false);
        foreach (WorldObject place in places.Where(each => each.Value <= now || each.Key.Destroyed).Select(each => each.Key).ToList())
        {
            places.Remove(place);
            if (!place.Destroyed && Seen.Wants("radio.pulse-relay", null, "back")) Seen.Note("radio.pulse-relay", null, place.LabelCap, "back");
        }
    }

    // ---- Unplugged (PU3) ----

    /// <summary>Unplugs a station's antennas, or plugs them back in.</summary>
    public static void Unplug(Thing station, bool off)
    {
        if (off ? !unplugged.Add(station) : !unplugged.Remove(station)) return;
        if (station.MapHeld is { } map) RadioNet.For(map).MarkDirty();
        if (off && Seen.Wants("radio.pulse-unplug", station)) Seen.Note("radio.pulse-unplug", station, station.LabelShort);
    }

    /// <summary>Every station of the colony on a map, unplugged or plugged back in at once. How many changed.</summary>
    public static int UnplugAll(Map map, bool off)
    {
        int changed = 0;
        foreach (CompRadio station in Stations(map))
        {
            if (Unplugged(station.parent) == off) continue;
            Unplug(station.parent, off);
            changed++;
        }
        return changed;
    }

    /// <summary>The colony's stations on a map, plugged in or not. Since Radio 0.402.1 through <see cref="Phobos.Framework.DefComps"/>, which answers "no"
    /// at once for a kind of building with no radio: the station's buttons ask this every frame while one is selected (the owner's recording of 10
    /// Dec 2026: 5% of the frame, most of it asking every building for its comps). Since Radio 0.480.1 from the map's own list of stations
    /// (<see cref="CompRadio.StationsOn"/>): that walk of every building was still 565 ms of the owner's recording of 15 Dec 2026.</summary>
    static IEnumerable<CompRadio> Stations(Map map)
    {
        // A copy, as unplugging marks the net, and nothing here may change the list while it is walked.
        foreach (CompRadio station in new List<CompRadio>(CompRadio.StationsOn(map)))
        {
            if (station.parent.Faction == Faction.OfPlayer) yield return station;
        }
    }

    /// <summary>Whether any of the colony's stations on a map is plugged in, without making a list.</summary>
    static bool AnyPluggedIn(Map map)
    {
        IReadOnlyList<CompRadio> stations = CompRadio.StationsOn(map);
        for (int i = 0; i < stations.Count; i++)
        {
            if (stations[i].parent.Faction == Faction.OfPlayer && !Unplugged(stations[i].parent)) return true;
        }
        return false;
    }

    /// <summary>A station's two buttons: its own antennas, and every station's on the map.</summary>
    public static IEnumerable<Gizmo> Gizmos(CompRadio station)
    {
        Thing thing = station.parent;
        bool off = Unplugged(thing);
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosRadioPulse_Unplug".Translate(),
            defaultDesc = "PhobosRadioPulse_UnplugDesc".Translate(),
            icon = UI.RadioTextures.PulseUnplug,
            isActive = () => off,
            toggleAction = () =>
            {
                Unplug(thing, !off);
                Messages.Message((off ? "PhobosRadioPulse_PluggedIn" : "PhobosRadioPulse_Unplugged").Translate(thing.LabelShort.Named("SET")), thing,
                    MessageTypeDefOf.SilentInput, historical: false);
            },
        };
        Map map = thing.Map;
        bool anyOn = AnyPluggedIn(map);
        yield return new Command_Action
        {
            defaultLabel = (anyOn ? "PhobosRadioPulse_UnplugAll" : "PhobosRadioPulse_PlugAll").Translate(),
            defaultDesc = (anyOn ? "PhobosRadioPulse_UnplugAllDesc" : "PhobosRadioPulse_PlugAllDesc").Translate(),
            icon = UI.RadioTextures.PulseUnplugAll,
            action = () =>
            {
                int changed = UnplugAll(map, anyOn);
                Messages.Message((anyOn ? "PhobosRadioPulse_UnpluggedAll" : "PhobosRadioPulse_PluggedAll").Translate(changed.Named("COUNT")), MessageTypeDefOf.SilentInput, historical: false);
            },
        };
    }

    /// <summary>The station's line while off the air: what it waits for. Null when it is on.</summary>
    public static string? InspectLine(Thing thing)
    {
        if (Unplugged(thing)) return "PhobosRadioPulse_InspectUnplugged".Translate().Resolve();
        if (!things.TryGetValue(thing, out int until)) return null;
        return "PhobosRadioPulse_InspectTripped".Translate((until - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve();
    }

    // ---- The world (PU12, PU13, PU17) ----

    /// <summary>A large burst darkened the sky: towns and relays near it are knocked out, and towns further off saw the flash.</summary>
    static void OnWorld(PlanetTile tile, PhobosSkyBlackout sky, string source)
    {
        if (Current.ProgramState != ProgramState.Playing || !tile.Valid) return;
        double reachKm = sky.radiusKm * KnockedOutShare, kmPerTile = RadioRulesDef.Current.hfMetresPerWorldTile / 1000.0;
        int knocked = 0, saw = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements.ToList())
        {
            if (!TownRadios.MayChange(town)) continue;
            double km = WorldPlaces.TilesApart(tile, town.Tile) * kmPerTile;
            if (km <= reachKm)
            {
                int days = Mathf.RoundToInt(Mathf.Lerp(TownDaysMost, TownDaysLeast, (float)(km / Math.Max(1.0, reachKm))));
                if (KnockOut(town, days)) knocked++;
            }
            else if (km <= sky.radiusKm && TownHappenings.SawFlash(town) != null) saw++;
        }
        List<WorldObject> relays = RelaysAt(tile, reachKm / kmPerTile).ToList();
        foreach (WorldObject relay in relays) places[relay] = Find.TickManager.TicksGame + OutTicks;
        if (relays.Count > 0)
        {
            OverHorizon.Changed();
            Messages.Message("PhobosRadioPulse_RelaysOut".Translate(relays.Select(each => each.LabelCap.ToString()).ToCommaList(useAnd: true).Named("RELAYS")),
                new LookTargets(relays), MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("radio.pulse-relay", null, "out")) Seen.Note("radio.pulse-relay", null, relays.Count + " relays", "out");
        }
        // UA33: the colony's aircraft aloft within the same reach.
        TripAloft(tile, reachKm / kmPerTile, reachKm / kmPerTile);
        RadioMod.Logger.Info("A nuclear burst (" + source + ") reached the region: " + knocked + " towns knocked off the air within " + reachKm.ToString("0")
            + " km, " + saw + " more saw it, " + relays.Count + " relays out.");
    }

    /// <summary>
    /// The colony's aircraft aloft within <paramref name="tiles"/> of a burst are tripped as a running vehicle is (UA33, Radio 0.366.0;
    /// docs/development/autonomous-aircraft.md): a vehicle's odds, falling from the burst to the edge of <paramref name="reachTiles"/>. Their
    /// radios and avionics are off the air, so a crewless one's link is lost and it starts its lost-link procedure (UA4). One message names them.
    /// </summary>
    static void TripAloft(PlanetTile tile, double tiles, double reachTiles)
    {
        if (takers.Count == 0) return;
        var tripped = new List<Thing>();
        foreach (IRadioPulseTaker taker in takers)
        {
            foreach ((Thing thing, double apart, bool crewed) in taker.Aloft(tile, tiles).ToList())
            {
                if (Tripped(thing)) continue;
                float odds = VehicleShare * Mathf.Lerp(OddsAtBurst, OddsAtFarSide, reachTiles <= 0 ? 0f : Mathf.Clamp01((float)(apart / reachTiles)));
                if (!Rand.Chance(odds)) continue;
                Trip(thing, PulseExposure.Vehicle, crewed);
                tripped.Add(thing);
                if (Seen.Wants("radio.pulse-flight", thing, crewed ? "crewed" : "crewless"))
                    Seen.Note("radio.pulse-flight", thing, thing.LabelShort + ", " + apart.ToString("0.#") + " tiles", crewed ? "crewed" : "crewless");
            }
        }
        if (tripped.Count == 0) return;
        Messages.Message("PhobosRadioPulse_FlightsOut".Translate(tripped.Select(each => each.LabelShort).ToCommaList(useAnd: true).Named("AIRCRAFT")).Resolve(),
            MessageTypeDefOf.NegativeEvent);
        RadioMod.Logger.Info("A nuclear burst's pulse reached " + tripped.Count + " of the colony's aircraft in flight.");
    }

    static bool KnockOut(Settlement town, int days)
    {
        bool spared = JointResearch.Partners.Any(partner => partner.town == town) || SatelliteMail.Items.Any(item => item.town == town);
        if (TownHappenings.Pulse(town, spared ? Math.Min(days, TownDaysSpared) : days) == null) return false;
        if (Seen.Wants("radio.pulse-town", null, spared ? "spared" : "town")) Seen.Note("radio.pulse-town", null, town.LabelCap + ": " + days + " days", spared ? "spared" : "town");
        return true;
    }

    /// <summary>The colony's relay masts and relay posts within <paramref name="tiles"/> of a tile.</summary>
    static IEnumerable<WorldObject> RelaysAt(PlanetTile tile, double tiles)
    {
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not (WorldObject_PhobosRelayMast or Outpost_PhobosRelayPost) || place.Faction != Faction.OfPlayer || PlaceOut(place)) continue;
            if (WorldPlaces.TilesApart(tile, place.Tile) <= tiles) yield return place;
        }
    }

    /// <summary>A caravan's button at a knocked-out relay: reset it, back at once.</summary>
    public static IEnumerable<Gizmo> ForCaravan(Caravan caravan, WorldObject relay)
    {
        if (!caravan.IsPlayerControlled || !places.ContainsKey(relay)) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioPulse_ResetRelay".Translate(),
            defaultDesc = "PhobosRadioPulse_ResetRelayDesc".Translate(relay.LabelCap.Named("RELAY")),
            icon = UI.RadioTextures.PulseResetRelay,
            action = () =>
            {
                if (!places.Remove(relay)) return;
                OverHorizon.Changed();
                Messages.Message("PhobosRadioPulse_RelayReset".Translate(relay.LabelCap.Named("RELAY")), relay, MessageTypeDefOf.TaskCompletion, historical: false);
                if (Seen.Wants("radio.pulse-relay", null, "reset")) Seen.Note("radio.pulse-relay", null, relay.LabelCap, "reset");
            },
        };
    }

    /// <summary>A relay's line while knocked out, for its pane. Null when it works.</summary>
    public static string? RelayLine(WorldObject relay) => places.TryGetValue(relay, out int until)
        ? "PhobosRadioPulse_RelayInspect".Translate((until - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve()
        : null;

    // ---- Saved ----

    // Held across the load's passes: references are resolved after the values are read, so the lists must outlive one call.
    static List<Thing>? keptThings, keptUnplugged;
    static List<int>? keptUntil, keptPlaceUntil;
    static List<WorldObject>? keptPlaces;

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            things.RemoveAll(each => each.Key.Destroyed);
            places.RemoveAll(each => each.Key.Destroyed);
            unplugged.RemoveWhere(each => each.Destroyed);
            keptThings = things.Keys.ToList();
            keptUntil = things.Values.ToList();
            keptPlaces = places.Keys.ToList();
            keptPlaceUntil = places.Values.ToList();
            keptUnplugged = unplugged.ToList();
        }
        Scribe_Collections.Look(ref keptThings, "PhobosPulseOut", LookMode.Reference);
        Scribe_Collections.Look(ref keptUntil, "PhobosPulseOutUntil", LookMode.Value);
        Scribe_Collections.Look(ref keptPlaces, "PhobosPulsePlaces", LookMode.Reference);
        Scribe_Collections.Look(ref keptPlaceUntil, "PhobosPulsePlacesUntil", LookMode.Value);
        Scribe_Collections.Look(ref keptUnplugged, "PhobosPulseUnplugged", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            things = new Dictionary<Thing, int>();
            for (int i = 0; keptThings != null && keptUntil != null && i < Math.Min(keptThings.Count, keptUntil.Count); i++)
                if (keptThings[i] != null) things[keptThings[i]] = keptUntil[i];
            places = new Dictionary<WorldObject, int>();
            for (int i = 0; keptPlaces != null && keptPlaceUntil != null && i < Math.Min(keptPlaces.Count, keptPlaceUntil.Count); i++)
                if (keptPlaces[i] != null) places[keptPlaces[i]] = keptPlaceUntil[i];
            unplugged = new HashSet<Thing>((keptUnplugged ?? new List<Thing>()).Where(each => each != null));
        }
        if (Scribe.mode is LoadSaveMode.Saving or LoadSaveMode.PostLoadInit)
        {
            keptThings = keptUnplugged = null;
            keptUntil = keptPlaceUntil = null;
            keptPlaces = null;
        }
    }
}

/// <summary>Keeps what a pulse knocked out, and what the player unplugged (Radio 0.300.0), and brings back what is due.</summary>
public class GameComponent_PhobosRadioPulse : GameComponent
{
    public GameComponent_PhobosRadioPulse(Game game) => RadioPulse.Clear();

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % (GenDate.TicksPerHour / 4) == 211) RadioPulse.Tick();
    }

    public override void ExposeData() => RadioPulse.ExposeData();
}
