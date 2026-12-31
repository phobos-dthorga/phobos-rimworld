using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>On a part that may be pressed from a billet as well as made at a bench (Framework 0.1045.0).</summary>
public class CompProperties_PhobosForged : CompProperties
{
    public CompProperties_PhobosForged() => compClass = typeof(CompPhobosForged);
}

/// <summary>
/// How one part was made (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM318): the same item with a mark, never a second item. A
/// forged one says so in its name and lies only with others of its mark; what it is fitted to remembers it. The mark is set by whoever forges it.
/// </summary>
public class CompPhobosForged : ThingComp
{
    public ForgeMark mark;

    public static ForgeMark Of(Thing? thing) => (thing as ThingWithComps)?.GetComp<CompPhobosForged>()?.mark ?? ForgeMark.None;

    public override string TransformLabel(string label) => mark switch
    {
        ForgeMark.Forged => "PhobosForged_Label".Translate(label.Named("PART")).Resolve(),
        ForgeMark.Fine => "PhobosForged_LabelFine".Translate(label.Named("PART")).Resolve(),
        _ => label,
    };

    public override bool AllowStackWith(Thing other) => Of(other) == mark && base.AllowStackWith(other);

    public override void PostSplitOff(Thing piece)
    {
        base.PostSplitOff(piece);
        if (piece != parent && (piece as ThingWithComps)?.GetComp<CompPhobosForged>() is { } comp) comp.mark = mark;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref mark, "PhobosForged_mark");
    }

    public override string CompInspectStringExtra() => mark == ForgeMark.None ? "" : "PhobosForged_Wear".Translate(ForgedRule.Wear(mark).ToStringPercent().Named("WEAR")).Resolve();

    public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
    {
        if (mark == ForgeMark.None) yield break;
        yield return new StatDrawEntry(StatCategoryDefOf.BasicsNonPawn, "PhobosForged_Stat".Translate(), ForgedRule.Wear(mark).ToStringPercent(), "PhobosForged_StatTip".Translate(), 1100);
    }
}
