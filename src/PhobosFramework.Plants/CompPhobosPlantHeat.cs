using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>One of a plant's joins to a heat main, and what the last look's sum did for it (Framework 0.1027.0). Worked out at each look, never saved.</summary>
public sealed class HeatPort
{
    public readonly PlantPort Port;
    /// <summary>Whether its grade's pipe touches the plant, and whether anybody on it asked for heat from this fire.</summary>
    public bool Joined, Wanted;
    /// <summary>Kilowatts it could give and gave, and asked for and got.</summary>
    public double Offers, Gave, Asks, Got;
    /// <summary>Since when it has got less than half of what it asked for, game ticks, or -1.</summary>
    public int ShortSince = -1;

    public HeatPort(PlantPort port) => Port = port;

    bool AsksAny => Asks > 0;
    /// <summary>Its main has heat, or soon will, and it needs none now.</summary>
    public bool Ready;

    /// <summary>What it does now, for the plant's window.</summary>
    public (string words, Color colour) Words() =>
        !Joined ? ("PhobosHeat_PortUnjoined".Translate().Resolve(), PhobosWidgets.Off)
        : Port.spare ? Got > 0 ? ("PhobosHeat_PortSheds".Translate(PlantHeatWords.Kilowatts(Got).Named("GOT")).Resolve(), PhobosWidgets.Good) : ("PhobosHeat_PortNoneSpare".Translate().Resolve(), PhobosWidgets.Off)
        : Got > 0 && AsksAny ? ("PhobosHeat_PortTakes".Translate(PlantHeatWords.Kilowatts(Got).Named("GOT"), PlantHeatWords.Kilowatts(Asks).Named("ASKED")).Resolve(),
            Got < Asks / 2 ? PhobosWidgets.Caution : PhobosWidgets.Good)
        : AsksAny ? ("PhobosHeat_PortNone".Translate(PlantHeatWords.Kilowatts(Asks).Named("ASKED")).Resolve(), PhobosWidgets.Caution)
        : Offers > 0 ? ("PhobosHeat_PortGives".Translate(PlantHeatWords.Kilowatts(Gave).Named("GAVE"), PlantHeatWords.Kilowatts(Offers).Named("OFFERS")).Resolve(), Gave > 0 ? PhobosWidgets.Good : Color.white)
        : Ready ? ("PhobosHeat_PortReady".Translate().Resolve(), PhobosWidgets.Good)
        : ("PhobosHeat_PortNothing".Translate().Resolve(), PhobosWidgets.Off);

    public string Tip() => (Joined ? "PhobosHeat_PortTip".Translate(Port.heat!.label.Named("GRADE"), GenText.ToStringTemperature((float)Port.heat!.celsius, "F0").Named("HEAT"))
        : "PhobosHeat_PortUnjoinedTip".Translate(Port.heat!.label.Named("GRADE"))).Resolve();
}

/// <summary>A plant on the heat mains (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM102 to HM111): what it offers and asks, and what it got.</summary>
public partial class CompPhobosPlant
{
    [Unsaved]
    List<HeatPort>? heatPorts;
    int heatRank; // 0: nobody has chosen, and it is as its kind is written

    ThingWithComps IPipeJoint.Building => parent;
    CompPhobosPlant? IPipeJoint.Plant => this;

    /// <summary>Its joins to heat mains, one for each.</summary>
    public IReadOnlyList<HeatPort> HeatPorts
    {
        get
        {
            // The open ports are the plant's own list, made anew when an upgrade opens one: so is this.
            if (heatPorts == null || heatPorts.Count != Ports.Count(port => port.heat != null)) heatPorts = Ports.Where(port => port.heat != null).Select(port => new HeatPort(port)).ToList();
            return heatPorts;
        }
    }

    /// <summary>Who is served first when a main is short: 3 first, 1 last. The player's, and saved.</summary>
    public int HeatRank
    {
        get => heatRank == 0 ? Props.heatRank : heatRank;
        set => heatRank = Math.Clamp(value, HeatTaker.LastRank, HeatTaker.FirstRank);
    }

    /// <summary>What a heat main took at the last look of the heat it loses, watts, which its room does not get (HM109). Not saved.</summary>
    [Unsaved]
    public double MainSpareWatts;

    /// <summary>Whether a port gives heat from a fire lit for it: a works boiler's.</summary>
    public bool FiredMain(PlantPort port) => port.main != "" && Run is { } plant && plant.Spec.Device(port.main) is var device and >= 0 && plant.Fired(device);

    /// <summary>The kilowatts of its waste a port can give a grade now.</summary>
    internal double WasteOffer(PlantPort port, PhobosHeatGradeDef grade) =>
        Run is not { } plant ? 0 : HeatMainRule.Waste(plant.Plant.Vessels[plant.Spec.Vessel(port.vessel)].Kelvin, grade.Kelvin, port.ofLosses, LostWatts, LineSpareWatts);

    /// <summary>The kilowatts a store kept hot asks of a grade now.</summary>
    internal double StoreAsks(PlantPort port, PhobosHeatGradeDef grade) =>
        Run is { } plant && parent.GetComp<CompPhobosHeatedStore>() is { } store ? store.AsksSteam(plant.Spec.Vessel(port.vessel), grade.Kelvin) : 0;

    HeatPort? StateOf(PlantPort port)
    {
        foreach (HeatPort each in HeatPorts)
        {
            if (each.Port == port) return each;
        }
        return null;
    }

