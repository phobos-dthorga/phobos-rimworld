using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.People;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// Founding a pit (D'thorga Industry 0.12.0; HM371): a caravan halts on ground that has been surveyed, everything it costs is said first, and it pays for the first stage. The button shows on every
/// caravan, greyed with its reason where there is nothing to dig, so that the possibility is never hidden.
/// </summary>
public static class PitFounding
{
    /// <summary>Why a caravan cannot found one where it stands, in the player's words; null when it can.</summary>
    public static string? Refusal(Caravan caravan, WorldObjectDef def)
    {
        var kind = def.GetModExtension<PhobosPitExtension>();
        PlanetTile here = caravan.Tile;
        if (!CaravanTravel.Halted(caravan)) return "PhobosIndustry_PlaceMoving".Translate().Resolve();
        if (!GameComponent_PhobosGroundSurveys.Surveyable(here)) return "PhobosIndustry_SurveyNoGround".Translate().Resolve();
        if (Find.WorldObjects.ObjectsAt(here).Any(static there => there is not Caravan)) return "PhobosPit_Taken".Translate().Resolve();
        if (!GameComponent_PhobosGroundSurveys.Surveyed(here)) return "PhobosPit_NotSurveyed".Translate().Resolve();
        if (!PitGround.Seam(def, here).Any) return "PhobosPit_NoSeam".Translate(kind.good.label.Named("WHAT")).Resolve();
        SiteStage first = kind.Stages(PhobosPitExtension.River(here))[0];
        return SiteBuild.CanPay(caravan, first) ? null : "PhobosPit_Short".Translate(first.CostText.Named("COST")).Resolve();
    }

    public static void Found(Caravan caravan, WorldObjectDef def)
    {
        if (Refusal(caravan, def) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        bool river = PhobosPitExtension.River(caravan.Tile);
        SiteBuild.PayFirst(caravan, def.GetModExtension<PhobosPitExtension>().Stages(river)[0]);
        WorldObject_PhobosPit pit = WorldObject_PhobosPit.Found(def, caravan.Tile);
        Messages.Message("PhobosPit_Founded".Translate(caravan.LabelCap.Named("CARAVAN"), pit.Label.Named("PIT")).Resolve(), pit, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.pit-founded", null, river ? "river" : "dry"))
            Seen.Note("industry.pit-founded", null, pit.Label, river ? "river" : "dry", new[] { new KeyValuePair<string, double>("tonnes", pit.Left / 1000.0), new KeyValuePair<string, double>("presses", pit.Presses ? 1 : 0) });
    }

    static void Ask(Caravan caravan, WorldObjectDef def)
    {
        var kind = def.GetModExtension<PhobosPitExtension>();
        PitSeam seam = PitGround.Seam(def, caravan.Tile);
        bool river = PhobosPitExtension.River(caravan.Tile);
        string text = "PhobosPit_FoundConfirm".Translate(caravan.LabelCap.Named("CARAVAN"), def.label.Named("PIT"), PitWords.Tonnes(seam.Kilograms).Named("TONNES"), kind.good.label.Named("WHAT")).Resolve() + PitWords.Pressing(seam.Presses)
            + "\n\n" + "PhobosPit_FoundStages".Translate().Resolve() + SiteBuild.StagesText(kind.Stages(river)) + (river ? "\n" + "PhobosPit_FoundRiver".Translate().Resolve() : "")
            + "\n\n" + "PhobosPit_FoundHands".Translate(SettledPeople.Hireable(caravan.Tile, kind.Terms).Named("HANDS"), kind.payPerDay.ToString("0").Named("PAY"), (4f * kind.figures.eachPerDay).ToString("0").Named("KILOGRAMS")).Resolve();
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () => Found(caravan, def)));
    }

    public static Command_Action Button(Caravan caravan)
    {
        List<WorldObjectDef> kinds = PitGround.Kinds;
        var found = new Command_Action
        {
            defaultLabel = "PhobosPit_Found".Translate(),
            defaultDesc = "PhobosPit_FoundDesc".Translate(kinds.Select(static def => def.GetModExtension<PhobosPitExtension>().good.label).ToCommaList(useAnd: true).Named("WHAT")).Resolve(),
            icon = KitIcons.Get("UI/Designators/MineVein", "UI/Designators/Mine"),
        };
        List<(WorldObjectDef Def, string? Why)> asked = kinds.Select(def => (def, Refusal(caravan, def))).ToList();
        if (asked.TrueForAll(static one => one.Why != null)) found.Disable(asked[0].Why);
        else if (asked.Count == 1) found.action = () => Ask(caravan, asked[0].Def);
        else found.action = () => Find.WindowStack.Add(new FloatMenu(asked.Select(one => new FloatMenuOption(one.Def.LabelCap + (one.Why == null ? "" : ": " + one.Why), one.Why == null ? () => Ask(caravan, one.Def) : null)).ToList()));
        return found;
    }
}

public class WorldObjectCompProperties_PhobosPitFounder : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosPitFounder() => compClass = typeof(WorldObjectComp_PhobosPitFounder);
}

/// <summary>Puts the founding buttons on a caravan, a pit's and a hall's. It saves nothing and does nothing each tick.</summary>
public class WorldObjectComp_PhobosPitFounder : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (parent is not Caravan { IsPlayerControlled: true } caravan || Find.WorldSelector.SingleSelectedObject != caravan) yield break;
        if (PitGround.Kinds.Count > 0) yield return PitFounding.Button(caravan);
        // A hall of the colony's own (0.27.0).
        if (OwnHalls.HallFounding.Button(caravan) is { } hall) yield return hall;
        foreach (Gizmo plans in ScaleUp.PlansOnTheRoad.Buttons(caravan)) yield return plans;
        if (PitTowns.Button(caravan) is { } amends) yield return amends;
    }
}

/// <summary>Gives every kind of caravan, the game's and other mods', the founding button, and a surveyed tile its line. Once, at start-up.</summary>
[StaticConstructorOnStartup]
static class PitStartup
{
    static PitStartup()
    {
        TileLines.Register(PitGround.Line);
        PitTowns.Register();
        // What the works beside a pit want beyond its own station is asked of the power lines (0.17.0).
        PowerLinePlaces.Register(static place => place is WorldObject_PhobosPit pit ? pit.WantsFromLines : 0f);
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Caravan).IsAssignableFrom(def.worldObjectClass) && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosPitFounder))
                def.comps.Add(new WorldObjectCompProperties_PhobosPitFounder());
    }
}
