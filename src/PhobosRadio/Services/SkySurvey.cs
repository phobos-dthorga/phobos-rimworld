using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>A radio telescope aboard a satellite (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL16): how well it hears and how it works. Every figure is in its item's Def.</summary>
public class SkyTelescope
{
    /// <summary>Its dish, in metres: how sharp its map is, in the words said of it.</summary>
    public float dishMetres = 5f;
    /// <summary>The whole of its own noise, in kelvin: its receiver, and what little the sky itself glows.</summary>
    public float systemNoiseK = 60f;
    /// <summary>The part of the time a place on the strip is in view: the planet hides nearly half the sky from a low orbit.</summary>
    public float shareSeen = 0.4f;
    /// <summary>How long one strip of the sky takes, in hours.</summary>
    public float hoursPerStrip = 6f;
    /// <summary>How many of its own looks a strip is worth taking; then it is known well enough.</summary>
    public int mostLooks = 4;
    /// <summary>How much data one strip is, in kilobytes: 180 places, 1,024 channels, two bytes each.</summary>
    public float kilobytesPerStrip = 369f;

    public double Weight => SkySurveyRule.Weight(systemNoiseK, hoursPerStrip, shareSeen);
    public double Enough => Weight * mostLooks;
    public double StripBits => kilobytesPerStrip * 8000.0;

    public IEnumerable<string> ConfigErrors()
    {
        if (systemNoiseK <= 0f || shareSeen <= 0f || hoursPerStrip <= 0f || mostLooks < 1 || kilobytesPerStrip <= 0f)
            yield return "a telescope needs systemNoiseK, shareSeen, hoursPerStrip, mostLooks and kilobytesPerStrip above 0";
    }
}

/// <summary>One strip of the sky as it was heard once: aboard a satellite, or at home and waiting for somebody to work it out.</summary>
public sealed class SkyStrip : IExposable
{
    public int id;
    public int row;
    public float weight;
    /// <summary>The bits of it that are down already.</summary>
    public float down;
    /// <summary>The home it came to, once it is there.</summary>
    public MapParent? home;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosSkyStripId");
        Scribe_Values.Look(ref row, "PhobosSkyStripRow");
        Scribe_Values.Look(ref weight, "PhobosSkyStripWeight");
        Scribe_Values.Look(ref down, "PhobosSkyStripDown");
        Scribe_References.Look(ref home, "PhobosSkyStripHome");
    }
}

/// <summary>What a telescope in orbit is at: the strip it listens along, and those it has aboard. Saved with its satellite.</summary>
public sealed class SkyListening : IExposable
{
    /// <summary>The strip it is on, −1 for none.</summary>
    public int row = -1;
    public float hours;
    public List<SkyStrip> aboard = new();

    public void ExposeData()
    {
        Scribe_Values.Look(ref row, "PhobosSkyRow", -1);
        Scribe_Values.Look(ref hours, "PhobosSkyHours");
        Scribe_Collections.Look(ref aboard, "PhobosSkyAboard", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        aboard ??= new List<SkyStrip>();
        aboard.RemoveAll(strip => strip == null);
    }
}

/// <summary>What was found in the sky.</summary>
public enum SkyFindingKind { FirstStrip, Arms, Curve, Cloud, Whole }

/// <summary>A finding, with who found it and when. A cloud and the whole galaxy have a name, which the player may change.</summary>
public sealed class SkyFinding : IExposable, IRenameable
{
    public SkyFindingKind kind;
    /// <summary>Which of the galaxy's clouds it is.</summary>
    public int cloud = -1;
    public string finder = "";
    public string given = "";
    public string name = "";
    public int tick;

    public bool Named => kind is SkyFindingKind.Cloud or SkyFindingKind.Whole;

    public string RenamableLabel { get => name.NullOrEmpty() ? given : name; set => name = value ?? ""; }
    public string BaseLabel => given;
    public string InspectLabel => RenamableLabel;

