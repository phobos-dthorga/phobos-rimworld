using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Verse;

namespace Phobos.Framework.Bills;

/// <summary>
/// One stage's goods, by role (YD11 of docs/development/strategic-submarine-yard.md; Framework 0.934.0): the parts bill of a thing that is built in
/// stages on a map. The stage's cost in XML is its shell, and each role is filled as any bill's is, so a stage takes another mod's part where one is
/// installed and suits, and ours otherwise. One Def a stage. The target is whatever holds the stages: a frame's ThingDef, or a vehicle whose last
/// stages are worked round it (<see cref="IPhobosStages"/>).
/// </summary>
public class PhobosStageBillDef : PhobosBillDef
{
    /// <summary>Which of the target's own stages, the first being 1.</summary>
    public int stage = 1;

    protected PhobosMapStage? Billed => StageLists.Of(target) is { } stages && stage >= 1 && stage <= stages.Count ? stages[stage - 1] : null;

    public override List<ThingDefCountClass>? Cost
    {
        get => Billed?.cost;
        set
        {
            if (Billed is { } billed && value != null) billed.cost = value;
        }
    }

    public override string Title => base.Title + ", " + (Billed?.label ?? "stage " + stage);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (target != null && Billed == null) yield return "its target " + target.defName + " has no stage " + stage;
    }
}

/// <summary>The same for a stage's other way (Framework 0.1045.0): its shell is the stage's otherCost, and its roles fill that. The stage's own bill is not touched.</summary>
public class PhobosOtherStageBillDef : PhobosStageBillDef
{
    public override List<ThingDefCountClass>? Cost
    {
        get => Billed?.otherCost;
        set
        {
            if (Billed is { } billed && value != null) billed.otherCost = value;
        }
    }

    public override string Title => base.Title + ", the other way";

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (Billed is { otherCost: null }) yield return "its stage has no otherCost, so it has one way only";
    }
}
