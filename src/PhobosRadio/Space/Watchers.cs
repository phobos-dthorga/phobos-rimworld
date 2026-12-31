using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// How other factions come to have recon satellites (Radio 0.413.0; docs/development/recon-satellites.md, RS19): one Def. A faction of a high
/// enough level saves for one from its towns that work satellites (the living region's LR1 parts, or its main station), by their people,
/// day by day, and launches when it has the price and fewer in orbit than its level allows. Dated, never a roll. Every figure is authored.
/// </summary>
public class PhobosReconWatchersDef : Def
{
    /// <summary>The least level of a faction that launches.</summary>
    public TechLevel leastTech = TechLevel.Industrial;
    /// <summary>What one costs them, in silver.</summary>
    public float price = 4000f;
    /// <summary>What each person of a town that works satellites puts by for it in a year, in silver.</summary>
    public float perPersonYear = 6f;
    /// <summary>How many a faction keeps in orbit at once, by its level: one for industrial, two above.</summary>
    public int industrialMost = 1;
    public int spacerMost = 2;
    /// <summary>How many days a picture of a home serves a raid (RS20) [authored].</summary>
    public float freshDays = 5f;
    /// <summary>The least sunlight their camera pictures by (RS1's, run the other way for RS22).</summary>
    public float leastSunGlow = 0.3f;
    /// <summary>The kind of orbit they go up into (its world object is theirs).</summary>
    public PhobosSpaceKindDef? kind;

    public static PhobosReconWatchersDef? Only => only ??= DefDatabase<PhobosReconWatchersDef>.AllDefsListForReading.FirstOrDefault();
    static PhobosReconWatchersDef? only;

    public int MostFor(TechLevel tech) => tech < leastTech ? 0 : tech <= TechLevel.Industrial ? industrialMost : spacerMost;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (kind?.worldObject == null) yield return "kind needs a worldObject";
        if (price <= 0f || perPersonYear <= 0f) yield return "price and perPersonYear must be above 0";
    }
}

/// <summary>
/// Another faction's recon satellite in orbit (Radio 0.413.0, RS19). It circles as ours do, on the satellite kit's orbit, and wears as they do
/// (its kind's wear, while the setting lets satellites age). It is not the player's: it relays nothing for the colony, carries no mail and takes
/// no pictures for it, and is drawn and listed only once the player knows of it (RS21: at once, or, with "Orbital objects are found only by
/// radar", once a surveillance radar finds it). What it does with what it sees is RS20, a later slice.
/// <para>Cost: the kit's look every 250 ticks; nothing of its own.</para>
/// </summary>
public class WorldObject_PhobosWatcherSatellite : WorldObject_PhobosSpaceThing
{
    int number;

    public override PhobosSpaceKindDef? Kind => PhobosReconWatchersDef.Only?.kind;
    public override double HeightMetres => Kind is { heightMetres: > 0f } kind ? kind.heightMetres : RadioRulesDef.Current.orbitHeightMetres;
    public override int LapTicks => Satellites.LapTicks;
    public override SpaceSky? Sky => SatelliteSky.Sky;
    public override bool Ages => base.Ages && RadioMod.Settings.satellitesAge;
    public override bool KnownToPlayer => GameComponent_PhobosOrbitWatch.Known(this);
    /// <summary>Known of, and what the player has chosen the world map to show (Radio 0.632.0).</summary>
    protected override bool ShownOnMap => KnownToPlayer && SatelliteView.Shows(ours: false, recon: true);
    /// <summary>Its kind's warning colour, whoever's it is (the owner's card of 1 Jan 2027), so it is never taken for one of the colony's.</summary>
    public override Color ExpandingIconColor => Kind?.plannerColour ?? Color.red;
    public override Vector3 DrawPos => Direction * Find.WorldGrid.Surface.Radius * (1f + RadioRulesDef.Current.satelliteDrawLift);

    public override string Label => Faction == null ? base.Label
        : "PhobosRadioWatch_Label".Translate(Faction.Name.Named("FACTION"), number.Named("NUMBER")).Resolve();

    internal void Prepare(int launchNumber) => number = launchNumber;

    /// <summary>Once a look (Radio 0.414.0, RS20): a picture of each home it passes over in daylight.</summary>
    protected override void Look() => WatcherSightings.Look(this);

