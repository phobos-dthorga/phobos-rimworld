using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Services;

/// <summary>What a telescope listens to. Astronomer: whichever the astronomer chooses.</summary>
public enum TelescopeSubject { Astronomer, Survey, Chemistry, Galaxy, Pulsar, Odd }

/// <summary>One thing to listen to: a strip of the sky, a molecule in a cloud, a galaxy, a pulsar, or the signal that is not natural.</summary>
public readonly record struct SkyJob(TelescopeSubject Subject, int Target = -1, string Molecule = "");

/// <summary>A tape, filling or full: what was listened to, for how long, with what telescope, and against how much of a home's own noise.</summary>
public sealed class SkyTape : IExposable
{
    public int id;
    public TelescopeSubject subject = TelescopeSubject.Survey;
    public int target = -1;
    public string molecule = "";
    public float hours;
    /// <summary>The home's noise that got past the telescope's pit, as milliwatts in 12.5 kHz on 2 m, added up over the hours.</summary>
    public double noise;
    public float litMetres = 13f, topMHz = 24500f;
    public string from = "";
    /// <summary>Somebody opened an oven beside it.</summary>
    public bool oven;
    /// <summary>The home it is at, once full.</summary>
    public MapParent? home;

    public SkyJob Job => new(subject, target, molecule);

    /// <summary>All the noise it was heard through at a note, in kelvin.</summary>
    public double SystemK(double mhz) => TelescopeRule.SystemK(hours <= 0 || noise <= 0 ? double.NegativeInfinity : 10 * Math.Log10(noise / hours), mhz, 0);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosTapeId");
        Scribe_Values.Look(ref subject, "PhobosTapeSubject", TelescopeSubject.Survey);
        Scribe_Values.Look(ref target, "PhobosTapeTarget", -1);
        Scribe_Values.Look(ref molecule, "PhobosTapeMolecule", "");
        Scribe_Values.Look(ref hours, "PhobosTapeHours");
        Scribe_Values.Look(ref noise, "PhobosTapeNoise");
        Scribe_Values.Look(ref litMetres, "PhobosTapeLit", 13f);
        Scribe_Values.Look(ref topMHz, "PhobosTapeTop", 24500f);
        Scribe_Values.Look(ref from, "PhobosTapeFrom", "");
        Scribe_Values.Look(ref oven, "PhobosTapeOven");
        Scribe_References.Look(ref home, "PhobosTapeHome");
    }
}

/// <summary>What a telescope is at. Saved with it.</summary>
public sealed class TelescopeState : IExposable
{
    /// <summary>What the player wants of it: Astronomer leaves it to whoever works the tapes out.</summary>
    public TelescopeSubject wish = TelescopeSubject.Astronomer;
    public int wishTarget = -1;
    public string wishMolecule = "";
    /// <summary>Its radar watches for rocks.</summary>
    public bool radar;
    /// <summary>The hours promised to others, and who they are.</summary>
    public float guestHours;
    public string guest = "";
    /// <summary>Its unfinished tapes: what sets waits on its own tape until it rises again.</summary>
    public List<SkyTape> reels = new();
    /// <summary>Full tapes that are still with it, when it stands away from home.</summary>
    public List<SkyTape> kept = new();
    /// <summary>How many tapes of each subject it has filled, so the astronomer takes them in turn.</summary>
    public List<int> filled = new();

    /// <summary>The tape it is on this hour, and why it listens to nothing: worked out again each hour.</summary>
    public SkyTape? now;
    public string? idle;

    public int Filled(TelescopeSubject subject) => (int)subject < filled.Count ? filled[(int)subject] : 0;

