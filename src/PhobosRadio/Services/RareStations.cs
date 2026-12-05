using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Incidents;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A rare station on the air (Radio 0.70.0): where, what, its callsign and when it goes off the air; since Radio 0.230.0 its mark
/// on the world map and its quest.</summary>
public sealed class RareStation : IExposable
{
    public int TileId = -1;
    /// <summary>Its kind's key: Ship, Ice or Outpost.</summary>
    public string Kind = "Outpost";
    public string Call = "";
    public int EndsTick;
    public WorldObject? Mark;
    public Quest? Quest;

    public void ExposeData()
    {
        Scribe_Values.Look(ref TileId, "PhobosRareTile", -1);
        Scribe_Values.Look(ref Kind, "PhobosRareKind", "Outpost");
        Scribe_Values.Look(ref Call, "PhobosRareCall", "");
        Scribe_Values.Look(ref EndsTick, "PhobosRareEnds");
        Scribe_References.Look(ref Mark, "PhobosRareMark");
        Scribe_References.Look(ref Quest, "PhobosRareQuest");
    }

    public PlanetTile Tile => new(TileId, Find.WorldGrid.Surface);
    public int TicksLeft => System.Math.Max(0, EndsTick - Find.TickManager.TicksGame);
    public string KindText => ("PhobosRadioRare_Kind" + Kind).Translate().Resolve();
}

/// <summary>How a rare station stands from home this hour (Radio 0.230.0): the band open to it now, or how long until one opens; -1 for
/// not before it goes off the air.</summary>
public readonly record struct RareOutlook(BandDef? OpenNow, int OpensInTicks);

/// <summary>
/// Rare stations and listener cards (Radio 0.70.0; docs/development/radio-qsl-in-play.md, part 4, the owner's cards of 28 Nov 2026).
/// <para>Now and then a rare station comes on the air for a few hours from somewhere unusual (a ship at sea, an expedition on the ice, a
/// lone outpost), at least the rules' distance away; an HF station works it while a band is open, for a rare card. A settlement the
/// colony hears but cannot reach (the link's one direction) earns a listener's card, marked heard only.</para>
/// <para>Since Radio 0.230.0 (docs/development/radio-menus-clear.md, MC1 to MC5, the owner's cards of 5 Dec 2026) it is found and worked
/// the way a DX expedition is: a mark on the world map and a quest that keeps time; a colonist calls it from the station's right-click or
/// their Radio calls and keeps calling every half hour until a band opens; the station's own button still tries once at once. Every text
/// about it says what to press, and when a band opens.</para>
/// <para>Cost: once a game hour, one roll while no rare station is on the air, and a look at a few settlements for listener cards (at
/// most <see cref="ListenLooks"/> links weighed); nothing per tick. While one is on the air, its outlook is worked out at most once a game
/// hour, and only when a text asks for it: each HF station's links now, then at each hour until it goes off the air (at most
/// <see cref="MaxHours"/> times).</para>
/// </summary>
public static class RareStations
{
    /// <summary>A rare station comes on the air about this often, in days (authored: about once a season).</summary>
    public const float MeanDays = 15f;
    /// <summary>At least this far away, in tiles (about 1,000 km at HF's scale; authored).</summary>
    public const int MinTiles = 34;
    public const int MinHours = 6;
    public const int MaxHours = 12;
    /// <summary>How many settlements the hourly listen weighs, at most (authored, for cost).</summary>
    public const int ListenLooks = 8;
    /// <summary>A colonist's sitting calling it: at most this long, a try each half hour (authored, as for a DX expedition).</summary>
    public const int SittingTicks = GenDate.TicksPerHour * 4, TryTicks = GenDate.TicksPerHour / 2;

    /// <summary>How long a colonist keeps calling, for the texts that say so.</summary>
    static string SittingText => SittingTicks.ToStringTicksToPeriod();
    const string CallJobDefName = "PhobosRadio_CallRareStation";

    public static RareStation? OnAir;
    private static int listenFrom;

    static readonly Phobos.Framework.Persistence.TickCache<(int Map, string Call), RareOutlook> outlooks = new(GenDate.TicksPerHour, 8);

    public static void Clear()
    {
        OnAir = null;
        listenFrom = 0;
    }