    /// <summary>In one line, for its letter and the list of findings.</summary>
    public string Label => kind switch
    {
        SkyFindingKind.Cloud => RenamableLabel.CapitalizeFirst(),
        SkyFindingKind.Whole => "PhobosRadioSky_FoundWhole".Translate(RenamableLabel.Named("NAME")).Resolve(),
        SkyFindingKind.Arms => "PhobosRadioSky_FoundArms".Translate(SkySurvey.Galaxy.Arms.Named("COUNT")).Resolve(),
        SkyFindingKind.Curve => "PhobosRadioSky_FoundCurve".Translate().Resolve(),
        _ => "PhobosRadioSky_FoundFirst".Translate().Resolve(),
    };

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosSkyFindingKind");
        Scribe_Values.Look(ref cloud, "PhobosSkyFindingCloud", -1);
        Scribe_Values.Look(ref finder, "PhobosSkyFindingFinder", "");
        Scribe_Values.Look(ref given, "PhobosSkyFindingGiven", "");
        Scribe_Values.Look(ref name, "PhobosSkyFindingName", "");
        Scribe_Values.Look(ref tick, "PhobosSkyFindingTick");
    }
}

[DefOf]
public static class SkySurveyDefOf
{
    public static JobDef PhobosRadio_ChartSky = null!;
    public static RulePackDef PhobosRadio_SkyNames = null!;
    public static ThoughtDef PhobosRadio_FoundInSky = null!;
    public static ThoughtDef PhobosRadio_SkyMapped = null!;
    static SkySurveyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SkySurveyDefOf));
}

/// <summary>
/// The colony's map of the sky in hydrogen (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL16 to HL20; the owner's go of 4 Dec 2026). A telescope in orbit listens
/// along a strip at a time, keeps the strips aboard and sends them down as data when it passes a home that hears it. A researcher works each one out at a bench: the map gains it, the
/// project in hand a few points, and now and then something is found.
/// <para>What is saved is how well each strip is known (60 numbers), the strips on their way, and the findings. The sky itself is never saved: the world's seed makes it again
/// (<see cref="Physics.Galaxy"/>).</para>
/// <para>Cost: with no telescope in orbit, a flag read every 250 ticks. With one, every 250 ticks a walk over the world's objects and a few sums; and, only with strips aboard and while it is
/// over a home, what any data from a satellite costs (<see cref="SatelliteSky"/>). The galaxy is asked only where a strip is worked out or the map is open.</para>
/// </summary>
public static class SkySurvey
{
    static List<float> weights = Blank();
    static List<SkyStrip> waiting = new();
    static List<SkyFinding> findings = new();
    static float held;
    static int nextId = 1;
    static Galaxy? galaxy;
    static int galaxySeed;
    static bool flying;

    static List<float> Blank() => Enumerable.Repeat(0f, SkySurveyRule.Rows).ToList();

    public static int GalaxySeed => Find.World?.info?.Seed ?? 0;

    /// <summary>This world's galaxy, made from its seed when first asked for.</summary>
    public static Galaxy Galaxy
    {
        get
        {
            int seed = GalaxySeed;
            if (galaxy == null || galaxySeed != seed) (galaxy, galaxySeed) = (new Galaxy(seed), seed);
            return galaxy;
        }
    }

    /// <summary>How well each strip is known (<see cref="SkySurveyRule"/>), the strips at home that wait to be worked out, and everything found.</summary>
    public static IReadOnlyList<float> Weights => weights;
    public static IReadOnlyList<SkyStrip> Waiting => waiting;
    public static IReadOnlyList<SkyFinding> Findings => findings;

    /// <summary>The strip the player wants next, −1 for whichever the telescopes choose.</summary>
    public static int Wanted { get; private set; } = -1;

    public static bool Found(SkyFindingKind kind)
    {
        foreach (SkyFinding finding in findings)
            if (finding.kind == kind) return true;
        return false;
    }

    /// <summary>Whether there is anything to look at: a telescope up, or a strip known or waiting.</summary>
    public static bool Offered => flying || waiting.Count > 0 || findings.Count > 0;

