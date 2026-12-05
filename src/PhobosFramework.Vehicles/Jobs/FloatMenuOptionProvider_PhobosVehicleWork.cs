using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A vehicle's right-click work order for one selected person, drafted or not (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md):
/// who may be given it is <see cref="VehicleSend.MayBeOrdered"/>, the one rule. A menu derives from this and writes only its option.
/// </summary>
public abstract class FloatMenuOptionProvider_PhobosVehicleWork : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;

    public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context) => VehicleSend.MayBeOrdered(pawn) && base.SelectedPawnValid(pawn, context);
}