    public static void ExposeData()
    {
        Scribe_Deep.Look(ref OnAir, "PhobosRadioRareStation");
    }

    public static JobDef? CallJob => DefDatabase<JobDef>.GetNamedSilentFail(CallJobDefName);

    /// <summary>Whether the colony has an HF station to hear one with: on the planet's surface (Radio 0.97.1), since HF reaches far by the
    /// sky above the ground, which a home in orbit is above, and the stations it hears are all on the surface.</summary>
    static Map? HfHome() =>
        Find.Maps?.FirstOrDefault(map => map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile) && HfStations(map).Any());

    static IEnumerable<CompRadio> HfStations(Map map) => RadioNet.For(map).Stations.Where(s => s.Bands.Any(b => b.path == BandPath.Hf));

    public static void Hourly()
    {
        int now = Find.TickManager.TicksGame;
        if (OnAir != null && now >= OnAir.EndsTick)
        {
            GoneOff(OnAir);
            OnAir = null;
        }
        if (HfHome() is not { } home) return;
        if (OnAir == null && Rand.MTBEventOccurs(MeanDays, GenDate.TicksPerDay, GenDate.TicksPerHour)) Start(home);
        Listen(home);
        // Radio 0.119.0: a contest fills the bands, so more is heard.
        if (RadioContests.Running) Listen(home);
    }

    static void Start(Map home)
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        for (int attempt = 0; attempt < 30; attempt++)
        {
            int id = Rand.Range(0, surface.TilesCount);
            var tile = new PlanetTile(id, surface);
            if (WorldPlaces.TilesApart(home.Tile, tile) < MinTiles) continue;
            string kind = surface[id].WaterCovered ? "Ship"
                : GroundWave.GroundOf(surface[id].PrimaryBiome?.defName ?? "") == HfGround.Ice ? "Ice" : "Outpost";
            string call = QslRule.Callsign(QslCalls.PlacePrefixOf(tile), Find.WorldGrid.LongLatOf(tile).y, id) + (kind == "Ship" ? "/MM" : "/P");
            var rare = new RareStation { TileId = id, Kind = kind, Call = call, EndsTick = Find.TickManager.TicksGame + Rand.Range(MinHours, MaxHours + 1) * GenDate.TicksPerHour };
            OnAir = rare;
            string area = QslCalls.AreaOf(tile);
            string km = WorldDistance.Text(WorldDistance.Km(home.Tile, tile));
            string where = (area.Length > 0 ? area : "?");
            int hours = Mathf.CeilToInt(rare.TicksLeft / (float)GenDate.TicksPerHour);
            rare.Mark = OnAirMarks.Place(tile, call, OnAirMarks.Rare);
            GlobalTargetInfo target = OnAirMarks.Target(rare.Mark, tile);
            // MC5: a quest that keeps its time, with an alert while it is on the air.
            rare.Quest = TimedQuests.Make(OnAirMarks.QuestDef,
                "PhobosRadioRare_QuestName".Translate(call.Named("CALL")).Resolve(),
                "PhobosRadioRare_QuestText".Translate(call.Named("CALL"), rare.KindText.Named("KIND"), where.Named("AREA"), km.Named("KM"), SittingText.Named("SITTING")).Resolve(),
                new[]
                {
                    new TimedQuests.Stage(rare.TicksLeft, "PhobosRadioOnAir_OffIn".Translate(TimedQuests.TimeLeft.Named("TIME")).Resolve(),
                        "PhobosRadioRare_Alert".Translate(call.Named("CALL"), TimedQuests.TimeLeft.Named("TIME")).Resolve(),
                        "PhobosRadioRare_AlertText".Translate(call.Named("CALL"), TimedQuests.TimeLeft.Named("TIME")).Resolve()),
                }, target);
            OnAirMarks.NoteQuest(rare.Quest, call, OnAirMarks.Rare);
            // MC2: the letter says what to press, and how the bands stand.
            string text = "PhobosRadioRare_Text".Translate(call.Named("CALL"), rare.KindText.Named("KIND"), where.Named("AREA"), km.Named("KM"),
                hours.Named("HOURS"), OutlookText(home, rare).Named("OUTLOOK"), SittingText.Named("SITTING"), TryTicks.ToStringTicksToPeriod().Named("EVERY")).Resolve();
            Find.LetterStack.ReceiveLetter("PhobosRadioRare_Label".Translate(), text, LetterDefOf.PositiveEvent, new LookTargets(target), null, rare.Quest);
            RadioLog.Add(RadioLogKind.World, text);
            if (Seen.Wants("radio.rare-station", null, kind)) Seen.Note("radio.rare-station", null, call, kind);
            return;
        }
    }

    /// <summary>For the dev action: a rare station on the air now (one already on the air goes off first). Says what came on.</summary>
    public static string StartNow()
    {
        if (HfHome() is not { } home) return "No home with an HF station on the planet's surface.";
        if (OnAir is { } old)
        {
            GoneOff(old);
            OnAir = null;
        }
        Start(home);
        return OnAir is { } rare ? rare.Call + " (" + rare.Kind + ") is on the air for " + rare.TicksLeft.ToStringTicksToPeriod() + "." : "No tile was found for one; try again.";
    }

    /// <summary>For the dev action: the rare station on the air goes off at the next hour's look.</summary>
    public static string EndSoon()
    {
        if (OnAir is not { } rare) return "No rare station is on the air.";
        rare.EndsTick = Find.TickManager.TicksGame;
        return rare.Call + " goes off the air at the next hour's look.";
    }

    /// <summary>It has gone off the air: its mark comes off the map, its quest closes, and the player hears of it.</summary>
    static void GoneOff(RareStation rare)
    {
        OnAirMarks.Remove(rare.Mark);
        TimedQuests.End(rare.Quest, success: false);
        string text = "PhobosRadioRare_OffAir".Translate(rare.Call.Named("CALL")).Resolve();
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.rare-off-air", null, rare.Kind)) Seen.Note("radio.rare-off-air", null, rare.Call, rare.Kind);
    }

    /// <summary>Whether a card from this rare station is already kept.</summary>
    public static bool Worked(RareStation rare) => RadioQsl.Cards.Any(card => card.Kind == QslContact.Rare && card.Call == rare.Call);

    /// <summary>The best link from a station to the rare station now, or null: for a caller, through the antennas nobody else is on.</summary>
    static LinkEvaluation? LinkTo(CompRadio station, RareStation rare, Pawn? caller = null)
    {
        if (FactionDoctors.RemoteEnd() is not { } far || station.parent.Map is not { } map) return null;
        LinkEvaluation? best = null;
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
        {
            if (caller != null && RadioOnAir.UserOf(map, end, caller) != null) continue;
            // Radio 0.137.0: the operator turns the beam to a station they mean to work.
            end.Steered = true;
            LinkEvaluation? link = LinkBudgetService.EvaluateWorld(end, map.Tile, RelayNode.SiteOf(map.Tile), far, rare.Tile, 0, RadioRulesDef.Current, out _);
            if (link != null && (best == null || link.MarginDb > best.MarginDb)) best = link;
        }
        return best;
    }

    /// <summary>How the rare station stands from this home's HF stations this hour (cached for the hour).</summary>
    public static RareOutlook Outlook(Map home, RareStation rare)
    {
        var key = (home.uniqueID, rare.Call);
        if (outlooks.TryGet(key, out RareOutlook kept)) return kept;
        List<CompRadio> stations = HfStations(home).ToList();
        LinkEvaluation? best = null;
        foreach (CompRadio station in stations)
            if (LinkTo(station, rare) is { InTouch: true } link && (best == null || link.MarginDb > best.MarginDb)) best = link;
        RareOutlook outlook = new(best?.Band, -1);
        if (best == null)
            for (int ahead = GenDate.TicksPerHour; ahead < rare.TicksLeft; ahead += GenDate.TicksPerHour)
                if (HfService.Ahead(ahead, () => stations.Any(station => LinkTo(station, rare) is { InTouch: true })))
                {
                    outlook = new RareOutlook(null, ahead);
                    break;
                }
        outlooks.Set(key, outlook);
        return outlook;
    }

    /// <summary>The outlook in words: the band open now, when one should open, or that none is likely to before it goes off the air.</summary>
    public static string OutlookText(Map home, RareStation rare)
    {
        RareOutlook outlook = Outlook(home, rare);
        if (outlook.OpenNow is { } band) return "PhobosRadioRare_OpenNow".Translate(band.LabelCap.Named("BAND")).Resolve();
        return outlook.OpensInTicks > 0
            ? "PhobosRadioRare_OpensIn".Translate(outlook.OpensInTicks.ToStringTicksToPeriod().Named("TIME")).Resolve()
            : "PhobosRadioRare_NoneBeforeOff".Translate().Resolve();
    }

    /// <summary>The world map mark's inspect text: what it is, the time left, how the bands stand and how to call it.</summary>
    public static string MarkText()
    {
        if (OnAir is not { } rare) return "PhobosRadioOnAir_Gone".Translate().Resolve();
        string text = "PhobosRadioRare_MarkText".Translate(rare.KindText.Named("KIND"), rare.TicksLeft.ToStringTicksToPeriod().Named("TIME")).Resolve();
        if (Worked(rare)) return text + "\n" + "PhobosRadioRare_MarkWorked".Translate().Resolve();
        if (HfHome() is { } home) text += "\n" + OutlookText(home, rare);
        return text + "\n" + "PhobosRadioRare_HowToCall".Translate().Resolve();
    }

    /// <summary>The call menus' line for it.</summary>
    public static string MenuLabel(RareStation rare) => "PhobosRadioRare_Menu".Translate(rare.Call.Named("CALL"), rare.KindText.Named("KIND")).Resolve();

    /// <summary>Why a colonist cannot call the rare station from this station now, or null.</summary>
    public static string? Refusal(CompRadio station)
    {
        if (OnAir is not { } rare) return "PhobosRadioRare_NoneOnAir".Translate().Resolve();
        if (Worked(rare)) return "PhobosRadioRare_HaveCard".Translate(rare.Call.Named("CALL")).Resolve();
        if (!station.Bands.Any(b => b.path == BandPath.Hf)) return "PhobosRadioDx_NoHf".Translate().Resolve();
        return null;
    }

    /// <summary>A station's button tries it once, now (Radio 0.70.0): a rare card while a band is open; otherwise why not, and when one opens (MC3).</summary>
    public static void Work(CompRadio station)
    {
        if (OnAir is not { } rare) return;
        if (Worked(rare))
        {
            Messages.Message("PhobosRadioRare_HaveCard".Translate(rare.Call.Named("CALL")), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (LinkTo(station, rare) is not { InTouch: true } link)
        {
            string outlook = station.parent.Map is { } map ? OutlookText(map, rare) : "";
            Messages.Message("PhobosRadioRare_NotOpen".Translate(rare.Call.Named("CALL"), outlook.Named("OUTLOOK")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            if (Seen.Wants("radio.rare-refused", station.parent)) Seen.Note("radio.rare-refused", station.parent, rare.Call + ": " + outlook);
            return;
        }
        Earn(station, rare, link, Operator(station.parent.Map), "Button");
    }

    /// <summary>One try by a colonist calling it at a station, from a desk or on the go: true when it answered and the card is earned.</summary>
    public static bool Try(CompRadio station, Pawn op, string how)
    {
        if (OnAir is not { } rare || Worked(rare)) return false;
        if (LinkTo(station, rare, op) is not { InTouch: true } link) return false;
        RadioOnAir.Hold(op, link.A, link.Band, TryTicks + RadioCallsOnTheGo.LookTicks);
        Earn(station, rare, link, op, how);
        return true;
    }

    /// <summary>A sitting ended with no answer: says when a band should open.</summary>
    public static void NoLuck(Pawn pawn)
    {
        if (OnAir is not { } rare || pawn.MapHeld is not { } map) return;
        Messages.Message("PhobosRadioRare_NoLuck".Translate(pawn.LabelShort.Named("PAWN"), rare.Call.Named("CALL"), OutlookText(map, rare).Named("OUTLOOK")).Resolve(),
            new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, historical: false);
    }

    static void Earn(CompRadio station, RareStation rare, LinkEvaluation link, Pawn? op, string how)
    {
        RadioQsl.Earn(new QslCard
        {
            Place = rare.KindText.CapitalizeFirst(),
            Operator = op?.LabelShort ?? "?",
            OperatorId = op?.thingIDNumber ?? 0,
            Tick = Find.TickManager.TicksAbs,
            Report = RadioQsl.Report(link.MarginDb, link.Mode.keyed),
            Tiles = (int)Find.WorldGrid.ApproxDistanceInTiles(station.parent.Map.Tile, rare.Tile),
            Kind = QslContact.Rare,
            Band = link.Band,
            Mode = link.Mode,
            Call = rare.Call,
            Area = QslCalls.AreaOf(rare.Tile),
            TileId = rare.TileId,
            Biome = Find.WorldGrid[rare.Tile]?.PrimaryBiome?.defName ?? "",
            Grid = QslCalls.Locator(rare.Tile),
            OurCall = QslCalls.Home(station.parent.Map.Tile),
        }, op);
        TimedQuests.End(rare.Quest, success: true);
        if (Seen.Wants("radio.rare-worked", station.parent, rare.Kind)) Seen.Note("radio.rare-worked", station.parent, rare.Call + ", " + link.Band.label, rare.Kind);
        if (Seen.Wants("radio.rare-worked-by", station.parent, how)) Seen.Note("radio.rare-worked-by", station.parent, rare.Call, how);
    }

    static Pawn? Operator(Map map) =>
        map.mapPawns.FreeColonists.FirstOrDefault(RadioQsl.WorksTheRadio) ?? map.mapPawns.FreeColonists.FirstOrDefault();

    /// <summary>A listener's card: a settlement heard at the colony (their signal reaches us) that our signal does not reach, a few weighed
    /// an hour in turn, on whichever antenna hears them best, over the whole planet (Radio 0.137.0).</summary>
    static void Listen(Map home)
    {
        var settlements = Find.WorldObjects.Settlements
            .Where(st => st.Faction is { } f && FactionDoctors.Talks(f) && !RadioQsl.Cards.Any(card => card.Settlement == st))
            .Where(st => WorldPlaces.SameLayer(home.Tile, st.Tile))
            .OrderBy(st => st.ID).ToList();
        if (settlements.Count == 0) return;
        List<RelayNode> ends = HfReach.HfEnds(FactionDoctors.CallEnds(home));
        if (ends.Count == 0) return;
        for (int i = 0; i < System.Math.Min(ListenLooks, settlements.Count); i++)
        {
            Settlement st = settlements[(listenFrom + i) % settlements.Count];
            if (FactionDoctors.EndOf(st) is not { } theirs) continue;
            LinkEvaluation? link = null;
            bool worked = false;
            foreach (RelayNode ours in ends)
            {
                LinkEvaluation? heard = LinkBudgetService.EvaluateHfWorld(ours.End, ours.Tile, ours.SiteMetres, theirs.End, theirs.Tile, theirs.SiteMetres,
                    RadioRulesDef.Current);
                worked |= heard is { InTouch: true };
                if (heard != null && (link == null || heard.Budget.Reverse.MarginDb > link.Budget.Reverse.MarginDb)) link = heard;
            }
            if (link == null || worked || link.Budget.Reverse.MarginDb < RadioRulesDef.Current.marginalDb) continue;
            Pawn? op = Operator(home);
            RadioQsl.Earn(new QslCard
            {
                Settlement = st,
                Faction = st.Faction,
                Place = st.LabelCap,
                Operator = op?.LabelShort ?? "?",
                Tick = Find.TickManager.TicksAbs,
                Report = RadioQsl.Report(link.Budget.Reverse.MarginDb, link.Mode.keyed),
                Tiles = (int)Find.WorldGrid.ApproxDistanceInTiles(home.Tile, st.Tile),
                Kind = QslContact.Listener,
                Band = link.Band,
                Mode = link.Mode,
                Call = QslCalls.Of(st),
                Area = QslCalls.AreaOf(st.Tile),
                TileId = st.Tile.tileId,
                Biome = Find.WorldGrid[st.Tile]?.PrimaryBiome?.defName ?? "",
                Grid = QslCalls.Locator(st.Tile),
                OurCall = QslCalls.Home(home.Tile),
            }, op);
            if (Seen.Wants("radio.listener-card", null, link.Band.defName)) Seen.Note("radio.listener-card", null, st.LabelCap + ", " + link.Band.label, link.Band.defName);
            break;
        }
        listenFrom += ListenLooks;
    }
}
