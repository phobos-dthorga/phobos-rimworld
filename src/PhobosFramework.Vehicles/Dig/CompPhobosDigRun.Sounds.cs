using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.VehicleSystems;

// Framework 0.882.0 (docs/development/vehicle-excavator.md, slice fossor-s7): what a digging machine sounds like. Presentation only: it reads what
// the run is doing and changes nothing. A vehicle whose Def names no sound for a key stays silent (VehicleWorkSounds).
public partial class CompPhobosDigRun
{
    // Not saved: what plays now, so a loop is set only when it changes; whether its last work was
    // lifting a loose thing, and whether the loop playing is that one's.
    bool slewHeard, digHeard, gathering, gatherHeard;
    ToolPurpose digPurpose;

    /// <summary>Notes that the tool worked just now, and whether it lifted something loose rather than dug.</summary>
    void Worked(bool gathering = false)
    {
        lastDugTick = Find.TickManager.TicksGame;
        this.gathering = gathering;
    }

    /// <summary>One look a tick while digging: the slewing motor while the house swings, and otherwise the tool on its ground while it works. The
    /// one that starts is set before the other ends, so the pump under both never stops and starts between them.</summary>
    void Sounds(CompPhobosToolArm arm, double degreesLeft)
    {
        bool slew = DigRule.SlewHeard(slewHeard, degreesLeft);
        bool dig = !slew && Digging;
        ToolPurpose purpose = arm.ToolFigures?.purpose ?? default;
        if (slew && !slewHeard) VehicleWorkSounds.Loop(Vehicle, "Slew", true);
        if (dig && (!digHeard || purpose != digPurpose || gathering != gatherHeard))
        {
            if (gathering) VehicleWorkSounds.Loop(Vehicle, "Dig", true, "Gather");
            else VehicleWorkSounds.Loop(Vehicle, "Dig", true, "Dig" + purpose, "Dig");
        }
        if (!dig && digHeard) VehicleWorkSounds.Loop(Vehicle, "Dig", false);
        if (!slew && slewHeard) VehicleWorkSounds.Loop(Vehicle, "Slew", false);
        slewHeard = slew;
        digHeard = dig;
        digPurpose = purpose;
        gatherHeard = gathering;
    }

    /// <summary>Ends both: driving to the next stand, or the run over.</summary>
    void Quiet()
    {
        if (!slewHeard && !digHeard) return;
        slewHeard = digHeard = false;
        VehicleWorkSounds.Loop(Vehicle, "Dig", false);
        VehicleWorkSounds.Loop(Vehicle, "Slew", false);
    }
}