    protected override void OnDied()
    {
        if (KnownToPlayer) Messages.Message("PhobosRadioWatch_Died".Translate(Label.Named("SATELLITE")), new GlobalTargetInfo(this), MessageTypeDefOf.NeutralEvent, historical: false);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        yield return UI.Window_LaunchControl.Button();
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        if (text.Length > 0) text.AppendLine();
        text.AppendLine("PhobosRadioWatch_Owner".Translate((Faction?.Name ?? "?").Named("FACTION"), (Faction != null && Faction.HostileTo(Faction.OfPlayer)
            ? "PhobosRadioWatch_Hostile" : "PhobosRadioWatch_NotHostile").Translate().Named("HOW")).Resolve());
        text.AppendLine(Dead ? "PhobosRadioSat_LifeDead".Translate().Resolve() : "PhobosRadioWatch_Working".Translate().Resolve());
        text.Append(Watchers.PassText(this));
        return text.ToString();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref number, "PhobosWatchNumber");
    }
}

/// <summary>What a faction has put by for its next satellite, and how many it has launched (RS19). Saved.</summary>
public class WatcherSavings : IExposable
{
    public double saved;
    public int savedOn = -1;
    public int launches;

    public void ExposeData()
    {
        Scribe_Values.Look(ref saved, "saved");
        Scribe_Values.Look(ref savedOn, "savedOn", -1);
        Scribe_Values.Look(ref launches, "launches");
    }
}

/// <summary>
/// Other factions' recon satellites (Radio 0.413.0; docs/development/recon-satellites.md, RS19 and RS21): their savings, their launches and
/// what the player is told. Behind the setting "Other factions launch recon satellites", on by default.
/// <para>Cost: once a day, a sum for each faction of a high enough level over its towns that work satellites; a launch when one has enough.
/// The alert: one look over the satellites in orbit, kept for 250 ticks, and a kept track for each known hostile one over each home.</para>
/// </summary>
public class GameComponent_PhobosWatchers : GameComponent
{
    Dictionary<int, WatcherSavings> factions = new();
    /// <summary>Pictures as saves before Radio 0.485.0 held them. Still read from an older save, and handed to the knowledge kit once
    /// (<see cref="HandOver"/>); empty after.</summary>
    List<WatcherSighting> sightings = new();
    /// <summary>Missiles on their way up at others' satellites (Radio 0.421.0, RS23's missile).</summary>
    List<SatelliteMissileShot> shots = new();

    /// <summary>Keeps a missile fired at a satellite, which destroys it when it arrives.</summary>
    internal void Shoot(WorldObject satellite, Map from, int arrives, bool warned) =>
        shots.Add(new SatelliteMissileShot { satellite = satellite, from = from, arrives = arrives, what = satellite.LabelCap, warned = warned });

    /// <summary>Whether a missile is already on its way up at a satellite, or a place in orbit.</summary>
    public bool Shot(WorldObject satellite) => shots.Any(one => one.satellite == satellite);

