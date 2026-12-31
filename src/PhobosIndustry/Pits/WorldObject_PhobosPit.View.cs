using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>A pit's mark, lines and buttons (D'thorga Industry 0.12.0). Each button asks and says; the pit decides.</summary>
public partial class WorldObject_PhobosPit
{
    /// <summary>How the stage being built stands, or what it waits for.</summary>
    internal string StageLine => Site is not { } site ? "" : (site == Build ? "" : SiteLabel.CapitalizeFirst() + ": ") + site.StageText(Builders(Camped()), Tile);

    /// <summary>The picture for how far it has come, and for whether anything stands beside it.</summary>
    string Mark => HasDredger && !Kind.dredgerPicture.NullOrEmpty() ? Kind.dredgerPicture : HasGas && !Kind.gasPicture.NullOrEmpty() ? Kind.gasPicture : (HasPress || HasStation) && !Kind.worksPicture.NullOrEmpty() ? Kind.worksPicture : Build.Picture;

    public override Texture2D ExpandingIcon => Drawn(Mark) ?? Drawn(Kind.worksPicture) ?? KitIcons.Get("UI/Designators/Mine");

    static Texture2D? Drawn(string? path) => path.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(path, reportFailure: false);

    public override Color ExpandingIconColor => Color.white;

    public override Material Material
    {
        get
        {
            string mark = Mark;
            if (material != null && materialFor == mark) return material;
            materialFor = mark;
            return material = MaterialPool.MatFrom(ExpandingIcon, ShaderDatabase.WorldOverlayTransparentLit, Color.white, WorldMaterials.WorldObjectRenderQueue);
        }
    }

    public override string GetInspectString()
    {
        var said = new List<string>();
        if (base.GetInspectString() is { Length: > 0 } text) said.Add(text);
        said.AddRange(PitWords.Lines(this));
        if (Site != null) said.Add(StageLine);
        return string.Join("\n", said);
    }

