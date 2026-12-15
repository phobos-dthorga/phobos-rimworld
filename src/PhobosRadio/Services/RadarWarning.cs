using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Incidents;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Early warning (Radio 0.74.0; docs/development/radar-and-air-defence.md, row RD7; the owner's cards of 28 Nov 2026). A raid does not exist
/// in RimWorld until it lands, so a radar's warning holds the storyteller's raid back and announces it, as the radio's allied warning does
/// (<see cref="RadioNews"/>), for drop and air raids only (card 2), once (card 3, <see cref="RaidHolds"/>).
/// <para>How long: how far the colony's radars see the raid along its way in (the sum, the horizon, the high ground; RD1 to RD3) ÷ the
/// rules' approach speed at play speed (the owner's card, "by the sum, at play speed"), between the rules' least and most.</para>
/// <para>To know drop from walk-in, the raid's faction, strategy and arrival mode are chosen now, by the game's own methods, into its
/// parms; the game keeps values already set (<c>TryGenerateRaidInfo</c>, read 28 Nov 2026), so the raid that lands is the one announced. It
/// comes from the bearing of its home town (Radio 0.232.0, LM2: the Framework's <c>RaidHomes</c>, which the raid letter names too); before
/// that, of its faction's nearest settlement [A], as the game does not say where raiders come from.</para>
/// <para>Since Radio 0.200.0 a radar that sees over the horizon may see it first, up to a day out (docs/development/radio-over-the-horizon.md, OH6; the owner's card of 4 Dec 2026), and lose it
/// again: then its blip stands where it should be by now, and it is no contact on the scope until something sees it again.</para>
/// <para>Cost: one look each time the storyteller fires a raid on a colony with a radar; then the held raids (a few) once a rare tick.</para>
/// </summary>
public static class RadarWarning
{
    private static readonly MethodInfo? resolveFaction = AccessTools.Method(typeof(IncidentWorker_Raid), "TryResolveRaidFaction");
    private static readonly List<PlanetTile> scratch = new();
    private static readonly FieldInfo? queuedIncidents = AccessTools.Field(typeof(IncidentQueue), "queuedIncidents");

    /// <summary>Holds a fresh storyteller drop or air raid a radar sees coming, and warns of it. True when it was held (the caller skips it).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (!RadioMod.Settings.radarHoldsRaids || RaidHolds.Releasing || fi?.def == null || fi.parms == null) return false;
        if (fi.def.Worker is not IncidentWorker_RaidEnemy worker || fi.parms.forced || fi.parms.quest != null) return false;
        if (fi.parms.target is not Map map || !map.IsPlayerHome) return false;
        var picture = MapComponent_PhobosRadar.For(map);
        if (!picture.AnyEyes) return false;
        if (!worker.CanFireNow(fi.parms) || !Resolve(worker, fi.parms)) return false;
        PawnsArrivalModeDef mode = fi.parms.raidArrivalMode;
        if (mode.walkIn || mode == PawnsArrivalModeDefOf.EmergeFromWater) return false;

        var rules = RadioRulesDef.Current;
        bool air = mode.defName == AirAssaultMode;
        int count = Mathf.Max(1, Mathf.RoundToInt(fi.parms.points / Mathf.Max(1f, rules.radarPointsPerRaider)));
        double squareMetres = count * rules.radarDropPodSquareMetres;
        double height = air ? rules.radarAirRaidMetres : rules.radarDropCarrierMetres;
        float bearing = BearingOf(map, fi.parms, out float fromKm);
        double metres = WarningMetres(picture, map, bearing, squareMetres, height, rules, out Thing? best);
        float hours = best == null ? 0f : Mathf.Min(rules.radarMaximumWarningHours, (float)(metres / 1000.0 / rules.radarApproachKmPerGameHour));
        // Radio 0.200.0: the longer of that and what is seen over the horizon.
        OverHorizonWarning? far = OverHorizon.Warn(picture.OverHorizonPictures, map, bearing, squareMetres, fromKm);
        if (far is { } seen && seen.Watch.FirstHour > hours) (hours, metres) = (seen.Watch.FirstHour, seen.Watch.FirstHour * rules.radarApproachKmPerGameHour * 1000.0);
        else far = null;
        if (hours < rules.radarMinimumWarningHours || best == null && far == null) return false;
        string radar = far?.Receiver.Label ?? best!.LabelShort;

        int now = Find.TickManager.TicksGame;
        int delay = Mathf.RoundToInt(hours * GenDate.TicksPerHour);
        int fireTick = now + delay;
        // Queued, it fires through the storyteller again, then as any raid does; RaidHolds lets it through the other holds.
        Find.Storyteller.incidentQueue.Add(fi.def, fireTick, fi.parms, GenDate.TicksPerDay);
        RaidHolds.MarkHeld(fi, fireTick);
        var raid = new PhobosInboundRaid
        {
            map = map,
            faction = fi.parms.faction,
            heldTick = now,
            fireTick = fireTick,
            bearing = bearing,
            metres = metres,
            countLow = Mathf.Max(1, Mathf.FloorToInt(count * (1f - rules.radarCountBlur * PulsarClock.BlurShare))),
            countHigh = Mathf.CeilToInt(count * (1f + rules.radarCountBlur * PulsarClock.BlurShare)),
            air = air,
            remote = far == null && best!.Map != map,
            overHorizon = far != null,
            squareMetres = (float)squareMetres,
        };
        GameComponent_PhobosRadarWarnings.Current?.Add(raid);
        raid.marker = WorldObject_PhobosRadarContact.Make(raid);
        string text = "PhobosRadar_WarningText".Translate(map.Parent.LabelCap.Named("COLONY"), raid.CountText.Named("COUNT"),
            CompassOf(bearing).Named("BEARING"), delay.ToStringTicksToPeriod().Named("TIME"), radar.Named("RADAR"),
            (air ? "PhobosRadar_KindAir" : "PhobosRadar_KindDrop").Translate().Named("KIND")).Resolve();
        if (far is { } watched)
            text += "\n\n" + (watched.Watch.UnseenHours == 0 ? "PhobosRadarSite_WarningFollowed" : watched.Watch.LastHour == 0 ? "PhobosRadarSite_WarningGaps" : "PhobosRadarSite_WarningLost")
                .Translate(watched.Watch.UnseenHours.Named("UNSEEN"), watched.Watch.LastHour.Named("LAST")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadar_WarningLabel".Translate(), text, LetterDefOf.ThreatSmall,
            new LookTargets(raid.marker != null ? new GlobalTargetInfo(raid.marker) : new GlobalTargetInfo(map.Parent)));
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (far is { } early)
        {
            if (Seen.Wants("radio.over-horizon-raid"))
                Seen.Note("radio.over-horizon-raid", null, raid.CountText + ", " + CompassOf(bearing) + ", " + radar, air ? "air" : "drop", new[]
                {
                    new KeyValuePair<string, double>("firstHour", early.Watch.FirstHour), new KeyValuePair<string, double>("lastHour", early.Watch.LastHour),
                    new KeyValuePair<string, double>("unseenHours", early.Watch.UnseenHours),
                });
            return true;
        }
        if (best!.TryGetComp<CompRadar>() == null && Seen.Wants("radio.passive-radar", best, "raid"))
            Seen.Note("radio.passive-radar", best, raid.CountText + ", " + (metres / 1000.0).ToString("0") + " km", "raid");
        if (Seen.Wants("radio.radar-hold", best))
            Seen.Note("radio.radar-hold", best, raid.CountText + ", " + CompassOf(bearing) + ", " + delay.ToStringTicksToPeriod(),
                air ? "air" : "drop");
        return true;
    }

    /// <summary>The game's queued raid a held raid stands for: the one for its colony and faction due at its tick. Null once it has come.</summary>
    public static QueuedIncident? QueuedFor(PhobosInboundRaid raid)
    {
        foreach (object entry in Find.Storyteller.incidentQueue)
        {
            if (entry is QueuedIncident queued && queued.FireTick == raid.fireTick && queued.FiringIncident?.parms is { } parms
                && parms.target == raid.map && parms.faction == raid.faction && queued.FiringIncident.def?.Worker is IncidentWorker_RaidEnemy)
                return queued;
        }
        return null;
    }

    /// <summary>
    /// A missile reached a held raid on its way in (Radio 0.85.0, RD10; the owner's card of 30 Nov 2026). A hit takes the raiders it accounts
    /// for out of the raid that will land: the queued raid's points fall (<see cref="AirDefenceRule.PointsAfterHits"/>), with the record that
    /// keeps it from being held twice (<see cref="RaidHolds.SetPoints"/>). A raid left with less than its faction can send at all, or less
    /// than half a raider, turns back: it is taken out of the game's queue, with a letter.
    /// </summary>
    public static void ShotAtInbound(PhobosInboundRaid raid, bool hit, float raidersPerHit, Thing? by)
    {
        string kind = raid.air ? "air" : "drop";
        if (!hit)
        {
            if (Seen.Wants("radio.sam-miss-inbound", by, kind)) Seen.Note("radio.sam-miss-inbound", by, AirDefence.Distance(raid.MetresOut) + " out", kind);
            return;
        }
        if (raid.map == null || QueuedFor(raid) is not { } queued) return;
        var rules = RadioRulesDef.Current;
        FiringIncident fi = queued.FiringIncident;
        float before = fi.parms.points;
        float left = (float)AirDefenceRule.PointsAfterHits(before, 1, raidersPerHit, rules.radarPointsPerRaider);
        float least = Mathf.Max(rules.radarPointsPerRaider * 0.5f,
            raid.faction?.def.MinPointsToGeneratePawnGroup(fi.parms.pawnGroupKind ?? PawnGroupKindDefOf.Combat) ?? 0f);
        int down = Mathf.Max(1, Mathf.RoundToInt(raidersPerHit));
        raid.shotDown += down;
        // Radio 0.253.0 (LM4): those shot down are a loss for the town the raid set out from, as those who fall on the colony's ground are.
        Settlement? home = TownLosses.ShotDown(fi.parms, down);
        // Radio 0.486.0 (FA15): their people shot down are a wrong the colony did them, kept a year on the Framework's ledger; it changes nothing in play.
        if (raid.faction != null)
            GameComponent_PhobosWars.Current?.NoteColonyWrong(raid.faction, PhobosColonyWrongKind.ShotDown, raid.map.Tile, Find.TickManager.TicksGame);
        if (left < least && queuedIncidents?.GetValue(Find.Storyteller.incidentQueue) is List<QueuedIncident> queue && queue.Remove(queued))
        {
            RaidHolds.Forget(fi);
            string who = raid.identified && raid.faction != null ? raid.faction.Name : "PhobosRadar_UnknownContacts".Translate().Resolve();
            string text = "PhobosAirDefence_TurnedBackText".Translate(raid.map.Parent.LabelCap.Named("COLONY"), who.Named("WHO"),
                raid.shotDown.Named("DOWN")).Resolve();
            // Named only once the raid is known for what it is: an unknown contact's town is not known either.
            if (home != null && raid.identified)
                text += "\n\n" + "PhobosAirDefence_TurnedBackHome".Translate(home.LabelCap.Named("TOWN")).Resolve();
            Find.LetterStack.ReceiveLetter("PhobosAirDefence_TurnedBackLabel".Translate(), text, LetterDefOf.PositiveEvent, new LookTargets(raid.map.Parent));
            RadioLog.Add(RadioLogKind.Diplomacy, text);
            if (Seen.Wants("radio.sam-raid-turned-back", by, kind))
                Seen.Note("radio.sam-raid-turned-back", by, before.ToString("0") + " points, " + raid.shotDown + " shot down", kind);
            GameComponent_PhobosRadarWarnings.Current?.Remove(raid);
            return;
        }
        left = Mathf.Max(left, least);
        if (!RaidHolds.SetPoints(fi, left)) fi.parms.points = left;
        int count = Mathf.Max(1, Mathf.RoundToInt(left / Mathf.Max(1f, rules.radarPointsPerRaider)));
        raid.countLow = Mathf.Max(1, Mathf.FloorToInt(count * (1f - rules.radarCountBlur * PulsarClock.BlurShare)));
        raid.countHigh = Mathf.CeilToInt(count * (1f + rules.radarCountBlur * PulsarClock.BlurShare));
        Messages.Message("PhobosAirDefence_InboundHit".Translate(raid.map.Parent.LabelCap.Named("COLONY"), raid.CountText.Named("COUNT")),
            raid.marker is { Destroyed: false } ? new LookTargets(new GlobalTargetInfo(raid.marker)) : new LookTargets(raid.map.Parent),
            MessageTypeDefOf.PositiveEvent, false);
        if (Seen.Wants("radio.sam-raid-thinned", by, kind))
            Seen.Note("radio.sam-raid-thinned", by, before.ToString("0") + " to " + left.ToString("0") + " points", kind);
    }

    /// <summary>The air assault's arrival mode (D'thorga Framework's vehicles): raiders' aircraft, flying in low.</summary>
    public const string AirAssaultMode = "PhobosAirAssault";

    /// <summary>The raid's faction, strategy and arrival mode, chosen by the game's own methods in its own order. False if any fails.</summary>
    internal static bool Resolve(IncidentWorker_RaidEnemy worker, IncidentParms parms)
    {
        if (parms.faction == null)
        {
            if (resolveFaction == null || resolveFaction.Invoke(worker, new object[] { parms }) is not true || parms.faction == null) return false;
        }
        worker.ResolveRaidStrategy(parms, parms.pawnGroupKind ?? PawnGroupKindDefOf.Combat);
        if (parms.raidStrategy == null) return false;
        if (parms.raidArrivalMode == null && !worker.TryResolveRaidArriveMode(parms)) return false;
        return parms.raidArrivalMode != null;
    }

    /// <summary>
    /// The bearing a raid comes from (Radio 0.232.0, LM2): its home town's (the Framework's <see cref="RaidHomes"/>, chosen now if it has none
    /// yet), with how far off it is in km at the radars' own scale; else, for a raid with no home town, as <see cref="BearingOf(Map, Faction, out float)"/>.
    /// </summary>
    public static float BearingOf(Map map, IncidentParms parms, out float km)
    {
        if (RaidHomes.For(parms) is { } home && home.Tile != map.Tile && WorldPlaces.SameLayer(map.Tile, home.Tile))
        {
            km = WorldPlaces.TilesApart(map.Tile, home.Tile) * RadioRulesDef.Current.radarMetresPerWorldTile / 1000f;
            if (Seen.Wants("radio.radar-bearing-home", null)) Seen.Note("radio.radar-bearing-home", null, home.LabelCap + ", " + CompassOf(Find.WorldGrid.GetHeadingFromTo(map.Tile, home.Tile)));
            return Find.WorldGrid.GetHeadingFromTo(map.Tile, home.Tile);
        }
        return BearingOf(map, parms.faction, out km);
    }

    /// <summary>The bearing the raid comes from: its faction's nearest settlement, else one of the compass's, the same for the same raid.</summary>
    public static float BearingOf(Map map, Faction? faction) => BearingOf(map, faction, out _);

    /// <summary>The same, with how far off that settlement is, in km at the radars' own scale: nothing comes from farther.</summary>
    public static float BearingOf(Map map, Faction? faction, out float km)
    {
        km = float.PositiveInfinity;
        PlanetTile home = map.Tile;
        Settlement? nearest = null;
        float best = float.MaxValue;
        if (faction != null)
        {
            foreach (Settlement settlement in Find.WorldObjects.Settlements)
            {
                if (settlement.Faction != faction) continue;
                float d = WorldPlaces.TilesApart(home, settlement.Tile);
                if (d < best)
                {
                    best = d;
                    nearest = settlement;
                }
            }
        }
        if (nearest != null && nearest.Tile != home)
        {
            km = best * RadioRulesDef.Current.radarMetresPerWorldTile / 1000f;
            return Find.WorldGrid.GetHeadingFromTo(home, nearest.Tile);
        }
        return Rand.RangeSeeded(0f, 360f, Gen.HashCombineInt(home.tileId, Find.TickManager.TicksGame / GenDate.TicksPerHour));
    }

    /// <summary>
    /// How far out the colony's radars see a raid coming in along a bearing, in metres; the radar that sees it farthest. A radar of the colony
    /// sees along the bearing as far as its sum and horizon allow, short of the first high ground standing over the line. A radar of another
    /// colony, by data link, sees the part of the way in that passes within its reach (flat ground taken, an approximation [A]), and since Radio
    /// 0.173.0 tells of it a picture later, by how far the raid has come on meanwhile (DL45). A passive radar (Radio 0.192.0, RU23) follows it as far out as a
    /// broadcast's echo is heard the whole way in, short of the first high ground on its own side.
    /// </summary>
    public static double WarningMetres(MapComponent_PhobosRadar picture, Map map, float bearing, double squareMetres, double heightMetres,
        RadioRulesDef rules, out Thing? best)
    {
        best = null;
        double farthest = 0.0;
        PlanetTile home = map.Tile;
        double tileMetres = rules.radarMetresPerWorldTile;
        foreach (CompRadar radar in picture.Watching())
        {
            double reach = radar.SeesMetres(squareMetres, heightMetres);
            double along;
            if (radar.parent.Map == map)
            {
                along = ShortOfHighGround(home, bearing, reach, radar.HeightMetres, heightMetres, rules);
            }
            else
            {
                PlanetTile from = radar.parent.Map.Tile;
                // Radio 0.97.1: a radar on another layer of the world (an orbital home) sees nothing of a raid's way in here.
                if (!WorldPlaces.SameLayer(home, from)) continue;
                double apart = Find.WorldGrid.ApproxDistanceInTiles(home, from) * tileMetres;
                double towards = apart * Math.Cos((Find.WorldGrid.GetHeadingFromTo(home, from) - bearing) * Mathf.Deg2Rad);
                double spare = towards * towards - apart * apart + reach * reach;
                along = spare < 0 ? 0 : towards + Math.Sqrt(spare);
                along -= picture.RefreshTicksOf(radar.parent.Map) / (double)GenDate.TicksPerHour * rules.radarApproachKmPerGameHour * 1000.0;
            }
            if (along > farthest)
            {
                farthest = along;
                best = radar.parent;
            }
        }
        foreach (PassiveEye eye in picture.Passive)
        {
            double along = PassiveRadar.AlongMetres(eye, bearing, heightMetres, squareMetres, rules);
            if (along <= farthest) continue;
            along = ShortOfHighGround(home, bearing, along, eye.HeightMetres, heightMetres, rules);
            if (along <= farthest) continue;
            farthest = along;
            best = eye.Station.parent;
        }
        return farthest;
    }

    /// <summary>A reach along a bearing from home, cut short half a tile before the first high ground that stands over the line.</summary>
    private static double ShortOfHighGround(PlanetTile home, float bearing, double reach, double fromMetres, double heightMetres, RadioRulesDef rules)
    {
        double tileMetres = rules.radarMetresPerWorldTile;
        int steps = Mathf.FloorToInt((float)(reach / tileMetres));
        PlanetTile at = home;
        for (int i = 1; i <= steps; i++)
        {
            at = StepAlong(home, at, bearing);
            if (!at.Valid) break;
            if (MapComponent_PhobosRadar.Shadowed(home, at, fromMetres, heightMetres, i * tileMetres, rules)) return Math.Min(reach, (i - 0.5) * tileMetres);
        }
        return reach;
    }

    /// <summary>One tile further out from home along a bearing: the neighbour that keeps closest to it.</summary>
    public static PlanetTile StepAlong(PlanetTile home, PlanetTile here, float bearing)
    {
        WorldGrid grid = Find.WorldGrid;
        grid.GetTileNeighbors(here, scratch);
        float hereDistance = here == home ? 0f : grid.ApproxDistanceInTiles(home, here);
        PlanetTile pick = PlanetTile.Invalid;
        float bestOff = float.MaxValue;
        foreach (PlanetTile next in scratch)
        {
            if (grid.ApproxDistanceInTiles(home, next) <= hereDistance) continue;
            float off = Mathf.Abs(Mathf.DeltaAngle(grid.GetHeadingFromTo(home, next), bearing));
            if (off < bestOff)
            {
                bestOff = off;
                pick = next;
            }
        }
        return pick;
    }

    /// <summary>A bearing as a compass point: "north-east".</summary>
    public static string CompassOf(float bearing)
    {
        int point = Mathf.RoundToInt(((bearing % 360f) + 360f) % 360f / 45f) % 8;
        return ("PhobosRadar_Compass" + point).Translate();
    }
}