    /// <summary>Each missile that arrives destroys its satellite (Radio 0.421.0): no roll. One the satellite left orbit before is spent for nothing.</summary>
    void Arrivals()
    {
        int now = Find.TickManager.TicksGame;
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            SatelliteMissileShot shot = shots[i];
            if (shot.arrives > now) continue;
            shots.RemoveAt(i);
            // A place in orbit, there or gone (Radio 0.605.0): a shot from an older save has no name, and only ever went at a satellite.
            if (shot.satellite is not WorldObject_PhobosWatcherSatellite && !shot.what.NullOrEmpty())
            {
                OrbitStrikes.Land(shot);
                continue;
            }
            if (shot.satellite is not { Destroyed: false } satellite) continue;
            string label = satellite.Label, faction = satellite.Faction?.Name ?? "?";
            satellite.Destroy();
            Find.LetterStack.ReceiveLetter("PhobosRadioMissile_HitLabel".Translate(label.Named("SATELLITE")),
                "PhobosRadioMissile_Hit".Translate(label.Named("SATELLITE"), faction.Named("FACTION"), (shot.from?.Parent?.LabelCap ?? "?").Named("HOME")),
                LetterDefOf.PositiveEvent, shot.from?.Parent != null ? new GlobalTargetInfo(shot.from.Parent) : GlobalTargetInfo.Invalid);
            if (Seen.Wants("radio.satellite-missile-hit")) Seen.Note("radio.satellite-missile-hit", null, label + " of " + faction);
        }
    }

    /// <summary>The pictures others' satellites took of the colony's homes (Radio 0.414.0, RS20): the newest of each faction's of each home, made
    /// from the knowledge kit on each ask (Radio 0.485.0), each with what it pictured that still stands.</summary>
    public IReadOnlyList<WatcherSighting> Sightings
    {
        get
        {
            var all = new List<WatcherSighting>();
            if (Kit() is not { } kit) return all;
            foreach (PhobosKnownFact fact in kit.Facts)
                if (fact.way == RadioKnowledgeDefOf.PhobosRadio_WayPictured.defName && Picture(fact) is { } picture) all.Add(picture);
            return all;
        }
    }

    /// <summary>Keeps a picture in place of the same faction's older one of the same home (in the knowledge kit since Radio 0.485.0: the things it
    /// held as their ID numbers, so what is gone since simply drops out). Pictures of homes no longer loaded are forgotten.</summary>
    internal void Saw(WatcherSighting sighting)
    {
        if (Kit() is not { } kit || sighting.faction is not { } faction || sighting.map is not { } map) return;
        kit.ForgetWhere(RadioKnowledgeDefOf.PhobosRadio_WayPictured, static fact => fact.subjectKind == SubjectKind.Map && Known.MapOf(fact.subject) == null);
        kit.Note(Known.Of(faction), Known.Of(map), RadioKnowledgeDefOf.PhobosRadio_WayPictured, sighting.taken, KnowledgeRule.Never,
            sighting.things.Where(static thing => thing != null).Select(static thing => thing.thingIDNumber));
    }

    /// <summary>The newest picture a faction took of a map, ended or not; null when it took none.</summary>
    internal WatcherSighting? PictureOf(Faction faction, Map map) =>
        Kit() is { } kit && kit.Fact(Known.Of(faction), Known.Of(map), RadioKnowledgeDefOf.PhobosRadio_WayPictured) is { } fact ? Picture(fact, faction, map) : null;

    /// <summary>A picture as the kit holds it, made whole again: its faction and map while they are in the game, and the things it held that still
    /// stand on a map, in the order it pictured them. Null when its faction or its map is gone.</summary>
    static WatcherSighting? Picture(PhobosKnownFact fact, Faction? faction = null, Map? map = null)
    {
        faction ??= Known.FactionOf(fact);
        map ??= Known.MapOf(fact.subject);
        if (faction == null || map == null) return null;
        return new WatcherSighting { faction = faction, map = map, taken = fact.learned, things = Standing(fact.detail) };
    }

    /// <summary>The things of these ID numbers that stand on a map now, in the order given: a picture holds only buildings, so the game's list of
    /// built things on each map is all that is looked through.</summary>
    static List<Thing> Standing(List<int> ids)
    {
        var found = new List<Thing>();
        if (ids.Count == 0) return found;
        var wanted = new HashSet<int>(ids);
        var byId = new Dictionary<int, Thing>();
        foreach (Map map in Find.Maps)
            foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial))
                if (wanted.Contains(thing.thingIDNumber)) byId[thing.thingIDNumber] = thing;
        foreach (int id in ids)
            if (byId.TryGetValue(id, out Thing? thing)) found.Add(thing);
        return found;
    }

    /// <summary>The knowledge kit, once what an older save held of pictures is handed to it.</summary>
    GameComponent_PhobosKnowledge? Kit()
    {
        GameComponent_PhobosKnowledge? kit = GameComponent_PhobosKnowledge.Current;
        if (kit != null) HandOver(kit);
        return kit;
    }

    /// <summary>
    /// Hands what an older save held of pictures to the knowledge kit, once: each by its faction, its map and when it was taken, with the things
    /// it held as their ID numbers. Run twice, it moves nothing more.
    /// </summary>
    void HandOver(GameComponent_PhobosKnowledge kit)
    {
        if (sightings.Count == 0) return;
        foreach (WatcherSighting old in sightings)
            if (old.faction is { } faction && old.map is { } map)
                kit.Note(Known.Of(faction), Known.Of(map), RadioKnowledgeDefOf.PhobosRadio_WayPictured, old.taken, KnowledgeRule.Never,
                    old.things.Where(static thing => thing != null).Select(static thing => thing.thingIDNumber));
        sightings.Clear();
    }

    public GameComponent_PhobosWatchers(Game game) { }

    public static GameComponent_PhobosWatchers? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosWatchers>();

    public WatcherSavings? Of(Faction faction) => factions.TryGetValue(faction.loadID, out WatcherSavings? held) ? held : null;

    public override void GameComponentTick()
    {
        if (shots.Count > 0 && Find.TickManager.TicksGame % 60 == 0) Arrivals();
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay != 1234 || !RadioMod.Settings.othersLaunchSatellites) return;
        Daily();
    }

    void Daily()
    {
        if (PhobosReconWatchersDef.Only is not { } rules) return;
        int today = TownRadios.Today;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction.IsPlayer || faction.defeated || faction.Hidden || rules.MostFor(faction.def.techLevel) <= 0) continue;
            List<Settlement> towns = Watchers.TownsOf(faction);
            if (!factions.TryGetValue(faction.loadID, out WatcherSavings? held))
            {
                if (towns.Count == 0) continue;
                factions[faction.loadID] = held = new WatcherSavings { savedOn = today };
                continue;
            }
            int people = towns.Sum(static town => TownKinds.Of(town)?.People ?? 0);
            held.saved = TownChangeRule.Saved(held.saved, held.savedOn, today, people, rules.perPersonYear);
            held.savedOn = today;
            if (held.saved < rules.price || towns.Count == 0 || Watchers.InOrbitOf(faction).Count(static one => !one.Dead) >= rules.MostFor(faction.def.techLevel)) continue;
            held.saved -= rules.price;
            held.launches++;
            Watchers.Launch(faction, towns[0], held.launches, rules);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref factions, "PhobosWatchFactions", LookMode.Value, LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.Saving) sightings.RemoveAll(static one => one.map is not { } map || Find.Maps.IndexOf(map) < 0 || one.faction == null);
        Scribe_Collections.Look(ref sightings, "PhobosWatchSightings", LookMode.Deep);
        Scribe_Collections.Look(ref shots, "PhobosWatchShots", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            factions ??= new Dictionary<int, WatcherSavings>();
            sightings ??= new List<WatcherSighting>();
            shots ??= new List<SatelliteMissileShot>();
            sightings.RemoveAll(static one => one.map == null || one.faction == null);
        }
    }
}