    public void Count(TelescopeSubject subject)
    {
        while (filled.Count <= (int)subject) filled.Add(0);
        filled[(int)subject]++;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref wish, "PhobosTelescopeWish", TelescopeSubject.Astronomer);
        Scribe_Values.Look(ref wishTarget, "PhobosTelescopeWishTarget", -1);
        Scribe_Values.Look(ref wishMolecule, "PhobosTelescopeWishMolecule", "");
        Scribe_Values.Look(ref radar, "PhobosTelescopeRadar");
        Scribe_Values.Look(ref guestHours, "PhobosTelescopeGuestHours");
        Scribe_Values.Look(ref guest, "PhobosTelescopeGuest", "");
        Scribe_Collections.Look(ref reels, "PhobosTelescopeReels", LookMode.Deep);
        Scribe_Collections.Look(ref kept, "PhobosTelescopeKept", LookMode.Deep);
        Scribe_Collections.Look(ref filled, "PhobosTelescopeFilled", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        reels ??= new List<SkyTape>();
        kept ??= new List<SkyTape>();
        filled ??= new List<int>();
        reels.RemoveAll(reel => reel == null);
        kept.RemoveAll(tape => tape == null);
    }
}

/// <summary>A huge telescope, whatever holds it: a building, or a world site.</summary>
public interface ITelescope
{
    TelescopeFigures Figures { get; }
    TelescopeState State { get; }
    string TelescopeLabel { get; }
    PlanetTile TelescopeTile { get; }
    /// <summary>The map it stands on, or null for one on the world map.</summary>
    Map? TelescopeMap { get; }
    GlobalTargetInfo Where { get; }
    /// <summary>The home a full tape is at once it is full, or null while it must wait with the telescope.</summary>
    MapParent? TapesGoTo { get; }
    /// <summary>Why it does not listen, in words, or null.</summary>
    string? Stopped { get; }
    /// <summary>The home noise at it, in dBm as the net counts it, before its pit: −∞ for none.</summary>
    double NoiseDbm { get; }
    /// <summary>Its full tapes stay with it, since somebody works them out there.</summary>
    bool KeepsTapes => false;
    /// <summary>Its radar was turned on or off.</summary>
    void RadarChanged() { }
}

[DefOf]
public static class TelescopeDefOf
{
    public static JobDef PhobosRadio_ReadTape = null!;
    public static StatDef PhobosRadio_TapeSpeed = null!;
    public static RulePackDef PhobosRadio_TelescopeNames = null!;
    public static ThoughtDef PhobosRadio_FoundGreat = null!;
    public static ThoughtDef PhobosRadio_WasTheOven = null!;
    public static ThoughtDef PhobosRadio_SomebodyThere = null!;
    static TelescopeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TelescopeDefOf));
}

/// <summary>
/// The huge radio telescopes at their work (Radio 0.193.0; docs/development/radio-huge-telescopes.md; the owner's go of 4 Dec 2026). Once a game hour each listens to one thing that stands in
/// its reach, against the home noise at its own place; six hours fill a tape. What is heard is worked out at a research bench (<see cref="TelescopeFinds"/>).
/// <para>What is saved is each telescope's wish, its tapes and what is known; the sky itself is made again from the world's seed (<see cref="TelescopeSky"/>).</para>
/// <para>Cost: with no telescope built, one count read a game hour. With one, once an hour: the noise at one cell (worked out already for the radio net), and for each subject a walk over
/// at most 60 strips, 12 clouds with their molecules, 4 galaxies or 50 pulsars with a few sums for each. Nothing per tick.</para>
/// </summary>
public static class Telescopes
{
    static readonly List<ITelescope> all = new();
    static List<SkyTape> waiting = new();
    static int nextId = 1;

    /// <summary>Every telescope that stands. One left on a map that was removed goes from the list here (Radio 0.590.2): the game gives a comp no despawn then, and it
    /// stayed listed, with no place of its own, until the next load.</summary>
    public static IReadOnlyList<ITelescope> All
    {
        get
        {
            all.RemoveAll(static telescope => telescope is ThingComp { parent: not { Spawned: true } });
            return all;
        }
    }

    /// <summary>The full tapes at home that nobody has worked out yet.</summary>
    public static IReadOnlyList<SkyTape> Waiting => waiting;

