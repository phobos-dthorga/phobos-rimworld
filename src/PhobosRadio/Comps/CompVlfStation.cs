using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A VLF transmitter (Radio 0.496.0; docs/development/submarine-signals.md, VL7 to VL12): it sends the colony's VLF timetable (<see cref="VlfTimetable"/>),
/// one way, to every receiver of the colony's in reach. What is sent, when and who hears it is the timetable's; the station keeps its own arrays, their
/// ice and its fill traffic (Radio 0.497.0).
/// <para>Cost: at its rare tick, one power figure set; once a game hour, for a station with heaters, the map's temperature, rain and snow read and one
/// sum for each array, and one look at the flare. Its reach is the link-budget service's, kept by the figures it sends with.</para>
/// </summary>
public class CompVlfStation : ThingComp, ISendingHeat
{
    public CompProperties_VlfStation Props => (CompProperties_VlfStation)props;

    /// <summary>Its power comp, found again at spawn: not saved.</summary>
    CompPowerTrader? power;
    /// <summary>The ice on each array, mm (saved).</summary>
    List<float> iceMm = new();
    /// <summary>The array being heated clear, -1 for none (saved).</summary>
    int heating = -1;
    /// <summary>Whether it keeps sending filler with nothing to say (saved; on at first, the owner's card).</summary>
    bool fill = true;
    /// <summary>The game tick of its next hourly look: worked out again after a load, not saved.</summary>
    int nextHour = -1;
    /// <summary>Whether this flare is already in its log: worked out again after a load, not saved (a load during a flare logs it once more).</summary>
    bool flareLogged;

    static IcingFigures Ice => IcingFigures.Standard;

    /// <summary>How many of its arrays send now: not iced past use, and not being heated.</summary>
    public int ArraysInUse
    {
        get
        {
            if (!Props.Ices) return Props.arrays;
            int use = 0;
            for (int i = 0; i < Props.arrays; i++)
                if (i != heating && !IcingRule.OutOfUse(Ice, IceOn(i))) use++;
            return use;
        }
    }

    /// <summary>Its own heat, or null for one without (a cache of its own comp, not saved).</summary>
    CompSendingHeat? heat;

    /// <summary>What it radiates now, in watts: each array in use its share, and less while it is too hot (Radio 0.559.0; <see cref="CompSendingHeat"/>).</summary>
    public double RadiatedWatts => (double)Props.radiatedWatts * ArraysInUse / Props.arrays * CompSendingHeat.PowerShareOf(heat);

    /// <summary>Whether its transmitter is keyed: filler between messages, or traffic waiting. Otherwise it stands by.</summary>
    bool Keyed => fill || VlfTimetable.Items.Count > 0;

    float ISendingHeat.SentShare => Keyed && OnAir ? (float)(RadiatedWatts / Props.radiatedWatts) : 0f;

    /// <summary>Its reach is kept by the figures it sends with, so only its draw needs setting.</summary>
    void ISendingHeat.SendingPowerChanged() => SetDraw();

    /// <summary>Whether it keeps sending filler between messages.</summary>
    public bool Fill => fill;

    float IceOn(int array) => array < iceMm.Count ? iceMm[array] : 0f;

    /// <summary>
    /// Whether it can send now: it works (powered, or cut only by the game's flare, which never stops VLF), switched on, not broken down, not tripped by a
    /// pulse, and with an array in use.
    /// </summary>
    public bool OnAir => parent.Spawned && parent.Faction is { IsPlayer: true } && RadioFlare.Works(parent) && ArraysInUse > 0 && AerialBlocked == 0;

    /// <summary>Why it cannot send now, in words; null when it can.</summary>
    public string? OffAirReason()
    {
        if (OnAir) return null;
        if (parent.TryGetComp<CompBreakdownable>() is { BrokenDown: true }) return "PhobosVlf_OffBroken".Translate();
        if (parent.TryGetComp<CompFlickable>() is { SwitchIsOn: false }) return "PhobosVlf_OffSwitched".Translate();
        if (RadioFlare.Works(parent) && AerialBlocked > 0)
            return !Props.HasTowers ? "PhobosVlf_OffAerial".Translate(AerialBlocked.Named("COUNT"), aerialCells.Count.Named("TOTAL"))
                : towersMissing ? "PhobosVlf_OffNoTowers".Translate(Props.towers!.label.Named("TOWERS"))
                : "PhobosVlf_OffTowersRoofed".Translate(AerialBlocked.Named("COUNT"), aerialCells.Count.Named("TOTAL"));
        if (RadioFlare.Works(parent) && ArraysInUse == 0) return "PhobosVlf_OffIce".Translate();
        return "PhobosVlf_OffPower".Translate();
    }

    // ---- Its aerial field (fault-read 16 Dec 2026, F8) ----
    // Until then only the hut took cells: colonists walked through the towers, walls went up under them, and a station built indoors radiated in full.
    // The field stays where the picture draws it, behind the hut, and is not a footprint, so a save keeps its stations as they stood; it must lie open.
    // The halls of Radio 0.514.0 have towers of their own north of them (the owner's card vlf-tower-passing): off the air until those stand there, and
    // while a roof covers them; the game keeps other buildings off the towers' footprint.

