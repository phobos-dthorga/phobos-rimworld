using System.Collections.Generic;
using Phobos.Framework.Items;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>Why a person on a map cannot point what they carry at the sky now.</summary>
public enum SkySetFault
{
    None,
    /// <summary>They carry nothing to point.</summary>
    NoGear,
    Walking,
    UnderRoof,
    /// <summary>A hand-pointed beam takes both hands, and they are at work.</summary>
    HandsBusy,
    /// <summary>They carry an ordinary hand-held that a great satellite would hear, but a roof is over them.</summary>
    HandheldUnderRoof,
}

/// <summary>
/// A colonist on a map no station of theirs serves, who calls home by what they point at the sky themselves (Radio 0.169.0;
/// docs/development/radio-orbit-gear.md, SG6 and SG8): a satellite manpack, its antenna set up beside them while they stand or work in one place, or a
/// hand-pointed beam on a hand-held, which takes both hands. Never under a roof. Such a colonist is a gateway of their own, as a dual-band vehicle is one for
/// others (<see cref="CrossBand"/>); <see cref="ConvoyRemoteReach.GatewayOf"/> chooses between the two.
/// Since Radio 0.183.0 (SG12) an ordinary hand-held is one too while a satellite with a great dish works: in the open, walking or at work, with nothing to point.
/// Since Radio 0.369.0 any radio they wear or carry is one, held in the hand, where it reaches home straight or through relays as it did from their caravan
/// (<see cref="Held"/>): an HF manpack, or a hand-held within a relay's reach.
/// <para>Cost: nothing runs on its own but <see cref="Refresh"/>, every 250 ticks on a map that is not a home: a look over each colonist's gear, and for one
/// who has any, the relay search from their radio, kept as a vehicle's is. Saves nothing.</para>
/// </summary>
public static class StandingSets
{
    /// <summary>How long one answer for a person is kept, in ticks: a tenth of a game hour, as a vehicle's is.</summary>
    const int KeepTicks = 250;

    static readonly Phobos.Framework.Persistence.TickCache<Pawn, CrossBand.Gateway?> kept = new(KeepTicks, 256);
    static readonly List<CompRadio> found = new();

    /// <summary>This person's own way to the sky, or null; kept a short while.</summary>
    public static CrossBand.Gateway? For(Pawn pawn) => kept.Get(pawn, Search);

    /// <summary>As last worked out, while fresh; never searches.</summary>
    public static CrossBand.Gateway? Kept(Pawn pawn) => kept.TryGet(pawn, out CrossBand.Gateway? held, KeepTicks * 2) ? held : null;

    /// <summary>Whether a colonist on this map carries something to point at the sky, or (Radio 0.369.0) last reached home with a radio in the hand.</summary>
    public static bool AnyOn(Map map)
    {
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (Carried(pawn, out _) != null || Plain(pawn) != null || Kept(pawn) is { Carried: true }) return true;
        return false;
    }

    /// <summary>The radio this person would point at the sky with, and its antenna: a satellite manpack first, else a hand-held with a beam for it.</summary>
    static CompRadio? Carried(Pawn pawn, out SkyGear gear)
    {
        gear = default;
        found.Clear();
        PawnGear.CompsOn(pawn, found);
        CompRadio? handheld = null;
        foreach (CompRadio radio in found)
        {
            if (HandSkyGear.Own(radio.Props) is { } own)
            {
                gear = own;
                found.Clear();
                return radio;
            }
            if (HandSkyGear.TakesBeam(radio.Props) && (handheld == null || radio.Props.transmitPowerWatts > handheld.Props.transmitPowerWatts)) handheld = radio;
        }
        found.Clear();
        if (handheld == null || HandSkyGear.BeamOn(pawn) is not { } beam) return null;
        gear = beam;
        return handheld;
    }

    /// <summary>The most powerful hand-held this person has that a satellite with a great dish hears as it is, or null: none, or no such satellite works now.</summary>
    static CompRadio? Plain(Pawn pawn)
    {
        if (Satellites.HandheldBands is not { Count: > 0 } bands) return null;
        CompRadio? best = null;
        found.Clear();
        PawnGear.CompsOn(pawn, found);
        foreach (CompRadio radio in found)
            if (HandSkyGear.TakesBeam(radio.Props) && radio.Props.bands.Exists(bands.Contains) && (best == null || radio.Props.transmitPowerWatts > best.Props.transmitPowerWatts)) best = radio;
        found.Clear();
        return best;
    }

