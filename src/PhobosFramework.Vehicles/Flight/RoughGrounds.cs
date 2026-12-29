using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What landing with no engine on open land between places does to an aircraft and the people aboard (Framework 0.979.0; the owner's answer
/// <c>am-rough-ground</c>, 29 Dec 2026, in docs/development/airmanship.md): by the hills, marsh and trees of the tile, never by chance, and said before the
/// place is chosen. Behind the "Rough landings" setting. Every figure is <see cref="RoughGroundRule"/>'s; over a map the emergency landing has its own.
/// </summary>
public static class RoughGrounds
{
    /// <summary>Whether the land costs anything: the player's setting, and not figures only.</summary>
    public static bool On => VehicleSystemsMod.Settings.roughLandings && !VehicleSystemsMod.Settings.showOnly;

    /// <summary>How rough this tile is for this aircraft to land on with no engine, 0 to 1; 0 while the land costs nothing.</summary>
    public static double Of(VehiclePawn vehicle, PlanetTile tile) => On ? RoughGroundRule.Rough(At(tile), WorldGlide.OnRotors(vehicle)) : 0;

    /// <summary>The land there; a town of anybody's, or a map of the player's own, has cleared ground.</summary>
    static LandUnder At(PlanetTile tile)
    {
        if (Find.WorldObjects.SettlementAt(tile) != null || WorldGlide.PlayersAt(tile)) return LandUnder.Cleared;
        Tile ground = Find.WorldGrid[tile];
        return new LandUnder((int)ground.hilliness, ground.swampiness, ground.PrimaryBiome?.TreeDensity ?? 0f, ground is SurfaceTile { Roads: { Count: > 0 } });
    }

    /// <summary>What landing there will cost it, in a sentence for the player, or null while the land costs nothing.</summary>
    public static string? CostWords(VehiclePawn vehicle, PlanetTile tile)
    {
        if (!On) return null;
        double rough = Of(vehicle, tile);
        if (rough < RoughGroundRule.Smooth) return "PhobosGlide_GroundSmooth".Translate().Resolve();
        NamedArgument ground = GroundWords(tile).Named("GROUND"), share = Share(vehicle, rough).ToStringPercent().Named("SHARE");
        return vehicle.AllPawnsAboard.Count > 0 ? "PhobosGlide_GroundRough".Translate(ground, share).Resolve() : "PhobosGlide_GroundRoughNobody".Translate(ground, share).Resolve();
    }

    /// <summary>What the land did, for the message that says it is down, or null where only its landing gear felt it.</summary>
    public static string? HarmWords(VehiclePawn vehicle, PlanetTile tile, double rough) => rough < RoughGroundRule.Smooth ? null
        : "PhobosGlide_GroundDid".Translate(GroundWords(tile).Named("GROUND"), Share(vehicle, rough).ToStringPercent().Named("SHARE")).Resolve();

    /// <summary>What every part loses, the pilot's practice counted.</summary>
    static float Share(VehiclePawn vehicle, double rough) => (float)RoughGroundRule.PartShare(rough) * VehiclePractice.LandingFactor(vehicle, noting: false);

    /// <summary>The land in words, by what makes it rough: "hilly and wooded".</summary>
    static string GroundWords(PlanetTile tile)
    {
        LandUnder land = At(tile);
        var features = new List<(double Rough, string Words)>
        {
            (RoughGroundRule.Hills(land.Hills), (land.Hills switch
            {
                <= 2 => "PhobosGlide_LandHilly".Translate(),
                3 => "PhobosGlide_LandSteep".Translate(),
                _ => "PhobosGlide_LandMountains".Translate(),
            }).Resolve()),
            (RoughGroundRule.Marsh(land.Marsh), "PhobosGlide_LandMarsh".Translate().Resolve()),
            (RoughGroundRule.Trees(land.Trees), "PhobosGlide_LandWood".Translate().Resolve()),
        };
        double least = Math.Min(RoughGroundRule.WorthNaming, features.Max(f => f.Rough));
        return features.Where(f => f.Rough >= least).Select(f => f.Words).ToCommaList(useAnd: true);
    }

    /// <summary>It has come down there: its landing gear is worn, and on rough land every part loses a share and the people aboard are hurt. Returns how rough
    /// it was.</summary>
    public static double Touch(VehiclePawn vehicle, PlanetTile tile)
    {
        if (!On) return 0;
        int wounds = Wounds(vehicle);
        double rough = Of(vehicle, tile), before = Whole(vehicle), least = RoughGroundRule.PartShare(rough) * VehiclePractice.LandingFactor(vehicle, noting: false);
        vehicle.GetComp<CompPhobosVehicleSystems>()?.WearLanding((float)RoughGroundRule.GearShare(rough));
        if (rough >= RoughGroundRule.Smooth)
        {
            CompPhobosFlight.HurtParts(vehicle, (float)RoughGroundRule.PartShare(rough));
            CompPhobosFlight.HurtAboard(vehicle, (float)RoughGroundRule.CrewHarm(rough));
        }
        // By the parts themselves, read back: what they lost is what the land promised, with the landing gear's own wear on top.
        double lost = before - Whole(vehicle);
        bool held = lost <= least + 0.05 && (rough < RoughGroundRule.Smooth || lost > 0);
        string land = rough < RoughGroundRule.Smooth ? "smooth" : "rough";
        if (Seen.WantsResult("aircraft.rough-ground", held, vehicle, land))
        {
            Seen.Result("aircraft.rough-ground", held, vehicle, tile.ToString(), land, new List<KeyValuePair<string, double>>
            {
                new("rough", rough), new("promised", least), new("lost", lost), new("aboard", vehicle.AllPawnsAboard.Count), new("wounds", Wounds(vehicle) - wounds),
            });
        }
        return rough;
    }

    /// <summary>The injuries the people aboard have between them.</summary>
    static int Wounds(VehiclePawn vehicle) => vehicle.AllPawnsAboard.Sum(pawn => pawn.health.hediffSet.hediffs.Count(h => h is Hediff_Injury));

    /// <summary>The share of their full health its parts have between them.</summary>
    static double Whole(VehiclePawn vehicle) => vehicle.statHandler.components is { Count: > 0 } parts ? parts.Average(p => p.MaxHealth > 0f ? p.Health / p.MaxHealth : 1f) : 1;
}
