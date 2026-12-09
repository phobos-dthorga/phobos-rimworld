using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a radio works on now (Radio 0.87.0): see <see cref="RadioFlare.PowerOf"/>.</summary>
public enum StationPower
{
    None,
    /// <summary>Its own power, or it needs none.</summary>
    Grid,
    /// <summary>The grid, cut only by the game's flare: the radio's own flare rule keeps it working.</summary>
    Flare,
    /// <summary>Its standby battery or its radioisotope cell, while the grid is down.</summary>
    Battery,
}

/// <summary>
/// The radio's own solar flare (Radio 0.72.0; docs/development/radio-hf.md, the owner's card 4 of 28 Nov 2026: "the radio's own flare: HF
/// out on the sunlit side, stations otherwise working", in place of the game's power cut for stations).
/// <para>The game's flare cuts every powered thing; the radio's kit keeps working through it (<see cref="Works"/>), as a real flare does
/// not cut mains power. HF's skywave is blacked out where its path's midpoint is in daylight, the Dellinger effect (<see cref="BlackedOut"/>);
/// the ground wave, VHF and the hand-helds carry on. A letter warns when one begins.</para>
/// <para>Cost: one look at the game's conditions when a station's power or an HF path is weighed; the letter's check once a game hour.</para>
/// </summary>
public static class RadioFlare
{
    private static bool? wasOn;

    public static void Clear()
    {
        wasOn = null;
        onTick = -1;
    }

    /// <summary>Whether a solar flare is on, on the world or any map.</summary>
    static GameConditionDef? flareDef;
    static bool looked;
    static int onTick = -1;
    static bool onNow;

    /// <summary>Asked for every sky path weighed, so looked up once a tick at most and kept for that tick (Radio 0.137.0).</summary>
    public static bool On()
    {
        int now = Find.TickManager.TicksGame;
        if (onTick == now) return onNow;
        onNow = LookNow();
        onTick = now;
        return onNow;
    }

    static bool LookNow()
    {
        if (!looked)
        {
            looked = true;
            flareDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("SolarFlare");
        }
        if (flareDef is not { } flare) return false;
        if (Find.World?.gameConditionManager?.ConditionIsActive(flare) == true) return true;
        return Find.Maps != null && Find.Maps.Any(map => map.gameConditionManager.ConditionIsActive(flare));
    }

    /// <summary>
    /// Whether a radio, station or amplifier works now: it has power, or it is off only because the game's flare cut the electricity (not
    /// switched off, not broken down, and on a power net).
    /// </summary>
    public static bool Works(Thing thing) => PowerOf(thing) != StationPower.None;

    /// <summary>
    /// What a radio, station or amplifier works on now (Radio 0.87.0 split out of <see cref="Works"/>): its own power or none needed, the
    /// grid's power cut only by the game's flare, or its standby battery (Framework's <c>CompPhobosStandbyBattery</c>; docs/development/
    /// radio-hf-upgrades.md) while the grid is down; nothing when switched off or broken down. Only <see cref="StationPower.Battery"/> drains
    /// the battery.
    /// </summary>
    public static StationPower PowerOf(Thing thing)
    {
        // Radio 0.300.0 (PU1, PU3): tripped by a nuclear pulse, or unplugged by the player: off the air, whatever its power.
        if (RadioPulse.OffAir(thing)) return StationPower.None;
        if (thing.TryGetComp<CompPowerTrader>() is not { } power || power.PowerOn) return StationPower.Grid;
        if (!thing.Spawned) return StationPower.None;
        if (thing.TryGetComp<CompFlickable>() is { SwitchIsOn: false }) return StationPower.None;
        if (thing.TryGetComp<CompBreakdownable>() is { BrokenDown: true }) return StationPower.None;
        if (power.PowerNet != null && thing.Map.gameConditionManager.ElectricityDisabled(thing.Map))
        {
            if (Seen.Wants("radio.flare-station-works", thing)) Seen.Note("radio.flare-station-works", thing, thing.LabelShort);
            return StationPower.Flare;
        }
        // Radio 0.186.0: or a radioisotope cell that is enough for it alone.
        if (Phobos.Framework.Power.CompPhobosStandbyBattery.For(thing) is { } own && own.Carries(thing.TryGetComp<CompRadio>()?.MostDrawWatts ?? float.MaxValue)) return StationPower.Battery;
        return StationPower.None;
    }

    /// <summary>Whether a sky path with this midpoint (a direction from the planet's centre) is blacked out: a flare is on and it is daylight there.</summary>
    public static bool BlackedOut(Vector3 midpoint)
    {
        if (!On()) return false;
        bool sunlit = Vector3.Dot(midpoint.normalized, GenCelestial.CurSunPositionInWorldSpace().normalized) > 0f;
        if (sunlit && Seen.Wants("radio.flare-blackout", null)) Seen.Note("radio.flare-blackout");
        return sunlit;
    }

    /// <summary>Once a game hour: a letter when a flare begins, while the colony has an HF station.</summary>
    public static void Hourly()
    {
        bool on = On();
        bool begins = on && wasOn == false;
        wasOn = on;
        if (!begins) return;
        bool hf = Find.Maps.Any(map => WorldPlaces.PlayersPlace(map) && RadioNet.For(map).Stations.Any(s => s.Bands.Any(b => b.path == BandPath.Hf)));
        if (!hf) return;
        Find.LetterStack.ReceiveLetter("PhobosRadioFlare_Label".Translate(), "PhobosRadioFlare_Text".Translate(), LetterDefOf.NegativeEvent);
        if (Seen.Wants("radio.flare-letter", null)) Seen.Note("radio.flare-letter");
    }
}