    internal static void Add(ITelescope telescope)
    {
        if (!all.Contains(telescope)) all.Add(telescope);
    }

    internal static void Remove(ITelescope telescope) => all.Remove(telescope);

    public static void Clear()
    {
        all.Clear();
        (waiting, nextId) = (new List<SkyTape>(), 1);
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref waiting, "PhobosTelescopeTapes", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosTelescopeNextId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        waiting ??= new List<SkyTape>();
        waiting.RemoveAll(tape => tape == null);
    }

    public static bool StandsOn(Map map)
    {
        foreach (ITelescope telescope in all)
            if (telescope.TelescopeMap == map) return true;
        return false;
    }

    /// <summary>Whether there is anything to show: a telescope, a tape or a find.</summary>
    public static bool Offered => All.Count > 0 || waiting.Count > 0 || TelescopeFinds.Book.Count > 0;

    // ---- Once an hour ----

    public static void Hourly()
    {
        if (All.Count == 0) return;
        foreach (ITelescope telescope in all.ToList())
        {
            Step(telescope);
            if (telescope is Outpost_PhobosValley valley) TelescopeAstronomers.Hourly(valley);
        }
        TelescopeGuests.Hourly();
        TelescopeGravships.Hourly();
    }

    /// <summary>The sky over a telescope now: what stands straight overhead.</summary>
    public static Vec3 OverheadOf(ITelescope telescope) => OverheadAt(telescope.TelescopeTile, Find.TickManager.TicksAbs);

    public static Vec3 OverheadAt(PlanetTile tile, long ticksAbs)
    {
        Vector2 place = Find.WorldGrid.LongLatOf(tile);
        return TelescopeRule.Overhead(place.y, TelescopeRule.SkyAngle(ticksAbs, place.x));
    }

    static float Latitude(ITelescope telescope) => Find.WorldGrid.LongLatOf(telescope.TelescopeTile).y;

    /// <summary>One hour of listening, or <paramref name="hours"/> of it for testing.</summary>
    internal static void Step(ITelescope telescope, float hours = 1f)
    {
        TelescopeState state = telescope.State;
        (state.now, state.idle) = (null, telescope.Stopped);
        if (state.idle != null) return;
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        if (state.kept.Count > 0 && !telescope.KeepsTapes && telescope.TapesGoTo is { } home) BringHome(telescope, home);
        if (state.guestHours > 0f)
        {
            // A guest takes their answer along: no tape of ours, so it goes on with no room for more.
            state.idle = "PhobosRadioTelescope_ForGuest".Translate(state.guest.Named("FACTION"), state.guestHours.ToString("0").Named("HOURS")).Resolve();
            state.guestHours = Mathf.Max(0f, state.guestHours - hours);
            return;
        }
        if (state.kept.Count >= rules.mostTapes || state.kept.Count == 0 && !telescope.KeepsTapes && telescope.TapesGoTo is { } full && waiting.Count(tape => tape.home == full) >= rules.mostTapes)
        {
            state.idle = "PhobosRadioTelescope_Full".Translate(rules.mostTapes.Named("COUNT")).Resolve();
            return;
        }
        SkyTape reel = Choose(telescope);
        state.now = reel;
        float share = hours * (state.radar ? 1f - rules.radarShare : 1f);
        double dbm = telescope.NoiseDbm;
        if (!double.IsNegativeInfinity(dbm)) reel.noise += share * Math.Pow(10, (dbm - telescope.Figures.shieldDb) / 10);
        reel.hours += share;
        if (!reel.oven && telescope.TelescopeMap is { } map && Rand.Chance(rules.ovenChance) && QuietHours.Cook(map) is { }) reel.oven = true;
        if (reel.hours >= rules.tapeHours - 0.001f) Finish(telescope, reel);
    }

