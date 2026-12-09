using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The hand-helds a caravan of the player's can call home with (Radio 0.44.0; the owner's cards of 27 Nov 2026: "Make it real", hand-helds
/// "worn or packed"; docs/development/radio-world-coverage.md). A hand-held worn by anyone in the caravan, or packed in its goods, counts
/// while someone in the caravan can use it: a person of the player's, not downed, able to talk. The best is the most powerful, then the
/// one held highest. A vehicle's own radio is not a hand-held: the vehicles tie-in prefers it where one is fitted.
/// <para>Cost: asked only when a caravan's reach home is worked out (at most once a tenth of a game hour for each caravan): one look over
/// its people's worn clothes and its goods.</para>
/// </summary>
public static class CaravanRadios
{
    /// <summary>The best hand-held this caravan can call with, or null when it has none, or nobody able to use one.</summary>
    public static CompRadio? BestHandheld(Caravan caravan)
    {
        if (caravan.Faction != Faction.OfPlayer) return null;
        CompRadio? best = null;
        bool anyAble = false;
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (!Able(pawn)) continue;
            anyAble = true;
            if (pawn.apparel == null) continue;
            foreach (Apparel worn in pawn.apparel.WornApparel) Consider(worn.TryGetComp<CompRadio>(), ref best);
        }
        if (!anyAble) return null;
        // Packed in the caravan's goods: someone able takes it out to call (the owner's card: "Worn or packed").
        foreach (Thing item in CaravanInventoryUtility.AllInventoryItems(caravan)) Consider(item.TryGetComp<CompRadio>(), ref best);
        return best;
    }

    /// <summary>
    /// The radios this caravan's people call from, the most powerful first, as ends between tiles (Radio 0.169.0; docs/development/radio-orbit-gear.md, SG6 and
    /// SG8): one of each kind worn or packed, as they all stand on one tile, but for a kind another outdoes in every way. Before it the most powerful alone
    /// counted, so an HF manpack silenced the hand-held beside it. <paramref name="atRest"/>, a satellite manpack's antenna is set up, and a hand-pointed beam is
    /// held for the most powerful hand-held it fits. Empty with no radio, or nobody able to use one.
    /// </summary>
    public static List<RelayNode> Ends(Caravan caravan, bool atRest)
    {
        if (caravan.Faction != Faction.OfPlayer || !caravan.PawnsListForReading.Exists(Able)) return new List<RelayNode>();
        // Packed in the caravan's goods: someone able takes it out to call (the owner's card: "Worn or packed").
        return EndsFrom(GearOf(caravan), caravan.Tile, caravan.LabelCap, caravan, atRest);
    }

    static IEnumerable<Thing> GearOf(Caravan caravan)
    {
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (!Able(pawn) || pawn.apparel == null) continue;
            foreach (Apparel worn in pawn.apparel.WornApparel) yield return worn;
        }
        foreach (Thing item in CaravanInventoryUtility.AllInventoryItems(caravan)) yield return item;
    }

    /// <summary>
    /// The ends one person calls from with what they wear and carry, as a caravan's people would (Radio 0.369.0; the owner's report of 10 Dec 2026: at a
    /// camp, colonists with hand-helds and an HF manpack reached nobody, though the same radios had worked on the road). For a laptop's desk
    /// (<see cref="LaptopDesks"/>) and a colonist on a map no station serves (the vehicles tie-in's <c>StandingSets</c>). <paramref name="owner"/> is whose
    /// ends they are, as for <see cref="EndsFrom"/>.
    /// </summary>
    public static List<RelayNode> PersonEnds(Pawn pawn, PlanetTile tile, string label, object owner, bool atRest) =>
        EndsFrom(GearOn(pawn), tile, label, owner, atRest);

    /// <summary>The radios and antennas a person has: worn, then carried.</summary>
    static IEnumerable<Thing> GearOn(Pawn pawn)
    {
        if (pawn.apparel != null)
            foreach (Apparel worn in pawn.apparel.WornApparel) yield return worn;
        if (pawn.inventory != null)
            foreach (Thing thing in pawn.inventory.innerContainer) yield return thing;
    }

    /// <summary>
    /// The ends a set of carried gear calls from, worn first and then packed, as <see cref="Ends(Caravan, bool)"/> gives them; shared since Radio 0.364.0 with a
    /// laptop's desk (<see cref="LaptopDesks"/>), whose carrier's own radios are its ends. <paramref name="owner"/> is whose ends they are (a caravan, a home's map).
    /// </summary>
    internal static List<RelayNode> EndsFrom(IEnumerable<Thing> gear, PlanetTile tile, string label, object owner, bool atRest)
    {
        var nodes = new List<RelayNode>();
        var radios = new List<CompRadio>();
        SkyGear? beam = null;
        foreach (Thing thing in gear)
        {
            if (thing.TryGetComp<CompRadio>() is { } radio)
            {
                if (Counts(radio) && !radios.Exists(held => held.Props == radio.Props)) radios.Add(radio);
            }
            else if (atRest && HandSkyGear.Beam(thing) is { } found && (beam == null || found.GainDbi > beam.Value.GainDbi)) beam = found;
        }
        if (radios.Count == 0) return nodes;
        // Worn before packed where two are as powerful: the order is kept.
        radios = radios.OrderByDescending(radio => radio.Props.transmitPowerWatts).ToList();
        double site = RelayNode.SiteOf(tile);
        for (int i = 0; i < radios.Count; i++)
        {
            CompRadio radio = radios[i];
            SkyGear? gearAt = atRest ? HandSkyGear.Own(radio.Props) : null;
            if (gearAt == null && beam != null && HandSkyGear.TakesBeam(radio.Props)) (gearAt, beam) = (beam, null);
            if (gearAt == null && Outdone(radios, i)) continue;
            nodes.Add(new RelayNode(RadioEndpoint.BuiltIn(radio.parent, IntVec3.Zero, radio).PointAtSky(gearAt), tile, label, owner, SiteMetres: site));
        }
        return nodes;
    }

    /// <summary>Whether a radio earlier in the list (so as powerful or more) has all this one's bands in its mode, with as much gain, height and hearing:
    /// then this one can add nothing.</summary>
    static bool Outdone(List<CompRadio> radios, int index)
    {
        CompProperties_Radio props = radios[index].Props;
        for (int i = 0; i < index; i++)
        {
            CompProperties_Radio better = radios[i].Props;
            if (better.mode == props.mode && better.noiseFigureDb <= props.noiseFigureDb && better.antennaHeightMetres >= props.antennaHeightMetres
                && props.bands.TrueForAll(band => better.bands.Contains(band) && better.GainOn(band) >= props.GainOn(band))) return true;
        }
        return false;
    }

    /// <summary>Whether the caravan has an antenna its people can point at the sky once it stops: what a caravan out of reach on the move is told.</summary>
    public static bool HasSkyGear(Caravan caravan)
    {
        bool beam = false, takes = false;
        bool Look(Thing thing)
        {
            if (thing.TryGetComp<CompRadio>() is not { } radio) beam |= HandSkyGear.Beam(thing) != null;
            else if (radio.Props.skyAtRest) return true;
            else takes |= HandSkyGear.TakesBeam(radio.Props);
            return beam && takes;
        }
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (pawn.apparel == null) continue;
            foreach (Apparel worn in pawn.apparel.WornApparel)
                if (Look(worn)) return true;
        }
        foreach (Thing item in CaravanInventoryUtility.AllInventoryItems(caravan))
            if (Look(item)) return true;
        return false;
    }

    /// <summary>
    /// The caravan's best radio with a Morse key of its own (Radio 0.86.0: the HF manpack), worn or packed, or null when it has none or
    /// nobody able to use one. Asked only when a convoy's voice search finds no way home.
    /// </summary>
    public static CompRadio? BestKeyed(Caravan caravan) => BestWith(caravan, props => props.morseKey);

    /// <summary>The caravan's best radio with a data modem of its own (Radio 0.89.0: the HF manpack), worn or packed, or null.</summary>
    public static CompRadio? BestDigital(Caravan caravan) => BestWith(caravan, props => props.digitalModem);

    /// <summary>The caravan's most powerful radio whose Def has what <paramref name="has"/> asks, worn or packed, or null when it has none or
    /// nobody able to use one (Radio 0.89.0, from the Morse key's search).</summary>
    static CompRadio? BestWith(Caravan caravan, System.Func<CompProperties_Radio, bool> has)
    {
        if (caravan.Faction != Faction.OfPlayer) return null;
        CompRadio? best = null;
        bool anyAble = false;
        void Consider(CompRadio? radio)
        {
            if (radio == null || !has(radio.Props)) return;
            if (best == null || radio.Props.transmitPowerWatts > best.Props.transmitPowerWatts) best = radio;
        }
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (!Able(pawn)) continue;
            anyAble = true;
            if (pawn.apparel == null) continue;
            foreach (Apparel worn in pawn.apparel.WornApparel) Consider(worn.TryGetComp<CompRadio>());
        }
        if (!anyAble) return null;
        foreach (Thing item in CaravanInventoryUtility.AllInventoryItems(caravan)) Consider(item.TryGetComp<CompRadio>());
        return best;
    }

    /// <summary>Whether this hand-held is worn (true) or packed in the goods (false): for the seen-in-play note.</summary>
    public static bool Worn(CompRadio radio) => radio.parent is Apparel { Wearer: not null };

    /// <summary>A person of the player's who can use a radio: not downed, and able to talk.</summary>
    internal static bool Able(Pawn pawn) =>
        pawn.Faction == Faction.OfPlayer && pawn.RaceProps.Humanlike && !pawn.Dead && !pawn.Downed
        && RadioUsers.Talks(pawn);

    /// <summary>Whether a radio is one a person holds and can call with: never a station, never a pawn's built-in.</summary>
    internal static bool Counts(CompRadio radio) =>
        radio.parent.def.race == null && radio.Props is { isStation: false, mode: not null, transmitPowerWatts: > 0, bands.Count: > 0 };

    /// <summary>Keeps the better of the two: a hand-held (worn radio, never a station, never a pawn's built-in), the most power, then the highest.</summary>
    internal static void Consider(CompRadio? radio, ref CompRadio? best)
    {
        if (radio == null || !Counts(radio)) return;
        CompProperties_Radio props = radio.Props;
        if (best != null)
        {
            CompProperties_Radio held = best.Props;
            if (props.transmitPowerWatts < held.transmitPowerWatts) return;
            if (props.transmitPowerWatts == held.transmitPowerWatts && props.antennaHeightMetres <= held.antennaHeightMetres) return;
        }
        best = radio;
    }
}