    public static IEnumerable<WorldObject_PhobosSatellite> Telescopes() =>
        flying ? Satellites.InOrbit().Where(satellite => satellite.Payload.telescope != null) : Enumerable.Empty<WorldObject_PhobosSatellite>();

    /// <summary>A telescope is in orbit, launched now or loaded: the looks begin.</summary>
    internal static void Flies() => flying = true;

    public static void Clear()
    {
        (weights, waiting, findings) = (Blank(), new List<SkyStrip>(), new List<SkyFinding>());
        (held, nextId, Wanted, flying, galaxy) = (0f, 1, -1, false, null);
    }

    public static void ExposeData()
    {
        int wanted = Wanted;
        Scribe_Collections.Look(ref weights, "PhobosSkyWeights", LookMode.Value);
        Scribe_Collections.Look(ref waiting, "PhobosSkyWaiting", LookMode.Deep);
        Scribe_Collections.Look(ref findings, "PhobosSkyFindings", LookMode.Deep);
        Scribe_Values.Look(ref held, "PhobosSkyHeld");
        Scribe_Values.Look(ref nextId, "PhobosSkyNextId", 1);
        Scribe_Values.Look(ref wanted, "PhobosSkyWanted", -1);
        Wanted = wanted;
        // A save from before this existed has none of them.
        if (Scribe.mode is not (LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit)) return;
        if (weights is not { Count: SkySurveyRule.Rows }) weights = Blank();
        waiting ??= new List<SkyStrip>();
        findings ??= new List<SkyFinding>();
        waiting.RemoveAll(strip => strip == null);
        findings.RemoveAll(finding => finding == null);
    }

    // ---- In orbit ----

    /// <summary>Every telescope goes on listening, and what it has goes down where it can. Called each 250 ticks, after the mail's own look.</summary>
    public static void Look()
    {
        if (!flying) return;
        // The mail starts the count of channels again at its look, but only with mail under way.
        if (SatelliteMail.Items.Count == 0) DataChannels.Begin();
        bool any = false;
        foreach (WorldObject_PhobosSatellite satellite in Telescopes())
        {
            any = true;
            if (satellite.Silent || satellite.Payload.telescope is not { } telescope) continue;
            SkyListening listening = satellite.Listening;
            Listen(satellite, telescope, listening, SatelliteMail.LookTicks / (float)GenDate.TicksPerHour);
            if (listening.aboard.Count > 0) SendDown(satellite, telescope, listening);
        }
        if (!any) flying = false;
    }

    static bool HasRoom(WorldObject_PhobosSatellite satellite, SkyTelescope telescope, SkyListening listening) =>
        (listening.aboard.Count + 1) * telescope.StripBits <= satellite.Payload.MemoryBits;

    static void Listen(WorldObject_PhobosSatellite satellite, SkyTelescope telescope, SkyListening listening, float hours)
    {
        if (!HasRoom(satellite, telescope, listening)) return;
        if (listening.row < 0)
        {
            listening.row = NextRow(telescope);
            listening.hours = 0f;
            if (listening.row < 0) return;
        }
        listening.hours += hours;
        if (listening.hours < telescope.hoursPerStrip) return;
        listening.aboard.Add(new SkyStrip { id = nextId++, row = listening.row, weight = (float)telescope.Weight });
        if (Seen.Wants("radio.sky-strip", null, "heard"))
            Seen.Note("radio.sky-strip", null, satellite.Label + ", " + HeightText(listening.row), "heard", new[] { new KeyValuePair<string, double>("aboard", listening.aboard.Count) });
        listening.row = -1;
    }

    /// <summary>How well each strip will be known once everything on its way is worked out.</summary>
    static double[] Coming()
    {
        var coming = new double[SkySurveyRule.Rows];
        for (int row = 0; row < coming.Length; row++) coming[row] = weights[row];
        foreach (SkyStrip strip in waiting) coming[strip.row] += strip.weight;
        foreach (WorldObject_PhobosSatellite other in Telescopes())
        {
            foreach (SkyStrip strip in other.Listening.aboard) coming[strip.row] += strip.weight;
            if (other.Listening.row >= 0) coming[other.Listening.row] += other.Payload.telescope!.Weight;
        }
        return coming;
    }

