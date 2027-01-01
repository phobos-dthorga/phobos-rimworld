using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.People;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>Whose land a hall stands on, and what they ask for it (D'thorga Industry 0.27.0; IN67).</summary>
public static class HallLand
{
    /// <summary>The other people who hold a tile, or null for nobody's land and the colony's own.</summary>
    public static Faction? Holder(PlanetTile tile) => Territory.HolderBesideColony(tile) is { IsPlayer: false, defeated: false } holder ? holder : null;

    /// <summary>The silver they ask for leave, once: nothing from an ally, or where nobody holds the land.</summary>
    public static int Price(PlanetTile tile, PhobosHallExtension hall) => Holder(tile) is { PlayerRelationKind: FactionRelationKind.Neutral } ? hall.leaveSilver : 0;

    /// <summary>Why they would not have a hall there, or null. Somebody neutral who thinks ill of the colony refuses.</summary>
    public static string? Refusal(PlanetTile tile) => Holder(tile) is not { } holder ? null
        : holder.HostileTo(Faction.OfPlayer) ? "PhobosHall_LandHostile".Translate(holder.Name.Named("FACTION")).Resolve()
        : holder.PlayerRelationKind == FactionRelationKind.Neutral && holder.PlayerGoodwill < 0 ? "PhobosHall_LandCool".Translate(holder.Name.Named("FACTION"), holder.PlayerGoodwill.Named("GOODWILL")).Resolve() : null;
}

/// <summary>
/// Founding a hall on empty land (D'thorga Industry 0.27.0; IN67): a caravan halts, a kind of hall is chosen, everything it costs is said first, and it pays for the first stage. The button shows on every
/// caravan, greyed with its reason where it cannot be, so that the possibility is never hidden (IN36).
/// </summary>
public static class HallFounding
{
    static WorldObjectDef? site;
    static bool looked;

    /// <summary>The kind of world object a hall is.</summary>
    static WorldObjectDef? Site
    {
        get
        {
            if (looked) return site;
            looked = true;
            return site = DefDatabase<WorldObjectDef>.AllDefsListForReading.Find(static def => def.GetModExtension<PhobosHallExtension>() is { inTown: false, works: false });
        }
    }

    internal static IEnumerable<PhobosHallKindDef> Kinds => DefDatabase<PhobosHallKindDef>.AllDefsListForReading.Where(static kind => kind.family != null).OrderBy(static kind => kind.label);

    /// <summary>Why nothing of the colony's own can be built where a caravan stands, whatever it costs; null when it can.</summary>
    internal static string? GroundRefusal(Caravan caravan)
    {
        PlanetTile here = caravan.Tile;
        if (!CaravanTravel.Halted(caravan)) return "PhobosIndustry_PlaceMoving".Translate().Resolve();
        if (!GameComponent_PhobosGroundSurveys.Surveyable(here)) return "PhobosHall_NoGround".Translate().Resolve();
        if (Find.WorldObjects.ObjectsAt(here).Any(static there => there is not Caravan)) return "PhobosPit_Taken".Translate().Resolve();
        return HallLand.Refusal(here);
    }

    /// <summary>What is said of leave to build here, or nothing on nobody's land.</summary>
    internal static string LeaveText(PlanetTile tile, int leave) => HallLand.Holder(tile) is not { } holder ? ""
        : "\n\n" + (leave > 0 ? "PhobosHall_FoundLeave".Translate(holder.Name.Named("FACTION"), leave.Named("SILVER")) : "PhobosHall_FoundAlly".Translate(holder.Name.Named("FACTION"))).Resolve();

    internal static string LeaveShort(PlanetTile tile, int leave) => "PhobosHall_LeaveShort".Translate(HallLand.Holder(tile)!.Name.Named("FACTION"), leave.Named("SILVER")).Resolve();

    /// <summary>Why a caravan cannot found any hall where it stands; null when it can.</summary>
    static string? Refusal(Caravan caravan, PhobosHallExtension hall)
    {
        PlanetTile here = caravan.Tile;
        if (GroundRefusal(caravan) is { } ground) return ground;
        SiteStage first = hall.stages[0];
        int leave = HallLand.Price(here, hall), silver = first.cost.Where(static cost => cost.thingDef == ThingDefOf.Silver).Sum(static cost => cost.count) + leave;
        if (!SiteBuild.CanPay(caravan, first)) return "PhobosPit_Short".Translate(first.CostText.Named("COST")).Resolve();
        return silver <= 0 || Stacks.Count(SiteBuild.Carried(caravan, ThingDefOf.Silver)) >= silver ? null : LeaveShort(here, leave);
    }

    /// <summary>Why this kind cannot stand here or be of use to the colony, in words that follow its name and a colon; null when it can.</summary>
    internal static string? KindRefusal(PhobosHallKindDef kind, PlanetTile tile) => kind.needsWater && !WorldPlaces.ByWater(tile) ? "PhobosHall_KindWater".Translate().Resolve()
        : HallGoods.Of(kind).Any(HallGoods.Known) ? null : "PhobosHall_KindUnknown".Translate().Resolve();

    static void Found(Caravan caravan, WorldObjectDef def, PhobosHallKindDef kind)
    {
        var hall = def.GetModExtension<PhobosHallExtension>();
        if ((Refusal(caravan, hall) ?? KindRefusal(kind, caravan.Tile)) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        int leave = HallLand.Price(caravan.Tile, hall), silver = Stacks.Count(SiteBuild.Carried(caravan, ThingDefOf.Silver));
        SiteBuild.PayFirst(caravan, hall.stages[0]);
        if (leave > 0) Stacks.Spend(SiteBuild.Carried(caravan, ThingDefOf.Silver), leave);
        WorldObject_PhobosHall made = WorldObject_PhobosHall.Found(def, caravan.Tile, kind);
        Messages.Message("PhobosHall_Founded".Translate(caravan.LabelCap.Named("CARAVAN"), made.Label.Named("HALL")).Resolve(), made, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.hall-founded", null, leave > 0 ? "leave" : "free"))
            Seen.Note("industry.hall-founded", null, made.Label, leave > 0 ? "leave" : "free", new[] { new KeyValuePair<string, double>("leave", leave), new KeyValuePair<string, double>("silver", silver - Stacks.Count(SiteBuild.Carried(caravan, ThingDefOf.Silver))) });
    }

    /// <summary>What the colony could make in a hall of a kind, in words: the first few by name.</summary>
    internal static string Makes(PhobosHallKindDef kind)
    {
        List<string> makes = HallGoods.Of(kind).Where(HallGoods.Known).Select(static recipe => recipe.products[0].thingDef.label).Distinct().ToList();
        const int Named = 6;
        return makes.Count <= Named ? makes.ToCommaList(useAnd: true) : "PhobosHall_MakesMore".Translate(makes.Take(Named).ToCommaList().Named("GOODS"), (makes.Count - Named).Named("COUNT")).Resolve();
    }

    static void Ask(Caravan caravan, WorldObjectDef def, PhobosHallKindDef kind)
    {
        var hall = def.GetModExtension<PhobosHallExtension>();
        int leave = HallLand.Price(caravan.Tile, hall);
        string goods = Makes(kind);
        string text = "PhobosHall_FoundConfirm".Translate(caravan.LabelCap.Named("CARAVAN"), kind.label.Named("HALL"), kind.description.Named("ABOUT"), goods.Named("GOODS")).Resolve()
            + "\n\n" + "PhobosPit_FoundStages".Translate().Resolve() + SiteBuild.StagesText(hall.stages)
            + LeaveText(caravan.Tile, leave)
            + "\n\n" + "PhobosHall_FoundHands".Translate(hall.MostPlaces.Named("PLACES"), SettledPeople.Hireable(caravan.Tile, hall.Terms).Named("HANDS"), hall.figures.payPerDay.ToString("0").Named("PAY")).Resolve();
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () => Found(caravan, def, kind)));
    }

    public static Command_Action? Button(Caravan caravan)
    {
        // In a town it is another matter: its people build it and share in it (0.29.0).
        if (Find.WorldObjects.SettlementAt(caravan.Tile) is { Faction: { IsPlayer: false } } town) return TownHalls.Button(caravan, town);
        if (Site is not { } def) return null;
        var found = new Command_Action
        {
            defaultLabel = "PhobosHall_Found".Translate(),
            defaultDesc = "PhobosHall_FoundDesc".Translate().Resolve(),
            icon = KitIcons.Get("Phobos/Industry/World/Hall", "UI/Commands/Settle"),
            action = () => Find.WindowStack.Add(new FloatMenu(Kinds.Select(kind => KindRefusal(kind, caravan.Tile) is { } why ? new FloatMenuOption(kind.LabelCap + ": " + why, null) : new FloatMenuOption(kind.LabelCap, () => Ask(caravan, def, kind))).ToList())),
        };
        if (Refusal(caravan, def.GetModExtension<PhobosHallExtension>()) is { } refused) found.Disable(refused);
        return found;
    }

    /// <summary>What a hall costs to begin, for the Ledger's empty page.</summary>
    internal static PhobosHallExtension? Costs => Site?.GetModExtension<PhobosHallExtension>();

    // For trying it.
    internal static WorldObject_PhobosHall? DevFound(PlanetTile tile, PhobosHallKindDef kind) => Site is { } def ? WorldObject_PhobosHall.Found(def, tile, kind) : null;
    internal static IEnumerable<PhobosHallKindDef> DevKinds => Kinds;
}

/// <summary>Halls ask the lines for power, once, at start-up.</summary>
[StaticConstructorOnStartup]
static class HallStartup
{
    static HallStartup()
    {
        PowerLinePlaces.Register(static place => place is WorldObject_PhobosHall hall ? hall.WantsFromLines : 0f);
        TownHalls.Start();
    }
}