    /// <summary>The field's cells, found again at spawn: not saved.</summary>
    List<IntVec3> aerialCells = new();
    int aerialBlocked, aerialLookedAt = int.MinValue;
    /// <summary>Whether its own towers were missing at the last look: worked out again, not saved.</summary>
    bool towersMissing;

    /// <summary>How long a look at the field stands, in ticks: a rare tick, as walls and roofs go up no faster.</summary>
    const int AerialLookTicks = 250;

    /// <summary>
    /// How many of the field's cells are built on (any building standing in the cell) or roofed over now; 0 when the field is open. For a hall with
    /// towers of its own: every cell while they are missing, else the cells roofed over. Cost: at most one look every 250 ticks, over 96 cells at most
    /// (the old great station's field, 6 by 16), and for towers of its own a look at the things in one cell first.
    /// </summary>
    public int AerialBlocked
    {
        get
        {
            if (aerialCells.Count == 0 || parent.Map is not { } map) return 0;
            int now = Find.TickManager.TicksGame;
            if (now >= aerialLookedAt && now - aerialLookedAt < AerialLookTicks) return aerialBlocked;
            aerialLookedAt = now;
            int blocked = 0;
            towersMissing = Props.HasTowers && VlfTowers.StandingFor(parent, Props) == null;
            if (towersMissing) blocked = aerialCells.Count;
            else
                foreach (IntVec3 cell in aerialCells)
                    if (!cell.InBounds(map) || cell.Roofed(map) || !Props.HasTowers && cell.GetEdifice(map) != null) blocked++;
            string ground = !Props.HasTowers ? "field" : towersMissing ? "no-towers" : "towers";
            if (blocked > 0 && Seen.Wants("radio.vlf-aerial", parent, ground))
                Seen.Note("radio.vlf-aerial", parent, blocked + " of " + aerialCells.Count + " cells", ground);
            return aerialBlocked = blocked;
        }
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (aerialCells.Count > 0 && parent.Map is { } map) GenDraw.DrawFieldEdges(aerialCells.FindAll(cell => cell.InBounds(map)));
    }

