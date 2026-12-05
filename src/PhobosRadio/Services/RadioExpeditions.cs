using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A DX expedition, announced or on the air (Radio 0.117.0): where, its callsign, the place's name, and when it starts and ends.</summary>
public sealed class DxExpedition : IExposable
{
    public int TileId = -1;
    public string Call = "";
    public string Place = "";
    public int StartsTick;
    public int EndsTick;
    public bool StartSaid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref TileId, "PhobosDxTile", -1);
        Scribe_Values.Look(ref Call, "PhobosDxCall", "");
        Scribe_Values.Look(ref Place, "PhobosDxPlace", "");
        Scribe_Values.Look(ref StartsTick, "PhobosDxStarts");
        Scribe_Values.Look(ref EndsTick, "PhobosDxEnds");
        Scribe_Values.Look(ref StartSaid, "PhobosDxStartSaid");
    }

    public PlanetTile Tile => new(TileId, Find.WorldGrid.Surface);
    public bool OnAir => Find.TickManager.TicksGame >= StartsTick && Find.TickManager.TicksGame < EndsTick;
}

/// <summary>
/// DX expeditions (Radio 0.117.0; docs/development/radio-contests-and-expeditions.md, the owner's cards of 1 Dec 2026): a bigger, announced
/// kind of rare station. A letter days ahead names where and when; on the air for days on every HF band; a colonist sits at an HF station
/// calling it through the pile-up (<see cref="PileUpRule"/>), and a worked expedition's card goes to the bureau with an award and a lift in
/// the operator's mood. Its rate is the setting <c>expeditionsPerYear</c>.
/// <para>Cost: once a game hour, one roll while none is planned; while a colonist calls it, one link through the station's antennas every
/// half hour. Nothing per tick.</para>
/// </summary>
public static class RadioExpeditions
{
    /// <summary>Days of notice, and days on the air (authored).</summary>
    public const int NoticeDaysMin = 3, NoticeDaysMax = 5, OnAirDaysMin = 3, OnAirDaysMax = 7;
    /// <summary>At least this far from home and from any town, in tiles (authored: somewhere nobody keeps a radio).</summary>
    public const int MinTilesFromHome = 34, MinTilesFromTowns = 10;
    /// <summary>A sitting at the pile-up: how long at most, and how often a try (authored: four hours, a try each half hour).</summary>
    public const int SittingTicks = GenDate.TicksPerHour * 4, TryTicks = GenDate.TicksPerHour / 2;
    /// <summary>The setting's presets, expeditions a year.</summary>
    public static readonly int[] PerYearPresets = { 0, 1, 2, 4 };
    const string ExpeditionDefName = "PhobosRadio_Expedition";

    public static DxExpedition? Current;

    public static void Clear() => Current = null;

    public static void ExposeData() => Scribe_Deep.Look(ref Current, "PhobosRadioDxExpedition");

    /// <summary>Whether a card from this expedition is already kept.</summary>
    public static bool Worked(DxExpedition dx) => RadioQsl.Cards.Any(card => card.Kind == QslContact.Expedition && card.Call == dx.Call);

    public static void Hourly()
    {
        int now = Find.TickManager.TicksGame;
        if (Current is { } dx)
        {
            if (now >= dx.EndsTick)
            {
                Say("PhobosRadioDx_Ended", dx);
                Current = null;
            }
            else if (!dx.StartSaid && now >= dx.StartsTick)
            {
                dx.StartSaid = true;
                Say("PhobosRadioDx_Started", dx);
            }
            return;
        }
        int perYear = RadioMod.Settings.expeditionsPerYear;
        if (perYear <= 0 || HfHome() is not { } home) return;
        if (Rand.MTBEventOccurs(GenDate.DaysPerYear / (float)perYear, GenDate.TicksPerDay, GenDate.TicksPerHour)) Plan(home);
    }

