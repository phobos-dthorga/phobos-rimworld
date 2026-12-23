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

/// <summary>A caravan's last position report at the roll call (Radio 0.82.0, RN3): saved for each of its colonists.</summary>
public sealed class RollCallReport : IExposable
{
    public int tick;
    public string text = "";

    public RollCallReport() { }

    public RollCallReport(int tick, string text)
    {
        this.tick = tick;
        this.text = text;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "tick");
        Scribe_Values.Look(ref text, "text", "");
    }
}

/// <summary>
/// Net control and the roll call (Radio 0.82.0; docs/development/radio-life-on-the-air.md, RN3). At the rules' two hours of each colony's day,
/// the colonist on watch calls each of the player's caravans whose nearest home it is: one that answers gives a position report for the Log
/// and its colonists a small "checked in" mood; one with a radio that does not, or one heard before that no longer is, is not heard from, and
/// an alert names its colonists with their last report. Allies in reach check in at the same time; with nobody on watch, one due misses it.
/// Behind the setting "A roll call twice a day", on.
/// <para>Cost: twice a game day for each colony with a station: one reach search for each away caravan (the evening call's own), and the
/// faction calls' list of towns in reach, kept a game hour. The alert reads the list made at the roll call.</para>
/// </summary>
public static class RadioRollCall
{
    private static Dictionary<Pawn, RollCallReport> lastHeard = new();
    private static readonly Dictionary<Map, int> calledHour = new();
    private static readonly Dictionary<Map, List<Pawn>> notHeard = new();

