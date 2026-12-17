using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Factory;

/// <summary>Gives a Pipe System machine the "Bring missing materials" switch. Added in code, see <see cref="HandLoading.AddSwitches"/>.</summary>
public class CompProperties_HandLoad : CompProperties
{
    public CompProperties_HandLoad()
    {
        compClass = typeof(CompHandLoad);
    }
}

/// <summary>
/// Whether colonists bring a factory machine the materials its hoppers lack (0.21.0; the owner's request of 18 Dec 2026). Off by default,
/// so a machine only ever takes from its hoppers until the player says so. The switch is the only saved state; <see cref="HandLoading"/>
/// decides what it means, and the haul is <see cref="WorkGiver_PhobosHandLoad"/>'s.
/// </summary>
public class CompHandLoad : ThingComp
{
    /// <summary>Saved key; never rename once saves can hold it.</summary>
    public const string SaveKey = "PhobosFactory_HandLoad";

    /// <summary>The game's own haul icon (Designator_Haul's "UI/Designators/Haul"), with our missing picture behind it.</summary>
    private static Texture2D Icon => KitIcons.Get("UI/Designators/Haul");

    private bool on;

    /// <summary>Whether colonists bring what the hoppers lack.</summary>
    public bool On
    {
        get => on;
        internal set => on = value;
    }

    /// <summary>Whether this machine fills from hoppers at all: a machine colonists already load (a vat) has no use for the switch.</summary>
    public bool Applies => HandLoading.TakesFromHoppers(parent.def);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (Applies) HandLoading.Register(this, parent.Map);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        HandLoading.Unregister(this, map);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        // Hidden, with the strong reasons of designs.md: another faction's machine, or a machine colonists already load by hand.
        if (parent.Faction != Faction.OfPlayer || !Applies) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosFactory_HandLoad".Translate(),
            defaultDesc = "PhobosFactory_HandLoadDesc".Translate(),
            icon = Icon,
            isActive = () => on,
            toggleAction = () => HandLoading.SetOn(this, !on),
        };
    }

    public override string? CompInspectStringExtra() => on && Applies ? HandLoading.InspectLine(this) : null;

    public override void PostExposeData()
    {
        Scribe_Values.Look(ref on, SaveKey, false);
    }
}
