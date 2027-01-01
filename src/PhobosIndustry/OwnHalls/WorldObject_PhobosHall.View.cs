using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.People;
using Phobos.Industry.Pits;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>A hall's mark, lines and buttons (D'thorga Industry 0.27.0). Each button asks and says; the hall decides.</summary>
public partial class WorldObject_PhobosHall
{
    Material? material; // not saved: made again from the picture
    PitPage? page; // not saved: worked out again each moment
    (int Tick, int Frame) pageAt = (-1, -1);

    public override Texture2D ExpandingIcon => (Build.Picture is { Length: > 0 } mark ? ContentFinder<Texture2D>.Get(mark, reportFailure: false) : null) ?? KitIcons.Get("UI/Commands/Settle");

    public override Color ExpandingIconColor => Color.white;

    public override Material Material => material ??= MaterialPool.MatFrom(ExpandingIcon, ShaderDatabase.WorldOverlayTransparentLit, Color.white, WorldMaterials.WorldObjectRenderQueue);

    /// <summary>Its page, kept for a moment, since a tab asks every frame.</summary>
    public PitPage Page
    {
        get
        {
            (int, int) now = (Find.TickManager.TicksGame / 60, Time.frameCount / 30);
            if (page != null && pageAt == now) return page;
            pageAt = now;
            return page = HallWords.Page(this);
        }
    }

    /// <summary>After an order, so that its page says so at once.</summary>
    void Said() => pageAt = (-1, -1);

    public override string GetInspectString()
    {
        var said = new List<string>();
        if (base.GetInspectString() is { Length: > 0 } text) said.Add(text);
        said.AddRange(HallWords.Lines(this));
        if (!Build.Finished) said.Add(BuildingLine);
        return string.Join("\n", said);
    }

    // ---- Orders, for its buttons and the Ledger's ----

    internal void AskGood() => Find.WindowStack.Add(new Dialog_PhobosHallGoods(this));

    internal void AskKeep()
    {
        var menu = new List<FloatMenuOption>();
        int each = Work?.Count ?? 1;
        foreach (int count in IsWorks ? new[] { 0, 100, 250, 500, 1000, 2500, 5000, 10000, 25000 } : new[] { 0, 5, 10, 25, 50, 100, 250, 500, 1000, 2500 })
        {
            if (count > 0 && count < each) continue;
            string label = count == 0 ? (sells ? "PhobosHall_KeepNone" : "PhobosHall_KeepAll").Translate().Resolve() : "PhobosHall_KeepCount".Translate(count.Named("COUNT")).Resolve();
            if (count == keep) label += " " + "PhobosPit_HireNow".Translate().Resolve();
            menu.Add(new FloatMenuOption(label, () => { KeepUpTo(count); Said(); }));
        }
        Find.WindowStack.Add(new FloatMenu(menu));
    }

