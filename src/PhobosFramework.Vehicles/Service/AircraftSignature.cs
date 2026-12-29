using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// How plainly an aircraft shows now (Framework 0.931.0; docs/development/vehicle-f35b-signature-sensors.md, JS1 to JS6): the one place every reader asks
/// for her radar cross-section and her heat. Her loadout says how she is clean (<see cref="AirTrackSpec.RadarSquareMetres"/>); what hangs in the open, an
/// open bay and fitted reflectors add to it (<see cref="SignatureRule"/>). An aircraft with none of those answers its loadout's figure, as it always did.
/// <para>Cost: nothing ticks. What hangs outside is worked out once, when it changes; the rest is a sum of four figures, when a radar or a screen asks.</para>
/// </summary>
public static class AircraftSignature
{
    /// <summary>Her radar cross-section now, part by part.</summary>
    public static RadarSize Of(VehiclePawn? vehicle)
    {
        CompPhobosStores? stores = vehicle?.GetComp<CompPhobosStores>();
        return With(vehicle, stores?.Sum ?? default, stores is { DoorsOpen: true } ? stores.Props.doorsSquareMetres : 0f);
    }

    /// <summary>The same with other stores on her or her bays open: for a flight not yet begun and a run being laid.</summary>
    public static RadarSize With(VehiclePawn? vehicle, StoresSum aboard, double doors) =>
        SignatureRule.Sum(AirCombat.Track(vehicle).RadarSquareMetres, aboard.OutsideSquareMetres, doors,
            reflectors: vehicle == null ? 0 : vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_ReflectorSquareMetres));

    public static float SquareMetres(VehiclePawn? vehicle) => (float)Of(vehicle).SquareMetres;

    /// <summary>Her size to a radar that asks her transponder too: one that answers everyone is found however small she is.</summary>
    public static double Answered(VehiclePawn? vehicle) => SkyRule.AnsweredSquareMetres(SquareMetres(vehicle), Transponder.AnswersEveryone(vehicle));

    // ---- Heat ----

    /// <summary>How hot her engines are from behind now, against full power without an afterburner (<see cref="SignatureRule.Heat"/>): 0 with the engines
    /// stopped, 1 for one whose engines we do not model. Before any shield: for the flares' sum, which counts the shields itself.</summary>
    public static double EngineHeat(VehiclePawn? vehicle) => AirCombat.Systems(vehicle)?.Powertrain?.HeatBehind() ?? 1;

    /// <summary>The share of that heat which shields over her exhausts hide (Framework 0.1000.0; GP1 of docs/development/aircraft-protection.md): 0 with none.</summary>
    public static double HeatHidden(VehiclePawn? vehicle) =>
        vehicle == null ? 0 : Math.Clamp(vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_ExhaustHeatHidden), 0, SignatureRule.MostHidden);

    /// <summary>How hot she looks from behind: her engines' heat, less what shields hide. What sees by heat asks this.</summary>
    public static double Heat(VehiclePawn? vehicle) => SignatureRule.Shown(EngineHeat(vehicle), HeatHidden(vehicle));

    // ---- How far off she is seen ----

    static PhobosSkySiteDef? station;
    static bool looked;

    /// <summary>The best radar another side keeps on the world map: a town's radar station. Null with none in any Def.</summary>
    static PhobosSkySiteDef? Station
    {
        get
        {
            if (looked) return station;
            looked = true;
            foreach (PhobosSkySiteDef site in DefDatabase<PhobosSkySiteDef>.AllDefsListForReading)
                if (site.Station && (station == null || site.radarTiles > station.radarTiles)) station = site;
            return station;
        }
    }

    /// <summary>How far off a town's radar station sees something of this size at this height, kilometres; not a number where no side keeps one.</summary>
    public static double SeenKilometres(double squareMetres, double metres) =>
        Station is { } site ? SkyRule.SeesTiles(site.radarTiles, metres, squareMetres) * WorldScaleRule.KilometresPerTile : double.NaN;

    /// <summary>The height she is seen at, metres: where she flies between places now, or where she would cruise.</summary>
    public static double Height(VehiclePawn vehicle) =>
        VehicleDevices.FlightOf(vehicle) is { } flight ? AirCombat.MetresOverGround(vehicle, FlightPlace.TileUnder(flight)) : AirCombat.Track(vehicle).cruiseMetres;

    // ---- In words ----

    /// <summary>Whether her size is worth a line: one with stations, or with a figure of her own. The rest are as large as they look.</summary>
    public static bool Worth(VehiclePawn vehicle) => vehicle.GetComp<CompPhobosStores>() is { HasStations: true } || AirCombat.Track(vehicle).radarSquareMetres > 0f;

    static readonly StringBuilder text = new();

    /// <summary>"Radar cross-section 0.26 m²: clean 0.01, outside 0.25", and how far off that is seen; and her heat while her afterburner is open. Null for
    /// one not worth a line.</summary>
    public static string? Inspect(VehiclePawn vehicle)
    {
        if (!Worth(vehicle)) return null;
        RadarSize size = Of(vehicle);
        double metres = Height(vehicle), kilometres = SeenKilometres(Answered(vehicle), metres);
        text.Clear();
        text.Append(Parts(size));
        if (!double.IsNaN(kilometres))
        {
            text.AppendLine();
            text.Append((Transponder.AnswersEveryone(vehicle) ? "PhobosSignature_SeenAnswering" : "PhobosSignature_Seen").Translate(kilometres.ToString("N0").Named("KM"),
                metres.ToString("N0").Named("METRES")).Resolve());
        }
        double heat = Heat(vehicle);
        if (SignatureRule.FlareWorth(EngineHeat(vehicle), HeatHidden(vehicle)) < 1) text.AppendLine().Append("PhobosSignature_Hot".Translate(heat.ToString("0.#").Named("TIMES")).Resolve());
        Note(vehicle, size, kilometres);
        return text.ToString();
    }

    /// <summary>The whole and what makes it up, each part by its name.</summary>
    public static string Parts(RadarSize size)
    {
        if (!size.More) return "PhobosSignature_LineClean".Translate(Figure(size.SquareMetres).Named("AREA")).Resolve();
        var parts = new List<string> { "PhobosSignature_Clean".Translate(Figure(size.Clean).Named("AREA")).Resolve() };
        if (size.Outside > 0) parts.Add("PhobosSignature_Outside".Translate(Figure(size.Outside).Named("AREA")).Resolve());
        if (size.Doors > 0) parts.Add("PhobosSignature_Doors".Translate(Figure(size.Doors).Named("AREA")).Resolve());
        if (size.Reflectors > 0) parts.Add("PhobosSignature_Reflectors".Translate(Figure(size.Reflectors).Named("AREA")).Resolve());
        return "PhobosSignature_Line".Translate(Figure(size.SquareMetres).Named("AREA"), parts.ToCommaList().Named("PARTS")).Resolve();
    }

    static string Figure(double squareMetres) => squareMetres.ToString(squareMetres < 10 ? "0.00" : "N0");

    /// <summary>Why a release from a bay is seen, for a run being laid; null where nothing says how far.</summary>
    public static string? DoorsWarning(VehiclePawn vehicle, CompPhobosStores stores)
    {
        double kilometres = SeenKilometres(With(vehicle, stores.Sum, stores.Props.doorsSquareMetres).SquareMetres, AirCombat.Track(vehicle).cruiseMetres);
        return double.IsNaN(kilometres) ? null : "PhobosSignature_WhileReleasing".Translate(kilometres.ToString("N0").Named("KM")).Resolve();
    }

    /// <summary>For the test list: her size as it was shown, by what made it.</summary>
    internal static void Note(VehiclePawn vehicle, RadarSize size, double kilometres)
    {
        string variant = size.Doors > 0 ? "doors" : size.Outside > 0 ? "outside" : "clean";
        if (!Seen.Wants("aircraft.radar-size", vehicle, variant)) return;
        Seen.Note("aircraft.radar-size", vehicle, null, variant, new List<KeyValuePair<string, double>>
        {
            new("squareMetres", size.SquareMetres), new("clean", size.Clean), new("outside", size.Outside), new("doors", size.Doors),
            new("kilometres", double.IsNaN(kilometres) ? 0 : kilometres),
        });
    }
}