    static void Finish(ITelescope telescope, SkyTape tape)
    {
        TelescopeState state = telescope.State;
        state.reels.Remove(tape);
        state.Count(tape.subject);
        tape.id = nextId++;
        tape.from = telescope.TelescopeLabel;
        if (Seen.Wants("radio.telescope-tape", null, tape.subject.ToString()))
            Seen.Note("radio.telescope-tape", null, telescope.TelescopeLabel + ": " + TelescopeSky.JobText(tape.Job), tape.subject.ToString(),
                new[] { new KeyValuePair<string, double>("systemK", tape.SystemK(SkySurveyRule.LineMHz)), new KeyValuePair<string, double>("hours", tape.hours) });
        if (!telescope.KeepsTapes && telescope.TapesGoTo is { } home) Arrive(telescope, tape, home);
        else state.kept.Add(tape);
    }

    static void Arrive(ITelescope telescope, SkyTape tape, MapParent home)
    {
        tape.home = home;
        bool first = waiting.Count == 0 && TelescopeFinds.Read == 0;
        waiting.Add(tape);
        if (!first) return;
        Find.LetterStack.ReceiveLetter("PhobosRadioTelescope_FirstTapeLabel".Translate(), "PhobosRadioTelescope_FirstTape".Translate(telescope.TelescopeLabel.Named("TELESCOPE"),
            home.Label.Named("HOME")), LetterDefOf.PositiveEvent, telescope.Where);
    }

    /// <summary>The tapes kept with a telescope away from home come to one: by a link, or carried.</summary>
    internal static int BringHome(ITelescope telescope, MapParent home)
    {
        int count = telescope.State.kept.Count;
        foreach (SkyTape tape in telescope.State.kept) Arrive(telescope, tape, home);
        telescope.State.kept.Clear();
        return count;
    }

    /// <summary>The tapes of a case that came to a home.</summary>
    internal static void Unpack(List<SkyTape> tapes, MapParent home, Thing from)
    {
        foreach (SkyTape tape in tapes)
        {
            tape.home = home;
            waiting.Add(tape);
        }
        Messages.Message("PhobosRadioTelescope_Unpacked".Translate(tapes.Count.Named("COUNT"), home.LabelCap.Named("HOME")).Resolve(), new TargetInfo(from.Position, from.Map), MessageTypeDefOf.PositiveEvent, historical: false);
    }

    /// <summary>Where a telescope looks now: a strip where it crosses the line from north to south, anything else where it stands. Null with nothing to look at.</summary>
    internal static (float Bearing, float Elevation)? AimOf(ITelescope telescope)
    {
        if (telescope.State.now is not { } tape || telescope.Stopped != null) return null;
        if (tape.subject == TelescopeSubject.Survey)
        {
            float off = (float)SkySurveyRule.HeightDegrees(tape.target) - Latitude(telescope);
            return (off >= 0f ? 0f : 180f, 90f - Mathf.Abs(off));
        }
        if (TelescopeSky.DirectionOf(tape.Job) is not { } there) return null;
        (double bearing, double elevation) = TelescopeRule.Stands(OverheadOf(telescope), there);
        // It sinks out of the circle during the hour: the telescope waits at the circle's edge.
        return ((float)bearing, Mathf.Max((float)elevation, 90f - telescope.Figures.reachDegrees));
    }

    // ---- What it listens to ----

    /// <summary>The tape to go on with: the player's wish while it stands in reach; else one begun already; else what the astronomer would take next.</summary>
    static SkyTape Choose(ITelescope telescope)
    {
        TelescopeState state = telescope.State;
        Vec3 overhead = OverheadOf(telescope);
        if (state.wish != TelescopeSubject.Astronomer && First(telescope, state.wish, overhead, state.wishTarget, state.wishMolecule) is { } wished) return Reel(telescope, wished);
        // One that nothing new can come of any more is dropped: another tape answered it first.
        state.reels.RemoveAll(reel => reel.subject != TelescopeSubject.Survey && !Gains(telescope, reel.Job));
        SkyTape? begun = null;
        foreach (SkyTape reel in state.reels)
            if (Up(telescope, reel.Job, overhead) && (begun == null || reel.hours > begun.hours)) begun = reel;
        if (begun != null) return begun;
        foreach (TelescopeSubject subject in InTurn(state))
            if (First(telescope, subject, overhead) is { } job) return Reel(telescope, job);
        // All that is in reach now is known: it goes on with the strip overhead, for what little more that gives.
        return Reel(telescope, new SkyJob(TelescopeSubject.Survey, SkySurveyRule.RowOf(overhead)));
    }

