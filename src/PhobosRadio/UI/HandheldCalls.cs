using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using Phobos.Radio.Work;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The hand-held's Radio calls button (Radio 0.135.0; docs/development/radio-on-the-go.md): every call its colonist can make while they go on
/// working, each through a station their radio reaches (<see cref="RadioRoutes"/>), and each refused with its reason when it cannot be made
/// now. While a call is on, the button says which, and offers to hang up. Presentation only: the route and the call are the services'.
/// </summary>
public static class HandheldCalls
{
    public static Command_Action Button(Pawn pawn)
    {
        RadioCallOnTheGo? on = RadioCallsOnTheGo.Of(pawn);
        return new Command_Action
        {
            defaultLabel = "PhobosRadioGo_Button".Translate(),
            defaultDesc = on != null
                ? "PhobosRadioGo_ButtonDescOn".Translate(pawn.LabelShort.Named("PAWN"), on.Label.Named("CALL")).Resolve()
                    + (on.Waiting is { } waiting ? "\n\n" + waiting.CapitalizeFirst() : "")
                : "PhobosRadioGo_ButtonDesc".Translate(pawn.LabelShort.Named("PAWN")).Resolve(),
            icon = RadioTextures.RadioCalls,
            action = () => Find.WindowStack.Add(new FloatMenu(Options(pawn).ToList())),
        };
    }

    static IEnumerable<FloatMenuOption> Options(Pawn pawn)
    {
        if (RadioCallsOnTheGo.Of(pawn) is { } on)
        {
            if (on.Waiting is { } waiting) yield return new FloatMenuOption(waiting.CapitalizeFirst(), null);
            yield return new FloatMenuOption("PhobosRadioGo_HangUp".Translate(on.Label.Named("CALL")).Resolve(), () => RadioCallsOnTheGo.HangUp(pawn));
            yield break;
        }
        if (!pawn.Spawned || pawn.Map is not { } map) yield break;
        // Radio 0.141.0: through a vehicle's dual-band radio, a faction call and a broadcast go out from the colony it reaches.
        Map calling = RadioRoutes.CallMap(pawn) ?? map;
        bool any = false;
        var reached = new HashSet<Faction>();
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (faction.IsPlayer || RadioDiplomacy.RequestReach(calling, faction, pawn) is not { } best) continue;
            any = true;
            reached.Add(faction);
            yield return FactionOption(pawn, calling, faction, best);
        }
        // Radio 0.182.0 (SG14): a ship overhead that the colony knows of.
        foreach (PassingShip passing in OrbitShips.Over(map))
        {
            if (passing is TradeShip { WasAnnounced: false }) continue;
            any = true;
            PassingShip ship = passing;
            yield return OrbitShips.TradeRefusal(ship, pawn) is { } no ? new FloatMenuOption(HailShipMenu.Label(ship) + ": " + no, null)
                : Option(pawn, HailShipMenu.Label(ship), RadioCallNeeds.Ship, () => new HailShipOnTheGo { ship = ship });
        }
        if (RadioBroadcast.Live(calling) == null)
        {
            any = true;
            yield return Option(pawn, "PhobosRadioGo_MenuBroadcast".Translate().Resolve(), RadioCallNeeds.Broadcast, () => new BroadcastOnTheGo());
        }
        if (RadioContests.Current is { } run)
        {
            any = true;
            yield return Option(pawn, "PhobosRadioContest_Menu".Translate(run.Label.Named("CONTEST")).Resolve(), RadioCallNeeds.Contest, () => new ContestOnTheGo());
        }
        if (RadioExpeditions.Current is { } dx)
        {
            any = true;
            yield return Option(pawn, "PhobosRadioDx_Menu".Translate(dx.Call.Named("CALL"), dx.Place.Named("PLACE")).Resolve(), RadioCallNeeds.Expedition,
                () => new ExpeditionOnTheGo());
        }
        // Radio 0.230.0 (MC1): a rare station on the air, called until a band opens.
        if (RareStations.OnAir is { } rare)
        {
            any = true;
            yield return Option(pawn, RareStations.MenuLabel(rare), RadioCallNeeds.Rare, () => new RareStationOnTheGo());
        }
        foreach (var target in SendSstvMenu.Targets(pawn, map))
        {
            any = true;
            var to = target;
            yield return Option(pawn, to.Label, RadioCallNeeds.Sstv, () => SstvOnTheGo.To(map, to.Settlement, to.Friend));
        }
        if (!any) yield return new FloatMenuOption("PhobosRadioCall_MenuNone".Translate(), null);
        foreach (FloatMenuOption cannot in FactionCallText.Unreached(calling, pawn, reached)) yield return cannot;
    }

    /// <summary>
    /// A faction's line (Radio 0.250.1, MC11): the way the call would go out from the station that would carry it, which the line names, so its
    /// two halves can no longer name different stations. Where only a station the call cannot pass into reaches them, it says so, and what
    /// would let it.
    /// </summary>
    static FloatMenuOption FactionOption(Pawn pawn, Map calling, Faction faction, FactionDoctorLink best)
    {
        FactionDoctorLink? link = null;
        Thing? from = null;
        string? refused = RadioRoutes.OnTheGo(pawn, RadioCallNeeds.FactionCall, out Thing? carrier, (serving, able) =>
        {
            from = serving;
            link = RadioDiplomacy.RequestReachThrough(calling, faction, pawn, able);
            return link?.Our?.Thing;
        });
        if (refused != null) return new FloatMenuOption(FactionCallText.Call(best, calling.Tile) + ": " + refused, null);
        if (link == null && from != null && best.Our?.Thing is { } only)
            return new FloatMenuOption("PhobosRadioCall_MenuCannot".Translate(faction.Name.Named("FACTION"),
                RadioRoutes.NotThrough(from, only, RadioCallNeeds.FactionCall).Named("WHY")).Resolve(), null);
        Faction called = faction;
        return Ready(pawn, FactionCallText.Call(link ?? best, calling.Tile), carrier, () => new FactionCallOnTheGo { faction = called });
    }

    static FloatMenuOption Option(Pawn pawn, string label, CallNeeds needs, System.Func<RadioCallOnTheGo> make) =>
        RadioRoutes.OnTheGo(pawn, needs, out Thing? carrier) is { } refused ? new FloatMenuOption(label + ": " + refused, null) : Ready(pawn, label, carrier, make);

    /// <summary>A call the route lets through: its label, then the station carrying it.</summary>
    static FloatMenuOption Ready(Pawn pawn, string label, Thing? carrier, System.Func<RadioCallOnTheGo> make)
    {
        string station = carrier?.LabelShort ?? "?";
        string through = carrier != null && carrier.Map != pawn.Map
            ? "PhobosRadioGo_ThroughHome".Translate(station.Named("STATION"), carrier.Map.Parent.LabelCap.Named("HOME")).Resolve()
            : "PhobosRadioGo_Through".Translate(station.Named("STATION")).Resolve();
        return new FloatMenuOption(label + " " + through, () => RadioCallsOnTheGo.Order(pawn, make()));
    }
}