    /// <summary>The radio this person calls by now and what they point with it, nothing for an ordinary hand-held; or no radio, and what keeps them from it: they walk, a
    /// roof is over them, or a hand-pointed beam finds their hands busy.</summary>
    static (CompRadio? Radio, SkyGear? Gear, SkySetFault Fault) Use(Pawn pawn)
    {
        CompRadio? radio = Carried(pawn, out SkyGear gear);
        // Radio 0.591.1: a pocket map (a cave, a facility below ground) has no sky over it, roofed or not.
        bool roofed = !OnWorld(pawn.Map) || pawn.Position.Roofed(pawn.Map);
        SkySetFault fault = radio == null ? SkySetFault.NoGear : pawn.pather is { Moving: true } ? SkySetFault.Walking : roofed ? SkySetFault.UnderRoof
            : radio.Props.skyAtRest || Idle(pawn) ? SkySetFault.None : SkySetFault.HandsBusy;
        if (fault == SkySetFault.None) return (radio, gear, fault);
        if (Plain(pawn) is not { } plain) return (null, null, fault);
        return roofed ? (null, null, radio == null ? SkySetFault.HandheldUnderRoof : SkySetFault.UnderRoof) : (plain, null, SkySetFault.None);
    }

    /// <summary>Standing with nothing to do, drafted or not.</summary>
    static bool Idle(Pawn pawn) => pawn.CurJobDef is not { } job || job == JobDefOf.Wait || job == JobDefOf.Wait_Wander || job == JobDefOf.Wait_Combat
        || job == JobDefOf.Wait_MaintainPosture;

    /// <summary>Whether a map stands on the world at all (Radio 0.591.1). A pocket map has no tile, so nobody on one reaches home by what they carry.</summary>
    static bool OnWorld(Map map) => map.Tile.Valid;

    static CrossBand.Gateway? Search(Pawn pawn)
    {
        if (!pawn.Spawned || !OnWorld(pawn.Map) || !RadioUsers.Able(pawn, hear: false) || RadioNet.For(pawn.Map).ServedBy(pawn) != null) return null;
        CrossBand.Gateway? sky = null;
        if (Use(pawn) is { Radio: { } radio, Gear: var gear })
        {
            RadioEndpoint end = RadioEndpoint.BuiltIn(radio.parent, pawn.Position, radio).PointAtSky(gear);
            // Their own radio: nothing stands between them and it, so the whole margin is the way home's.
            sky = new CrossBand.Gateway(pawn, double.PositiveInfinity,
                new RelayNode(end, pawn.Map.Tile, pawn.LabelShort, pawn, SiteMetres: RelayNode.SiteOf(pawn.Map.Tile)));
            if (ConvoyReachSource.ChainHome(new[] { sky.WorldEnd }, null, pawn) != null) return sky;
        }
        return Held(pawn) ?? sky;
    }

    /// <summary>
    /// This person's way home by what they wear and carry, held in the hand, as their caravan called home before it made camp (Radio 0.369.0; the owner's
    /// report of 10 Dec 2026: at a camp, colonists with hand-helds and an HF manpack reached nobody once the vehicles' batteries ran low, though the same
    /// radios had worked on the road): the end that reaches a home of the player's with the most to spare, straight or through relays, or null. Nothing is
    /// pointed at the sky here; <see cref="Use"/> does that, with its rules for roofs and walking.
    /// <para>Cost: one relay search for each radio of a different kind the person has (one or two), when <see cref="For"/>'s kept answer is stale.</para>
    /// </summary>
    static CrossBand.Gateway? Held(Pawn pawn)
    {
        RelayNode? best = null;
        double bestMargin = double.NegativeInfinity;
        foreach (RelayNode end in CaravanRadios.PersonEnds(pawn, pawn.Map.Tile, pawn.LabelShort, pawn, atRest: false))
        {
            if (ConvoyReachSource.ChainHome(new[] { end }, null, pawn) is not { } home || home.MarginDb <= bestMargin) continue;
            best = end;
            bestMargin = home.MarginDb;
        }
        return best == null ? null : new CrossBand.Gateway(pawn, double.PositiveInfinity, best) { Carried = true };
    }

