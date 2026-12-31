using Phobos.Framework.Effects;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// What a smouldering heap shows and sounds like (Framework 0.1041.0, HM256; the owner's answer of 31 Dec 2026, "Add some neat SFX too!"): smoke that hangs over the bay
/// and drifts off, shimmer, and three dull red places in the coal that show best at night. Renewed at the yard's look, so a heap that is only lying there costs nothing. Never saved.
/// </summary>
public sealed class HeapEmbers
{
    /// <summary>Authored by eye: puffs and shimmer an hour over a whole bay.</summary>
    const float SmokeAnHour = 420f, ShimmerAnHour = 90f;
    static readonly Color Smoke = new(0.42f, 0.38f, 0.34f, 0.55f), Ember = new(1f, 0.32f, 0.08f, 0.3f);
    /// <summary>Where the embers lie from the bay's middle (cells), and how large each is.</summary>
    static readonly (float East, float North, float Size)[] Embers = { (-0.7f, 1f, 0.8f), (0.6f, -0.3f, 1f), (-0.2f, -1.4f, 0.6f) };

    readonly CompPhobosHeap heap;
    readonly SustainedSound sound = new();
    readonly object[] smokeKeys = Keys(HeapRule.Bays), shimmerKeys = Keys(HeapRule.Bays), emberKeys = Keys(HeapRule.Bays * Embers.Length);

    public HeapEmbers(CompPhobosHeap heap) => this.heap = heap;

    static object[] Keys(int count)
    {
        var keys = new object[count];
        for (int i = 0; i < count; i++) keys[i] = new object();
        return keys;
    }

    /// <summary>At each look of the yard's: one loop for the yard, however many of its bays smoulder.</summary>
    public void Look()
    {
        bool any = false;
        for (int i = 0; i < heap.Bays.Count; i++)
        {
            if (!heap.Bays[i].smoulders) continue;
            any = true;
            Show(heap.Bays[i].place);
        }
        sound.Set(heap.Props.smoulderSound, any, heap.parent);
    }

    void Show(int place)
    {
        ThingWithComps yard = heap.parent;
        Vector3 from = StockyardPicture.MiddleOf(yard, place) - yard.DrawPos;
        FxLamp at = BuildingFx.Placed(default, yard, from.x, from.z);
        FxEmission smoke = FxEmission.Of(FleckDefOf.Smoke, SmokeAnHour, 1.7f);
        smoke.colour = Smoke;
        smoke.forward = at.forward;
        smoke.right = at.right;
        smoke.spread = 1.1f;
        smoke.speed = 0.25f;
        smoke.drift = true;
        smoke.rank = FxRank.Warning;
        BuildingFx.Hold(yard, smokeKeys[place], smoke);
        FxEmission shimmer = BuildingFx.Shimmer(ShimmerAnHour, 1f, FxRank.Work);
        shimmer.forward = at.forward;
        shimmer.right = at.right;
        shimmer.spread = 1.1f;
        BuildingFx.Hold(yard, shimmerKeys[place], shimmer);
        for (int i = 0; i < Embers.Length; i++)
        {
            (float east, float north, float size) = Embers[i];
            BuildingFx.Lamp(yard, emberKeys[place * Embers.Length + i], BuildingFx.Placed(FxLamp.Steady(Ember, size), yard, from.x + east, from.z + north));
        }
    }

    /// <summary>It has gone out, or been turned: its glow and its sound end at once, not at the next look; the last smoke drifts off.</summary>
    public void Cooled(int place)
    {
        for (int i = 0; i < Embers.Length; i++) BuildingFx.DropLamp(heap.parent, emberKeys[place * Embers.Length + i]);
        PlantSounds.Play(heap.Props.cooledSound, heap.parent);
        Look();
    }

    public void Catches() => PlantSounds.Play(heap.Props.catchesSound, heap.parent);

    public void End() => sound.End();
}
