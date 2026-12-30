using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Recon;
using Phobos.Radio.Services;
using Phobos.Radio.Traffic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The intercept desk's window (Radio 0.610.0; docs/development/signals-intelligence-desk.md, SI6, SI18 and SI28): what the colony hears others say on the air, how busy each net is against its
/// own usual, when each can be heard from here, and what the listening watch is set to. It opens at every station, as a station's own ears and the listening posts feed it too; the watch itself
/// needs the desk. It reads and says; each change is one call to <see cref="ListeningDesks"/>.
/// <para>Cost: while it is open, the nets read again once a second, and one net's hours to come worked out in a frame, each kept for the hour.</para>
/// </summary>
public class Window_PhobosInterceptDesk : KitPanel
{
    const float ReadEverySeconds = 1f;
    const int MostNets = 60, HoursAhead = 24;

    static readonly (int From, int To, string Key)[] Watches =
    {
        (0, 0, "PhobosRadioDesk_HoursAll"), (6, 18, "PhobosRadioDesk_HoursDay"), (18, 6, "PhobosRadioDesk_HoursNight"), (18, 0, "PhobosRadioDesk_HoursEvening"),
    };

    readonly CompRadio station;
    readonly InterceptDeskView view = new();
    readonly Dictionary<TrafficNet, (int Hour, List<TrafficNets.HourAhead>? Ahead)> ahead = new();
    List<HeardNet> shown = new();
    List<BandDef> bands = new();
    List<string> words = new();
    DeskPicture desk = new();
    float readAgain;

    public Window_PhobosInterceptDesk(CompRadio station) => this.station = station;

    protected override Vector2 WantedSize => new(960f, 640f);

    protected override string Title => "PhobosRadioDesk_Title".Translate();

    protected override string GuideName => "Window_PhobosInterceptDesk";