    /// <summary>Keeps the answers fresh on a map of the player's that is not a home: called by <see cref="MapComponent_PhobosCrossBand"/>.</summary>
    public static void Refresh(Map map)
    {
        if (map.IsPlayerHome || !OnWorld(map)) return;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (For(pawn) is not { } gateway || ConvoyRemoteReach.FirstHome(gateway) is not { } home) continue;
            if (gateway.Carried)
            {
                if (Seen.Wants("radio.carried-at-camp", pawn)) Seen.Note("radio.carried-at-camp", pawn, gateway.WorldEnd.End.Thing.LabelNoCount + " to " + home.Home.Parent.Label);
                continue;
            }
            if (Use(pawn) is not { Radio: { } radio, Gear: var gear }) continue;
            string how = gear == null ? "handheld" : radio.Props.skyAtRest ? "manpack" : "beam";
            if (Seen.Wants("radio.sky-standing", pawn, how)) Seen.Note("radio.sky-standing", pawn, home.MarginDb.ToString("0") + " dB", how);
        }
    }

    /// <summary>The radio button's line for a person away from home with something to point at the sky: the one thing it waits for, or what it reaches. Null for
    /// anybody else, and at a home, where a station serves. Reads kept answers only.</summary>
    public static string? Line(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Map.IsPlayerHome) return null;
        // Radio 0.369.0: their own radio in the hand reaches home, so nothing they would point at the sky is waited for.
        if (Kept(pawn) is { Carried: true } held && ConvoyRemoteReach.KeptFirstHome(held) is { } reached)
            return "PhobosRadioSky_CarriedReaches".Translate(pawn.LabelShort.Named("PAWN"), held.WorldEnd.End.Thing.LabelNoCount.Named("RADIO"),
                reached.Home.Parent.LabelCap.Named("HOME"), LinkText.OutcomeLabel(RadioRulesDef.Current.MarginBands.Classify(reached.MarginDb)).Named("OUTCOME")).Resolve();
        (CompRadio? radio, SkyGear? gear, SkySetFault fault) = Use(pawn);
        switch (fault)
        {
            case SkySetFault.NoGear: return VehicleWhy(pawn.Map);
            case SkySetFault.Walking: return "PhobosRadioSky_StandStill".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
            case SkySetFault.UnderRoof: return "PhobosRadioSky_PersonUnderRoof".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
            case SkySetFault.HandsBusy: return "PhobosRadioSky_HandsBusy".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
            case SkySetFault.HandheldUnderRoof: return "PhobosRadioSky_HandheldUnderRoof".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        }
        // An ordinary hand-held: nothing is pointed, and where it reaches nobody the radio's own line says enough.
        if (radio != null && gear == null)
            return Kept(pawn) is { } own && ConvoyRemoteReach.KeptFirstHome(own) is { } heard
                ? "PhobosRadioSky_HandheldReaches".Translate(pawn.LabelShort.Named("PAWN"), heard.Home.Parent.LabelCap.Named("HOME"),
                    LinkText.OutcomeLabel(RadioRulesDef.Current.MarginBands.Classify(heard.MarginDb)).Named("OUTCOME")).Resolve()
                : VehicleWhy(pawn.Map);
        if (Kept(pawn) is not { } gateway) return "PhobosRadioSky_SettingUp".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        return ConvoyRemoteReach.KeptFirstHome(gateway) is { } home
            ? "PhobosRadioSky_ReachesHome".Translate(home.Home.Parent.LabelCap.Named("HOME"),
                LinkText.OutcomeLabel(RadioRulesDef.Current.MarginBands.Classify(home.MarginDb)).Named("OUTCOME")).Resolve()
            : "PhobosRadioSky_NobodyUp".Translate().Resolve();
    }

    /// <summary>
    /// Why the dual-band radio of a vehicle of the player's here cannot pass calls on now, in the vehicle systems' words, or null when none is out
    /// (Radio 0.369.0; the owner's report of 10 Dec 2026: at a camp the hand-helds fell silent with nothing to say that the vehicles' batteries were low,
    /// their radios off to keep enough charge to start). Only while the radio button is drawn: one look over the faction's pawns on the map.
    /// </summary>
    static string? VehicleWhy(Map map)
    {
        foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
        {
            if (pawn is not global::Vehicles.VehiclePawn vehicle || CrossBand.Fitted(vehicle)) continue;
            if (Phobos.VehicleSystems.Feeds.WhyNot(vehicle, CrossBand.Grant, "PhobosRadio_DualBandWhat".Translate().Resolve()) is { } why) return why;
        }
        return null;
    }
}

/// <summary>Registers people's own ways to the sky with the radio core (Radio 0.169.0).</summary>
[StaticConstructorOnStartup]
public static class StandingSetsStartup
{
    static StandingSetsStartup()
    {
        AwayReach.Register(pawn => StandingSets.Kept(pawn) is { } gateway && ConvoyRemoteReach.KeptFirstHome(gateway) is { } home ? home.MarginDb : null);
        SignalGizmo.AwayLine = StandingSets.Line;
    }
}