    // ---- Buttons of its own ----

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        yield return new Command_Action
        {
            defaultLabel = "PhobosPit_Hire".Translate(),
            defaultDesc = "PhobosPit_HireDesc".Translate(Kind.payPerDay.ToString("0").Named("PAY"), Kind.hireTiles.ToString("0").Named("TILES"), Kind.handsEachTown.Named("EACH")).Resolve(),
            icon = KitIcons.Get("UI/Commands/ForColonists"),
            action = () => Find.WindowStack.Add(new FloatMenu(HireMenu())),
        };
        var out_ = new Command_Action
        {
            defaultLabel = "PhobosPit_Out".Translate(),
            defaultDesc = "PhobosPit_OutDesc".Translate().Resolve(),
            icon = KitIcons.Get("UI/Commands/FormCaravan"),
            action = () => Find.WindowStack.Add(new FloatMenu(OutMenu())),
        };
        if (lodgers.Count == 0) out_.Disable("PhobosPit_PageNobodyLives".Translate());
        yield return out_;
        foreach (Gizmo gizmo in WorksGizmos()) yield return gizmo;
        if (CanBurn) yield return new Command_Action
        {
            defaultLabel = "PhobosPit_Cover".Translate(),
            defaultDesc = "PhobosPit_CoverDesc".Translate(PitWords.Order(cover).Named("ORDER")).Resolve(),
            icon = KitIcons.Get("UI/Designators/SmoothSurface", "UI/Designators/Mine"),
            action = () => Find.WindowStack.Add(new FloatMenu(((PitCover[])Enum.GetValues(typeof(PitCover))).Select(order => new FloatMenuOption((order == cover ? "PhobosPit_CoverNow".Translate(PitWords.Order(order).Named("ORDER")).Resolve() : PitWords.Order(order)), () => Order(order))).ToList())),
        };
        if (WorldComponent_PhobosPowerLines.Current is { } lines) yield return LineButtons.Plan(lines, Tile);
        // A belt from its loading place, and the pipe for its gas: from here as from a home.
        if (Belts.WorldBeltWorker.Kinds.FirstOrDefault() is { } belt && WorldComponent_PhobosWorldLines.Of(belt) is { } belts)
            yield return WorldLineButtons.Plan(belts, Tile, Build.Finished ? belts.PlanRefusal(Tile) : "PhobosPit_WorkPitFirst".Translate().Resolve());
        if (HasGas && Gas!.gasLine is { } pipe && WorldComponent_PhobosWorldLines.Of(pipe) is { } pipes) yield return WorldLineButtons.Plan(pipes, Tile, pipes.PlanRefusal(Tile));
        var giveUp = new Command_Action
        {
            defaultLabel = "PhobosPit_GiveUp".Translate(),
            defaultDesc = "PhobosPit_GiveUpDesc".Translate(Label.Named("PIT")).Resolve(),
            icon = KitIcons.Get("UI/Buttons/Abandon"),
            action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosPit_GiveUpConfirm".Translate(Label.Named("PIT"), PitWords.Tonnes(store + made + charred).Named("TONNES"), purse.Named("SILVER")) + (HasDredger ? "\n\n" + "PhobosPit_GiveUpDredger".Translate().Resolve() : ""), Destroy, destructive: true)),
        };
        // A fire does not end because nobody owns it: it is put out, or burns out, first.
        if (Burning) giveUp.Disable("PhobosPit_GiveUpBurning".Translate(PitWords.Days(FireLeft).Named("TIME")));
        yield return giveUp;
        if (!DebugSettings.ShowDevGizmos) yield break;
        foreach (Gizmo gizmo in DevGizmos()) yield return gizmo;
    }

    List<FloatMenuOption> HireMenu()
    {
        int most = Hireable;
        var menu = new List<FloatMenuOption>();
        foreach (int hands in new[] { 0, 2, 4, 8, 12 }.Where(count => count <= Kind.mostHired))
        {
            string label = (hands == 0 ? "PhobosPit_HireNone".Translate() : "PhobosPit_HireCount".Translate(hands.Named("COUNT"), (hands * Kind.payPerDay).ToString("0").Named("PAY"))).Resolve();
            if (hands == wanted) label += " " + "PhobosPit_HireNow".Translate().Resolve();
            if (hands > most) menu.Add(new FloatMenuOption(label + ": " + (most == 0 ? "PhobosPit_HireNobody".Translate(Kind.hireTiles.ToString("0").Named("TILES")) : "PhobosPit_HireFewer".Translate(most.Named("MOST"))).Resolve(), null));
            else menu.Add(new FloatMenuOption(label, () => Hire(hands)));
        }
        return menu;
    }

    List<FloatMenuOption> OutMenu()
    {
        var menu = new List<FloatMenuOption> { new("PhobosPit_OutAll".Translate(lodgers.Count.Named("COUNT")).Resolve(), () => SendOut(lodgers.ToList())) };
        menu.AddRange(lodgers.Select(pawn => new FloatMenuOption(pawn.LabelCap, () => SendOut(new[] { pawn }))));
        return menu;
    }

    // ---- Buttons of a caravan that stands here ----

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        if (!caravan.IsPlayerControlled) yield break;
        string? moving = CaravanTravel.Halted(caravan) ? null : "PhobosIndustry_PlaceMoving".Translate().Resolve();
        if (Site?.HandOverButton(caravan, this, KitIcons.Get("UI/Commands/LoadTransporter")) is { } give)
        {
            if (moving != null) give.Disable(moving);
            yield return give;
        }
        yield return Asked("PhobosPit_Load", "PhobosPit_LoadDesc".Translate(Fetched.Select(PitWords.Many).ToCommaListOr().Named("WHAT")), "UI/Designators/Haul", moving ?? (Fetched.All(good => Pieces(Lies(good), good) == 0) ? "PhobosPit_LoadNothing".Translate().Resolve() : null), () => LoadMenu(caravan));
        List<Pawn> people = CaravanHands.All(caravan).ToList();
        yield return Asked("PhobosPit_Stay", "PhobosPit_StayDesc".Translate(Label.Named("PIT")), "UI/Commands/Settle", moving ?? (people.Count == 0 ? "PhobosPit_StayNobody".Translate().Resolve() : null), () => StayMenu(caravan, people));
        float food = FoodOf(caravan);
        yield return Asked("PhobosPit_Food", "PhobosPit_FoodDesc".Translate(PitWords.FoodDays(this).ToString("0.#").Named("DAYS")), "UI/Buttons/Ingest", moving ?? (food <= 0f ? "PhobosPit_FoodNone".Translate().Resolve() : null), () => FoodMenu(caravan, food));
        int silver = SilverOf(caravan);
        yield return Asked("PhobosPit_Silver", "PhobosPit_SilverDesc".Translate(purse.Named("SILVER")), "UI/Commands/OfferGifts", moving ?? (silver == 0 && purse == 0 ? "PhobosPit_SilverNone".Translate().Resolve() : null), () => SilverMenu(caravan, silver));
        if (radio || Kind.radioCost.Count == 0) yield break;
        var set = new Command_Action
        {
            defaultLabel = "PhobosPit_Radio".Translate(),
            defaultDesc = "PhobosPit_RadioDesc".Translate(PitWords.Goods(Kind.radioCost).Named("COST")).Resolve(),
            icon = KitIcons.Get("Phobos/Radio/UI/Signal", "UI/Commands/CallAid"),
            action = () => SetUpRadio(caravan),
        };
        if ((moving ?? RadioRefusal(caravan)) is { } why) set.Disable(why);
        yield return set;
    }

    static Command_Action Asked(string label, TaggedString desc, string icon, string? refused, Func<List<FloatMenuOption>> menu)
    {
        var command = new Command_Action { defaultLabel = label.Translate(), defaultDesc = desc.Resolve(), icon = KitIcons.Get(icon), action = () => Find.WindowStack.Add(new FloatMenu(menu())) };
        if (refused != null) command.Disable(refused);
        return command;
    }

    /// <summary>What can lie here to be fetched: what the works make first, being worth more.</summary>
    IEnumerable<ThingDef> Fetched => new[] { HasGas ? Gas!.makes : null, HasPress ? Press!.makes : null, Kind.good }.OfType<ThingDef>();

    List<FloatMenuOption> LoadMenu(Caravan caravan) => Fetched.Where(good => Pieces(Lies(good), good) > 0).SelectMany(good => LoadMenu(caravan, good)).ToList();

    List<FloatMenuOption> LoadMenu(Caravan caravan, ThingDef good)
    {
        int all = Pieces(Lies(good), good), carries = Mathf.Clamp(Mathf.FloorToInt((caravan.MassCapacity - caravan.MassUsage) / good.BaseMass), 0, all);
        var menu = new List<FloatMenuOption>();
        FloatMenuOption Option(string label, int pieces) => new((HasPress ? good.LabelCap + ": " : "") + label, () => Load(caravan, good, pieces));
        if (carries > 0) menu.Add(Option("PhobosPit_LoadCarries".Translate(carries.Named("COUNT")).Resolve(), carries));
        else menu.Add(new FloatMenuOption("PhobosPit_LoadHeavy".Translate().Resolve(), null));
        // More than it carries leaves it standing still until something is left behind, so no more than that is offered.
        foreach (int pieces in new[] { 100, 250, 500, 1000, 2500 })
            if (pieces < carries) menu.Add(Option("PhobosPit_LoadCount".Translate(pieces.Named("COUNT")).Resolve(), pieces));
        return menu;
    }

    List<FloatMenuOption> StayMenu(Caravan caravan, List<Pawn> people)
    {
        var menu = new List<FloatMenuOption>();
        int can = people.Count(pawn => StayRefusal(caravan, pawn) == null);
        if (can > 1) menu.Add(new FloatMenuOption("PhobosPit_StayAll".Translate().Resolve(), () =>
        {
            // Asked again for each: the last of them may have to stay with the animals.
            foreach (Pawn pawn in people) Stay(caravan, pawn);
        }));
        foreach (Pawn pawn in people)
            menu.Add(StayRefusal(caravan, pawn) is { } why ? new FloatMenuOption(pawn.LabelShortCap + ": " + why, null)
                : new FloatMenuOption("PhobosPit_StayOne".Translate(pawn.LabelShortCap.Named("PERSON"), (Pace(pawn) * F.eachPerDay).ToString("0").Named("KILOGRAMS")).Resolve(), () => Stay(caravan, pawn)));
        return menu;
    }

    List<FloatMenuOption> FoodMenu(Caravan caravan, float food)
    {
        var menu = new List<FloatMenuOption> { new("PhobosPit_FoodAll".Translate(food.ToString("0.#").Named("FOOD")).Resolve(), () => LeaveFood(caravan, food)) };
        if (EatsPerDay is not (> 0f and float eat)) return menu;
        foreach (int days in new[] { 5, 15, 30, 60 })
            if (days * eat < food) menu.Add(new FloatMenuOption("PhobosPit_FoodDays".Translate(days.Named("DAYS"), (days * eat).ToString("0.#").Named("FOOD")).Resolve(), () => LeaveFood(caravan, days * eat)));
        return menu;
    }

    List<FloatMenuOption> SilverMenu(Caravan caravan, int silver)
    {
        var menu = new List<FloatMenuOption>();
        foreach (int sum in new[] { 100, 250, 500, 1000, 2500 })
            if (sum < silver) menu.Add(new FloatMenuOption("PhobosPit_SilverGive".Translate(sum.Named("SILVER")).Resolve(), () => LeaveSilver(caravan, sum)));
        if (silver > 0) menu.Add(new FloatMenuOption("PhobosPit_SilverGiveAll".Translate(silver.Named("SILVER")).Resolve(), () => LeaveSilver(caravan, silver)));
        if (purse > 0) menu.Add(new FloatMenuOption("PhobosPit_SilverTake".Translate(purse.Named("SILVER")).Resolve(), () => TakeSilver(caravan)));
        return menu;
    }

    // ---- For trying it ----

    IEnumerable<Gizmo> DevGizmos()
    {
        if (Site != null) yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = () => FinishStage() };
        yield return new Command_Action
        {
            defaultLabel = "DEV: A day goes by",
            action = () =>
            {
                (today, dredgedToday, coverToday, fightToday) = (0.0, 0.0, 0.0, 0.0);
                DoWork(Camped(), BuildingNow, 1.0, work: false);
                for (int hour = 0; hour < GenDate.HoursPerDay; hour++) WorksHour();
                Day();
            },
        };
        yield return new Command_Action { defaultLabel = "DEV: 100 silver, 50 food", action = () => (purse, larder) = (purse + 100, larder + 50f) };
        yield return new Command_Action { defaultLabel = "DEV: Fill the store", action = () => DevStore(Holds) };
        if (HasPress) yield return new Command_Action { defaultLabel = "DEV: Fill the works", action = DevMade };
        if (HasDredger) yield return new Command_Action { defaultLabel = "DEV: Teeth at 51%", action = () => DevTeeth(0.51) };
        if (HasDredger) yield return new Command_Action { defaultLabel = "DEV: Teeth at 1%", action = () => DevTeeth(0.01) };
        yield return new Command_Action { defaultLabel = "DEV: 10 t left in the ground", action = () => DevSeam(10_000) };
        if (!CanBurn) yield break;
        yield return new Command_Action { defaultLabel = "DEV: 70% bare", action = () => DevBare(0.7) };
        yield return new Command_Action { defaultLabel = "DEV: Weeks of heat", action = () => DevDry(FireFigures!.takes * 0.75) };
        yield return new Command_Action { defaultLabel = "DEV: Set it alight", action = () => { if (Bare < FireFigures!.leastBare) DevBare(0.7); Catch(PitFireCause.PowerLine); } };
    }
}