/// <summary>A raid a radar is holding back, until it lands (Radio 0.74.0). Saved.</summary>
public sealed class PhobosInboundRaid : IExposable
{
    public Map? map;
    public Faction? faction;
    public int heldTick;
    public int fireTick;
    public float bearing;
    public double metres;
    public int countLow;
    public int countHigh;
    public bool air;
    public bool remote;
    public bool identified;
    /// <summary>Radio 0.484.0 (EB1 to EB5): what the colony made of its call on guard as another faction's flight, weighed once as it first comes in sight; and whether the
    /// listener believed it, so the batteries hold and the radar names it only once it is close.</summary>
    public ClaimOutcome claim = ClaimOutcome.NoClaim;
    public bool claimWeighed, claimBelieved;
    /// <summary>The faction it claimed to be, for the warning's letter.</summary>
    public Faction? claimed;
    /// <summary>Raiders air defence has shot out of it on its way in (Radio 0.85.0).</summary>
    public int shotDown;
    public WorldObject_PhobosRadarContact? marker;
    /// <summary>Radio 0.126.0 (RR2): whether the raid has been put on the net, and its landing called.</summary>
    public bool announced;
    public bool landingCalled;
    /// <summary>Radio 0.126.0 (RR3): the colonists who heard the radar's call on the net.</summary>
    public List<Pawn>? warned;