    /// <summary>Whether it buys and sells, and where its silver goes: one button, one menu (0.28.0).</summary>
    internal void AskTrade()
    {
        static string Box(bool on, string key) => (on ? "PhobosHall_IsOn" : "PhobosHall_IsOff").Translate(key.Translate().Resolve().Named("WHAT")).Resolve();
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
        {
            new(Box(sells, "PhobosHall_Sell"), () => { Sell(!sells); Said(); }) { tooltip = "PhobosHall_SellDesc".Translate(TownTrade.Reach.ToString("0").Named("TILES")).Resolve() },
            new(Box(buys, "PhobosHall_Buy"), () => { Buy(!buys); Said(); }) { tooltip = "PhobosHall_BuyDesc".Translate(Hall.buyDays.Named("DAYS")).Resolve() },
            new("PhobosHall_KeepSilver".Translate((keepSilver < 0 ? "PhobosHall_KeepSilverAll".Translate() : "PhobosHall_Silver".Translate(keepSilver.Named("COUNT"))).Resolve().Named("NOW")).Resolve(), AskSilver)
                { tooltip = "PhobosHall_KeepSilverDesc".Translate().Resolve() },
        }));
    }

    void AskSilver()
    {
        var menu = new List<FloatMenuOption> { new("PhobosHall_KeepSilverAll".Translate().Resolve().CapitalizeFirst(), () => { KeepSilverUpTo(-1); Said(); }) };
        string? none = TownTrade.AccountNear(Tile) == null ? "PhobosHall_SilverNoAccount".Translate().Resolve() : null;
        foreach (int silver in new[] { 0, 100, 250, 500, 1000, 2500 })
            menu.Add(new FloatMenuOption("PhobosHall_KeepSilverOver".Translate(silver.Named("SILVER")).Resolve() + (none == null ? "" : ": " + none), none != null ? null : () => { KeepSilverUpTo(silver); Said(); }));
        Find.WindowStack.Add(new FloatMenu(menu));
    }

    internal void AskClose()
    {
        if (off || People.Hired == 0) Turn();
        else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosHall_CloseConfirm".Translate(Label.Named("HALL"), People.Hired.Named("COUNT")), Turn));
        void Turn()
        {
            Close(!off);
            Said();
        }
    }

    /// <summary>The orders that can be given from anywhere, as the Ledger shows them: a name, what it does and why it cannot be given, if it cannot.</summary>
    internal IEnumerable<(string Label, string Desc, string Icon, string? Refused, Action Act)> Orders()
    {
        // What a works makes is its plans'.
        if (!IsWorks) yield return ("PhobosHall_Good".Translate().Resolve(), "PhobosHall_GoodDesc".Translate().Resolve(), "UI/Designators/Claim", HallKind == null ? HallWords.Why(this, Rules.HallStop.Unknown) : null, AskGood);
        yield return ("PhobosHall_Keep".Translate().Resolve(), (sells ? "PhobosHall_KeepDescSells" : "PhobosHall_KeepDesc").Translate().Resolve(), "UI/Commands/Halt", Work == null ? HallWords.Why(this, IsWorks ? Rules.HallStop.Unknown : Rules.HallStop.NoGood) : null, AskKeep);
        yield return ("PhobosHall_Trade".Translate().Resolve(), "PhobosHall_TradeDesc".Translate().Resolve(), "UI/Commands/Trade", TownTrade.Refusal, AskTrade);
        if (InTown) yield return ("PhobosHall_Share".Translate().Resolve(), "PhobosHall_ShareDesc".Translate(TownName.Named("TOWN")).Resolve(), "UI/Commands/OfferGifts", OfferRefusal, AskShare);
        yield return ((IsWorks ? off ? "PhobosGreatWorks_Open" : "PhobosGreatWorks_Close" : off ? "PhobosHall_Open" : "PhobosHall_Close").Translate().Resolve(), (off ? "PhobosHall_OpenDesc" : "PhobosHall_CloseDesc").Translate().Resolve(), off ? "UI/Commands/ForceCaravanToDepart" : "UI/Commands/PauseCaravan", null, AskClose);
    }

    // ---- Buttons of its own ----

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        foreach ((string label, string desc, string icon, string? refused, Action act) in Orders())
        {
            var order = new Command_Action { defaultLabel = label, defaultDesc = desc, icon = KitIcons.Get(icon), action = act };
            if (refused != null) order.Disable(refused);
            yield return order;
        }
        yield return People.HireButton();
        yield return People.OutButton();
        if (WorldComponent_PhobosPowerLines.Current is { } lines) yield return LineButtons.Plan(lines, Tile);
        yield return DownButton();
        if (!DebugSettings.ShowDevGizmos) yield break;
        foreach (Gizmo dev in DevButtons()) yield return dev;
    }

    /// <summary>In a town: the town buys it, with its price said first (0.29.0).</summary>
    internal Command_Action SaleButton()
    {
        var sale = new Command_Action
        {
            defaultLabel = "PhobosHall_Sale".Translate(),
            defaultDesc = "PhobosHall_SaleDesc".Translate(TownName.Named("TOWN"), SalePrice.Named("SILVER")).Resolve(),
            icon = KitIcons.Get("UI/Commands/Trade"),
            action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosHall_SaleConfirm".Translate(Label.Named("HALL"), TownName.Named("TOWN"), SalePrice.Named("SILVER")), SellToTown, destructive: true)),
        };
        if (SaleRefusal() is { } why) sale.Disable(why);
        return sale;
    }

    internal Command_Action DownButton()
    {
        bool there = SomebodyThere;
        List<ThingDefCountClass> back = GivesBack();
        return new Command_Action
        {
            defaultLabel = (there ? "PhobosHall_Down" : "PhobosHall_Leave").Translate(),
            defaultDesc = there ? "PhobosHall_DownDesc".Translate(HallWords.Goods(back).Named("GOODS")).Resolve() : "PhobosHall_LeaveDesc".Translate().Resolve(),
            icon = there ? KitIcons.Get("UI/Designators/Deconstruct") : KitIcons.Get("UI/Buttons/Abandon"),
            action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(there ? "PhobosHall_DownConfirm".Translate(Label.Named("HALL"), HallWords.Goods(back).Named("GOODS"))
                : "PhobosHall_LeaveConfirm".Translate(Label.Named("HALL"), HallWords.Weight(store.Kilograms).Named("WEIGHT"), People.Purse.Named("SILVER")), TakeDown, destructive: true)),
        };
    }

    internal IEnumerable<Command_Action> DevButtons()
    {
        if (!Build.Finished) yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = () => FinishStage() };
        yield return new Command_Action { defaultLabel = "DEV: A day goes by", action = () => { Day(); Said(); } };
        yield return new Command_Action { defaultLabel = "DEV: 100 silver, 50 food", action = () => People.DevGive(100, 50f) };
        if (Work != null) yield return new Command_Action { defaultLabel = "DEV: Goods for 20 batches", action = () => { DevGoods(20); Said(); } };
        if (Design is { Components: > 0 }) yield return new Command_Action { defaultLabel = "DEV: A quadrum's wear", action = () => { DevWear(); Said(); } };
    }

    // ---- Buttons of a caravan that stands here ----

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        if (!caravan.IsPlayerControlled) yield break;
        string? moving = CaravanTravel.Halted(caravan) ? null : "PhobosIndustry_PlaceMoving".Translate().Resolve();
        if (Build.HandOverButton(caravan, this, KitIcons.Get("UI/Commands/LoadTransporter")) is { } give)
        {
            if (moving != null) give.Disable(moving);
            yield return give;
        }
        if (Places > 0)
        {
            List<ThingDef> brings = Work is { } work ? Brought(caravan, work).Select(static thing => thing.def).Distinct().ToList() : new List<ThingDef>();
            string? useless = Work == null ? "PhobosHall_BringNoGood".Translate().Resolve() : brings.Count == 0 ? "PhobosHall_BringNone".Translate(HallWords.Takes(Work).Named("GOODS")).Resolve() : brings.All(good => RoomFor(good) <= 0) ? "PhobosHall_BringFull".Translate().Resolve() : null;
            yield return SettledPeople.Asked("PhobosHall_Bring".Translate(), "PhobosHall_BringDesc".Translate().Resolve(), "UI/Commands/AddToCaravan", moving ?? useless, () => BringMenu(caravan, brings));
            yield return SettledPeople.Asked("PhobosPit_Load".Translate(), "PhobosHall_LoadDesc".Translate().Resolve(), "UI/Designators/Haul", moving ?? (store.Piles.Count == 0 ? "PhobosPit_LoadNothing".Translate().Resolve() : null), () => LoadMenu(caravan));
        }
        if (RefitButton(caravan, moving) is { } refit) yield return refit;
        foreach (Gizmo gizmo in People.CaravanButtons(caravan, moving)) yield return gizmo;
        if (radio || Hall.radioCost.Count == 0) yield break;
        var set = new Command_Action
        {
            defaultLabel = "PhobosPit_Radio".Translate(),
            defaultDesc = "PhobosHall_RadioDesc".Translate(HallWords.Goods(Hall.radioCost).Named("COST")).Resolve(),
            icon = KitIcons.Get("Phobos/Radio/UI/Signal", "UI/Commands/CallAid"),
            action = () => { SetUpRadio(caravan); Said(); },
        };
        if ((moving ?? RadioRefusal(caravan)) is { } why) set.Disable(why);
        yield return set;
    }

    List<FloatMenuOption> BringMenu(Caravan caravan, List<ThingDef> brings)
    {
        int Most(ThingDef good) => Math.Min(RoomFor(good), Brought(caravan, Work!).Where(thing => thing.def == good).Sum(static thing => thing.stackCount));
        var menu = new List<FloatMenuOption>();
        if (brings.Count(good => Most(good) > 0) > 1) menu.Add(new FloatMenuOption("PhobosHall_BringAll".Translate().Resolve(), () =>
        {
            foreach (ThingDef good in brings) Bring(caravan, good, Most(good));
            Said();
        }));
        foreach (ThingDef good in brings)
            menu.Add(Most(good) is > 0 and int most ? new FloatMenuOption(good.LabelCap + " (" + most + ")", () => HowMany("PhobosHall_BringCount", good.label, most, count => Bring(caravan, good, count)))
                : new FloatMenuOption(good.LabelCap + ": " + "PhobosHall_BringFull".Translate().Resolve(), null));
        return menu;
    }

    List<FloatMenuOption> LoadMenu(Caravan caravan)
    {
        float room = caravan.MassCapacity - caravan.MassUsage;
        int Carries(HallPile pile) => HallGoods.Mass(pile.good, pile.stuff) is > 0f and var each ? Mathf.Clamp(Mathf.FloorToInt(room / each), 0, pile.count) : pile.count;
        // What is made first, and what it is made from last.
        return store.Piles.OrderBy(pile => pile.stuff == null && Work?.Uses(pile.good) == true ? 1 : 0).ThenByDescending(static pile => pile.Worth)
            .Select(pile => Carries(pile) is > 0 and int most ? new FloatMenuOption(pile.Name.CapitalizeFirst() + " (" + pile.count + ")", () => HowMany("PhobosHall_LoadCount", pile.Name, most, count => Load(caravan, pile, count)))
                : new FloatMenuOption(pile.Name.CapitalizeFirst() + ": " + "PhobosPit_LoadHeavy".Translate().Resolve(), null)).ToList();
    }

    /// <summary>Asks how many on the game's own slider, all of them to begin with.</summary>
    void HowMany(string key, string what, int most, Action<int> act) => Find.WindowStack.Add(new Dialog_Slider(count => key.Translate(count.Named("COUNT"), what.Named("WHAT")).Resolve(), 1, most, count => { act(count); Said(); }, most));
}

/// <summary>A hall's page on the world map (D'thorga Industry 0.27.0). It only shows; the hall's buttons decide. Cost: nothing unless it is open.</summary>
public class WITab_PhobosHall : KitWorldTab
{
    public WITab_PhobosHall() => labelKey = "PhobosHall_Tab";

    protected WorldObject_PhobosHall? Hall => SelObject as WorldObject_PhobosHall;

    public override bool IsVisible => Hall != null;

    protected override float Width => WITab_PhobosPit.PageWidth;

    protected override float WantedHeight => Hall is { } hall ? WITab_PhobosPit.HeightOf(hall.Page, Width - KitTab.Margin * 2f) + KitTab.Margin * 2f : 0f;

    protected override void DrawTab(Rect rect)
    {
        if (Hall is { } hall) WITab_PhobosPit.Draw(rect, hall.Page);
    }
}

/// <summary>The same page for a works, under its own name (0.31.0).</summary>
public class WITab_PhobosWorks : WITab_PhobosHall
{
    public WITab_PhobosWorks() => labelKey = "PhobosGreatWorks_Tab";
}