    /// <summary>A look at the mains begins: nothing is joined until it is met.</summary>
    internal void BeginHeat()
    {
        MainSpareWatts = 0;
        foreach (HeatPort port in HeatPorts)
        {
            port.Joined = port.Wanted = port.Ready = false;
            port.Offers = port.Gave = port.Asks = port.Got = 0;
        }
    }

    internal void GaveHeat(PlantPort port, double offers, double gave, bool wanted, double seconds)
    {
        if (Run is not { } plant || StateOf(port) is not { } state) return;
        (state.Joined, state.Offers, state.Gave, state.Wanted) = (true, offers, gave, wanted);
        if (port.main != "") return;
        MainSpareWatts += gave * 1000;
        plant.GaveWaste(gave * seconds / 3600);
    }

    internal void TookHeat(PlantPort port, bool there, double asks, double got, double seconds)
    {
        if (Run is not { } plant || StateOf(port) is not { } state) return;
        (state.Joined, state.Ready, state.Asks, state.Got) = (true, there, asks, got);
        // A tower waits for nothing, and a turbine makes electricity of whatever share it gets.
        if (asks <= 0 || got >= asks / 2 || port.spare || plant.Turbine >= 0) state.ShortSince = -1;
        else if (state.ShortSince < 0) state.ShortSince = Find.TickManager.TicksGame;
        if (port.main != "") return;
        plant.TookForStore(got * seconds / 3600);
        StoreHears(port, there, asks, got);
    }

    /// <summary>A store kept hot learns what its main has for it, and what share of its asking it got.</summary>
    internal void StoreHears(PlantPort port, bool there, double asks, double got)
    {
        if (port.main == "" && Run is { } plant && parent.GetComp<CompPhobosHeatedStore>() is { } store)
            store.TakesSteam(plant.Spec.Vessel(port.vessel), there, asks <= 0 ? 0 : got / asks, port.heat!.Kelvin);
    }

    /// <summary>The look at the mains is over: each Main device is told once what it gave and took on every main it is on.</summary>
    internal void EndHeat(double seconds)
    {
        if (Run is not { } plant) return;
        for (int d = 0; d < plant.Spec.devices.Count; d++)
        {
            if (plant.Spec.devices[d].kind != ProcessDeviceKind.Main) continue;
            double kilowatts = 0;
            bool asked = false;
            foreach (HeatPort port in HeatPorts)
            {
                if (port.Port.main != plant.Spec.devices[d].key) continue;
                kilowatts += port.Gave - port.Got;
                asked |= port.Wanted;
            }
            plant.SettleHeat(d, kilowatts, asked, seconds);
        }
    }

    /// <summary>A plant that works on a main's heat and has gone short of it for an hour. A store with a heater of its own only draws more power.</summary>
    string? HeatTrouble()
    {
        foreach (HeatPort port in HeatPorts)
        {
            if (port.Port.main == "" || port.ShortSince < 0 || Find.TickManager.TicksGame - port.ShortSince < GenDate.TicksPerHour) continue;
            if (Seen.Wants("framework.heat-short", parent, "plant")) Seen.Note("framework.heat-short", parent, parent.def.defName, "plant");
            return "PhobosHeat_PlantShort".Translate(port.Port.heat!.label.Named("GRADE")).Resolve();
        }
        return null;
    }

    void ExposeHeat() => Scribe_Values.Look(ref heatRank, "PhobosPlant_heatRank");
}

/// <summary>What the heat mains say, in the player's words (Framework 0.1027.0).</summary>
public static class PlantHeatWords
{
    /// <summary>A plant's joins to heat mains, in its window: a line for each, with its grade's colour.</summary>
    public static void DrawPorts(ref float y, float width, IReadOnlyList<HeatPort> ports)
    {
        foreach (HeatPort port in ports)
        {
            PhobosHeatGradeDef grade = port.Port.heat!;
            var row = new Rect(8f, y, width - 14f, 22f);
            Widgets.DrawBoxSolid(new Rect(row.x, row.y + 6f, 10f, 10f), grade.colour);
            (string figure, Color colour) = port.Words();
            float wide;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, colour))
            {
                wide = Text.CalcSize(figure).x + 2f;
                Widgets.Label(new Rect(row.xMax - wide, row.y, wide, row.height), figure);
            }
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(row.x + 16f, row.y, row.width - wide - 24f, row.height), grade.LabelCap.ToString().Truncate(row.width - wide - 24f));
            TooltipHandler.TipRegion(row, port.Tip());
            y += 24f;
        }
    }

    /// <summary>The ranks a player may choose from, first to last.</summary>
    public static readonly int[] Ranks = { HeatTaker.FirstRank, HeatTaker.UsualRank, HeatTaker.LastRank };

    /// <summary>A figure of heat: "1.4 kW", with two places while it is small.</summary>
    public static string Kilowatts(double kilowatts) => "PhobosPlant_Kilowatts".Translate(kilowatts.ToString(kilowatts is > 0 and < 1 ? "0.00" : "0.0").Named("VALUE")).Resolve();

    public static string Rank(int rank) => (rank switch
    {
        >= HeatTaker.FirstRank => "PhobosHeat_RankFirst".Translate(),
        <= HeatTaker.LastRank => "PhobosHeat_RankLast".Translate(),
        _ => "PhobosHeat_RankUsual".Translate(),
    }).Resolve();

    /// <summary>The button that says and changes who is served first.</summary>
    public static string Served(int rank) => "PhobosHeat_ServedButton".Translate(Rank(rank).Named("RANK")).Resolve();
}