    static Map? HfHome() =>
        Find.Maps?.FirstOrDefault(map => map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile)
            && RadioNet.For(map).Stations.Any(s => s.Bands.Any(b => b.path == BandPath.Hf)));

    static void Plan(Map home)
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        var towns = Find.WorldObjects.Settlements.Where(st => WorldPlaces.SameLayer(st.Tile, home.Tile)).Select(st => st.Tile).ToList();
        for (int attempt = 0; attempt < 60; attempt++)
        {
            int id = Rand.Range(0, surface.TilesCount);
            var tile = new PlanetTile(id, surface);
            if (surface[id].WaterCovered || WorldPlaces.TilesApart(home.Tile, tile) < MinTilesFromHome) continue;
            if (towns.Any(t => WorldPlaces.TilesApart(t, tile) < MinTilesFromTowns)) continue;
            int now = Find.TickManager.TicksGame;
            int starts = now + Rand.RangeInclusive(NoticeDaysMin, NoticeDaysMax) * GenDate.TicksPerDay;
            int days = Rand.RangeInclusive(OnAirDaysMin, OnAirDaysMax);
            string area = QslCalls.AreaOf(tile);
            Current = new DxExpedition
            {
                TileId = id,
                Call = QslRule.Callsign(QslCalls.PlacePrefixOf(tile), Find.WorldGrid.LongLatOf(tile).y, id),
                Place = area.Length > 0 ? area : "PhobosRadioDx_Nowhere".Translate().Resolve(),
                StartsTick = starts,
                EndsTick = starts + days * GenDate.TicksPerDay,
            };
            int inDays = (starts - now) / GenDate.TicksPerDay;
            string text = "PhobosRadioDx_Text".Translate(Current.Call.Named("CALL"), Current.Place.Named("PLACE"), inDays.Named("DAYS"),
                days.Named("LENGTH")).Resolve();
            Find.LetterStack.ReceiveLetter("PhobosRadioDx_Label".Translate(Current.Call.Named("CALL")), text, LetterDefOf.PositiveEvent,
                new LookTargets(new GlobalTargetInfo(tile)));
            RadioLog.Add(RadioLogKind.World, text);
            if (Seen.Wants("radio.expedition-announced", null)) Seen.Note("radio.expedition-announced", null, Current.Call + " at " + Current.Place);
            return;
        }
    }

    static void Say(string key, DxExpedition dx)
    {
        string text = key.Translate(dx.Call.Named("CALL"), dx.Place.Named("PLACE")).Resolve();
        Messages.Message(text, new LookTargets(new GlobalTargetInfo(dx.Tile)), MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
    }

    static ThingDef? ExpeditionDef => DefDatabase<ThingDef>.GetNamedSilentFail(ExpeditionDefName);

    /// <summary>The best link from a station to the expedition now, or null: for a caller, through the antennas nobody else is on (Radio 0.138.0).</summary>
    public static LinkEvaluation? LinkTo(CompRadio station, DxExpedition dx, Pawn? caller = null)
    {
        if (ExpeditionDef is not { } def || SettlementRadios.EndFor(def) is not { } far || station.parent.Map is not { } map) return null;
        LinkEvaluation? best = null;
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
        {
            if (caller != null && RadioOnAir.UserOf(map, end, caller) != null) continue;
            LinkEvaluation? link = LinkBudgetService.EvaluateHfWorld(end, map.Tile, RelayNode.SiteOf(map.Tile), far, dx.Tile, 0, RadioRulesDef.Current);
            if (link != null && (best == null || link.MarginDb > best.MarginDb)) best = link;
        }
        return best;
    }

    /// <summary>Why a colonist cannot call the expedition from this station now, or null.</summary>
    public static string? Refusal(CompRadio station)
    {
        if (Current is not { } dx) return "PhobosRadioDx_NoneOnAir".Translate();
        if (!dx.OnAir) return "PhobosRadioDx_NotYet".Translate(((dx.StartsTick - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS"));
        if (Worked(dx)) return "PhobosRadioDx_Already".Translate(dx.Call.Named("CALL"));
        if (!station.Bands.Any(b => b.path == BandPath.Hf)) return "PhobosRadioDx_NoHf".Translate();
        return null;
    }

    /// <summary>A colonist's sitting at the pile-up ended with no luck (Radio 0.135.0: one ending for the desk and the hand-held).</summary>
    public static void NoLuck(Pawn pawn)
    {
        if (Current is { } dx)
            Messages.Message("PhobosRadioDx_NoLuck".Translate(pawn.LabelShort.Named("PAWN"), dx.Call.Named("CALL")).Resolve(), new LookTargets(pawn),
                MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>
    /// One try at the pile-up by a colonist at a station: true when the expedition picks them out, and the card is earned. Each try teaches
    /// a little Social, through or not.
    /// </summary>
    public static bool Try(CompRadio station, Pawn op)
    {
        if (Current is not { OnAir: true } dx || Worked(dx)) return false;
        op.skills?.Learn(SkillDefOf.Social, 20f);
        if (LinkTo(station, dx, op) is not { } link) return false;
        RadioOnAir.Hold(op, link.A, link.Band, TryTicks + RadioCallsOnTheGo.LookTicks);
        if (!PileUpRule.StandsOut(link.MarginDb)) return false;
        int social = op.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;
        if (!Rand.Chance((float)PileUpRule.ChancePerTry(social))) return false;
        RadioQsl.Earn(new QslCard
        {
            Place = dx.Place,
            Operator = op.LabelShort,
            OperatorId = op.thingIDNumber,
            Tick = Find.TickManager.TicksAbs,
            Report = RadioQsl.Report(link.MarginDb, link.Mode.keyed),
            Tiles = (int)Find.WorldGrid.ApproxDistanceInTiles(station.parent.Map.Tile, dx.Tile),
            Kind = QslContact.Expedition,
            Band = link.Band,
            Mode = link.Mode,
            Call = dx.Call,
            Area = QslCalls.AreaOf(dx.Tile),
            TileId = dx.TileId,
            Biome = Find.WorldGrid[dx.Tile]?.PrimaryBiome?.defName ?? "",
            Grid = QslCalls.Locator(dx.Tile),
            OurCall = QslCalls.Home(station.parent.Map.Tile),
        }, op);
        if (DefDatabase<ThoughtDef>.GetNamedSilentFail("PhobosRadio_WorkedExpedition") is { } thought) op.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
        if (Seen.Wants("radio.expedition-worked", station.parent, link.Band.defName))
            Seen.Note("radio.expedition-worked", station.parent, dx.Call + ", " + link.Band.label + " by " + op.LabelShort, link.Band.defName);
        return true;
    }
}
