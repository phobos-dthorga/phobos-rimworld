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
            if (faction.IsPlayer || RadioDiplomacy.RequestReach(calling, faction, pawn) is not { } link) continue;
            any = true;
            reached.Add(faction);
            string label = FactionCallText.Call(link, calling.Tile);
            Faction called = faction;
            yield return Option(pawn, label, RadioCallNeeds.FactionCall, () => new FactionCallOnTheGo { faction = called });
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

    static FloatMenuOption Option(Pawn pawn, string label, CallNeeds needs, System.Func<RadioCallOnTheGo> make)
    {
        if (RadioRoutes.OnTheGo(pawn, needs, out Thing? carrier) is { } refused) return new FloatMenuOption(label + ": " + refused, null);
        string station = carrier?.LabelShort ?? "?";
        string through = carrier != null && carrier.Map != pawn.Map
            ? "PhobosRadioGo_ThroughHome".Translate(station.Named("STATION"), carrier.Map.Parent.LabelCap.Named("HOME")).Resolve()
            : "PhobosRadioGo_Through".Translate(station.Named("STATION")).Resolve();
        return new FloatMenuOption(label + " " + through, () => RadioCallsOnTheGo.Order(pawn, make()));
    }
}