    public string CountText => countLow == countHigh ? countLow.ToString() : "PhobosRadar_CountRange".Translate(countLow.Named("LOW"), countHigh.Named("HIGH")).Resolve();

    /// <summary>How far through its warning it is now, 0 to 1.</summary>
    public float Progress => fireTick <= heldTick ? 1f : Mathf.Clamp01((Find.TickManager.TicksGame - heldTick) / (float)(fireTick - heldTick));

    /// <summary>How far out it is now, in metres: closing at a steady rate from where it was first seen.</summary>
    public double MetresOut => metres * (1f - Progress);

    /// <summary>Radio 0.200.0: first seen over the horizon, so it may be out of sight on its way; and what it shows a radar, in square metres.</summary>
    public bool overHorizon;
    public float squareMetres;
    private int sightTick = -999999;
    private bool inSight = true;

    /// <summary>Whether any radar of the colony's sees it where it is now. Asked again every 250 ticks. One that an ordinary radar warned of is seen all the way in.</summary>
    public bool InSight
    {
        get
        {
            if (!overHorizon || map == null) return true;
            int now = Find.TickManager.TicksGame;
            if (now - sightTick < GenTicks.TickRareInterval && now >= sightTick) return inSight;
            sightTick = now;
            return inSight = LookForIt(map);
        }
    }

