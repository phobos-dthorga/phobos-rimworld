using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A rock on its way that a radar has seen: when and where it lands, what it is made of, how wide it is and its shape's own number.</summary>
public sealed class SkyRock : IExposable
{
    public Map? map;
    public IntVec3 cell;
    public ThingDef? stuff;
    public int count;
    public int seenAt, landsAt;
    public float across;
    public int shape;
    public string name = "";
    /// <summary>How far off its echo was first seen, in km.</summary>
    public float reachKm;
    public float litMetres;
    public IncidentDef? incident;

    public ThingDef? Stuff => stuff;
    public int TicksLeft => Mathf.Max(0, landsAt - Find.TickManager.TicksGame);
    /// <summary>How far off it is now, in km: it closes at an even pace [simplification].</summary>
    public double KmNow => reachKm * TicksLeft / (double)Mathf.Max(1, landsAt - seenAt);

    public void ExposeData()
    {
        Scribe_References.Look(ref map, "PhobosRockMap");
        Scribe_Values.Look(ref cell, "PhobosRockCell");
        Scribe_Defs.Look(ref stuff, "PhobosRockStuff");
        Scribe_Values.Look(ref count, "PhobosRockCount");
        Scribe_Values.Look(ref seenAt, "PhobosRockSeenAt");
        Scribe_Values.Look(ref landsAt, "PhobosRockLandsAt");
        Scribe_Values.Look(ref across, "PhobosRockAcross");
        Scribe_Values.Look(ref shape, "PhobosRockShape");
        Scribe_Values.Look(ref name, "PhobosRockName", "");
        Scribe_Values.Look(ref reachKm, "PhobosRockReachKm");
        Scribe_Values.Look(ref litMetres, "PhobosRockLit");
        Scribe_Defs.Look(ref incident, "PhobosRockIncident");
    }
}

/// <summary>
/// Rocks seen coming by a huge telescope's radar (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT10). While one watches, a meteorite the storyteller sends is held until its
/// warning has run: how long that is comes from the radar equation, the telescope's size and the rock's. Where it lands and what it is made of are settled when it is seen, as the game would settle
/// them when it falls, and then it lands just so. Other things that fall, of any mod (<see cref="SkyFallDef"/>), are held and told of by when and what.
/// <para>Cost: once each time the storyteller fires an incident, a look at which it is. With a rock on its way, one comparison every 250 ticks and one ring a frame on its map.</para>
/// </summary>
public static class SkyRocks
{
    static List<SkyRock> coming = new();

    public static IReadOnlyList<SkyRock> Coming => coming;

