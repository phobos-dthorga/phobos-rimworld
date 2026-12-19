using Vehicles;

namespace Phobos.VehicleSystems;

/// <summary>
/// How much more the tool on a digging machine's arm heats its hydraulic oil while it works, as a share of a full working load's heat (Framework
/// 0.796.0; docs/development/vehicle-excavator.md, "Its tools": a breaker "runs the oil hot"). 0 for every other vehicle and for a tool that only
/// digs, so the flow that reads it first stops at this one read. Read through Vehicle Framework's cached comps, a few times a minute.
/// </summary>
public class Input_ToolHeat : VehicleSystemInput
{
    protected override float Raw(SystemContext context) => context.Vehicle.GetCachedComp<CompPhobosDigRun>()?.ToolHeat ?? 0f;
}
