using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>One good of a heap: a count of pieces in a bay, which stones of one kind may share. A good whose mod is gone keeps its bay, by name.</summary>
public class HeapBay : IExposable
{
    /// <summary>Null while its mod is not loaded.</summary>
    public ThingDef? good;
    public string goodName = "";
    /// <summary>0 to 3; -1 until it is given one.</summary>
    public int place = -1;
    public int count;
    public int ready = HeapRule.UsualReady;
    public float warmed;
    public bool smoulders;
    /// <summary>Part of one piece burnt, carried to the next look.</summary>
    public float burning;
    /// <summary>Stacks of it at the loading end, at the last look.</summary>
    [Unsaved] public int outside;
    /// <summary>Where it stands among the heaps, at the last look.</summary>
    [Unsaved] internal int row;

    public double Kilograms => good == null ? 0 : (double)count * good.BaseMass;
    public double Tonnes => Kilograms / 1000.0;
    public string Label => good?.label ?? goodName;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && good != null) goodName = good.defName;
        Scribe_Values.Look(ref goodName, "good", "");
        Scribe_Values.Look(ref place, "place", -1);
        Scribe_Values.Look(ref count, "count");
        Scribe_Values.Look(ref ready, "ready", HeapRule.UsualReady);
        Scribe_Values.Look(ref warmed, "warmed");
        Scribe_Values.Look(ref smoulders, "smoulders");
        Scribe_Values.Look(ref burning, "burning");
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            good = DefDatabase<ThingDef>.GetNamedSilentFail(BackCompatibility.BackCompatibleDefName(typeof(ThingDef), goodName));
    }
}