/// <summary>Others' recon satellites: which there are, their launches and their passes (Radio 0.413.0, RS19 and RS21).</summary>
public static class Watchers
{
    /// <summary>Every other faction's recon satellite in orbit, known to the player or not.</summary>
    public static IEnumerable<WorldObject_PhobosWatcherSatellite> InOrbit()
    {
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
            if (thing is WorldObject_PhobosWatcherSatellite watcher) yield return watcher;
    }

    public static IEnumerable<WorldObject_PhobosWatcherSatellite> InOrbitOf(Faction faction) => InOrbit().Where(one => one.Faction == faction);

    /// <summary>Those the player knows of.</summary>
    public static IEnumerable<WorldObject_PhobosWatcherSatellite> Known() => InOrbit().Where(static one => one.KnownToPlayer);

    /// <summary>A faction's towns that work satellites, oldest first: they save for its satellites, and the oldest launches them.</summary>
    internal static List<Settlement> TownsOf(Faction faction) => Find.WorldObjects.Settlements
        .Where(town => town.Faction == faction && !town.Destroyed && WorldPlaces.OnSurface(town.Tile) && SettlementRadios.WorksSatellites(town) && !LivingEconomy.Besieged(town))
        .OrderBy(static town => town.ID).ToList();

    /// <summary>Puts one up over a town, heading a way that follows from the faction and its count of launches: no roll.</summary>
    internal static void Launch(Faction faction, Settlement from, int launchNumber, PhobosReconWatchersDef rules)
    {
        float heading = (Gen.HashCombineInt(faction.loadID, launchNumber) & 0xffff) / 65536f * 2f * Mathf.PI;
        WorldObject_PhobosWatcherSatellite up = Phobos.Framework.Space.Orbit.Launch<WorldObject_PhobosWatcherSatellite>(rules.kind!, from.Tile, heading,
            faction: faction, prepare: one => one.Prepare(launchNumber));
        bool hostile = faction.HostileTo(Faction.OfPlayer);
        if (up.KnownToPlayer)
            Find.LetterStack.ReceiveLetter("PhobosRadioWatch_LaunchedLabel".Translate(faction.Name.Named("FACTION")),
                "PhobosRadioWatch_Launched".Translate(faction.Name.Named("FACTION"), from.LabelCap.Named("TOWN"), up.Label.Named("SATELLITE"),
                    (hostile ? "PhobosRadioWatch_LaunchedHostile" : "PhobosRadioWatch_LaunchedFriendly").Translate().Named("WHAT")),
                hostile ? LetterDefOf.ThreatSmall : LetterDefOf.NeutralEvent, new GlobalTargetInfo(up));
        string how = up.KnownToPlayer ? hostile ? "hostile" : "other" : "unknown";
        if (Seen.Wants("radio.watcher-launch", null, how)) Seen.Note("radio.watcher-launch", null, up.Label + " from " + from.LabelCap, how);
    }

