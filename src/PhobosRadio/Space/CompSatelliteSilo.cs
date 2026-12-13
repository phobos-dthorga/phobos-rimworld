using System.Collections.Generic;
using Phobos.Framework.Space;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// The launch silo's comp (Radio 0.101.0; docs/development/radio-orbit-and-satellites.md, step 2). Since Radio 0.389.0 it is the satellite kit's
/// launcher part (SK8 in docs/development/satellite-kit.md), keeping the name its loaded satellite is saved under.
/// </summary>
public class CompProperties_SatelliteSilo : CompProperties_PhobosLauncher
{
    public CompProperties_SatelliteSilo()
    {
        compClass = typeof(CompSatelliteSilo);
        saveKey = "PhobosSiloLoaded";
    }
}

/// <summary>
/// The silo's Launch satellite button: presentation only, it asks <see cref="Satellites"/> why not, and delegates the launch there.
/// The satellite is loaded as the silo's fuel (its refuelable comp), so colonists haul it in like any fuel; the kit's launcher part notes it,
/// keeps it and launches it.
/// </summary>
public class CompSatelliteSilo : CompPhobosLauncher
{
    /// <summary>The kind loaded now, the plain satellite where none was noted (Radio 0.240.0, for a planned launch).</summary>
    public ThingDef? LoadedKind => LoadedPayload;

    public override string? CompInspectStringExtra() => Noted is { } loaded && parent.TryGetComp<CompRefuelable>() is { Fuel: >= 1f }
        ? "PhobosRadioSat_LoadedKind".Translate(loaded.LabelCap.Named("KIND")).Resolve() : null;

    /// <summary>Why it cannot launch, in the silo's own words.</summary>
    protected override string Says(LaunchBlock block) => block switch
    {
        LaunchBlock.NoMap => "PhobosRadioSat_NoMap".Translate().Resolve(),
        LaunchBlock.NotOnGround => "PhobosRadioSat_NotOnGround".Translate().Resolve(),
        LaunchBlock.NotLoaded => "PhobosRadioSat_NotLoaded".Translate().Resolve(),
        LaunchBlock.NoPower => "PhobosRadioSat_NoPower".Translate().Resolve(),
        LaunchBlock.Roofed => "PhobosRadioSat_Roofed".Translate().Resolve(),
        LaunchBlock.Weather => HeldForWeather(),
        _ => base.Says(block),
    };

    /// <summary>The kit's words for a weather hold (Radio 0.454.0), with the seen-in-play note kept here, where the radio's notes are.</summary>
    string HeldForWeather()
    {
        if (parent.Map is { } map && WeatherNow(map) is var now && Seen.Wants("radio.launch-hold", parent, now.Hold.ToString()))
            Seen.Note("radio.launch-hold", parent, now.Knots.ToString("0") + " kt, " + now.Celsius.ToString("0") + " °C", now.Hold.ToString());
        return WeatherSays();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent is not Building silo || parent.Faction != Faction.OfPlayer) yield break;
        var launch = new Command_Action
        {
            defaultLabel = "PhobosRadioSat_LaunchLabel".Translate(),
            defaultDesc = "PhobosRadioSat_LaunchDesc".Translate(),
            icon = UI.SatelliteTextures.Launch,
            action = () => Satellites.Launch(silo),
        };
        if (Satellites.LaunchRefusal(silo) is { } why) launch.Disable(why);
        yield return launch;
        // Radio 0.103.0: when each satellite next passes over each home.
        yield return UI.Window_SatellitePasses.Button();
        // Radio 0.238.0 (SPL5): the planner.
        yield return UI.Window_SatellitePlanner.Button();
    }
}
