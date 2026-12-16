using System.Runtime.CompilerServices;
using Phobos.Framework.Environment;
using Phobos.Framework.Power;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A warm camp at night from the radioisotope generators a caravan carries (Framework 0.708.0; docs/development/rtg-carried.md, RC14). While the caravan
/// rests for the night, the people and animals in it feel the tile's air warmed by the generators' heat (<see cref="CarriedRadioisotopeRule.CampCelsius"/>),
/// through the Framework's held temperature registry, as a vehicle's cab is felt: the game's own cold and comfort rules do the rest, so fewer cold
/// injuries on a long trip through tundra or ice. On the move, or with nothing carried, the game carries on as before. Those in a vehicle's cab feel
/// the cab instead (part 1 of the record).
/// <para>Cost: each ask is a weak-table lookup and the tile's temperature. The heat carried is summed over the caravan's goods at most once a game
/// hour, so a generator packed or unpacked counts within the hour. Derived, never saved. The registry is applied by this project's Harmony postfix,
/// so it works where Vehicle Framework is loaded; a next game or a Framework without it would need the same postfix in the Framework.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class CampGenerators
{
    sealed class Kept
    {
        public int until = -1;
        public double heat;
    }

    static readonly ConditionalWeakTable<Caravan, Kept> kept = new();

    static CampGenerators()
    {
        HeldTemperature.Register<Caravan>((caravan, thing) => CampTemperature(caravan, thing));
    }

    static float? CampTemperature(Caravan caravan, Thing? thing)
    {
        if (thing is not Pawn || !caravan.NightResting || caravan.Faction is not { IsPlayer: true }) return null;
        double heat = HeatOf(caravan);
        if (heat <= 0) return null;
        float air = GenTemperature.GetTemperatureAtTile(caravan.Tile);
        return (float)CarriedRadioisotopeRule.CampCelsius(air, heat);
    }

    /// <summary>
    /// The heat the caravan's carried generators give the camp now, summed at most once a game hour. A vehicle's own share is only its loose cargo's:
    /// one in its cradle warms its cab and engine instead (fault-read of 16 Dec 2026, G10), so the same heat is never felt twice.
    /// </summary>
    static double HeatOf(Caravan caravan)
    {
        Kept held = kept.GetOrCreateValue(caravan);
        int now = Phobos.Framework.GameNow.Ticks();
        if (now < held.until) return held.heat;
        held.until = now + GenDate.TicksPerHour;
        double heat = 0;
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (pawn is VehiclePawn vehicle && CompPhobosVehicleSystems.Anywhere(vehicle) is { } systems)
            {
                heat += systems.CarriedGenerators.Supply.LooseHeat;
                continue;
            }
            if (pawn.inventory?.innerContainer is not { } items) continue;
            foreach (Thing thing in items)
                if (CompPhobosRadioisotope.In(thing) is { } generator) heat += generator.HeatNow * thing.stackCount;
        }
        held.heat = heat;
        if (heat > 0 && Seen.Wants("vehicles.camp-warmed", null)) NoteWarmed(caravan, heat);
        return heat;
    }

    static void NoteWarmed(Caravan caravan, double heat)
    {
        float air = GenTemperature.GetTemperatureAtTile(caravan.Tile);
        if (Seen.Wants("vehicles.camp-warmed", null))
            Seen.Note("vehicles.camp-warmed", null, caravan.LabelCap + ": " + air.ToString("0") + " C to " + CarriedRadioisotopeRule.CampCelsius(air, heat).ToString("0") + " C");
    }
}