    private bool LookForIt(Map home)
    {
        var rules = RadioRulesDef.Current;
        var picture = MapComponent_PhobosRadar.For(home);
        double away = MetresOut;
        if (RadarWarning.WarningMetres(picture, home, bearing, squareMetres, air ? rules.radarAirRaidMetres : rules.radarDropCarrierMetres, rules, out _) >= away) return true;
        UnityEngine.Vector3 at = OverHorizon.PointAt(Find.WorldGrid.GetTileCenter(home.Tile), bearing, (float)(away / 1000.0));
        return picture.OverHorizonPictures.Any(far => OverHorizon.Sees(far, at, squareMetres));
    }

    /// <summary>With people at a radar that sees it over the horizon, it is told apart sooner.</summary>
    public float Sooner => !overHorizon || map == null ? 1f
        : MapComponent_PhobosRadar.For(map).OverHorizonPictures.Where(static far => far.Coming).Select(static far => far.Sooner).DefaultIfEmpty(1f).Max();

    public RadarIdentity Identity => identified ? MapComponent_PhobosRadar.Standing(faction) : RadarIdentity.Unknown;

    public void ExposeData()
    {
        Scribe_References.Look(ref map, "map");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref heldTick, "heldTick");
        Scribe_Values.Look(ref fireTick, "fireTick");
        Scribe_Values.Look(ref bearing, "bearing");
        Scribe_Values.Look(ref metres, "metres");
        Scribe_Values.Look(ref countLow, "countLow");
        Scribe_Values.Look(ref countHigh, "countHigh");
        Scribe_Values.Look(ref air, "air");
        Scribe_Values.Look(ref remote, "remote");
        Scribe_Values.Look(ref identified, "identified");
        Scribe_Values.Look(ref claim, "claim");
        Scribe_Values.Look(ref claimWeighed, "claimWeighed");
        Scribe_Values.Look(ref claimBelieved, "claimBelieved");
        Scribe_References.Look(ref claimed, "claimed");
        Scribe_Values.Look(ref shotDown, "shotDown");
        Scribe_Values.Look(ref overHorizon, "overHorizon");
        Scribe_Values.Look(ref squareMetres, "squareMetres");
        Scribe_References.Look(ref marker, "marker");
        Scribe_Values.Look(ref announced, "announced");
        Scribe_Values.Look(ref landingCalled, "landingCalled");
        Scribe_Collections.Look(ref warned, "warned", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) warned?.RemoveAll(pawn => pawn == null);
    }
}