    public static void Clear()
    {
        lastHeard = new Dictionary<Pawn, RollCallReport>();
        calledHour.Clear();
        notHeard.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref lastHeard, "PhobosRadio_RollCallLastHeard", LookMode.Reference, LookMode.Deep, ref heardKeys, ref heardValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            lastHeard ??= new Dictionary<Pawn, RollCallReport>();
            lastHeard.RemoveAll(pair => pair.Key == null || pair.Value == null);
        }
    }

    private static List<Pawn>? heardKeys;
    private static List<RollCallReport>? heardValues;

    /// <summary>A colonist's last report, or null.</summary>
    public static RollCallReport? LastOf(Pawn pawn) => lastHeard.TryGetValue(pawn, out RollCallReport? held) ? held : null;

    /// <summary>The colonists not heard from at the last roll call, still away and alive.</summary>
    public static IEnumerable<Pawn> NotHeardNow()
    {
        if (!RadioMod.Settings.rollCall) yield break;
        foreach (List<Pawn> pawns in notHeard.Values)
            foreach (Pawn pawn in pawns)
                if (!pawn.Dead && !pawn.Destroyed && pawn.GetCaravan() != null) yield return pawn;
    }

    /// <summary>Once a game hour: a roll call on each colony whose hour it is.</summary>
    public static void Hourly()
    {
        if (!RadioMod.Settings.rollCall) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map)) continue;
            int hour = GenLocalDate.HourOfDay(map);
            if (!NetworkRule.RollCallHour(hour, rules.rollCallMorningHour, rules.rollCallEveningHour)) continue;
            int stamp = Find.TickManager.TicksGame / GenDate.TicksPerHour;
            if (calledHour.TryGetValue(map, out int last) && last == stamp) continue;
            calledHour[map] = stamp;
            Call(map, rules);
        }
    }

    /// <summary>The roll call on one colony now (the dev action calls it too). Null when made, or why not.</summary>
    public static string? Call(Map map, RadioRulesDef rules)
    {
        RadioWatchState state = RadioWatch.Of(map, fresh: true);
        if (!state.HasStation) return "PhobosRadioRollCall_NoStation".Translate().Resolve();
        Pawn? op = state.Reached;
        List<FactionDoctorLink> allies = RadioDiplomacy.InReach(map).Where(link => link.Faction.PlayerRelationKind == FactionRelationKind.Ally).ToList();
        if (op == null)
        {
            RadioLog.Add(RadioLogKind.Watch, "PhobosRadioRollCall_NoWatch".Translate(map.Parent.LabelCap.Named("COLONY")).Resolve());
            foreach (FactionDoctorLink link in allies) MissedCheckIn(link.Faction, rules);
            if (Seen.Wants("radio.roll-call", null, "no watch")) Seen.Note("radio.roll-call", null, map.Parent.LabelCap, "no watch");
            return null;
        }
        var missing = new List<Pawn>();
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != Faction.OfPlayer || WorldPlaces.NearestHome(caravan.Tile, out _)?.Map != map) continue;
            List<Pawn> members = caravan.PawnsListForReading.Where(p => p.IsColonist && !p.Dead).ToList();
            if (members.Count == 0) continue;
            bool reached = members.Any(member => RemoteReach.Of(member).Any(home => home.Home == map
                && rules.MarginBands.Classify(home.MarginDb) != LinkOutcome.NoContact));
            if (reached)
            {
                string report = Report(caravan, map, members);
                int now = Find.TickManager.TicksGame;
                foreach (Pawn member in members)
                {
                    lastHeard[member] = new RollCallReport(now, report);
                    member.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioNetworkDefOf.PhobosRadio_CheckedIn);
                }
                RadioLog.Add(RadioLogKind.Watch, "PhobosRadioRollCall_Heard".Translate(op.LabelShort.Named("OPERATOR"), report.Named("REPORT")).Resolve());
                // Radio 0.109.0 (slice F): the caravan's answer turns the colony's beams toward it.
                RadioBeams.Heard(map.Tile, caravan.Tile, members.SelectMany(member => RemoteReach.Of(member)).Where(home => home.Home == map)
                    .Select(home => home.MarginDb).DefaultIfEmpty(0).Max());
                if (Seen.Wants("radio.roll-call", members[0], "answered"))
                    Seen.Note("radio.roll-call", members[0], caravan.LabelCap + ", " + report, "answered");
                continue;
            }
            bool radio = CaravanRadios.BestHandheld(caravan) != null;
            if (!NetworkRule.NotHeardFrom(false, radio, members.Any(m => lastHeard.ContainsKey(m)))) continue;
            missing.AddRange(members);
            RadioLog.Add(RadioLogKind.Watch, "PhobosRadioRollCall_NotHeard".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve());
            if (Seen.Wants("radio.roll-call", members[0], "not heard")) Seen.Note("radio.roll-call", members[0], caravan.LabelCap, "not heard");
        }
        notHeard[map] = missing;
        foreach (FactionDoctorLink link in allies)
        {
            if (RadioDiplomacy.CheckInRefusal(link.Faction) != null) continue;
            string reply = RadioDiplomacy.CheckIn(op, link.Faction, link);
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioRollCall_AllyCheckedIn".Translate(reply.Named("REPLY")).Resolve());
            if (Seen.Wants("radio.roll-call-check-in", op, "answered")) Seen.Note("radio.roll-call-check-in", op, link.Faction.Name, "answered");
        }
        // Colonists back home, or gone, need no last report.
        lastHeard.RemoveAll(pair => pair.Key.Dead || pair.Key.Destroyed || pair.Key.GetCaravan() == null && pair.Key.Spawned);
        return null;
    }

    /// <summary>A caravan's position report: where it is, how far and which way from home, and how it fares.</summary>
    private static string Report(Caravan caravan, Map map, List<Pawn> members)
    {
        int hurt = members.Count(p => p.Downed || p.health.HasHediffsNeedingTend());
        float tiles = SpacePath.Apart(map.Tile, caravan.Tile);
        string bearing = RadarWarning.CompassOf(Find.WorldGrid.GetHeadingFromTo(map.Tile, caravan.Tile));
        string fares = hurt == 0 ? "PhobosRadioRollCall_AllWell".Translate().Resolve() : "PhobosRadioRollCall_Hurt".Translate(hurt.Named("COUNT")).Resolve();
        return "PhobosRadioRollCall_Report".Translate(caravan.LabelCap.Named("CARAVAN"), WorldPlaces.Describe(caravan.Tile).Named("PLACE"),
            WorldDistance.Text(WorldDistance.KmOfTiles(tiles)).Named("KM"), bearing.Named("BEARING"), fares.Named("FARES")).Resolve();
    }

    /// <summary>An ally due a check-in called and nobody was on watch: a little goodwill, and it calls again after the usual wait.</summary>
    private static void MissedCheckIn(Faction faction, RadioRulesDef rules)
    {
        if (!NetworkRule.CheckInMissed(RadioDiplomacy.CheckInRefusal(faction) == null, onWatch: false)) return;
        Faction.OfPlayer.TryAffectGoodwillWith(faction, -rules.checkInMissedGoodwill, canSendMessage: false, canSendHostilityLetter: false,
            RadioNetworkDefOf.PhobosRadio_MissedCheckIn);
        GameComponent_PhobosRadioDiplomacy.Current?.CheckedIn(faction);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioRollCall_MissedCheckIn".Translate(faction.Name.Named("FACTION"),
            rules.checkInMissedGoodwill.Named("GOODWILL")).Resolve());
        if (Seen.Wants("radio.roll-call-check-in", null, "missed")) Seen.Note("radio.roll-call-check-in", null, faction.Name, "missed");
    }
}

