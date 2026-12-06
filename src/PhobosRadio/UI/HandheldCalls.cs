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
        // Radio 0.252.0 (MC7): a few short lines, each opening a second menu; the faction search runs only when its line is chosen.
        yield return CallMenus.Opens("Factions", "PhobosRadioCalls_Factions".Translate(CallMenus.InReach(calling, pawn).Named("COUNT")).Resolve(),
            RadioTextures.RadioCalls, () => Factions(pawn, calling));
        List<FloatMenuOption> onAir = OnAir(pawn);
        yield return CallMenus.Group("OnAir", "PhobosRadioCalls_OnAir".Translate(onAir.Count.Named("COUNT")).Resolve(), RadioTextures.CallsOnAir, onAir,
            "PhobosRadioCalls_OnAirNone".Translate().Resolve());
        List<FloatMenuOption> ships = Ships(pawn, map);
        yield return CallMenus.Group("Ships", "PhobosRadioCalls_Ships".Translate(ships.Count.Named("COUNT")).Resolve(), RadioTextures.CallsShips, ships,
            "PhobosRadioCalls_ShipsNone".Translate().Resolve());
        var pictures = new List<FloatMenuOption>();
        foreach (var target in SendSstvMenu.Targets(pawn, map))
        {
            var to = target;
            pictures.Add(Option(pawn, to.Label, RadioCallNeeds.Sstv, () => SstvOnTheGo.To(map, to.Settlement, to.Friend)));
        }
        yield return CallMenus.Group("Pictures", "PhobosRadioCalls_Pictures".Translate(pictures.Count.Named("COUNT")).Resolve(), RadioTextures.CallsPictures,
            pictures, "PhobosRadioCalls_PicturesNone".Translate().Resolve());
        string broadcast = "PhobosRadioGo_MenuBroadcast".Translate().Resolve();
        yield return RadioBroadcast.Live(calling) != null
            ? CallMenus.Greyed(broadcast, "PhobosRadioCalls_AlreadyOnAir".Translate().Resolve(), RadioTextures.CallsBroadcast)
            : Option(pawn, broadcast, RadioCallNeeds.Broadcast, () => new BroadcastOnTheGo(), RadioTextures.CallsBroadcast);
    }

    /// <summary>"Call a faction...": every faction in reach, then those out of reach folded into one line (MC10), each with its reason.</summary>
    static List<FloatMenuOption> Factions(Pawn pawn, Map calling)
    {
        var lines = new List<CallMenus.FactionLine>();
        var unreached = new List<FloatMenuOption>();
        var reached = new HashSet<Faction>();
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
        {
            if (faction.IsPlayer || RadioDiplomacy.RequestReach(calling, faction, pawn) is not { } best) continue;
            reached.Add(faction);
            if (FactionOption(pawn, calling, faction, best) is { } line) lines.Add(line);
            else unreached.Add(NotThrough(pawn, calling, faction, best));
        }
        unreached.AddRange(FactionCallText.Unreached(calling, pawn, reached));
        return CallMenus.Factions(lines, unreached);
    }

    /// <summary>What is on the air for a few hours or days: the contest, the DX expedition, the rare station.</summary>
    static List<FloatMenuOption> OnAir(Pawn pawn)
    {
        var options = new List<FloatMenuOption>();
        // Radio 0.230.0 (MC1): a rare station on the air, called until a band opens; first, as it lasts the shortest.
        if (RareStations.OnAir is { } rare)
            options.Add(Option(pawn, RareStations.MenuLabel(rare), RadioCallNeeds.Rare, () => new RareStationOnTheGo(), RadioTextures.CallRareStation));
        if (RadioExpeditions.Current is { } dx)
            options.Add(Option(pawn, "PhobosRadioDx_Menu".Translate(dx.Call.Named("CALL"), dx.Place.Named("PLACE")).Resolve(), RadioCallNeeds.Expedition,
                () => new ExpeditionOnTheGo()));
        if (RadioContests.Current is { } run)
            options.Add(Option(pawn, "PhobosRadioContest_Menu".Translate(run.Label.Named("CONTEST")).Resolve(), RadioCallNeeds.Contest, () => new ContestOnTheGo()));
        return options;
    }

    /// <summary>Radio 0.182.0 (SG14): every ship overhead that the colony knows of.</summary>
    static List<FloatMenuOption> Ships(Pawn pawn, Map map)
    {
        var options = new List<FloatMenuOption>();
        foreach (PassingShip passing in OrbitShips.Over(map))
        {
            if (passing is TradeShip { WasAnnounced: false }) continue;
            PassingShip ship = passing;
            options.Add(OrbitShips.TradeRefusal(ship, pawn) is { } no ? new FloatMenuOption(HailShipMenu.Label(ship) + ": " + no, null)
                : Option(pawn, HailShipMenu.Label(ship), RadioCallNeeds.Ship, () => new HailShipOnTheGo { ship = ship }));
        }
        return options;
    }

    /// <summary>
    /// A faction's line (Radio 0.250.1, MC11): the way the call would go out from the station that would carry it, named in its tooltip since
    /// Radio 0.252.0 (MC9). Null where no station the call can pass into reaches them (<see cref="NotThrough"/> says why).
    /// </summary>
    static CallMenus.FactionLine? FactionOption(Pawn pawn, Map calling, Faction faction, FactionDoctorLink best)
    {
        FactionDoctorLink? link = null;
        string? refused = RadioRoutes.OnTheGo(pawn, RadioCallNeeds.FactionCall, out Thing? carrier, (serving, able) =>
        {
            link = RadioDiplomacy.RequestReachThrough(calling, faction, pawn, able);
            return link?.Our?.Thing;
        });
        if (refused != null) return new CallMenus.FactionLine(best, CallMenus.FactionOption(best, calling.Tile, null, null, refused));
        if (link == null && best.Our?.Thing != null) return null;
        Faction called = faction;
        FactionDoctorLink used = link ?? best;
        return new CallMenus.FactionLine(used, CallMenus.FactionOption(used, calling.Tile, Through(pawn, carrier),
            () => RadioCallsOnTheGo.Order(pawn, new FactionCallOnTheGo { faction = called }), null));
    }

    /// <summary>A faction only a station the call cannot pass into reaches: out of reach for this colonist, saying why and what would let it.</summary>
    static FloatMenuOption NotThrough(Pawn pawn, Map calling, Faction faction, FactionDoctorLink best)
    {
        Thing from = RadioNet.For(calling).ServedBy(pawn) ?? RemoteReach.StationOf(pawn) ?? best.Our!.Thing;
        return new FloatMenuOption("PhobosRadioCall_MenuCannot".Translate(faction.Name.Named("FACTION"),
            RadioRoutes.NotThrough(from, best.Our!.Thing, RadioCallNeeds.FactionCall).Named("WHY")).Resolve(), null);
    }

    static FloatMenuOption Option(Pawn pawn, string label, CallNeeds needs, System.Func<RadioCallOnTheGo> make, UnityEngine.Texture2D? icon = null)
    {
        if (RadioRoutes.OnTheGo(pawn, needs, out Thing? carrier) is { } refused) return CallMenus.Greyed(label, refused, icon);
        string text = label + " " + Through(pawn, carrier);
        System.Action act = () => RadioCallsOnTheGo.Order(pawn, make());
        return icon == null ? new FloatMenuOption(text, act) : new FloatMenuOption(text, act, icon, UnityEngine.Color.white);
    }

    /// <summary>The station carrying a call: "(through the HF station)", or the home it is at.</summary>
    static string Through(Pawn pawn, Thing? carrier)
    {
        string station = carrier?.LabelShort ?? "?";
        return carrier != null && carrier.Map != pawn.Map
            ? "PhobosRadioGo_ThroughHome".Translate(station.Named("STATION"), carrier.Map.Parent.LabelCap.Named("HOME")).Resolve()
            : "PhobosRadioGo_Through".Translate(station.Named("STATION")).Resolve();
    }
}