/// <summary>
/// The raids radars are holding back (Radio 0.74.0, rows RD7 to RD9): identified partway through the warning, with a letter (the owner's
/// card of 28 Nov 2026, "unknown, then identified"), sooner with a colonist on watch or the plot extractor; gone once they land. Saved.
/// <para>Cost: one look at a few entries once every 250 ticks.</para>
/// </summary>
public class GameComponent_PhobosRadarWarnings : GameComponent
{
    private const int LookTicks = 250;
    /// <summary>How long a held raid stays after it was due, in case the game's queue tries it again (its retries last a day).</summary>
    private const int StayAfterTicks = GenDate.TicksPerHour;

    private List<PhobosInboundRaid> inbound = new();

    public GameComponent_PhobosRadarWarnings(Game game) { }

    public static GameComponent_PhobosRadarWarnings? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosRadarWarnings>();

    public IReadOnlyList<PhobosInboundRaid> Inbound => inbound;

    public void Add(PhobosInboundRaid raid) => inbound.Add(raid);

    /// <summary>A held raid that will not come after all (air defence turned it back): its blip goes with it.</summary>
    public void Remove(PhobosInboundRaid raid)
    {
        if (raid.marker is { Destroyed: false }) raid.marker.Destroy();
        inbound.Remove(raid);
    }

