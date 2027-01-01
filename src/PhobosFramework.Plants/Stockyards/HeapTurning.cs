using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>Turning coal that warms in a heap (HM256): builders do it by themselves, several at once on one figure, through the jobs that fit upgrades. It takes no goods and no skill.</summary>
public sealed class HeapTurning : IBuildingWork, IBuildingWorkHands
{
    [Unsaved]
    readonly CompPhobosHeap heap;
    float done;
    int begun = -1;
    [Unsaved]
    bool registered;

    public HeapTurning(CompPhobosHeap heap) => this.heap = heap;

    /// <summary>None while a stacker sees to it.</summary>
    HeapBay? Coal => heap.TurnedByStacker ? null : heap.ToTurn(begun);
    static float WorkOf(HeapBay bay) => StagedBuildRule.StageWork((float)HeapRule.TurningDays(bay.Tonnes), 1f);

    public ThingWithComps Building => heap.parent;
    public List<(ThingDef what, int count)> Missing() => new();
    public bool WantsMaterials => false;
    public bool ReadyForWork => Coal != null;
    public int SkillNeeded => 0;
    public float Progress => Coal is { } bay && bay.place == begun ? Mathf.Clamp01(done / WorkOf(bay)) : 0f;
    public int Hands => ManyHandsRule.BySize(heap.parent.def.size.Area);
    public void Brought(ThingDef what, int count) { }

    public bool Work(Pawn pawn, float amount)
    {
        if (Coal is not { } bay) return true;
        if (bay.place != begun)
        {
            begun = bay.place;
            done = 0f;
        }
        done += amount;
        if (done < WorkOf(bay)) return false;
        done = 0f;
        begun = -1;
        heap.Turned(bay);
        Register();
        return true;
    }

    /// <summary>The builders' jobs see it only while there is coal to turn. Work begun on coal that has cooled by itself is dropped.</summary>
    internal void Register()
    {
        bool wanted = Coal != null;
        if (!wanted)
        {
            done = 0f;
            begun = -1;
        }
        if (wanted == registered) return;
        registered = wanted;
        if (wanted) MapRegistry<IBuildingWork>.Add(heap.parent.Map, this);
        else MapRegistry<IBuildingWork>.Remove(heap.parent.Map, this);
    }

    internal void Despawned(Map map)
    {
        if (registered) MapRegistry<IBuildingWork>.Remove(map, this);
        registered = false;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref done, "PhobosHeap_turned");
        Scribe_Values.Look(ref begun, "PhobosHeap_turning", -1);
    }
}
