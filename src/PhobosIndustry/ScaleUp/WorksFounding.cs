using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.WorldMap;
using Phobos.Industry.OwnHalls;
using Phobos.Industry.People;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.ScaleUp;

/// <summary>
/// A works begun by a caravan that carries its plans (D'thorga Industry 0.31.0; docs/development/world/scale-up.md, HM456): from the plans' own window, at the size shown there. Where it may stand is a hall's rule.
/// The plans are kept. What the land's holders ask is paid at once, and the goods for the first stage are brought like the rest, since no caravan carries all of it.
/// </summary>
static class WorksFounding
{
    static WorldObjectDef? site;
    static bool looked;

    static WorldObjectDef? Site
    {
        get
        {
            if (looked) return site;
            looked = true;
            return site = DefDatabase<WorldObjectDef>.AllDefsListForReading.Find(static def => def.GetModExtension<PhobosHallExtension>() is { works: true });
        }
    }

    public static bool Possible => Site != null;

    static int Silver(Caravan caravan) => Stacks.Count(SiteBuild.Carried(caravan, ThingDefOf.Silver));

    /// <summary>Why no works can be begun where this caravan stands; null when one can.</summary>
    public static string? Refusal(Caravan caravan)
    {
        if (Site?.GetModExtension<PhobosHallExtension>() is not { } hall) return "PhobosGreatWorks_NoTile".Translate().Resolve();
        if (HallFounding.GroundRefusal(caravan) is { } ground) return ground;
        int leave = HallLand.Price(caravan.Tile, hall);
        return Silver(caravan) >= leave ? null : HallFounding.LeaveShort(caravan.Tile, leave);
    }

    public static void Ask(Caravan caravan, WorksDesign design)
    {
        if (Site is not { } def) return;
        var hall = def.GetModExtension<PhobosHallExtension>();
        string text = "PhobosGreatWorks_FoundConfirm".Translate(caravan.LabelCap.Named("CARAVAN"), design.Plans.Name.Named("WORKS"), design.Title.Named("TITLE"), PlansWords.ADay(design).Named("DOES")).Resolve()
            + "\n\n" + "PhobosGreatWorks_FoundStages".Translate().Resolve() + SiteBuild.StagesText(design.Stages(hall, design.Cost))
            + HallFounding.LeaveText(caravan.Tile, HallLand.Price(caravan.Tile, hall))
            + "\n\n" + "PhobosGreatWorks_FoundHands".Translate(design.Hands.Named("COUNT"), SettledPeople.Hireable(caravan.Tile, hall.Terms with { MostHired = design.Places }).Named("HANDS"), hall.figures.payPerDay.ToString("0").Named("PAY")).Resolve();
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () => Found(caravan, def, design)));
    }

    static void Found(Caravan caravan, WorldObjectDef def, WorksDesign design)
    {
        if (Refusal(caravan) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        int leave = HallLand.Price(caravan.Tile, def.GetModExtension<PhobosHallExtension>()), silver = Silver(caravan);
        if (leave > 0) Stacks.Spend(SiteBuild.Carried(caravan, ThingDefOf.Silver), leave);
        WorldObject_PhobosHall made = WorldObject_PhobosHall.FoundWorks(def, caravan.Tile, design);
        Messages.Message("PhobosGreatWorks_Founded".Translate(caravan.LabelCap.Named("CARAVAN"), made.Label.Named("WORKS")).Resolve(), made, MessageTypeDefOf.TaskCompletion, historical: false);
        bool held = silver - Silver(caravan) == leave && made.Build.Wanting(nextStageOnly: false).Sum(static good => good.count) == design.Cost.Sum(static good => good.count);
        if (Seen.WantsResult("industry.works-founded", held))
            Seen.Result("industry.works-founded", held, null, made.Label, null, new[] { new KeyValuePair<string, double>("size", design.Size), new KeyValuePair<string, double>("goods", design.Cost.Sum(static good => good.count)) });
    }

    // For trying it.
    internal static WorldObject_PhobosHall? DevFound(PlanetTile tile, WorksDesign design) => Site is { } def ? WorldObject_PhobosHall.FoundWorks(def, tile, design) : null;
}
