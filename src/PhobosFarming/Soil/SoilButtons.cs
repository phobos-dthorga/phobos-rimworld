using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Farming;

/// <summary>A field's soil buttons (presentation; each delegates to <see cref="SoilCare"/>): mulch on every field that may be mulched, and feed, lime and test where the
/// soil rules cover it.</summary>
public static class SoilButtons
{
    static Texture2D? feed, lime, test;
    public static Texture2D FeedIcon => feed ??= Icon("SoilFeed");
    public static Texture2D LimeIcon => lime ??= Icon("SoilLime");
    public static Texture2D TestIcon => test ??= Icon("SoilTest");

    /// <summary>The mulch button's icon: the wood chips' own picture, as the game draws the item.</summary>
    static Texture2D MulchIcon => Phobos.Framework.Kit.KitIcons.Or(ThingDefOf_Farming.PhobosFarming_WoodChips?.uiIcon, FeedIcon);

    static Texture2D Icon(string name) => ContentFinder<Texture2D>.Get("Phobos/Farming/UI/" + name, reportFailure: false)
        ?? ContentFinder<Texture2D>.Get("UI/Designators/ZoneCreate_Growing", reportFailure: false) ?? BaseContent.WhiteTex;

    public static IEnumerable<Gizmo> For(Zone_Growing zone)
    {
        if (!SoilCare.Mulches(zone)) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosFarming_GizmoMulch".Translate().Resolve(),
            defaultDesc = "PhobosFarming_GizmoMulchDesc".Translate(SoilCare.CoverOn(zone).ToStringPercent().Named("COVER"), SoilCare.CoverAdds(zone).ToStringPercent().Named("ADDS")).Resolve(),
            icon = MulchIcon,
            isActive = () => SoilCare.Field(zone) is { mulch: true },
            toggleAction = () => SoilCare.SetMulch(zone, SoilCare.Field(zone) is not { mulch: true }),
        };
        if (!SoilCare.Covers(zone)) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosFarming_GizmoFeed".Translate().Resolve(),
            defaultDesc = "PhobosFarming_GizmoFeedDesc".Translate().Resolve(),
            icon = FeedIcon,
            isActive = () => SoilCare.Of(zone) is { feed: true },
            toggleAction = () => SoilCare.SetFeed(zone, SoilCare.Of(zone) is not { feed: true }),
        };
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosFarming_GizmoLime".Translate().Resolve(),
            defaultDesc = "PhobosFarming_GizmoLimeDesc".Translate(SoilCare.RetestDays.Named("DAYS")).Resolve(),
            icon = LimeIcon,
            isActive = () => SoilCare.Of(zone) is { lime: true },
            toggleAction = () => SoilCare.SetLime(zone, SoilCare.Of(zone) is not { lime: true }),
        };
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosFarming_GizmoTest".Translate().Resolve(),
            defaultDesc = "PhobosFarming_GizmoTestDesc".Translate().Resolve(),
            icon = TestIcon,
            isActive = () => SoilCare.Of(zone) is { testNow: true },
            toggleAction = () => SoilCare.SetTestNow(zone, SoilCare.Of(zone) is not { testNow: true }),
        };
    }
}
