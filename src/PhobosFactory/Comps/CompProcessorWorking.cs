using Phobos.Framework.Effects;
using PipeSystem;
using RimWorld;
using Verse;

namespace Phobos.Factory;

/// <summary>
/// Says whether a Vanilla Expanded Framework processor is at work now (Factory Additions 0.23.0, FX10 of docs/development/more-effects.md),
/// for D'thorga Framework's work looks: while its process runs, with its power on and every comp it needs on. Looks only, never saved.
/// </summary>
public class CompProperties_ProcessorWorking : CompProperties
{
    public CompProperties_ProcessorWorking() => compClass = typeof(CompProcessorWorking);
}

public class CompProcessorWorking : ThingComp, IFxWork
{
    /// <summary>Found when it is set down; not saved.</summary>
    CompAdvancedResourceProcessor? processor;
    CompPowerTrader? power;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        processor = parent.GetComp<CompAdvancedResourceProcessor>();
        power = parent.GetComp<CompPowerTrader>();
    }

    public bool WorkingNow
    {
        get
        {
            if (processor == null || power is { PowerOn: false } || !processor.AllCompsOn) return false;
            bool working = processor.Process is { IsRunning: true };
            if (working && Seen.Wants("factory.bay-sparks", parent)) Seen.Note("factory.bay-sparks", parent, null, parent.def.defName);
            return working;
        }
    }

    public float WorkShare => 1f;
}