/// <summary>
/// The colonists the last roll call did not hear from (Radio 0.82.0, RN3), with their last reports. Reads the list the roll call made, kept
/// a second: it works nothing out.
/// </summary>
public class Alert_PhobosRadioNotHeardFrom : Alert
{
    private List<Pawn> held = new();
    private int heldTick = -1;

    public Alert_PhobosRadioNotHeardFrom()
    {
        defaultLabel = "PhobosRadioRollCall_AlertLabel".Translate();
        defaultPriority = AlertPriority.Medium;
    }

    private List<Pawn> Pawns
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - heldTick >= 60 || now < heldTick)
            {
                held = RadioRollCall.NotHeardNow().ToList();
                heldTick = now;
            }
            return held;
        }
    }

    public override AlertReport GetReport() => Pawns.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(Pawns);

    public override TaggedString GetExplanation()
    {
        var lines = new List<string>();
        foreach (Pawn pawn in Pawns)
        {
            RollCallReport? last = RadioRollCall.LastOf(pawn);
            lines.Add(last == null
                ? "PhobosRadioRollCall_AlertNever".Translate(pawn.LabelShort.Named("NAME")).Resolve()
                : "PhobosRadioRollCall_AlertLast".Translate(pawn.LabelShort.Named("NAME"), last.text.Named("REPORT"),
                    (Find.TickManager.TicksGame - last.tick).ToStringTicksToPeriod().Named("AGO")).Resolve());
            // Radio 0.189.0: their radio's own position reports, which come by the hour and may be newer than any roll call.
            if (LastHeard.Line(LastHeard.Of(pawn)) is { } heard) lines[lines.Count - 1] += "\n    " + heard;
        }
        return "PhobosRadioRollCall_AlertText".Translate(string.Join("\n", lines).Named("LINES"));
    }
}