    static SkyTape Reel(ITelescope telescope, SkyJob job)
    {
        foreach (SkyTape reel in telescope.State.reels)
            if (reel.Job == job) return reel;
        var made = new SkyTape { subject = job.Subject, target = job.Target, molecule = job.Molecule, litMetres = telescope.Figures.litMetres, topMHz = telescope.Figures.topMHz };
        telescope.State.reels.Add(made);
        return made;
    }

    static readonly TelescopeSubject[] subjects = { TelescopeSubject.Survey, TelescopeSubject.Chemistry, TelescopeSubject.Galaxy, TelescopeSubject.Pulsar };

    /// <summary>The odd one first, then the subject it has spent the fewest tapes on.</summary>
    static IEnumerable<TelescopeSubject> InTurn(TelescopeState state) => subjects.OrderBy(state.Filled).Prepend(TelescopeSubject.Odd);

    /// <summary>The first thing of a subject in reach now that something new can come of, or null.</summary>
    static SkyJob? First(ITelescope telescope, TelescopeSubject subject, Vec3 overhead, int target = -1, string molecule = "")
    {
        foreach (SkyJob job in TelescopeSky.Jobs(telescope, subject))
            if ((target < 0 || job.Target == target) && (molecule.NullOrEmpty() || job.Molecule == molecule) && Up(telescope, job, overhead) && Gains(telescope, job)) return job;
        return null;
    }

    /// <summary>Whether it stands in the telescope's circle now. A strip always does when it ever comes there: the sky drifts through it.</summary>
    public static bool Up(ITelescope telescope, SkyJob job, Vec3 overhead) =>
        job.Subject == TelescopeSubject.Survey ? StripInReach(telescope, job.Target)
            : TelescopeSky.DirectionOf(job) is { } there && TelescopeRule.InReach(overhead, there, telescope.Figures.reachDegrees);

    public static bool StripInReach(ITelescope telescope, int row) => Mathf.Abs((float)SkySurveyRule.HeightDegrees(row) - Latitude(telescope)) <= telescope.Figures.reachDegrees;

    /// <summary>The part of a day a thing stands in the telescope's circle; 0 for never.</summary>
    public static double ShareOfDay(ITelescope telescope, Vec3 direction) =>
        TelescopeRule.ShareOfDay(Latitude(telescope), TelescopeRule.DeclinationDegrees(direction), telescope.Figures.reachDegrees);

    public static double ShareOfSky(ITelescope telescope) => TelescopeRule.ShareOfSky(Latitude(telescope), telescope.Figures.reachDegrees);

    /// <summary>How long until a thing comes into the circle, in hours, or −1 for never. 0 while it is in it.</summary>
    public static int RisesIn(ITelescope telescope, Vec3 direction)
    {
        for (int hour = 0; hour < 25; hour++)
            if (TelescopeRule.InReach(OverheadAt(telescope.TelescopeTile, Find.TickManager.TicksAbs + hour * GenDate.TicksPerHour), direction, telescope.Figures.reachDegrees)) return hour;
        return -1;
    }

    /// <summary>All its noise at a note now, in kelvin.</summary>
    public static double SystemK(ITelescope telescope, double mhz) => TelescopeRule.SystemK(telescope.NoiseDbm, mhz, telescope.Figures.shieldDb);

