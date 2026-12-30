using System;
using System.Linq;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The pipes' half of our laid networks (Framework 0.915.0; here since 0.958.0, docs/development/framework-homes.md, slice fh-s7): the plan of a buried gas,
/// liquid, heated or heat main pipe is drawn as any other plan is, by the core's <see cref="LaidPieces.ShowPlans"/>, which does the same for data cable.
/// </summary>
[StaticConstructorOnStartup]
public static class LaidPipes
{
    static LaidPipes() => LaidPieces.ShowPlans(IsPipe);

    public static bool IsPipe(ThingDef? def) => typeof(Building_PhobosGasPipe).IsAssignableFrom(def?.thingClass);
}

/// <summary>Takes up pipes of every gas, liquid and grade of heat, and their valves, laid or buried: where several goods' pipes share a cell, one at each pass.</summary>
public sealed class Designator_DeconstructPipes : Designator_DeconstructLaid
{
    static readonly PipeKind[] Kinds = Enum.GetValues(typeof(PipeKind)).Cast<PipeKind>().ToArray();

    public Designator_DeconstructPipes() : base("PhobosPipe_Deconstruct", "PhobosPipe_DeconstructDesc") { }

    protected override bool Takes(ThingDef def) => LaidPipes.IsPipe(def);

    protected override void Show(Map map)
    {
        foreach (PipeKind kind in Kinds) MapComponent_PhobosPipes.For(map, kind).DrawWhilePlacing();
    }
}