    /// <summary>The raid held for this colony at these ticks: how a missile in flight finds its raid again, a save and load between.</summary>
    public PhobosInboundRaid? HeldAt(Map map, int heldTick, int fireTick)
    {
        foreach (PhobosInboundRaid raid in inbound)
            if (raid.map == map && raid.heldTick == heldTick && raid.fireTick == fireTick) return raid;
        return null;
    }

    /// <summary>Whether the radar has identified a raid of this faction held for this colony (and not yet an hour landed).</summary>
    public bool IdentifiedFor(Map map, Faction faction)
    {
        foreach (PhobosInboundRaid raid in inbound)
            if (raid.map == map && raid.faction == faction && raid.identified) return true;
        return false;
    }

    public bool AnyUnknownFor(Map map) => inbound.Any(r => r.map == map && !r.identified && Find.TickManager.TicksGame < r.fireTick);

    /// <summary>The held raids on a colony's way, as contacts on its scope.</summary>
    public void AddContacts(Map map, List<RadarContact> into)
    {
        int now = Find.TickManager.TicksGame;
        foreach (PhobosInboundRaid raid in inbound)
        {
            if (raid.map != map || now >= raid.fireTick || !raid.InSight) continue;
            into.Add(new RadarContact
            {
                Key = raid,
                Kind = RadarContactKind.Raid,
                Identity = raid.Identity,
                Label = raid.identified && raid.faction != null ? raid.faction.Name : "PhobosRadar_UnknownContacts".Translate().Resolve(),
                Faction = raid.identified ? raid.faction : null,
                BearingDegrees = raid.bearing,
                RangeMetres = raid.MetresOut,
                HeightMetres = raid.air ? RadioRulesDef.Current.radarAirRaidMetres : RadioRulesDef.Current.radarDropCarrierMetres,
                Remote = raid.remote,
                Rough = raid.overHorizon && raid.MetresOut > OverHorizonRulesDef.Current.nearestKm * 1000f,
                Count = raid.CountText,
            });
        }
    }

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % LookTicks != 0) return;
        // Radio 0.128.0 (RR5): something falling alone on a home map, followed down.
        RadarLastTrack.Look();
        LookForInbound();
        // Radio 0.192.0 (RU28): the console's bell.
        RadarOnTheNet.WatchAlarms();
        if (inbound.Count == 0) return;
        for (int i = inbound.Count - 1; i >= 0; i--)
        {
            PhobosInboundRaid raid = inbound[i];
            if (raid.map == null || now >= raid.fireTick + StayAfterTicks)
            {
                if (raid.marker is { Destroyed: false }) raid.marker.Destroy();
                inbound.RemoveAt(i);
                continue;
            }
            // Radio 0.126.0 (RR1 to RR3): the radar alarm and the call on the net once a raid is held, and the second call as it lands.
            if (!raid.announced)
            {
                raid.announced = true;
                RadarOnTheNet.Held(raid);
            }
            if (now >= raid.fireTick)
            {
                if (!raid.landingCalled)
                {
                    raid.landingCalled = true;
                    RadarOnTheNet.Landed(raid);
                }
                continue;
            }
            if (!raid.identified && raid.InSight)
            {
                int? skill = MapComponent_PhobosRadar.For(raid.map).WatchSkill();
                // Radio 0.484.0 (EB1 to EB6): an air raid calls on guard as another faction's flight as it first comes in sight.
                if (!raid.claimWeighed) Claimed(raid);
                if (!raid.identified && (raid.claimBelieved ? raid.Progress >= EnemyClaims.CloseShare
                    : now >= raid.heldTick + MapComponent_PhobosRadar.IdentifyShare(skill) / raid.Sooner * (raid.fireTick - raid.heldTick)))
                {
                    raid.identified = true;
                    Identified(raid, skill);
                }
            }
            // Radio 0.85.0: the colony's missile batteries fire at it while it is inside their envelopes; Radio 0.484.0 (EB5): not while a believed claim holds them.
            if (raid.identified || !raid.claimBelieved) AirDefence.EngageInbound(raid, now);
        }
    }

    /// <summary>
    /// A missile or shell on its way to a colony warns even with no scope open: while one is in flight towards the player, each colony with a
    /// radar watching looks, once every 250 ticks, and its first sight of it sends the letter. Nothing in flight, nothing asked.
    /// </summary>
    private static void LookForInbound()
    {
        bool asked = false;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.GetComponent<MapComponent_PhobosRadar>() is not { } picture || !picture.AnyEyes) continue;
            if (!asked)
            {
                if (!RadarTargets.AnyInbound()) return;
                asked = true;
            }
            picture.Contacts();
        }
    }

    /// <summary>
    /// An air raid's claim on guard, weighed once (EB1 to EB6): believed, the batteries hold and the radar names it only once it is close; seen through, it is named at once, and the
    /// faction it claimed to be hears of it.
    /// </summary>
    private static void Claimed(PhobosInboundRaid raid)
    {
        raid.claimWeighed = true;
        if (!raid.air || raid.faction == null || raid.map == null) return;
        ClaimVerdict verdict = EnemyClaims.Weigh(raid.map, raid.faction, named: false);
        (raid.claim, raid.claimed, raid.claimBelieved) = (verdict.Outcome, verdict.Claimed, verdict.Outcome == ClaimOutcome.Believed);
        EnemyClaims.Logged(raid.map, verdict);
        if (verdict.Outcome != ClaimOutcome.SeenThrough) return;
        raid.identified = true;
        Identified(raid, MapComponent_PhobosRadar.For(raid.map).WatchSkill(), EnemyClaims.Caught(raid.map, raid.faction, verdict));
    }

    private static void Identified(PhobosInboundRaid raid, int? skill, string? caught = null)
    {
        string who = raid.faction?.Name ?? "PhobosRadar_UnknownFaction".Translate().Resolve();
        string time = (raid.fireTick - Find.TickManager.TicksGame).ToStringTicksToPeriod();
        string text = "PhobosRadar_IdentifiedText".Translate(raid.map!.Parent.LabelCap.Named("COLONY"), who.Named("FACTION"), raid.CountText.Named("COUNT"),
            RadarWarning.CompassOf(raid.bearing).Named("BEARING"), time.Named("TIME")).Resolve();
        // Framework 0.534.0 (VR2): a faction VehicleRaid Framework has vehicles set for may bring them; never more than "may".
        if (RaidVehicles.MayBring(raid.faction)) text += "\n\n" + "PhobosRadio_RaidMayBringVehicles".Translate(who.Named("FACTION")).Resolve();
        // Radio 0.484.0 (EB5, EB6): how its call on guard was seen through, or that it had been believed until now.
        if (caught != null) text += "\n\n" + caught;
        else if (raid.claimBelieved && raid.claimed != null) text += "\n\n" + "PhobosEnemyClaim_WasBelieved".Translate(raid.claimed.Name.Named("CLAIMED")).Resolve();
        LetterDef letter = MapComponent_PhobosRadar.Standing(raid.faction) == RadarIdentity.Hostile ? LetterDefOf.ThreatBig : LetterDefOf.NeutralEvent;
        Find.LetterStack.ReceiveLetter("PhobosRadar_IdentifiedLabel".Translate(who.Named("FACTION")), text, letter,
            new LookTargets(raid.marker is { Destroyed: false } ? new GlobalTargetInfo(raid.marker) : new GlobalTargetInfo(raid.map.Parent)));
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.radar-identified", null, skill == null ? "unmanned" : "watched"))
            Seen.Note("radio.radar-identified", null, who + ", " + time + " out", skill == null ? "unmanned" : "watched");
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref inbound, "PhobosRadar_Inbound", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            inbound ??= new List<PhobosInboundRaid>();
            inbound.RemoveAll(r => r == null || r.map == null);
        }
    }
}

