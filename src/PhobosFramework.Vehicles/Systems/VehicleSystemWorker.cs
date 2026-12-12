using Phobos.Framework.Machines;

namespace Phobos.VehicleSystems;

/// <summary>
/// Runs one system for one vehicle: the generic stock-and-flow model every shipped system uses. Since Framework 0.625.0 the core's
/// <see cref="MachineSystemWorker"/>, which buildings share (docs/development/machine-systems.md); the name stays for the Defs and mods that
/// give it. A mod whose system needs maths the XML cannot say subclasses either and names it in the system's workerClass.
/// </summary>
public class VehicleSystemWorker : MachineSystemWorker
{
}