    /// <summary>The strip to listen along next: the player's wish, or the least known; −1 when all are known well enough.</summary>
    static int NextRow(SkyTelescope telescope)
    {
        double[] coming = Coming();
        int wanted = Wanted;
        if (wanted < 0 || coming[wanted] >= telescope.Enough * 0.999) return SkySurveyRule.Next(coming, telescope.Enough);
        Wanted = -1;
        return wanted;
    }

    /// <summary>Asks for a strip, or takes the wish back; false when no telescope up would learn more from it.</summary>
    public static bool Want(int row)
    {
        if (row == Wanted)
        {
            Wanted = -1;
            return true;
        }
        double[] coming = Coming();
        if (!Telescopes().Any(satellite => !satellite.Dead && coming[row] < satellite.Payload.telescope!.Enough * 0.999)) return false;
        Wanted = row;
        return true;
    }

    /// <summary>What a telescope has goes down to a home it is over, in the room that home's calls leave, or by one of its far ground stations.</summary>
    static void SendDown(WorldObject_PhobosSatellite satellite, SkyTelescope telescope, SkyListening listening)
    {
        double clock = SatelliteSky.Clock(satellite), from = clock - SatelliteMail.LookTicks;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || !WorldPlaces.OnSurface(map.Tile)) continue;
            // Asked of the sky first, which is cheap: nothing more while it is not up, unless a far ground station may hear it instead.
            if (Backbone.All.Count == 0 && (SatelliteSky.Track(satellite, map.Tile) is not { } track || track.PassAt(from).Rises > clock)) continue;
            (SkyFigures? sky, Thing? station, DataRoom room, SkyGround? far) = SatelliteSky.Now(satellite, map);
            if (sky == null || !room.Any) continue;
            double wanted = 0;
            foreach (SkyStrip strip in listening.aboard) wanted += telescope.StripBits - strip.down;
            double bits = sky.Carry(from, clock, wanted, down: true).Bits;
            if (bits <= 0) continue;
            int until = Find.TickManager.TicksGame + SatelliteMail.LookTicks * 2;
            SatelliteSky.Carry(satellite, far?.Site is WorldObject site ? site.Tile : map.Tile, until);
            if (far is { Way: { } way }) Backbone.Carry(way, until);
            else if (station != null) DataChannels.Note(station, sky.Link.WidthAt(sky.Track, clock, sky.Choice), room, "PhobosRadioSky_Crossing".Translate(satellite.Label.Named("CALL")).Resolve());
            Receive(satellite, telescope, listening, map, bits);
            if (listening.aboard.Count == 0) return;
        }
    }

    static void Receive(WorldObject_PhobosSatellite satellite, SkyTelescope telescope, SkyListening listening, Map map, double bits)
    {
        while (listening.aboard.Count > 0 && bits > 0)
        {
            SkyStrip strip = listening.aboard[0];
            double takes = System.Math.Min(bits, telescope.StripBits - strip.down);
            strip.down += (float)takes;
            bits -= takes;
            if (strip.down < telescope.StripBits - 1) return;
            listening.aboard.RemoveAt(0);
            strip.home = map.Parent;
            bool first = findings.Count == 0 && waiting.Count == 0;
            waiting.Add(strip);
            if (Seen.Wants("radio.sky-strip", null, "home")) Seen.Note("radio.sky-strip", null, satellite.Label + " to " + map.Parent.Label, "home");
            if (!first) continue;
            Find.LetterStack.ReceiveLetter("PhobosRadioSky_FirstHomeLabel".Translate(), "PhobosRadioSky_FirstHome".Translate(satellite.Label.Named("CALL"), map.Parent.Label.Named("HOME")),
                LetterDefOf.PositiveEvent, new GlobalTargetInfo(satellite));
        }
    }

    // ---- At the bench ----

    /// <summary>A strip at this home that nobody is working out, or null.</summary>
    public static SkyStrip? Strip(Map home)
    {
        foreach (SkyStrip strip in waiting)
            if (SatelliteMail.HomeOf(strip.home) == home && !BeingWorked(strip, home)) return strip;
        return null;
    }

    public static SkyStrip? ById(int id)
    {
        foreach (SkyStrip strip in waiting)
            if (strip.id == id) return strip;
        return null;
    }

    static bool BeingWorked(SkyStrip strip, Map home)
    {
        foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
            if (pawn.CurJobDef == SkySurveyDefOf.PhobosRadio_ChartSky && pawn.CurJob.count == strip.id) return true;
        return false;
    }

    /// <summary>Somebody has worked a strip out: the map gains it, the project in hand its points, and what it shows is found.</summary>
    public static void Chart(SkyStrip strip, Pawn reader)
    {
        if (!waiting.Remove(strip)) return;
        int looks = Mathf.RoundToInt(weights[strip.row] / Mathf.Max(strip.weight, 1e-9f));
        // A second look at the same strip shows less that is new, a third less again.
        float points = RadioRulesDef.Current.skyStripPoints / (looks + 1);
        Learn(strip.row, strip.weight, reader, points);
        if (Seen.Wants("radio.sky-strip", reader, "charted"))
            Seen.Note("radio.sky-strip", reader, HeightText(strip.row), "charted",
                new[] { new KeyValuePair<string, double>("strips", weights.Count(weight => weight > 0f)), new KeyValuePair<string, double>("points", points) });
    }

    /// <summary>
    /// A strip is known so much better, whoever heard it: what it shows now is found. Looks by different telescopes add (Radio 0.193.0: the huge ones on the ground too, whose own points
    /// <see cref="TelescopeFinds"/> gives). <paramref name="points"/> are for the look itself, <paramref name="share"/> is of what its findings give. Whether it showed anything new.
    /// </summary>
    public static bool Learn(int row, float weight, Pawn reader, float points = 0f, float share = 1f)
    {
        var rules = RadioRulesDef.Current;
        bool first = !Found(SkyFindingKind.FirstStrip), news = weights[row] <= 0f;
        weights[row] += weight;
        var clouds = new List<int>();
        for (int i = 0; i < Galaxy.Clouds.Count; i++)
            if (SkySurveyRule.RowOf(Galaxy.Clouds[i].Direction) == row && !FoundCloud(i) && SkySurveyRule.Shows(Galaxy.Clouds[i], weights[row])) clouds.Add(i);
        double plane = Found(SkyFindingKind.Arms) && Found(SkyFindingKind.Curve) ? 0 : SkySurveyRule.PlaneKnown(Galaxy, weights.ConvertAll(static known => (double)known));
        bool arms = plane >= rules.skyArmsShare && !Found(SkyFindingKind.Arms), curve = plane >= rules.skyCurveShare && !Found(SkyFindingKind.Curve);
        bool whole = !Found(SkyFindingKind.Whole) && weights.All(known => known > 0f);
        points += share * (clouds.Count * rules.skyCloudPoints + (arms ? rules.skyFindingPoints : 0f) + (curve ? rules.skyFindingPoints : 0f));
        string given = points > 0f ? Give(points, reader) : "";
        if (first) Announce(SkyFindingKind.FirstStrip, reader, "PhobosRadioSky_LetterFirst", given);
        foreach (int cloud in clouds) Announce(SkyFindingKind.Cloud, reader, "PhobosRadioSky_LetterCloud", given, cloud);
        if (arms) Announce(SkyFindingKind.Arms, reader, "PhobosRadioSky_LetterArms", given);
        if (curve) Announce(SkyFindingKind.Curve, reader, "PhobosRadioSky_LetterCurve", given);
        if (whole) Announce(SkyFindingKind.Whole, reader, "PhobosRadioSky_LetterWhole", given);
        return news || first || clouds.Count > 0 || arms || curve || whole;
    }

    static bool FoundCloud(int cloud)
    {
        foreach (SkyFinding finding in findings)
            if (finding.kind == SkyFindingKind.Cloud && finding.cloud == cloud) return true;
        return false;
    }

    /// <summary>The points go to the project in hand, by the game's own call. With none, they wait for the next strip.</summary>
    static string Give(float points, Pawn reader)
    {
        held += points;
        if (Find.ResearchManager.GetProject() is not { } project || !JointResearch.Possible(project)) return "PhobosRadioSky_PointsWait".Translate().Resolve();
        float goes = Mathf.Min(held, project.Cost - Find.ResearchManager.GetProgress(project));
        held -= goes;
        Find.ResearchManager.AddProgress(project, goes, reader);
        return "PhobosRadioSky_PointsGiven".Translate(goes.ToString("N0").Named("POINTS"), project.label.Named("PROJECT")).Resolve();
    }

    static void Announce(SkyFindingKind kind, Pawn reader, string key, string points, int cloud = -1)
    {
        var finding = new SkyFinding { kind = kind, cloud = cloud, finder = reader.LabelShort, tick = Find.TickManager.TicksGame };
        if (finding.Named) finding.given = MakeName(kind == SkyFindingKind.Cloud ? "r_cloud" : "r_galaxy", reader);
        findings.Add(finding);
        if (kind == SkyFindingKind.Whole)
            foreach (Pawn colonist in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
                colonist.needs?.mood?.thoughts?.memories?.TryGainMemory(SkySurveyDefOf.PhobosRadio_SkyMapped);
        else if (kind != SkyFindingKind.FirstStrip) reader.needs?.mood?.thoughts?.memories?.TryGainMemory(SkySurveyDefOf.PhobosRadio_FoundInSky);
        Galaxy sky = Galaxy;
        double speed = cloud >= 0 ? sky.Clouds[cloud].SpeedKms : 0;
        string text = key.Translate(reader.LabelShort.Named("PAWN"), finding.RenamableLabel.Named("NAME"), sky.Arms.Named("COUNT"), LightYears(sky.OurKpc).Named("FAR"),
            sky.OurSpeedKms.ToString("0").Named("SPEED"), YearText().Named("YEAR"), System.Math.Abs(speed).ToString("0").Named("FAST"),
            (speed < 0 ? "PhobosRadioSky_Coming" : "PhobosRadioSky_Going").Translate().Named("WAY")).Resolve();
        Find.LetterStack.ReceiveLetter(finding.Label, text + "\n\n" + points, LetterDefOf.PositiveEvent, reader);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioSky_Log".Translate(finding.finder.Named("PAWN"), finding.Label.Named("FINDING")).Resolve());
        if (Seen.Wants("radio.sky-finding", reader, kind.ToString())) Seen.Note("radio.sky-finding", reader, finding.Label, kind.ToString());
    }

    static string MakeName(string root, Pawn reader)
    {
        for (int tries = 0; ; tries++)
        {
            GrammarRequest request = default;
            request.Includes.Add(SkySurveyDefOf.PhobosRadio_SkyNames);
            request.Rules.Add(new Rule_String("finder", reader.LabelShort));
            string name = GrammarResolver.Resolve(root, request, "PhobosRadio_SkyNames");
            if (tries >= 20 || findings.All(found => found.given != name)) return name;
        }
    }

    // ---- In words ----

    /// <summary>A distance in light-years, to the nearest hundred: one kiloparsec is 3,262 of them.</summary>
    public static string LightYears(double kpc) => (System.Math.Round(kpc * 32.62) * 100).ToString("N0");

    /// <summary>How long this planet's star takes to go round its galaxy, in millions of years.</summary>
    public static string YearText() => (System.Math.Round(Galaxy.TurnMillionYears / 10) * 10).ToString("0");

    /// <summary>Where a strip lies: so many degrees north or south of the sky's own equator.</summary>
    public static string HeightText(int row)
    {
        double up = SkySurveyRule.HeightDegrees(row);
        return (up >= 0 ? "PhobosRadioSky_North" : "PhobosRadioSky_South").Translate(System.Math.Abs(up).ToString("0.#").Named("DEGREES")).Resolve();
    }

    /// <summary>What a telescope in orbit is doing now.</summary>
    public static string Doing(WorldObject_PhobosSatellite satellite)
    {
        if (satellite.Payload.telescope is not { } telescope) return "";
        if (satellite.Silent) return "PhobosRadioSky_DoingSilent".Translate().Resolve();
        SkyListening listening = satellite.Listening;
        if (!HasRoom(satellite, telescope, listening)) return "PhobosRadioSky_DoingFull".Translate().Resolve();
        if (listening.row >= 0)
            return "PhobosRadioSky_DoingStrip".Translate(HeightText(listening.row).Named("STRIP"), Mathf.Clamp01(listening.hours / telescope.hoursPerStrip).ToStringPercent().Named("DONE")).Resolve();
        return (NextKnown(telescope) ? "PhobosRadioSky_DoingDone" : "PhobosRadioSky_DoingTurning").Translate().Resolve();
    }

    /// <summary>Whether it has no strip left worth listening to.</summary>
    static bool NextKnown(SkyTelescope telescope) => SkySurveyRule.Next(Coming(), telescope.Enough) < 0;

    /// <summary>What it has aboard and when that comes down, or why it does not.</summary>
    public static string AboardText(WorldObject_PhobosSatellite satellite)
    {
        string text = "PhobosRadioSky_Aboard".Translate(satellite.Listening.aboard.Count.Named("COUNT")).Resolve();
        if (satellite.Silent) return text;
        (Map Home, int Ticks)? next = null;
        Map? nearest = null;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || !WorldPlaces.OnSurface(map.Tile)) continue;
            nearest ??= map;
            if (SatelliteSky.Next(satellite, map, down: true) is { } pass && (next == null || pass.Ticks < next.Value.Ticks)) next = (map, pass.Ticks);
        }
        if (next is { } at)
            return text + " " + (at.Ticks <= 0 ? "PhobosRadioSky_DownNow".Translate(at.Home.Parent.Label.Named("HOME"))
                : "PhobosRadioSky_DownIn".Translate(at.Home.Parent.Label.Named("HOME"), at.Ticks.ToStringTicksToPeriod().Named("TIME"))).Resolve();
        return nearest == null ? text : text + " " + "PhobosRadioSky_DownNever".Translate(nearest.Parent.Label.Named("HOME"), SatelliteMail.WhyText(satellite, nearest).Named("WHY")).Resolve();
    }

    /// <summary>A telescope's two lines for its inspect text.</summary>
    public static string InspectText(WorldObject_PhobosSatellite satellite) => Doing(satellite) + "\n" + AboardText(satellite);

    // ---- Testing ----

    /// <summary>For testing: every telescope finishes so many strips, and all it has is at home at once. How many came.</summary>
    internal static int BringHome(int strips)
    {
        Map? home = Find.Maps.FirstOrDefault(map => map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile));
        int before = waiting.Count;
        foreach (WorldObject_PhobosSatellite satellite in Telescopes().ToList())
        {
            if (satellite.Payload.telescope is not { } telescope || home == null) continue;
            for (int i = 0; i < strips; i++)
            {
                Listen(satellite, telescope, satellite.Listening, telescope.hoursPerStrip);
                Receive(satellite, telescope, satellite.Listening, home, double.MaxValue);
            }
        }
        return waiting.Count - before;
    }

    /// <summary>For testing: one colonist works out everything at home at once. How many strips.</summary>
    internal static int ChartAll(Pawn reader)
    {
        int count = waiting.Count;
        while (waiting.Count > 0) Chart(waiting[0], reader);
        return count;
    }
}