/// <summary>
/// A held raid on the world map (Radio 0.74.0, row RD8): a blip that closes on the colony along its bearing as the warning runs out, then
/// goes. Drawn as a diamond in its identity's colour; the expanded icon is the same. Saved.
/// </summary>
public class WorldObject_PhobosRadarContact : WorldObject
{
    private PhobosInboundRaid? held;
    private PlanetTile home = PlanetTile.Invalid;
    private PlanetTile start = PlanetTile.Invalid;

    public static WorldObject_PhobosRadarContact? Make(PhobosInboundRaid raid)
    {
        if (raid.map == null || RadarContactDefOf.PhobosRadio_RadarContact == null) return null;
        PlanetTile home = raid.map.Tile;
        PlanetTile start = home;
        int steps = Mathf.Max(1, Mathf.RoundToInt((float)(raid.metres / RadioRulesDef.Current.radarMetresPerWorldTile)));
        for (int i = 0; i < steps; i++)
        {
            PlanetTile next = RadarWarning.StepAlong(home, start, raid.bearing);
            if (!next.Valid) break;
            start = next;
        }
        var contact = (WorldObject_PhobosRadarContact)WorldObjectMaker.MakeWorldObject(RadarContactDefOf.PhobosRadio_RadarContact!);
        contact.held = raid;
        contact.home = home;
        contact.start = start;
        contact.Tile = start;
        Find.WorldObjects.Add(contact);
        return contact;
    }