/// <summary>
/// Incidents heard first on the radio (Radio 0.82.0; docs/development/radio-life-on-the-air.md, RN28 and RN29): the weather net, the space
/// weather bulletin and distress calls, each a <see cref="RadioForewarningDef"/>. A fresh storyteller incident of such a kind on a colony
/// with a working station is held and queued again for later, with a letter, when someone warns and someone on watch hears it. It never
/// gates the game's event. Behind the setting "Neighbours and strangers call ahead", on.
/// <para>Cost: one look at the incident each time the storyteller fires one; for a matching kind, the faction calls' list of towns in reach,
/// kept a game hour.</para>
/// </summary>
public static class RadioForewarnings
{
    /// <summary>Holds a fresh incident a caller warns of. True when it was held (the caller skips it).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (!RadioMod.Settings.forewarnings || fi?.def == null || fi.parms == null || fi.parms.forced || fi.parms.quest != null) return false;
        if (RadioForewarningDef.For(fi.def) is not { } def) return false;
        // A world condition (the solar flare) has the world as its target: the first colony with a working station hears of it.
        Map? map = fi.parms.target switch
        {
            Map one => one,
            World => Find.Maps.FirstOrDefault(m => WorldPlaces.PlayersPlace(m) && RadioGossipHour.HasWorkingStation(m)),
            _ => null,
        };
        if (map == null || !WorldPlaces.PlayersPlace(map) || !RadioGossipHour.HasWorkingStation(map)) return false;
        if (!fi.def.Worker.CanFireNow(fi.parms)) return false;
        (int warners, string who) = Warners(def, map);
        if (warners <= 0) return false;
        float hours = NetworkRule.AheadHours(warners, def.firstHours, def.perMoreHours, def.mostHours);
        if (hours <= 0f) return false;
        string what = fi.def.label;
        if (RadioWatch.Hear(map, who, what, "forewarning " + def.defName, matters: true) is not { } listener) return false;
        int delay = Mathf.RoundToInt(hours * GenDate.TicksPerHour);
        Find.Storyteller.incidentQueue.Add(fi.def, Find.TickManager.TicksGame + delay, fi.parms, GenDate.TicksPerDay);
        string text = def.letterText.Formatted(who.Named("WHO"), what.Named("WHAT"), delay.ToStringTicksToPeriod().Named("TIME"),
            map.Parent.LabelCap.Named("COLONY")).Resolve();
        Find.LetterStack.ReceiveLetter(def.letterLabel.Formatted(what.Named("WHAT")), text, def.letter ?? LetterDefOf.NeutralEvent, new LookTargets(map.Parent));
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.forewarning", listener, def.defName))
            Seen.Note("radio.forewarning", listener, who + ", " + what + ", " + delay.ToStringTicksToPeriod(), def.defName);
        return true;
    }

    /// <summary>How many warn, and who first.</summary>
    private static (int count, string who) Warners(RadioForewarningDef def, Map map)
    {
        if (def.from == ForewarningFrom.Stranger) return (1, "PhobosRadioAhead_Stranger".Translate().Resolve());
        List<FactionDoctorLink> neighbours = RadioDiplomacy.InReach(map).Where(link => !link.Faction.HostileTo(Faction.OfPlayer)).ToList();
        if (neighbours.Count > 0) return (neighbours.Count, neighbours[0].Faction.Name);
        if (def.from == ForewarningFrom.NeighboursOrHf && HasHf(map)) return (1, "PhobosRadioAhead_Bulletin".Translate().Resolve());
        return (0, "");
    }

    /// <summary>Whether the colony has a working HF station to hear a bulletin on.</summary>
    private static bool HasHf(Map map) =>
        RadioNet.For(map).Stations.Any(station => RadioFlare.Works(station.parent) && station.Bands.Any(band => band.path == BandPath.Hf));
}

