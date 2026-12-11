using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>
/// A wet thing that dries into another on a drying rack (Framework 0.619.0; docs/development/colony-gazette.md, GZ24: the Radio Framework's wet paper,
/// hung on its drying rack, the owner's card of 12 Dec 2026). How long it takes in a mild room is the Def's; how fast it goes is
/// <see cref="DryingRule"/>'s, by the warmth where it hangs.
/// </summary>
public class CompProperties_PhobosDries : CompProperties
{
    /// <summary>What it becomes once dry, as many as there were.</summary>
    public ThingDef? driesInto;
    /// <summary>Hours to dry on a rack in a mild room (20 °C) [A, per Def].</summary>
    public float hoursInMildRoom = 24f;

    public CompProperties_PhobosDries() => compClass = typeof(CompPhobosDries);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (driesInto == null) yield return "driesInto is not set";
        if (hoursInMildRoom <= 0f) yield return "hoursInMildRoom must be more than 0";
    }
}

/// <summary>
/// How far along a stack's drying is. It is kept on the stack, so sheets carried off a rack and hung again go on where they left off; stacks put together
/// are weighed by count, and a stack split keeps its share.
/// </summary>
public class CompPhobosDries : ThingComp
{
    float done;

    public CompProperties_PhobosDries Props => (CompProperties_PhobosDries)props;

    /// <summary>How far along, from 0 (just wet) to 1 (dry).</summary>
    public float Done => done;

    /// <summary>Dries it for some hours at a pace; true once it is dry.</summary>
    public bool Dry(double hours, double pace)
    {
        done = DryingRule.Advance(done, hours, Props.hoursInMildRoom, pace);
        return done >= 1f;
    }

    public override void PreAbsorbStack(Thing otherStack, int count)
    {
        base.PreAbsorbStack(otherStack, count);
        if (otherStack.TryGetComp<CompPhobosDries>() is { } other) done = DryingRule.Mix(done, parent.stackCount, other.done, count);
    }

    public override void PostSplitOff(Thing piece)
    {
        base.PostSplitOff(piece);
        if (piece.TryGetComp<CompPhobosDries>() is { } other) other.done = done;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref done, "PhobosDriesDone", 0f);
    }

    public override string CompInspectStringExtra()
    {
        string into = Props.driesInto?.label ?? "";
        if (parent.Spawned && parent.Position.GetEdifice(parent.Map) is Building_PhobosDryingRack rack)
        {
            double pace = rack.Pace;
            if (pace <= 0.0) return "PhobosFramework_DriesWetted".Translate(done.ToStringPercent().Named("SHARE"), into.Named("WHAT")).Resolve();
            double hours = DryingRule.HoursLeft(done, Props.hoursInMildRoom, pace);
            return "PhobosFramework_DriesOnRack".Translate(done.ToStringPercent().Named("SHARE"), into.Named("WHAT"),
                ((int)(hours * GenDate.TicksPerHour)).ToStringTicksToPeriod().Named("TIME")).Resolve();
        }
        return "PhobosFramework_DriesNeedsRack".Translate(done.ToStringPercent().Named("SHARE"), into.Named("WHAT")).Resolve();
    }
}