    /// <summary>Whether this telescope could learn anything new from a full tape of it, by its noise now.</summary>
    public static bool Gains(ITelescope telescope, SkyJob job)
    {
        TelescopeFigures figures = telescope.Figures;
        float hours = TelescopeRulesDef.Current.tapeHours;
        if (EnoughWait(telescope, job)) return false;
        switch (job.Subject)
        {
            case TelescopeSubject.Survey:
                return StripInReach(telescope, job.Target) && Coming(job.Target) < WeightOfTape(telescope) * TelescopeRulesDef.Current.mostLooks * 0.999;
            case TelescopeSubject.Chemistry:
                if (DefDatabase<SkyMoleculeDef>.GetNamedSilentFail(job.Molecule) is not { } molecule || molecule.LowestMHz > figures.topMHz) return false;
                return TelescopeFinds.Tried(job.Target, molecule) switch
                {
                    ChemistryTried.Not => true,
                    ChemistryTried.TooFaint => TelescopeSky.Stands(TelescopeSky.Clouds[job.Target], molecule, figures.topMHz, hours, mhz => SystemK(telescope, mhz)) >= SkyChemistryRule.Sure,
                    _ => false,
                };
            case TelescopeSubject.Galaxy:
                FarGalaxy galaxy = TelescopeSky.Galaxies[job.Target];
                return !TelescopeFinds.Has(TelescopeFindKind.Galaxy, job.Target)
                    || !TelescopeFinds.Has(TelescopeFindKind.Arms, job.Target) && FarGalaxyRule.ArmsSeen(galaxy, TelescopeRule.BeamDegrees(figures.litMetres, SkySurveyRule.LineMHz));
            case TelescopeSubject.Pulsar:
                return !TelescopeFinds.ClockMade && TelescopeFinds.Timed(job.Target) < 1f && TapesToTime(telescope, TelescopeSky.Pulsars[job.Target]) > 0;
            case TelescopeSubject.Odd:
                return OddSignal.Listening;
            default:
                return false;
        }
    }

    /// <summary>Whether the full tapes of it that nobody has worked out yet are all it takes: a survey's count by their own weight (<see cref="Coming"/>).</summary>
    public static bool EnoughWait(ITelescope telescope, SkyJob job)
    {
        if (job.Subject == TelescopeSubject.Survey) return false;
        int tapes = 0;
        foreach (SkyTape tape in waiting)
            if (tape.Job == job) tapes++;
        foreach (ITelescope other in All)
            foreach (SkyTape tape in other.State.kept)
                if (tape.Job == job) tapes++;
        return tapes > 0 && tapes >= job.Subject switch
        {
            TelescopeSubject.Pulsar => Mathf.CeilToInt(TapesToTime(telescope, TelescopeSky.Pulsars[job.Target]) * (1f - TelescopeFinds.Timed(job.Target)) - 0.01f),
            TelescopeSubject.Odd => OddSignal.TapesWanted,
            _ => 1,
        };
    }

    /// <summary>How many tapes this telescope takes to time a pulsar, by its noise now; 0 for one too faint for it.</summary>
    public static int TapesToTime(ITelescope telescope, Pulsar pulsar) =>
        PulsarRule.TapesToTime(PulsarRule.Stands(pulsar, telescope.Figures.litMetres, SystemK(telescope, (PulsarRule.LowMHz + PulsarRule.HighMHz) / 2), TelescopeRulesDef.Current.tapeHours));

    static double WeightOfTape(ITelescope telescope) =>
        TelescopeRule.PulsarWeight(telescope.Figures.litMetres, SystemK(telescope, SkySurveyRule.LineMHz), TelescopeRulesDef.Current.tapeHours);

    /// <summary>What a strip will be worth to the search for pulsars once every tape of it is worked out.</summary>
    static double Coming(int row)
    {
        double coming = TelescopeFinds.Weights[row];
        foreach (SkyTape tape in waiting) Count(tape);
        foreach (ITelescope telescope in All)
            foreach (SkyTape tape in telescope.State.kept) Count(tape);
        return coming;

        void Count(SkyTape tape)
        {
            if (tape.subject == TelescopeSubject.Survey && tape.target == row) coming += TelescopeRule.PulsarWeight(tape.litMetres, tape.SystemK(SkySurveyRule.LineMHz), tape.hours);
        }
    }

