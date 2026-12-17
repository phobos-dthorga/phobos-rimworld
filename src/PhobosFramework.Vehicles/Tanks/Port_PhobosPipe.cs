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
/// </summary>
public class Port_PhobosPipe : TankPort
{
    /// <summary>The good, by its defName: a PhobosLiquidDef or a PhobosGasDef. Named by text, so a load can name a good of a mod that is not installed.</summary>
    [NoTranslate] public string good = "";

    PhobosPipedDef? found;
    bool looked;

    PhobosPipedDef? Good
    {
        get
        {
            if (looked) return found;
            looked = true;
            found = (PhobosPipedDef?)DefDatabase<PhobosLiquidDef>.GetNamedSilentFail(good) ?? DefDatabase<PhobosGasDef>.GetNamedSilentFail(good);
            return found;
        }
    }

    static PipeKind KindOf(PhobosPipedDef good) => good is PhobosLiquidDef liquid ? (liquid.heated ? PipeKind.Heated : PipeKind.Liquid) : PipeKind.Gas;

    /// <summary>Whether this vehicle meets our pipes for the good now: parked as its other pipes are, with the good installed.</summary>
    bool Meets(CompPhobosTank tank, out PhobosPipedDef def, out MapComponent_PhobosPipes pipes)
    {
        def = Good!;
        pipes = null!;
        bool parked = tank.Vehicle.AllComps.OfType<VehiclePipes.IHost>().Any(host => host.ParkedForPipes);
        if (!UndersideRule.VehicleMeetsPipe(parked, tankTakesGood: Good != null) || tank.Vehicle.Map is not { } map) return false;
        pipes = MapComponent_PhobosPipes.For(map, KindOf(def));
        return true;
    }

    static float KilogramsPerUnit(CompPhobosTank tank) => tank.Contents is { kilogramsPerUnit: > 0f } contents ? contents.kilogramsPerUnit : 1f;

    public override float Draw(CompPhobosTank tank, float most, out string? reason)
    {
        reason = null;
        if (!Meets(tank, out PhobosPipedDef def, out MapComponent_PhobosPipes pipes))
        {
            reason = "PhobosVehicleSystems_TankNoPipe".Translate().Resolve();
            return 0f;
        }
        float perUnit = KilogramsPerUnit(tank);
        double taken = pipes.TakeForVehicle(tank.Vehicle, tank.Vehicle.OccupiedRect(), def, System.Math.Min(most, tank.Space) * perUnit, out VehiclePipeMeet meet, out PhobosPipedDef? other);
        reason = Why(meet, other);
        return (float)(taken / perUnit);
    }

    public override float Give(CompPhobosTank tank, float most, out string? reason)
    {
        reason = null;
        if (!Meets(tank, out PhobosPipedDef def, out MapComponent_PhobosPipes pipes))
        {
            reason = "PhobosVehicleSystems_TankNoPipe".Translate().Resolve();
            return 0f;
        }
        float perUnit = KilogramsPerUnit(tank);
        double given = pipes.GiveFromVehicle(tank.Vehicle, tank.Vehicle.OccupiedRect(), def, most * perUnit, out VehiclePipeMeet meet, out PhobosPipedDef? other);
        reason = Why(meet, other);
        return (float)(given / perUnit);
    }

    static string? Why(VehiclePipeMeet meet, PhobosPipedDef? other) => meet switch
    {
        VehiclePipeMeet.NoPipe => "PhobosVehicleSystems_TankNoPipe".Translate().Resolve(),
        VehiclePipeMeet.OtherGood when other != null => "PhobosVehicleSystems_TankPipeOtherGood".Translate(other.label.Named("GOOD")).Resolve(),
        VehiclePipeMeet.OtherGood => "PhobosVehicleSystems_TankNoPipe".Translate().Resolve(),
        VehiclePipeMeet.Empty => "PhobosVehicleSystems_TankPipeEmpty".Translate().Resolve(),
        VehiclePipeMeet.Full => "PhobosVehicleSystems_TankPipeFull".Translate().Resolve(),
        _ => null,
    };
}
