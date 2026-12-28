using System.Linq;
using Phobos.Framework.Plants;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Our own gas, liquid or heated pipe under or beside a parked vehicle (Framework 0.777.0; the owner's card pu-vehicles-our-pipes of 18 Dec 2026, "Yes, for
/// vehicles with a tank that can hold the good"; docs/development/pipe-undersides.md, slice 2). A load names this port with the good its tank can hold, so only a
/// tank set to that load meets the pipe: a truck with no tank, or the wrong load, ignores it. The underside is virtual, as a machine's is: nothing is laid, a pipe
/// the player built beneath the vehicle stays theirs and part of the run, and every side meets a pipe beside it (UndersideRule). It moves only when the tank's
/// pump runs, as with Rimefeller's and Vanilla Expanded's pipes, by the load's kilograms to one unit, so nothing is made or lost on the way.
/// <para>The pipes are the Framework's plants part's (Framework 0.958.0), asked through the core's <see cref="PlantNetworks.Part"/>: with no mod that makes
/// plants there are none, and the port meets no pipe.</para>
/// </summary>
public class Port_PhobosPipe : TankPort
{
    /// <summary>The good, by its defName: a PhobosLiquidDef or a PhobosGasDef. Named by text, so a load can name a good of a mod that is not installed.</summary>
    [NoTranslate] public string good = "";

    bool known;
    bool looked;

    /// <summary>Whether some installed mod has the good, looked up once.</summary>
    bool Known
    {
        get
        {
            if (looked) return known;
            looked = true;
            known = PlantNetworks.Part?.KnowsGood(good) == true;
            return known;
        }
    }

    /// <summary>Whether this vehicle meets our pipes for the good now: parked as its other pipes are, with the good installed.</summary>
    bool Meets(CompPhobosTank tank, out IPhobosPlantsPart pipes)
    {
        pipes = PlantNetworks.Part!;
        bool parked = tank.Vehicle.AllComps.OfType<VehiclePipes.IHost>().Any(host => host.ParkedForPipes);
        return UndersideRule.VehicleMeetsPipe(parked, tankTakesGood: Known) && tank.Vehicle.Map != null;
    }

    static float KilogramsPerUnit(CompPhobosTank tank) => tank.Contents is { kilogramsPerUnit: > 0f } contents ? contents.kilogramsPerUnit : 1f;

    public override float Draw(CompPhobosTank tank, float most, out string? reason)
    {
        reason = null;
        if (!Meets(tank, out IPhobosPlantsPart pipes))
        {
            reason = "PhobosVehicleSystems_TankNoPipe".Translate().Resolve();
            return 0f;
        }
        float perUnit = KilogramsPerUnit(tank);
        double taken = pipes.TakeFromPipes(tank.Vehicle, tank.Vehicle.OccupiedRect(), good, System.Math.Min(most, tank.Space) * perUnit, out VehiclePipeMeet meet, out string? other);
        reason = Why(meet, other);
        return (float)(taken / perUnit);
    }

    public override float Give(CompPhobosTank tank, float most, out string? reason)
    {
        reason = null;
        if (!Meets(tank, out IPhobosPlantsPart pipes))
        {
            reason = "PhobosVehicleSystems_TankNoPipe".Translate().Resolve();
            return 0f;
        }
        float perUnit = KilogramsPerUnit(tank);
        double given = pipes.GiveToPipes(tank.Vehicle, tank.Vehicle.OccupiedRect(), good, most * perUnit, out VehiclePipeMeet meet, out string? other);
        reason = Why(meet, other);
        return (float)(given / perUnit);
    }

    static string? Why(VehiclePipeMeet meet, string? other) => meet switch
    {
        VehiclePipeMeet.NoPipe => "PhobosVehicleSystems_TankNoPipe".Translate().Resolve(),
        VehiclePipeMeet.OtherGood when other != null => "PhobosVehicleSystems_TankPipeOtherGood".Translate(other.Named("GOOD")).Resolve(),
        VehiclePipeMeet.OtherGood => "PhobosVehicleSystems_TankNoPipe".Translate().Resolve(),
        VehiclePipeMeet.Empty => "PhobosVehicleSystems_TankPipeEmpty".Translate().Resolve(),
        VehiclePipeMeet.Full => "PhobosVehicleSystems_TankPipeFull".Translate().Resolve(),
        _ => null,
    };
}