    /// <summary>The station's button.</summary>
    public static Command_Action Button(CompRadio station) => new()
    {
        defaultLabel = "PhobosRadioDesk_Button".Translate(),
        defaultDesc = "PhobosRadioDesk_ButtonDesc".Translate(),
        icon = RadioTextures.InterceptDesk,
        action = () => Open(new Window_PhobosInterceptDesk(station)),
    };

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (!station.parent.Spawned)
        {
            Close(doCloseSound: false);
            return;
        }
        if (Time.realtimeSinceStartup >= readAgain) Read();
        DeskClick click = view.Draw(body, desk);
        if (click.Part == DeskPart.None) return;
        Do(click);
        Read();
    }

    void Do(DeskClick click)
    {
        switch (click.Part)
        {
            case DeskPart.On:
                ListeningDesks.SetOn(station, click.Index == 1);
                break;
            case DeskPart.Band:
                ListeningDesks.SetBand(station, click.Index == 0 ? "" : bands[click.Index - 1].defName);
                break;
            case DeskPart.Kind:
                ListeningDesks.SetWord(station, click.Index == 0 ? "" : words[click.Index - 1]);
                break;
            case DeskPart.Hours:
                ListeningDesks.SetHours(station, Watches[click.Index].From, Watches[click.Index].To);
                break;
            case DeskPart.Place:
                Find.WindowStack.Add(new FloatMenu(PlaceMenu(shown[click.Index])));
                break;
            case DeskPart.Papers:
                Open(new Window_TownPapers());
                break;
            case DeskPart.Follow when station.Listening.Follows == shown[click.Index].Net:
                ListeningDesks.Unfollow(station);
                break;
            case DeskPart.Follow:
                ListeningDesks.Follow(station, shown[click.Index].Net);
                break;
        }
    }

    // ---- Where a net is sent from (Radio 0.611.0) ----

    const int MostPlaces = 10;

    /// <summary>For each station of the net that is placed: to see it on the world map, and to ask for a picture of the town it most likely is.</summary>
    static List<FloatMenuOption> PlaceMenu(HeardNet net)
    {
        var options = new List<FloatMenuOption>();
        WorldObjectComp_ReconCamera? camera = ReconFollowUps.ToAsk();
        foreach (PlacedStation station in StationPlaces.Of(net.Net).Take(MostPlaces))
        {
            string where = StationPlaces.Words(station);
            options.Add(new FloatMenuOption("PhobosRadioDesk_WhereShow".Translate(where.Named("WHERE")), () => Show(station)));
            if (StationPlaces.LikelyTown(net.Net, station) is not { } town) continue;
            string? refused = camera == null ? "PhobosRadioDesk_WhereNoSatellite".Translate().Resolve() : ReconFollowUps.Asked(town.Tile) ? "PhobosRadioDesk_WhereAsked".Translate().Resolve() : null;
            string label = "PhobosRadioDesk_WhereAsk".Translate(town.LabelCap.Named("TOWN")).Resolve();
            options.Add(refused != null ? new FloatMenuOption(label + " (" + refused + ")", null) : new FloatMenuOption(label, () => Ask(camera!, town)));
        }
        return options;
    }

    static void Show(PlacedStation station)
    {
        KitGlobe.JumpTo(station.Tile);
        KitGlobe.Flash(() => Find.WorldGrid.GetTileCenter(station.Tile), KitColours.Caution, 4f, 40f);
        if (Seen.Wants("radio.placed-shown", null)) Seen.Note("radio.placed-shown", null, StationPlaces.Words(station));
    }

    static void Ask(WorldObjectComp_ReconCamera camera, Settlement town)
    {
        camera.Ask(town.Tile);
        Messages.Message("PhobosRadioPlaced_Looks".Translate(camera.Satellite.Label.Named("SATELLITE"), town.LabelCap.Named("TOWN")), camera.Satellite, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.placed-asked", null)) Seen.Note("radio.placed-asked", null, camera.Satellite.Label + " to " + town.LabelCap);
    }

    // ---- Reading it ----

    void Read()
    {
        readAgain = Time.realtimeSinceStartup + ReadEverySeconds;
        ListeningPlan plan = station.Listening;
        List<RelayNode> nodes = ListeningDesks.NodesOf(station);
        bands = ListeningDesks.BandsOf(nodes);
        words = DefDatabase<PhobosTrafficKindDef>.AllDefsListForReading.Where(static kind => !kind.onAirBand).Select(static kind => kind.net).Distinct().ToList();
        bool has = ListeningDesks.Has(station);
        GameComponent_PhobosTownPapers? papers = GameComponent_PhobosTownPapers.Current;
        int fresh = papers?.NotLookedAt ?? 0;
        string? refused = !has ? "PhobosRadioDesk_NoDesk".Translate().Resolve() : bands.Count == 0 ? "PhobosRadioDesk_NoAntenna".Translate().Resolve() : null;
        (string now, Color colour) = Now(refused, plan);
        var made = new DeskPicture
        {
            Now = now, NowColour = colour, On = plan.on, Refused = refused,
            Bands = bands.Select(static band => band.ShortLabel).Prepend("PhobosRadioDesk_EveryBand".Translate().Resolve()).ToList(),
            Kinds = words.Select(Intercepts.WordFor).Prepend("PhobosRadioDesk_EveryKind".Translate().Resolve()).ToList(),
            Hours = Watches.Select(static watch => watch.Key.Translate().Resolve()).ToList(),
            Band = plan.Follows != null ? -1 : plan.band.Length == 0 ? 0 : bands.FindIndex(band => band.defName == plan.band) + 1,
            Kind = plan.Follows != null ? -1 : plan.word.Length == 0 ? 0 : words.IndexOf(plan.word) + 1,
            Hour = System.Array.FindIndex(Watches, watch => watch.From == plan.from && watch.To == plan.to),
            Sum = Sum(plan), Foot = Foot(),
            Papers = (fresh > 0 ? "PhobosPaper_DeskNew".Translate(fresh.Named("COUNT")) : "PhobosPaper_Desk".Translate()).Resolve(),
            PapersRefused = papers is { Any: true } ? null : "PhobosPaper_None".Translate().Resolve(),
        };
        shown = GameComponent_PhobosIntercepts.Current is { } store
            ? store.Nets.OrderBy(static net => net.told == NetReading.Usual ? 1 : 0).ThenByDescending(static net => net.last).Take(MostNets).ToList() : new List<HeardNet>();
        List<RelayNode> ours = FactionDoctors.StationEnds(station.parent.Map);
        bool worked = false;
        foreach (HeardNet net in shown)
        {
            // One in a frame, so opening the window is no hitch: the rest at the next.
            if (!worked && Intercepts.Named(net.Net) && (!ahead.TryGetValue(net.Net, out var kept) || kept.Hour != Hour))
            {
                ahead[net.Net] = (Hour, TrafficNets.Forecast(net.Net, ours, HoursAhead));
                worked = true;
                readAgain = 0f;
            }
            made.Nets.Add(Row(net, plan, refused));
        }
        desk = made;
    }

    static int Hour => Find.TickManager.TicksGame / GenDate.TicksPerHour;

    (string, Color) Now(string? refused, ListeningPlan plan)
    {
        if (refused != null) return (refused, KitColours.Quiet);
        foreach (ManningDesk at in ListeningDesks.Manned(station.parent.Map, Find.TickManager.TicksGame))
            if (at.Station == station)
                return ((at.Who != null ? "PhobosRadioDesk_NowPawn".Translate(at.Who.LabelShort.Named("PAWN")) : "PhobosRadioDesk_NowSubpersona".Translate()).Resolve(), KitColours.Good);
        if (!plan.on) return ("PhobosRadioDesk_NowOff".Translate().Resolve(), KitColours.Quiet);
        return ListeningDesks.Wanted(station) ? ("PhobosRadioDesk_NowNobody".Translate().Resolve(), KitColours.Caution) : ("PhobosRadioDesk_NowLater".Translate().Resolve(), KitColours.Quiet);
    }

    /// <summary>What the three steps come to.</summary>
    string Sum(ListeningPlan plan)
    {
        string hours = Watches.FirstOrDefault(watch => watch.From == plan.from && watch.To == plan.to).Key is { } key ? key.Translate().Resolve() : "PhobosRadioDesk_HoursAll".Translate().Resolve();
        if (plan.Follows is { } net)
            return "PhobosRadioDesk_SumFollow".Translate((Intercepts.Of(net) is { } heard ? Intercepts.NameOf(heard) : Intercepts.NetName(net)).Named("NET"), hours.Named("HOURS")).Resolve();
        BandDef? on = bands.Find(band => band.defName == plan.band);
        string kind = plan.word.Length == 0 ? "PhobosRadioDesk_EveryKind".Translate().Resolve() : Intercepts.WordFor(plan.word);
        return on != null ? "PhobosRadioDesk_SumBand".Translate(on.label.Named("BAND"), kind.Named("KIND"), hours.Named("HOURS")).Resolve()
            : "PhobosRadioDesk_SumScan".Translate((ListeningDesks.ScanDwellTicks * 60 / GenDate.TicksPerHour).Named("MINUTES"), bands.Count.Named("BANDS"), kind.Named("KIND"), hours.Named("HOURS")).Resolve();
    }

    string Foot()
    {
        int waits = GameComponent_PhobosIntercepts.Current?.Logs.Count(log => log.home == station.parent.Map.Parent && log.Closed && log.Waits) ?? 0;
        string told = "PhobosRadioDesk_Told".Translate().Resolve();
        return waits == 0 ? told : told + " " + "PhobosRadioIntercept_Waiting".Translate(waits.Named("COUNT")).Resolve();
    }

    DeskNetRow Row(HeardNet net, ListeningPlan plan, string? refused)
    {
        bool named = Intercepts.Named(net.Net);
        NetCounts seen = NetReadings.CountsOf(net);
        NetRead read = NetReadings.Of(net);
        string ago = "PhobosRadioDesk_Ago".Translate((Find.TickManager.TicksGame - net.last).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();
        var row = new DeskNetRow
        {
            Name = Intercepts.NameOf(net).CapitalizeFirst(),
            Detail = (read.What == NetReading.TooEarly
                ? "PhobosRadioDesk_DetailEarly".Translate(seen.Recent.Named("CALLS"), (seen.RecentHours + seen.EarlierHours).ToString("0").Named("HOURS"), ago.Named("AGO"))
                : "PhobosRadioDesk_Detail".Translate(seen.Recent.Named("CALLS"), NetReadings.Due(read.Due).Named("USUAL"), ago.Named("AGO"))).Resolve(),
            Reading = ("PhobosRadioDesk_Reading" + read.What).Translate(),
            ReadingTip = Tip(read, seen),
            Colour = read.What switch
            {
                NetReading.Busy or NetReading.New or NetReading.Silent => KitColours.Caution,
                NetReading.Quiet => KitColours.Planned,
                NetReading.Usual => KitColours.Good,
                _ => KitColours.Quiet,
            },
            Followed = plan.Follows == net.Net,
            FollowRefused = refused ?? (net.word == "Air" ? "PhobosRadioDesk_FollowAir".Translate().Resolve() : null),
        };
        IReadOnlyList<PlacedStation> placed = StationPlaces.Of(net.Net);
        if (placed.Count == 0) row.PlaceRefused = "PhobosRadioDesk_WhereUnknown".Translate().Resolve();
        else
        {
            string first = StationPlaces.Short(placed[0]);
            row.Place = (placed.Count == 1 ? "PhobosRadioDesk_WhereOne".Translate(first.Named("WHERE")) : "PhobosRadioDesk_WhereMore".Translate(first.Named("WHERE"), (placed.Count - 1).Named("MORE"))).Resolve();
            row.PlaceTip = "PhobosRadioDesk_WhereAll".Translate(placed.Take(MostPlaces).Select(StationPlaces.Words).ToLineList("- ").Named("PLACES")).Resolve();
        }
        if (!named) row.NoHours = "PhobosRadioDesk_HoursUnnamed".Translate(PhobosTrafficRulesDef.Current.callsToName.Named("CALLS")).Resolve();
        else if (!ahead.TryGetValue(net.Net, out var kept)) row.NoHours = "PhobosRadioDesk_HoursSoon".Translate().Resolve();
        else if (kept.Ahead == null) row.NoHours = "PhobosRadioDesk_HoursNone".Translate().Resolve();
        else
        {
            row.Hours = kept.Ahead.ConvertAll(static hour => ReachOf(hour.MarginDb));
            row.HoursTip = HoursTip(kept.Ahead);
        }
        return row;
    }

    static string Tip(NetRead read, NetCounts seen)
    {
        if (read.What == NetReading.TooEarly) return "PhobosRadioDesk_TipEarly".Translate(NetReadingRule.LeastEarlierHours.ToString("0").Named("HOURS")).Resolve();
        string counted = "PhobosRadioDesk_TipCounted".Translate(seen.Recent.Named("CALLS"), seen.RecentHours.ToString("0.#").Named("RECENT"), seen.Earlier.Named("EARLIER"),
            seen.EarlierHours.ToString("0").Named("HOURS")).Resolve();
        return read.What == NetReading.Usual ? counted : counted + "\n\n" + "PhobosRadioDesk_TipLuck".Translate(Odds(read.Chance).Named("ODDS")).Resolve();
    }

    static string Odds(double chance) => chance < 0.001 ? "1000" : (1.0 / chance).ToString(chance > 0.2 ? "0.#" : "0");

    static HearingHour ReachOf(double margin) => !(margin >= 0.0) ? HearingHour.No : margin < 6.0 ? HearingHour.Faint : margin < 15.0 ? HearingHour.Fair : HearingHour.Good;

    /// <summary>The same in words: from which hour to which, on which band.</summary>
    string HoursTip(List<TrafficNets.HourAhead> hours)
    {
        var lines = new List<string>();
        float zone = HfForecast.LocalHour(station.parent.Map);
        for (int i = 0; i < hours.Count;)
        {
            int start = i;
            for (i++; i < hours.Count && hours[i].Band == hours[start].Band; i++) { }
            if (hours[start].Band is { } band)
                lines.Add("PhobosRadioDesk_HoursOn".Translate(Clock(zone + start).Named("FROM"), Clock(zone + i).Named("TO"), band.label.Named("BAND"), hours.GetRange(start, i - start).Max(static hour => hour.MarginDb).ToString("0").Named("DB")).Resolve());
        }
        return (lines.Count == 0 ? "PhobosRadioDesk_HoursNever".Translate() : "PhobosRadioDesk_HoursTip".Translate(lines.ToLineList().Named("HOURS"))).Resolve();
    }

    static string Clock(float hour) => ((int)hour % 24).ToString("00") + ":00";
}
