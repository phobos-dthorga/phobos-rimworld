using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A valve in a pipe (Framework 0.432.0; docs/development/chemistry.md, CH2): it joins the pipes of its good at its two ends while it is open, and parts the run
/// in two while it is shut. Since 0.805.0 each good has a valve of its own, as it has a pipe, gas or liquid by the good its Def names.
/// Somebody goes and turns it, as they would a switch (the game's own CompFlickable, which saves how it stands). Its picture is the pipe itself with the valve on it, not linked.
/// </summary>
public class Building_PhobosGasValve : Building_PhobosGasPipe
{
    CompFlickable? lever;

    public bool Shut => lever is { SwitchIsOn: false };

    /// <summary>Its own paint, whatever gas is in it.</summary>
    public override Color DrawColor => def.graphicData.color;
    public override Graphic Graphic => lever?.CurrentGraphic ?? base.Graphic;

    /// <summary>Whether a cell beside one lies at one of its ends: unturned, it runs from left to right.</summary>
    public static bool LiesAlong(Rot4 rotation, IntVec3 valve, IntVec3 other) => rotation.IsHorizontal ? other.x == valve.x : other.z == valve.z;

    public bool LiesAlong(IntVec3 other) => LiesAlong(Rotation, Position, other);

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        lever = GetComp<CompFlickable>();
        base.SpawnSetup(map, respawningAfterLoad);
        RedrawBeside(map);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        Map map = Map;
        base.DeSpawn(mode);
        RedrawBeside(map);
    }

    /// <summary>The pipes beside it reach out to it or no longer do. The game sees to that for pictures that link, and this one does not.</summary>
    void RedrawBeside(Map map)
    {
        foreach (IntVec3 beside in GenAdj.CardinalDirections)
        {
            if ((Position + beside).InBounds(map)) map.mapDrawer.MapMeshDirty(Position + beside, MapMeshFlagDefOf.Things);
        }
    }

    protected override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (!Spawned || signal is not (CompFlickable.FlickedOnSignal or CompFlickable.FlickedOffSignal)) return;
        PlantSounds.Play(def.GetModExtension<PhobosValveSoundExtension>()?.turned, this);
        Network(Map).GasChanged();
        Seen.Note("framework.gas-valve", this, null, Shut ? "shut" : "opened");
    }

    public override string GetInspectString() => Shut ? "PhobosPipe_ValveShut".Translate().Resolve() : base.GetInspectString();
}
