using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a VLF station gives at a place: what it has to spare at the surface, how far apart they are, and how deep it is still heard.</summary>
public readonly record struct VlfHeard(double MarginDb, double Km, double DepthMetres, double BitsPerSecond)
{
    /// <summary>Whether it is heard at the surface at all.</summary>
    public bool Heard => MarginDb >= 0.0;
}

/// <summary>
/// The VLF band in the one link-budget service (Radio 0.496.0; docs/development/submarine-signals.md, VL2 to VL5). One way, by the duct's sum
/// (<see cref="VlfRule"/>) and the depth rule (<see cref="SignalDepthRule"/>); no terrain, walls or horizon, so no path walk.
/// <para>Cost: a handful of logarithms for one station, mode and place. A station's reach for each of its modes is worked once for a world and kept
/// (<see cref="VlfReachKm"/>) by the figures it sends with, so a great station with an array out of use is worked once more at half power (Radio 0.497.0);
/// nothing runs by the tick.</para>
/// </summary>
public static partial class LinkBudgetService
{
    static World? vlfWorld;
    static double vlfRadiusKm;
    static readonly Dictionary<VlfLink, double> vlfReach = new();

    static void VlfReset()
    {
        if (vlfWorld == Find.World) return;
        vlfWorld = Find.World;
        vlfReach.Clear();
        var surface = Find.WorldGrid.Surface;
        // The planet's radius in tiles, at the owner's 30 km a tile: the sums fit whatever size of world the player made.
        vlfRadiusKm = surface.AverageTileSize > 0 ? WorldScaleRule.Kilometres(surface.Radius / surface.AverageTileSize) : 6371.0;
    }

    /// <summary>The planet's radius in km, at 30 km a tile.</summary>
    public static double PlanetRadiusKm
    {
        get
        {
            VlfReset();
            return vlfRadiusKm;
        }
    }

    /// <summary>A station's figures for one mode, as the duct's sum takes them, at what it radiates now (its arrays in use).</summary>
    public static VlfLink VlfLinkOf(CompVlfStation station, ModeDef mode)
    {
        VlfFigures f = RadioRulesDef.Current.vlf;
        return new VlfLink(station.RadiatedWatts, station.Props.frequencyKHz, mode.bandwidthHz, mode.requiredSnrDb, f.skyNoiseFaDb, PlanetRadiusKm, f.ductHeightKm, f.lossDbPer1000Km);
    }

    /// <summary>How far a station is heard by a mode now, in km; kept for the world by the figures it sends with.</summary>
    public static double VlfReachKm(CompVlfStation station, ModeDef mode)
    {
        VlfReset();
        VlfLink link = VlfLinkOf(station, mode);
        if (vlfReach.TryGetValue(link, out double km)) return km;
        return vlfReach[link] = VlfRule.ReachKm(link);
    }

    /// <summary>Whether a station is heard everywhere on the planet by a mode now.</summary>
    public static bool VlfEverywhere(CompVlfStation station, ModeDef mode) => VlfRule.Everywhere(VlfReachKm(station, mode), PlanetRadiusKm);

    /// <summary>Sea water's loss a metre at a station's frequency.</summary>
    public static double VlfLossDbPerMetre(CompProperties_VlfStation station) =>
        VlfRule.LossDbPerMetre(station.frequencyKHz * 1000.0, RadioRulesDef.Current.vlf.seaSiemensPerMetre);

    /// <summary>
    /// How fast a mode carries a message, in bits a second, with so much to spare: Morse by its words a minute; a modem as the player has chosen data to
    /// run (the one physics setting), held to the station's aerial, which no mode outruns.
    /// </summary>
    public static double VlfBitsPerSecond(CompProperties_VlfStation station, ModeDef mode, double marginDb)
    {
        if (marginDb < 0) return 0.0;
        if (mode.modem is not { } modem) return mode.wordsPerMinute > 0 ? VlfRule.MorseBitsPerSecond(mode.wordsPerMinute) : 0.0;
        ModemFigures figures = modem.Figures(mode).Within(station.antennaBandwidthHz, out double gainDb);
        return DataSpeed.Bps(figures, marginDb + mode.requiredSnrDb + gainDb, RadioMod.Settings.dataSpeed);
    }

    /// <summary>
    /// What a station gives at a place on the surface by a mode, one way: null where the place is not on the planet's surface (orbit, the moon).
    /// The station stands where its map is.
    /// </summary>
    public static VlfHeard? Vlf(CompVlfStation station, PlanetTile to, ModeDef mode)
    {
        if (station.parent.MapHeld is not { } map) return null;
        PlanetTile from = map.Tile;
        if (!WorldPlaces.OnSurface(from) || !WorldPlaces.OnSurface(to) || !WorldPlaces.SameLayer(from, to)) return null;
        double km = WorldDistance.Km(from, to);
        double margin = VlfRule.MarginDb(VlfLinkOf(station, mode), km);
        double depth = SignalDepthRule.ReachMetres(margin, RadioRulesDef.Current.vlf.skyExcessDb, VlfLossDbPerMetre(station.Props));
        return new VlfHeard(margin, km, depth, VlfBitsPerSecond(station.Props, mode, margin));
    }
}