    /// <summary>Whether one is over a place's sky now, high enough to see it.</summary>
    internal static bool OverNow(WorldObject_PhobosSpaceThing satellite, PlanetTile tile)
    {
        if (satellite.TrackOver(tile) is not { } track) return false;
        double clock = satellite.Clock;
        (double rises, _) = track.PassAt(clock);
        return rises <= clock;
    }

    /// <summary>When it next stands over each of the player's homes, in words; the same lines as for ours.</summary>
    internal static string PassText(WorldObject_PhobosSpaceThing satellite)
    {
        var lines = new List<string>();
        double clock = satellite.Clock;
        foreach (Map map in Find.Maps)
        {
            if (!SatelliteSky.HomeUnder(map)) continue;
            NamedArgument home = map.Parent.LabelCap.Named("HOME");
            if (satellite.TrackOver(map.Tile) is not { } track)
            {
                lines.Add("PhobosRadioSat_PassNever".Translate(home).Resolve());
                continue;
            }
            (double rises, double sets) = track.PassAt(clock);
            lines.Add(rises <= clock ? "PhobosRadioSat_PassNow".Translate(home, ((int)(sets - clock)).ToStringTicksToPeriod().Named("LEFT")).Resolve()
                : "PhobosRadioSat_PassNext".Translate(home, ((int)(rises - clock)).ToStringTicksToPeriod().Named("IN"),
                    ((int)(sets - rises)).ToStringTicksToPeriod().Named("FOR")).Resolve());
        }
        return lines.Count == 0 ? "PhobosRadioSat_NoHomes".Translate().Resolve() : string.Join("\n", lines);
    }

    static readonly Phobos.Framework.Persistence.TickCache<bool, List<(WorldObject_PhobosWatcherSatellite Satellite, Map Home)>> overhead = new(WorldObject_PhobosSpaceThing.LookTicks, 2);

    /// <summary>Known hostile recon satellites over a home of the player's now, each with the home; kept 250 ticks (RS21).</summary>
    public static List<(WorldObject_PhobosWatcherSatellite Satellite, Map Home)> Overhead => Over(hostile: true);

    /// <summary>Every other faction's known recon satellites over a home now, or the hostile ones alone; kept 250 ticks (Radio 0.593.0: a dazzler may be told to blind a treaty
    /// partner's).</summary>
    public static List<(WorldObject_PhobosWatcherSatellite Satellite, Map Home)> Over(bool hostile) => overhead.Get(hostile, static hostileOnly =>
    {
        var found = new List<(WorldObject_PhobosWatcherSatellite, Map)>();
        foreach (WorldObject_PhobosWatcherSatellite one in InOrbit())
        {
            if (one.Dead || one.Faction == null || hostileOnly && !one.Faction.HostileTo(Faction.OfPlayer) || !one.KnownToPlayer) continue;
            foreach (Map map in Find.Maps)
                if (SatelliteSky.HomeUnder(map) && OverNow(one, map.Tile)) found.Add((one, map));
        }
        return found;
    });
}

/// <summary>A known hostile recon satellite is over a home now (Radio 0.413.0, RS21).</summary>
public class Alert_PhobosWatcherOverhead : Alert
{
    public Alert_PhobosWatcherOverhead()
    {
        defaultLabel = "PhobosRadioWatch_AlertLabel".Translate();
        defaultPriority = AlertPriority.Medium;
    }

    public override TaggedString GetExplanation()
    {
        var lines = Watchers.Overhead.Select(static each => "PhobosRadioWatch_AlertLine".Translate(each.Satellite.Label.Named("SATELLITE"),
            each.Home.Parent.LabelCap.Named("HOME")).Resolve());
        return "PhobosRadioWatch_AlertDesc".Translate(string.Join("\n", lines).Named("LINES"));
    }

    public override AlertReport GetReport()
    {
        if (!RadioMod.Settings.othersLaunchSatellites) return false;
        List<(WorldObject_PhobosWatcherSatellite Satellite, Map Home)> over = Watchers.Overhead;
        if (over.Count == 0) return false;
        if (Seen.Wants("radio.watcher-overhead", null)) Seen.Note("radio.watcher-overhead", null, over[0].Satellite.Label + " over " + over[0].Home.Parent.LabelCap);
        return AlertReport.CulpritsAre(over.Select(static each => new GlobalTargetInfo(each.Satellite)).ToList());
    }
}
