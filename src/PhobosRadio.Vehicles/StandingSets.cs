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

    /// <summary>Whether a colonist on this map carries something to point at the sky.</summary>
    public static bool AnyOn(Map map)
    {
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (Carried(pawn, out _) != null || Plain(pawn) != null) return true;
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
        bool roofed = pawn.Position.Roofed(pawn.Map);
        SkySetFault fault = radio == null ? SkySetFault.NoGear : pawn.pather is { Moving: true } ? SkySetFault.Walking : roofed ? SkySetFault.UnderRoof
            : radio.Props.skyAtRest || Idle(pawn) ? SkySetFault.None : SkySetFault.HandsBusy;
        if (fault == SkySetFault.None) return (radio, gear, fault);
        if (Plain(pawn) is not { } plain) return (null, null, fault);
        return roofed ? (null, null, radio == null ? SkySetFault.HandheldUnderRoof : SkySetFault.UnderRoof) : (plain, null, SkySetFault.None);
    }

    /// <summary>Standing with nothing to do, drafted or not.</summary>
    static bool Idle(Pawn pawn) => pawn.CurJobDef is not { } job || job == JobDefOf.Wait || job == JobDefOf.Wait_Wander || job == JobDefOf.Wait_Combat
        || job == JobDefOf.Wait_MaintainPosture;

    static CrossBand.Gateway? Search(Pawn pawn)
    {
        if (!pawn.Spawned || !RadioUsers.Able(pawn, hear: false) || Use(pawn) is not { Radio: { } radio, Gear: var gear } || RadioNet.For(pawn.Map).ServedBy(pawn) != null) return null;
        RadioEndpoint end = RadioEndpoint.BuiltIn(radio.parent, pawn.Position, radio).PointAtSky(gear);
        // Their own radio: nothing stands between them and it, so the whole margin is the way home's.
        return new CrossBand.Gateway(pawn, double.PositiveInfinity,
            new RelayNode(end, pawn.Map.Tile, pawn.LabelShort, pawn, SiteMetres: RelayNode.SiteOf(pawn.Map.Tile)));
    }

    /// <summary>Keeps the answers fresh on a map of the player's that is not a home: called by <see cref="MapComponent_PhobosCrossBand"/>.</summary>
    public static void Refresh(Map map)
    {
        if (map.IsPlayerHome) return;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (Use(pawn) is not { Radio: { } radio, Gear: var gear } || For(pawn) is not { } gateway || ConvoyRemoteReach.FirstHome(gateway) is not { } home) continue;
            string how = gear == null ? "handheld" : radio.Props.skyAtRest ? "manpack" : "beam";
            if (Seen.Wants("radio.sky-standing", pawn, how)) Seen.Note("radio.sky-standing", pawn, home.MarginDb.ToString("0") + " dB", how);
        }
    }

    /// <summary>The radio button's line for a person away from home with something to point at the sky: the one thing it waits for, or what it reaches. Null for
    /// anybody else, and at a home, where a station serves. Reads kept answers only.</summary>
    public static string? Line(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Map.IsPlayerHome) return null;
        (CompRadio? radio, SkyGear? gear, SkySetFault fault) = Use(pawn);
        switch (fault)
        {
            case SkySetFault.NoGear: return null;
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
                : null;
        if (Kept(pawn) is not { } gateway) return "PhobosRadioSky_SettingUp".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        return ConvoyRemoteReach.KeptFirstHome(gateway) is { } home
            ? "PhobosRadioSky_ReachesHome".Translate(home.Home.Parent.LabelCap.Named("HOME"),
                LinkText.OutcomeLabel(RadioRulesDef.Current.MarginBands.Classify(home.MarginDb)).Named("OUTCOME")).Resolve()
            : "PhobosRadioSky_NobodyUp".Translate().Resolve();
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