    // ---- At the bench ----

    /// <summary>A full tape at this home that nobody is working out, or null.</summary>
    public static SkyTape? Tape(Map home)
    {
        foreach (SkyTape tape in waiting)
            if (SatelliteMail.HomeOf(tape.home) == home && !BeingWorked(tape, home)) return tape;
        return null;
    }

    public static SkyTape? ById(int id)
    {
        foreach (SkyTape tape in waiting)
            if (tape.id == id) return tape;
        return null;
    }

    static bool BeingWorked(SkyTape tape, Map home)
    {
        foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
            if (pawn.CurJobDef == TelescopeDefOf.PhobosRadio_ReadTape && pawn.CurJob.count == tape.id) return true;
        return false;
    }

    /// <summary>Somebody has worked a tape out.</summary>
    public static void Done(SkyTape tape, Pawn reader)
    {
        if (waiting.Remove(tape)) TelescopeFinds.WorkOut(tape, reader);
    }

    // ---- What the player asks ----

    /// <summary>The player wants one thing listened to while it stands in reach; a subject of Astronomer leaves it to whoever works the tapes out. From the next hour.</summary>
    public static void Wish(ITelescope telescope, SkyJob job) =>
        (telescope.State.wish, telescope.State.wishTarget, telescope.State.wishMolecule) = (job.Subject, job.Target, job.Molecule);

    public static bool Wished(ITelescope telescope, SkyJob job) =>
        telescope.State.wish == job.Subject && telescope.State.wishTarget == job.Target && telescope.State.wishMolecule == job.Molecule;

    public static void SetRadar(ITelescope telescope, bool on)
    {
        telescope.State.radar = on;
        telescope.RadarChanged();
    }

    // ---- In words ----

    /// <summary>What it is doing now, in a line.</summary>
    public static string Doing(ITelescope telescope)
    {
        TelescopeState state = telescope.State;
        if (telescope.Stopped is { } stopped) return stopped;
        if (state.idle != null) return state.idle;
        if (state.now is not { } tape) return "PhobosRadioTelescope_Turning".Translate().Resolve();
        return "PhobosRadioTelescope_Doing".Translate(TelescopeSky.JobText(tape.Job).Named("WHAT"),
            Mathf.Clamp01(tape.hours / TelescopeRulesDef.Current.tapeHours).ToStringPercent().Named("DONE")).Resolve();
    }

    /// <summary>The tapes that wait, in a line, or null for none.</summary>
    public static string? TapesText(ITelescope telescope)
    {
        if (telescope.State.kept.Count > 0) return "PhobosRadioTelescope_Kept".Translate(telescope.State.kept.Count.Named("COUNT")).Resolve();
        int here = 0;
        foreach (SkyTape tape in waiting)
            if (tape.home == telescope.TapesGoTo) here++;
        return here == 0 ? null : "PhobosRadioTelescope_Waiting".Translate(here.Named("COUNT")).Resolve();
    }

    // ---- Testing ----

    /// <summary>For testing: a telescope fills so many tapes at once. How many came.</summary>
    internal static int Fill(ITelescope telescope, int tapes)
    {
        int before = waiting.Count + telescope.State.kept.Count;
        for (int i = 0; i < tapes * 8 && waiting.Count + telescope.State.kept.Count < before + tapes; i++) Step(telescope, TelescopeRulesDef.Current.tapeHours);
        return waiting.Count + telescope.State.kept.Count - before;
    }

    internal static int WorkOutAll(Pawn reader)
    {
        int count = waiting.Count;
        while (waiting.Count > 0) Done(waiting[0], reader);
        return count;
    }
}