    /// <summary>Its raid, kept by the warnings' component (which saves it); found again after a load.</summary>
    private PhobosInboundRaid? raid => held ??= GameComponent_PhobosRadarWarnings.Current?.Inbound.FirstOrDefault(r => r.marker == this);

    private RadarIdentity Identity => raid?.Identity ?? RadarIdentity.Unknown;

    public override Vector3 DrawPos
    {
        get
        {
            if (raid == null || !home.Valid || !start.Valid) return base.DrawPos;
            Vector3 from = Find.WorldGrid.GetTileCenter(start);
            Vector3 to = Find.WorldGrid.GetTileCenter(home);
            return Vector3.Slerp(from, to, raid.Progress);
        }
    }

    public override Material Material => RadarSymbols.BlipMaterial(Identity);

    public override Texture2D ExpandingIcon => RadarSymbols.Blip(Identity);

    public override Color ExpandingIconColor => Color.white;

    public override string Label => raid == null ? base.Label
        : raid.identified && raid.faction != null ? "PhobosRadar_ContactLabelKnown".Translate(raid.faction.Name.Named("FACTION")).Resolve()
        : "PhobosRadar_UnknownContacts".Translate().Resolve();

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        if (raid?.map == null) return text;
        string line = "PhobosRadar_ContactInspect".Translate(raid.CountText.Named("COUNT"), raid.map.Parent.LabelCap.Named("COLONY"),
            Mathf.Max(0, raid.fireTick - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve();
        if (!raid.InSight) line += "\n" + "PhobosRadarSite_ContactUnseen".Translate().Resolve();
        if (raid.shotDown > 0) line += "\n" + "PhobosAirDefence_ContactShotDown".Translate(raid.shotDown.Named("DOWN")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    protected override void Tick()
    {
        base.Tick();
        if (raid == null || raid.map == null || Find.TickManager.TicksGame >= raid.fireTick) Destroy();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref home, "PhobosRadar_Home");
        Scribe_Values.Look(ref start, "PhobosRadar_Start");
    }
}

/// <summary>The world contact's Def, looked up when first wanted (the radar's Defs load from their own folder only once its pictures are in).</summary>
public static class RadarContactDefOf
{
    private static WorldObjectDef? contact;

    public static WorldObjectDef? PhobosRadio_RadarContact => contact ??= DefDatabase<WorldObjectDef>.GetNamedSilentFail("PhobosRadio_RadarContact");
}