/// <summary>
/// Overheard raiders (Radio 0.82.0; docs/development/radio-life-on-the-air.md, RN30, with the least of EW17): a raid's faction carries radios
/// when its towns keep one (RN32's kit), its net one set, the rules' field set, a few tiles out along the way it comes (the radar's bearing).
/// A fresh storyteller raid that walks in or comes by air is heard when the colony's best station hears that net through the one link budget
/// and someone is on watch: on a workable line or better, how many and from which side; on a marginal one, only that something comes. It is
/// held a while through the Framework's one hold per raid. Drop-pod raids stay the radar's. Behind the setting "Raiders' radios can be
/// overheard", on.
/// <para>Cost: once per raid, one budget for each of the colony's stations against one far end.</para>
/// </summary>
public static class RadioOverheardRaiders
{
    /// <summary>Holds a fresh raid whose radios are overheard. True when it was held (the caller skips it).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (!RadioMod.Settings.overhearRaiders || RaidHolds.Releasing || fi?.def == null || fi.parms == null) return false;
        if (fi.def.Worker is not IncidentWorker_RaidEnemy worker || fi.parms.forced || fi.parms.quest != null) return false;
        if (fi.parms.target is not Map map || !WorldPlaces.PlayersPlace(map)) return false;
        if (!worker.CanFireNow(fi.parms) || !RadarWarning.Resolve(worker, fi.parms)) return false;
        PawnsArrivalModeDef mode = fi.parms.raidArrivalMode;
        if (!mode.walkIn && mode.defName != RadarWarning.AirAssaultMode) return false;
        if (fi.parms.faction is not { } faction || !SettlementRadios.KeepsRadio(faction)) return false;
        RadioRulesDef rules = RadioRulesDef.Current;
        if (rules.fieldSet == null || SettlementRadios.EndFor(rules.fieldSet) is not { } set) return false;
        float bearing = RadarWarning.BearingOf(map, fi.parms, out _);
        PlanetTile tile = map.Tile;
        for (int step = 0; step < Mathf.RoundToInt(rules.overheardRaidTiles); step++)
        {
            PlanetTile next = RadarWarning.StepAlong(map.Tile, tile, bearing);
            if (!next.Valid) break;
            tile = next;
        }
        if (tile == map.Tile) return false;
        var net = new RelayNode(set, tile, faction.Name, faction, SiteMetres: RelayNode.SiteOf(tile));
        LinkOutcome best = LinkOutcome.NoContact;
        bool drownedHere = false;
        foreach (RelayNode station in FactionDoctors.StationEnds(map))
            if (LinkBudgetService.EvaluateWorld(station, net, rules) is { } link)
            {
                if (link.Outcome > best) best = link.Outcome;
                // Radio 0.335.0 (NR3, VR6): our own jamming, at our end, holding the link back.
                if (link.JammingLimits && !double.IsNegativeInfinity(link.JammingAtADbm)) drownedHere = true;
            }
        if (!NetworkRule.Heard(best))
        {
            if (drownedHere) RaidNets.Deafened(fi.parms, map);
            return false;
        }
        // Nobody on watch: nobody heard, and nothing is logged; the raid comes as the game sends it.
        if (RadioWatch.Reaches(map, matters: true) is not { } listener) return false;
        RaidWarnings.Hold(fi, map, Talk(fi.parms, map, faction, listener, best, rules.overheardRaidHours));
        return true;
    }

    /// <summary>What a listener at home made of the raiders' talk (Radio 0.546.0: shared with <see cref="RaidWarnings"/>): on a workable line or better who, how many and from
    /// which side; on a poor one, only that something comes.</summary>
    internal static RaidWarned Talk(IncidentParms parms, Map map, Faction faction, Pawn listener, LinkOutcome how, float hours)
    {
        bool madeOut = NetworkRule.MadeOut(how);
        NamedArgument colony = map.Parent.LabelCap.Named("COLONY"), who = listener.LabelShort.Named("LISTENER");
        return new RaidWarned(madeOut ? "radio at home" : "radio at home, faint", hours, madeOut ? RaidTells.All : RaidTells.None, "PhobosRadioOverheard_Label".Translate(), time => madeOut
            ? "PhobosRadioOverheard_Text".Translate(who, faction.Name.Named("FACTION"), RadarWarning.CountOf(parms.points).Named("COUNT"),
                RadarWarning.CompassOf(RadarWarning.BearingOf(map, parms, out _)).Named("BEARING"), time, colony).Resolve() + MadeOutToo(parms, faction)
            : "PhobosRadioOverheard_Faint".Translate(who, time, colony).Resolve())
        {
            Noted = _ =>
            {
                string variant = madeOut ? "made out" : "faint";
                if (Seen.Wants("radio.raid-overheard", listener, variant)) Seen.Note("radio.raid-overheard", listener, faction.Name + ", " + how, variant);
            },
        };
    }

    /// <summary>What talk made out gives away besides: the plan the raid was, which the colony then knows, and that they may have vehicles with them (words for the letter).</summary>
    internal static string MadeOutToo(IncidentParms parms, Faction faction)
    {
        // Radio 0.492.0 (FA32): a raid that was a plan gives away who sent it and which home it goes for.
        if (RaidHomes.For(parms) != null) PlanSigns.Overheard(parms);
        // Framework 0.534.0 (VR2): what was made out of their talk says they may have vehicles with them.
        // Radio 0.332.0 (VR14): with the raid's home town known (LM1), the talk names where its vehicles set out from.
        if (!RaidVehicles.MayBring(faction)) return "";
        return "\n\n" + (RaidHomes.For(parms) is { } home
            ? "PhobosRadio_RaidVehiclesFromTown".Translate(faction.Name.Named("FACTION"), home.LabelCap.Named("TOWN"))
            : "PhobosRadio_RaidMayBringVehicles".Translate(faction.Name.Named("FACTION"))).Resolve();
    }
}

[DefOf]
public static class RadioNetworkDefOf
{
    public static ThoughtDef PhobosRadio_CheckedIn = null!;
    public static HistoryEventDef PhobosRadio_MissedCheckIn = null!;

    static RadioNetworkDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioNetworkDefOf));
}