    /// <summary>Sets whether it sends filler between messages (the station's button).</summary>
    public void SetFill(bool on)
    {
        fill = on;
        SetDraw();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        heat = parent.GetComp<CompSendingHeat>();
        while (iceMm.Count < Props.arrays) iceMm.Add(0f);
        if (heating >= Props.arrays) heating = -1;
        aerialCells = Props.AerialCells(parent.OccupiedRect());
        aerialLookedAt = int.MinValue;
        VlfStations.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        VlfStations.Remove(this);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref iceMm, "PhobosVlf_IceMm", LookMode.Value);
        Scribe_Values.Look(ref heating, "PhobosVlf_Heating", -1);
        Scribe_Values.Look(ref fill, "PhobosVlf_Fill", true);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) iceMm ??= new List<float>();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned) return;
        // The game sets a machine's draw again whenever its net changes, so the station's own draw is put on top here, as the jammer's is.
        SetDraw();
        int now = Find.TickManager.TicksGame;
        if (now < nextHour) return;
        nextHour = now + GenDate.TicksPerHour;
        if (Props.Ices) Hourly();
        LogFlare();
    }

    /// <summary>Its draw: all of it while it sends filler or has traffic waiting, less while it is too hot to send at full power, its standby share otherwise;
    /// and its heaters on top while one works.</summary>
    void SetDraw()
    {
        if (power is not { PowerOn: true }) return;
        bool full = Keyed;
        float draw = power.Props.PowerConsumption * (full ? Mathf.Lerp(Props.standbyShare, 1f, CompSendingHeat.PowerShareOf(heat)) : Props.standbyShare) + (heating >= 0 ? Props.deIceWatts : 0f);
        if (power.PowerOutput != -draw) power.PowerOutput = -draw;
        if (!full && Seen.Wants("radio.vlf-standby", parent)) Seen.Note("radio.vlf-standby", parent, parent.LabelShort);
    }

    /// <summary>Once a game hour: ice builds or melts on each array by the map's own weather; one iced array at a time is heated clear while it has power.</summary>
    void Hourly()
    {
        Map map = parent.Map;
        float temp = map.mapTemperature.OutdoorTemp, rain = map.weatherManager.RainRate, snow = map.weatherManager.SnowRate;
        bool heats = heating >= 0 && power is { PowerOn: true };
        for (int i = 0; i < Props.arrays; i++)
            iceMm[i] = (float)IcingRule.Step(Ice, iceMm[i], temp, rain, snow, heats && i == heating);
        if (heating >= 0 && iceMm[heating] <= 0f)
        {
            Messages.Message("PhobosVlf_Cleared".Translate(parent.LabelCap.Named("STATION"), (heating + 1).Named("NUMBER")), parent, MessageTypeDefOf.NeutralEvent, historical: false);
            if (Seen.Wants("radio.vlf-ice", parent, "cleared")) Seen.Note("radio.vlf-ice", parent, parent.LabelShort, "cleared");
            heating = -1;
        }
        if (heating >= 0) return;
        int worst = -1;
        for (int i = 0; i < Props.arrays; i++)
            if (IcingRule.OutOfUse(Ice, iceMm[i]) && (worst < 0 || iceMm[i] > iceMm[worst])) worst = i;
        if (worst < 0) return;
        heating = worst;
        SetDraw();
        int left = ArraysInUse;
        Messages.Message("PhobosVlf_HeatingStarts".Translate(parent.LabelCap.Named("STATION"), (worst + 1).Named("NUMBER"), left.Named("LEFT"), Props.arrays.Named("COUNT"),
            IcingRule.HoursToShed(Ice, iceMm[worst]).Named("HOURS")), parent, MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("radio.vlf-ice", parent, "heating"))
            Seen.Note("radio.vlf-ice", parent, parent.LabelShort, "heating",
                new[] { new KeyValuePair<string, double>("iceMm", iceMm[worst]), new KeyValuePair<string, double>("inUse", left) });
    }

    /// <summary>Once a game hour: a flare steps VLF's strength but never stops it, and the station's log keeps the step, once a flare, as a record of it.</summary>
    void LogFlare()
    {
        if (!RadioFlare.On())
        {
            flareLogged = false;
            return;
        }
        if (flareLogged || !OnAir) return;
        flareLogged = true;
        RadioLog.Add(RadioLogKind.World, "PhobosVlf_LogFlare".Translate(parent.LabelCap.Named("STATION")).Resolve());
        if (Seen.Wants("radio.vlf-flare", parent)) Seen.Note("radio.vlf-flare", parent, parent.LabelShort);
    }

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        text.Append("PhobosVlf_Sends".Translate(Props.frequencyKHz.ToString("0.0").Named("KHZ"), (RadiatedWatts / 1000.0).ToString("0.#").Named("KW"),
            Props.antennaBandwidthHz.ToString("0").Named("HZ")));
        foreach (ModeDef mode in Props.modes)
        {
            double km = LinkBudgetService.VlfReachKm(this, mode);
            text.AppendLine();
            text.Append(LinkBudgetService.VlfEverywhere(this, mode)
                ? "PhobosVlf_ReachEverywhere".Translate(mode.LabelCap.Named("MODE"), VlfTimetable.SpeedText(Props, mode).Named("SPEED"))
                : "PhobosVlf_Reach".Translate(mode.LabelCap.Named("MODE"), VlfTimetable.SpeedText(Props, mode).Named("SPEED"), WorldDistance.Text(km).Named("KM")));
        }
        if (Props.arrays > 1 || Props.Ices)
        {
            text.AppendLine();
            text.Append("PhobosVlf_Arrays".Translate(ArraysInUse.Named("USE"), Props.arrays.Named("COUNT")));
            float most = iceMm.Count > 0 ? iceMm.Max() : 0f;
            if (most > 0.05f)
            {
                text.AppendLine();
                text.Append("PhobosVlf_IceOn".Translate(most.ToString("0.0").Named("MM")));
            }
            if (heating >= 0)
            {
                text.AppendLine();
                text.Append("PhobosVlf_Heating".Translate((heating + 1).Named("NUMBER"), IcingRule.HoursToShed(Ice, IceOn(heating)).Named("HOURS")));
            }
        }
        text.AppendLine();
        text.Append((fill ? "PhobosVlf_FillOn" : "PhobosVlf_FillOff").Translate());
        text.AppendLine();
        text.Append(VlfTimetable.WaitingText(this));
        if (OffAirReason() is { } why)
        {
            text.AppendLine();
            text.Append("PhobosVlf_OffAir".Translate(why.Named("WHY")));
        }
        return text.ToString();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction is not { IsPlayer: true }) yield break;
        var send = new Command_Action
        {
            defaultLabel = "PhobosVlf_SendLabel".Translate(),
            defaultDesc = "PhobosVlf_SendDesc".Translate(),
            icon = VlfIcons.Send,
            action = () => Find.WindowStack.Add(new UI.Dialog_VlfSend(this)),
        };
        if (VlfTimetable.Full) send.Disable("PhobosVlf_TimetableFull".Translate(VlfTimetable.MostWaiting.Named("COUNT")));
        yield return send;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosVlf_FillLabel".Translate(),
            defaultDesc = "PhobosVlf_FillDesc".Translate(Props.standbyShare.ToStringPercent().Named("SHARE")),
            icon = VlfIcons.Fill,
            isActive = () => fill,
            toggleAction = () => SetFill(!fill),
        };
    }
}

/// <summary>The VLF buttons' pictures: the radio's own, with the kit's visible fallback (never the game's red X).</summary>
public static class VlfIcons
{
    public static Texture2D Send => Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/UI/RadioLetter");
    public static Texture2D Fill => Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/UI/Signal");
}