    public static void Clear() => coming = new List<SkyRock>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref coming, "PhobosSkyRocks", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        coming ??= new List<SkyRock>();
        coming.RemoveAll(rock => rock?.map == null || rock.stuff == null);
    }

    /// <summary>The telescope whose radar sees farthest for a home, and how far it sees one square metre, in km: the valley's serves every home.</summary>
    public static (ITelescope Telescope, double Km)? Watching(Map map)
    {
        (ITelescope Telescope, double Km)? best = null;
        foreach (ITelescope telescope in Telescopes.All)
        {
            if (!telescope.State.radar || telescope.Stopped != null) continue;
            // One on a map watches over its own home; the valley over every home its radio reaches.
            if (telescope.TelescopeMap is { } on ? on != map : telescope.TapesGoTo == null) continue;
            double km = RadarKm(telescope);
            if (best == null || km > best.Value.Km) best = (telescope, km);
        }
        return best;
    }

    /// <summary>How far a telescope's radar sees something that shows it so many square metres, by its noise now.</summary>
    public static double RadarKm(ITelescope telescope, double squareMetres = 1) =>
        TelescopeRule.RadarKm(telescope.Figures.litMetres, telescope.Figures.radarWatts, Telescopes.SystemK(telescope, TelescopeRule.RadarMHz), squareMetres);

    /// <summary>How long ahead a radar sees an ordinary rock (3 m across), in words.</summary>
    public static string WarningText(ITelescope telescope) =>
        Mathf.RoundToInt((float)(HoursAhead(RadarKm(telescope, TelescopeRule.RockM2(3))) * GenDate.TicksPerHour)).ToStringTicksToPeriod(allowSeconds: false);

    static double HoursAhead(double km)
    {
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        double hours = TelescopeRule.WarningHours(km);
        return hours < rules.rockLeastHours ? 0 : System.Math.Min(hours, rules.rockMostHours);
    }

    /// <summary>Holds what falls until its warning has run. True when it was held (the caller skips it).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (Telescopes.All.Count == 0 || !RadioMod.Settings.radarSeesRocks || fi?.def == null || fi.parms is not { forced: false, quest: null }) return false;
        if (fi.parms.target is not Map { IsPlayerHome: true } map || Watching(map) is not { } watching) return false;
        // The game's own meteorite, by its own worker: one a mod has changed is held like any other that falls.
        if (fi.def.Worker.GetType() == typeof(IncidentWorker_MeteoriteImpact)) return fi.def.Worker.CanFireNow(fi.parms) && Hold(map, fi.def, watching.Telescope) == null;
        foreach (SkyFallDef fall in DefDatabase<SkyFallDef>.AllDefsListForReading)
        {
            if (!fall.Covers(fi.def.defName)) continue;
            double hours = HoursAhead(RadarKm(watching.Telescope, fall.squareMetres));
            if (hours <= 0 || !fi.def.Worker.CanFireNow(fi.parms)) return false;
            int ticks = Mathf.RoundToInt((float)(hours * GenDate.TicksPerHour));
            Find.Storyteller.incidentQueue.Add(fi.def, Find.TickManager.TicksGame + ticks, fi.parms, GenDate.TicksPerDay);
            Find.LetterStack.ReceiveLetter("PhobosRadioRock_FallLabel".Translate(), "PhobosRadioRock_Fall".Translate(watching.Telescope.TelescopeLabel.Named("TELESCOPE"),
                fi.def.label.Named("WHAT"), map.Parent.LabelCap.Named("COLONY"), ticks.ToStringTicksToPeriod().Named("TIME")), LetterDefOf.NeutralEvent, watching.Telescope.Where);
            if (Seen.Wants("radio.telescope-rock", null, "other")) Seen.Note("radio.telescope-rock", null, fi.def.defName + " in " + ticks.ToStringTicksToPeriod(), "other");
            return true;
        }
        return false;
    }

    delegate bool CellFinder(out IntVec3 cell, Map map);

    /// <summary>The game's own choice of where a meteorite lands: room for all its ore, and clear of a finished monument. Null when the game no longer has it: then none is held.</summary>
    static readonly CellFinder? TryFindCell =
        AccessTools.Method(typeof(IncidentWorker_MeteoriteImpact), "TryFindCell") is { } method ? AccessTools.MethodDelegate<CellFinder>(method) : null;

    /// <summary>A meteorite seen coming: why it was not, for the dev action, or null.</summary>
    internal static string? Hold(Map map, IncidentDef incident, ITelescope telescope)
    {
        int shape = Rand.Range(1, int.MaxValue);
        float across = (float)SkyRockRule.AcrossMetres(new SkyDice(shape, 5001));
        double km = RadarKm(telescope, TelescopeRule.RockM2(across)), hours = HoursAhead(km);
        if (hours <= 0) return "a rock " + across.ToString("0.#") + " m wide is seen only " + km.ToString("N0") + " km off, too late to say";
        if (TryFindCell == null || !TryFindCell(out IntVec3 cell, map)) return "the game finds no place for one to land";
        List<Thing> made = ThingSetMakerDefOf.Meteorite.root.Generate();
        if (made.Count == 0) return "the game made no meteorite";
        var rock = new SkyRock
        {
            map = map, cell = cell, stuff = made[0].def, count = made.Count, across = across, shape = shape, reachKm = (float)km, litMetres = telescope.Figures.litMetres, incident = incident,
            seenAt = Find.TickManager.TicksGame, landsAt = Find.TickManager.TicksGame + Mathf.RoundToInt((float)(hours * GenDate.TicksPerHour)),
        };
        foreach (Thing thing in made) thing.Destroy();
        Pawn? finder = map.mapPawns.FreeColonistsSpawned.Where(pawn => !pawn.Downed && pawn.skills != null && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research))
            .OrderByDescending(pawn => pawn.skills.GetSkill(SkillDefOf.Intellectual).Level).FirstOrDefault();
        rock.name = finder == null ? "PhobosRadioRock_Unnamed".Translate().Resolve() : TelescopeFinds.MakeName("r_rock", finder);
        coming.Add(rock);
        IntVec3 off = cell - map.Center;
        string where = RadarWarning.CompassOf(Mathf.Repeat(Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg, 360f));
        string prices = TelescopeMarket.Announce(rock) is { } news ? "\n\n" + news : "";
        Find.LetterStack.ReceiveLetter("PhobosRadioRock_Label".Translate(rock.name.Named("NAME")), "PhobosRadioRock_Text".Translate(telescope.TelescopeLabel.Named("TELESCOPE"), rock.name.Named("NAME"),
            across.ToString("0.#").Named("METRES"), WorldDistance.Text(km).Named("KM"), rock.TicksLeft.ToStringTicksToPeriod().Named("TIME"), where.Named("WHERE"),
            map.Parent.LabelCap.Named("COLONY"), rock.stuff.label.Named("STUFF")) + prices, LetterDefOf.NeutralEvent, new TargetInfo(cell, map));
        if (Seen.Wants("radio.telescope-rock", null, "meteorite"))
            Seen.Note("radio.telescope-rock", null, rock.name + " in " + rock.TicksLeft.ToStringTicksToPeriod(), "meteorite",
                new[] { new KeyValuePair<string, double>("hours", hours), new KeyValuePair<string, double>("metres", across) });
        if (finder != null) TelescopeFinds.FoundRock(rock, telescope.TelescopeLabel, finder);
        return null;
    }

    /// <summary>Every 250 ticks with a rock on its way: those whose time has come land.</summary>
    public static void Look()
    {
        if (coming.Count == 0) return;
        for (int i = coming.Count - 1; i >= 0; i--)
        {
            SkyRock rock = coming[i];
            if (rock.map is not { } map || !Find.Maps.Contains(map))
            {
                coming.RemoveAt(i);
                continue;
            }
            if (rock.TicksLeft > 0) continue;
            coming.RemoveAt(i);
            Land(rock, map);
        }
    }

    static void Land(SkyRock rock, Map map)
    {
        var contents = new List<Thing>();
        for (int i = 0; i < rock.count; i++)
        {
            Thing thing = ThingMaker.MakeThing(rock.stuff);
            if (thing is Building building) building.canChangeTerrainOnDestroyed = false;
            contents.Add(thing);
        }
        Skyfaller falling = SkyfallerMaker.SpawnSkyfaller(ThingDefOf.MeteoriteIncoming, contents, rock.cell, map);
        falling.impactLetter = LetterMaker.MakeLetter("PhobosRadioRock_LandedLabel".Translate(rock.name.Named("NAME")),
            "PhobosRadioRock_Landed".Translate(rock.name.Named("NAME"), rock.stuff!.label.Named("STUFF")), rock.stuff.building?.isResourceRock == true ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent,
            new TargetInfo(rock.cell, map));
        Record(rock.incident, map);
        TelescopeMarket.Landed(rock);
        if (Seen.Wants("radio.telescope-rock", null, "landed")) Seen.Note("radio.telescope-rock", null, rock.name, "landed");
    }

    /// <summary>The storyteller and the colony's tales count it, as the game does for one it lets fall itself.</summary>
    static void Record(IncidentDef? incident, Map map)
    {
        if (incident == null) return;
        if (incident.tale != null && map.mapPawns.FreeColonistsSpawned.RandomElementWithFallback() is { } teller) TaleRecorder.RecordTale(incident.tale, teller);
        map.StoryState.Notify_IncidentFired(new FiringIncident(incident, null, new IncidentParms { target = map }));
        Find.Storyteller.RecordIncidentFired(incident);
    }

    /// <summary>For testing: every rock lands now.</summary>
    internal static void LandNow()
    {
        foreach (SkyRock rock in coming) rock.landsAt = Find.TickManager.TicksGame;
        Look();
    }

    /// <summary>The place each will land, for its map's own drawing.</summary>
    internal static void DrawFor(Map map)
    {
        for (int i = 0; i < coming.Count; i++)
        {
            if (coming[i].map != map) continue;
            GenDraw.DrawRadiusRing(coming[i].cell, 3.9f, new Color(1f, 0.62f, 0.2f));
            GenDraw.DrawTargetHighlight(coming[i].cell);
        }
    }

    // ---- The Sun by day ----

    /// <summary>A solar flare: a telescope that listens hears the Sun stir some hours before (HT16). True when it was held (the caller skips it).</summary>
    public static bool TryHoldFlare(FiringIncident fi)
    {
        if (Telescopes.All.Count == 0 || !RadioMod.Settings.forewarnings || fi?.def != FlareIncident || fi?.parms is not { forced: false, quest: null }) return false;
        ITelescope? hears = Telescopes.All.FirstOrDefault(telescope => telescope.Stopped == null);
        if (hears == null || !fi.def!.Worker.CanFireNow(fi.parms)) return false;
        int ticks = Mathf.RoundToInt(TelescopeRulesDef.Current.flareHours * GenDate.TicksPerHour);
        Find.Storyteller.incidentQueue.Add(fi.def, Find.TickManager.TicksGame + ticks, fi.parms, GenDate.TicksPerDay);
        Find.LetterStack.ReceiveLetter("PhobosRadioTelescope_FlareLabel".Translate(), "PhobosRadioTelescope_Flare".Translate(hears.TelescopeLabel.Named("TELESCOPE"),
            ticks.ToStringTicksToPeriod().Named("TIME")), LetterDefOf.NegativeEvent, hears.Where);
        if (Seen.Wants("radio.telescope-flare")) Seen.Note("radio.telescope-flare", null, ticks.ToStringTicksToPeriod());
        return true;
    }

    static IncidentDef? flare;
    static IncidentDef? FlareIncident => flare ??= DefDatabase<IncidentDef>.GetNamedSilentFail("SolarFlare");
}
