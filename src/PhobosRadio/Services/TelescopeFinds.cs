using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>What a telescope found.</summary>
public enum TelescopeFindKind { Pulsar, Clock, Molecule, Warmth, Galaxy, Arms, Rock, Odd }

/// <summary>What has come of listening to a cloud for a molecule.</summary>
public enum ChemistryTried { Not, TooFaint, Absent, Found }

/// <summary>A page of the book of finds: what, who, when and with what. Its picture is drawn from its numbers. Most may be named by the player.</summary>
public sealed class TelescopeFind : IExposable, IRenameable
{
    public TelescopeFindKind kind;
    /// <summary>Which pulsar, cloud, galaxy or rock.</summary>
    public int number = -1;
    /// <summary>A molecule's defName, or what a rock is made of.</summary>
    public string what = "";
    /// <summary>How many times over the noise it stood, a cloud's warmth in kelvin, or a rock's width in metres.</summary>
    public float figure;
    public string finder = "";
    public string telescope = "";
    public string given = "";
    public string name = "";
    public int tick;
    /// <summary>It was a first of its kind.</summary>
    public bool great;

    public bool Named => kind is TelescopeFindKind.Pulsar or TelescopeFindKind.Galaxy or TelescopeFindKind.Rock or TelescopeFindKind.Odd;
    public string RenamableLabel { get => name.NullOrEmpty() ? given : name; set => name = value ?? ""; }
    public string BaseLabel => given;
    public string InspectLabel => RenamableLabel;
    public SkyMoleculeDef? Molecule => DefDatabase<SkyMoleculeDef>.GetNamedSilentFail(what);

    /// <summary>In one line, for its letter and its row in the book.</summary>
    public string Label => kind switch
    {
        TelescopeFindKind.Pulsar => "PhobosRadioTelescope_FoundPulsar".Translate(RenamableLabel.Named("NAME")).Resolve(),
        TelescopeFindKind.Clock => "PhobosRadioTelescope_FoundClock".Translate().Resolve(),
        TelescopeFindKind.Molecule => "PhobosRadioTelescope_FoundMolecule".Translate((Molecule?.label ?? "?").Named("MOLECULE"), TelescopeSky.CloudText(number).Named("CLOUD")).Resolve().CapitalizeFirst(),
        TelescopeFindKind.Warmth => "PhobosRadioTelescope_FoundWarmth".Translate(TelescopeSky.CloudText(number).Named("CLOUD"), Warm(figure).Named("WARMTH")).Resolve().CapitalizeFirst(),
        TelescopeFindKind.Galaxy => "PhobosRadioTelescope_FoundGalaxy".Translate(RenamableLabel.Named("NAME")).Resolve(),
        TelescopeFindKind.Arms => "PhobosRadioTelescope_FoundArms".Translate(TelescopeSky.GalaxyText(number).Named("NAME"), TelescopeSky.Galaxies[number].Arms.Named("COUNT")).Resolve().CapitalizeFirst(),
        TelescopeFindKind.Rock => "PhobosRadioTelescope_FoundRock".Translate(RenamableLabel.Named("NAME"), figure.ToString("0.#").Named("METRES")).Resolve(),
        _ => "PhobosRadioTelescope_FoundOdd".Translate(RenamableLabel.Named("NAME")).Resolve(),
    };

    /// <summary>A cloud's warmth as the player reads warmth: above absolute zero.</summary>
    static string Warm(float kelvin) => "PhobosRadioTelescope_Kelvin".Translate(kelvin.ToString("0").Named("KELVIN"), (kelvin - 273.15f).ToStringTemperature("F0").Named("DEGREES")).Resolve();

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosFindKind");
        Scribe_Values.Look(ref number, "PhobosFindNumber", -1);
        Scribe_Values.Look(ref what, "PhobosFindWhat", "");
        Scribe_Values.Look(ref figure, "PhobosFindFigure");
        Scribe_Values.Look(ref finder, "PhobosFindFinder", "");
        Scribe_Values.Look(ref telescope, "PhobosFindTelescope", "");
        Scribe_Values.Look(ref given, "PhobosFindGiven", "");
        Scribe_Values.Look(ref name, "PhobosFindName", "");
        Scribe_Values.Look(ref tick, "PhobosFindTick");
        Scribe_Values.Look(ref great, "PhobosFindGreat");
    }
}

/// <summary>How much research the telescopes give: the player's setting.</summary>
public enum TelescopeResearch { Off, Trickle, Strong }

/// <summary>
/// What comes of a tape at the bench, and the book of finds (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT1 to HT9). Every tape gives the project in hand some points; a first of
/// its kind finishes a good part of it at once. What was found goes in the book with its finder's name.
/// <para>Points go by the game's own call with the finder given, so a mod that follows who researched what knows them.</para>
/// </summary>
public static class TelescopeFinds
{
    static List<float> weights = Blank();
    static List<TelescopeFind> book = new();
    static List<string> firsts = new();
    static Dictionary<int, float> timed = new();
    static Dictionary<string, ChemistryTried> tried = new();
    static float held;
    static int heldGreat, read;

    static List<float> Blank() => Enumerable.Repeat(0f, SkySurveyRule.Rows).ToList();

    /// <summary>How well each strip is known to the search for pulsars (<see cref="TelescopeRule.PulsarWeight"/>), in seconds ÷ jansky².</summary>
    public static IReadOnlyList<float> Weights => weights;
    public static IReadOnlyList<TelescopeFind> Book => book;
    /// <summary>How many tapes were ever worked out.</summary>
    public static int Read => read;

    public static void Clear()
    {
        (weights, book, firsts, timed, tried) = (Blank(), new List<TelescopeFind>(), new List<string>(), new Dictionary<int, float>(), new Dictionary<string, ChemistryTried>());
        (held, heldGreat, read) = (0f, 0, 0);
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref weights, "PhobosTelescopeWeights", LookMode.Value);
        Scribe_Collections.Look(ref book, "PhobosTelescopeBook", LookMode.Deep);
        Scribe_Collections.Look(ref firsts, "PhobosTelescopeFirsts", LookMode.Value);
        Scribe_Collections.Look(ref timed, "PhobosTelescopeTimed", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref tried, "PhobosTelescopeTried", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref held, "PhobosTelescopeHeld");
        Scribe_Values.Look(ref heldGreat, "PhobosTelescopeHeldGreat");
        Scribe_Values.Look(ref read, "PhobosTelescopeRead");
        if (Scribe.mode is not (LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit)) return;
        if (weights is not { Count: SkySurveyRule.Rows }) weights = Blank();
        book ??= new List<TelescopeFind>();
        firsts ??= new List<string>();
        timed ??= new Dictionary<int, float>();
        tried ??= new Dictionary<string, ChemistryTried>();
        book.RemoveAll(find => find == null);
    }

    // ---- What is known ----

    public static TelescopeFind? Of(TelescopeFindKind kind, int number)
    {
        foreach (TelescopeFind find in book)
            if (find.kind == kind && find.number == number) return find;
        return null;
    }

    /// <summary>True the first time in a game that it is asked about something, and never again.</summary>
    internal static bool Once(string what)
    {
        if (firsts.Contains(what)) return false;
        firsts.Add(what);
        return true;
    }

    public static bool Has(TelescopeFindKind kind, int number) => Of(kind, number) != null;

    public static bool Known(SkyMoleculeDef molecule)
    {
        foreach (TelescopeFind find in book)
            if (find.kind == TelescopeFindKind.Molecule && find.what == molecule.defName) return true;
        return false;
    }

    static string Key(int cloud, SkyMoleculeDef molecule) => cloud + " " + molecule.defName;
    public static ChemistryTried Tried(int cloud, SkyMoleculeDef molecule) => tried.TryGetValue(Key(cloud, molecule), out ChemistryTried known) ? known : ChemistryTried.Not;

    /// <summary>How much of a pulsar's timing is done, 0 to 1.</summary>
    public static float Timed(int pulsar) => timed.TryGetValue(pulsar, out float done) ? done : 0f;

    public static int PulsarsTimed
    {
        get
        {
            int count = 0;
            foreach (float done in timed.Values)
                if (done >= 0.999f) count++;
            return count;
        }
    }

    public static bool ClockMade => Has(TelescopeFindKind.Clock, -1);

    /// <summary>Whether the pulsar clock keeps time now: it was made, and some telescope of the colony's works, to hear the beats.</summary>
    public static bool ClockRuns
    {
        get
        {
            if (Telescopes.All.Count == 0 || !ClockMade) return false;
            foreach (ITelescope telescope in Telescopes.All)
                if (telescope.Stopped == null) return true;
            return false;
        }
    }

    // ---- Working a tape out ----

    /// <summary>A tape worked out: what it shows is found, and the project in hand gains.</summary>
    internal static void WorkOut(SkyTape tape, Pawn reader)
    {
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        read++;
        if (tape.oven)
        {
            Oven(tape, reader);
            return;
        }
        int before = book.Count;
        bool news = tape.subject switch
        {
            TelescopeSubject.Survey => Survey(tape, reader),
            TelescopeSubject.Chemistry => Chemistry(tape, reader),
            TelescopeSubject.Galaxy => AnotherGalaxy(tape, reader),
            TelescopeSubject.Pulsar => Timing(tape, reader),
            TelescopeSubject.Odd => OddSignal.Heard(tape, reader),
            _ => false,
        };
        float points = rules.tapePoints * (news ? 1f : rules.nothingNewShare);
        string given = Give(points, reader, tape.subject == TelescopeSubject.Chemistry);
        if (book.Count == before)
            Messages.Message("PhobosRadioTelescope_TapeDone".Translate(reader.LabelShort.Named("PAWN"), TelescopeSky.JobText(tape.Job).Named("WHAT")).Resolve() + " " + given, reader,
                MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.telescope-read", reader, tape.subject.ToString()))
            Seen.Note("radio.telescope-read", reader, TelescopeSky.JobText(tape.Job), tape.subject.ToString(), new[] { new KeyValuePair<string, double>("points", points * Share) });
        if (Seen.On) NoteExpertise(reader);
    }

    /// <summary>Test row 1479: how fast a reader with the expertise works tapes out, and its level as the game's own account of that speed gives it ("Radio astronomy (3): +30%").</summary>
    static void NoteExpertise(Pawn reader)
    {
        StatDef stat = TelescopeDefOf.PhobosRadio_TapeSpeed;
        float speed = reader.GetStatValue(stat);
        if (speed <= 1f || !Seen.Wants("radio.tape-expertise", reader)) return;
        var level = System.Text.RegularExpressions.Regex.Match(stat.Worker.GetExplanationUnfinalized(StatRequest.For(reader), ToStringNumberSense.Absolute), @"([^\r\n]+) \((\d+)\): ");
        if (!level.Success || !int.TryParse(level.Groups[2].Value, out int levels) || levels <= 0 || !Seen.On) return;
        Seen.Note("radio.tape-expertise", reader, level.Groups[1].Value.Trim(), null, new[]
        {
            new KeyValuePair<string, double>("speed", speed), new KeyValuePair<string, double>("level", levels), new KeyValuePair<string, double>("percentEach", Math.Round((speed - 1f) * 100.0 / levels, 1)),
        });
    }

    static void Oven(SkyTape tape, Pawn reader)
    {
        bool first = !firsts.Contains("oven");
        if (first) firsts.Add("oven");
        reader.needs?.mood?.thoughts?.memories?.TryGainMemory(TelescopeDefOf.PhobosRadio_WasTheOven);
        string given = Give(TelescopeRulesDef.Current.tapePoints * TelescopeRulesDef.Current.nothingNewShare, reader, chemistry: false);
        string text = "PhobosRadioTelescope_Oven".Translate(reader.LabelShort.Named("PAWN"), tape.from.Named("TELESCOPE")).Resolve();
        if (first) Find.LetterStack.ReceiveLetter("PhobosRadioTelescope_OvenLabel".Translate(), text + "\n\n" + "PhobosRadioTelescope_OvenQuiet".Translate().Resolve() + "\n\n" + given, LetterDefOf.NeutralEvent, reader);
        else Messages.Message(text, reader, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
        TelescopeTales.Feat("Oven");
        if (Seen.Wants("radio.telescope-oven", reader)) Seen.Note("radio.telescope-oven", reader, tape.from);
    }

    /// <summary>A strip of the sky: its hydrogen joins the map the telescopes in orbit draw, and its pulsars stand out or do not.</summary>
    static bool Survey(SkyTape tape, Pawn reader)
    {
        int row = tape.target;
        if (row is < 0 or >= SkySurveyRule.Rows) return false;
        double systemK = tape.SystemK(SkySurveyRule.LineMHz);
        bool news = weights[row] <= 0f;
        weights[row] += (float)TelescopeRule.PulsarWeight(tape.litMetres, systemK, tape.hours);
        news |= SkySurvey.Learn(row, (float)SkySurveyRule.Weight(systemK, tape.hours, 1), reader, share: Share);
        foreach (Pulsar pulsar in TelescopeSky.Pulsars)
        {
            if (SkySurveyRule.RowOf(pulsar.Direction) != row || Has(TelescopeFindKind.Pulsar, pulsar.Number)) continue;
            double stands = PulsarRule.Stands(pulsar, weights[row]);
            if (stands < PulsarRule.Sure) continue;
            news = true;
            string beat = BeatText(pulsar);
            // The first of all, and the first of the fast ones, are great finds.
            string? first = pulsar.Fast && !firsts.Contains("fast") ? "fast" : !firsts.Contains("pulsar") ? "pulsar" : null;
            Found(new TelescopeFind { kind = TelescopeFindKind.Pulsar, number = pulsar.Number, figure = (float)stands, given = pulsar.Code }, tape.from, reader, first,
                pulsar.Fast ? "PhobosRadioTelescope_LetterFast" : "PhobosRadioTelescope_LetterPulsar", beat, FarText(pulsar.LightYears));
            if (first == "fast" && !firsts.Contains("pulsar")) firsts.Add("pulsar");
        }
        if (OddSignal.MayBegin(row)) OddSignal.Begin(tape, reader);
        else TelescopeRuins.MayHear(tape, reader);
        return news;
    }

    static bool Chemistry(SkyTape tape, Pawn reader)
    {
        if (DefDatabase<SkyMoleculeDef>.GetNamedSilentFail(tape.molecule) is not { } molecule || tape.target < 0 || tape.target >= TelescopeSky.Clouds.Count) return false;
        MoleculeCloud cloud = TelescopeSky.Clouds[tape.target];
        double stands = TelescopeSky.Stands(cloud, molecule, tape.topMHz, tape.hours, tape.SystemK);
        ChemistryTried was = Tried(cloud.Number, molecule);
        bool sure = stands >= SkyChemistryRule.Sure, holds = TelescopeSky.Holds(cloud.Number, molecule);
        if (was >= ChemistryTried.Absent) return false;
        tried[Key(cloud.Number, molecule)] = !sure ? ChemistryTried.TooFaint : holds ? ChemistryTried.Found : ChemistryTried.Absent;
        if (!sure || !holds) return was == ChemistryTried.Not;
        string? first = molecule.hands && !firsts.Contains("hands") ? "hands" : molecule.needles > 0 && !firsts.Contains("maser") ? "maser" : !firsts.Contains("molecule") ? "molecule" : null;
        Found(new TelescopeFind { kind = TelescopeFindKind.Molecule, number = cloud.Number, what = molecule.defName, figure = (float)stands }, tape.from, reader, first,
            molecule.hands ? "PhobosRadioTelescope_LetterHands" : molecule.needles > 0 ? "PhobosRadioTelescope_LetterMaser" : "PhobosRadioTelescope_LetterMolecule",
            molecule.label, TelescopeSky.CloudText(cloud.Number), molecule.formula, molecule.words, chemistry: true);
        if (!molecule.thermometer || Has(TelescopeFindKind.Warmth, cloud.Number)) return true;
        // Its first two notes: how much higher the one stands than the other, with the noise left in both, is the cloud's warmth.
        double noise = SkyChemistryRule.NoiseK(molecule.notes[0].mhz, tape.SystemK(molecule.notes[0].mhz), tape.hours);
        double high = molecule.notes[0].kelvin * cloud.Strength, low = high / SkyChemistryRule.AmmoniaRatio(cloud.WarmthK);
        double ratio = Math.Max(0.7, (high + noise * SkySurveyRule.Grain(cloud.Number, 1, tape.id)) / Math.Max(noise, low + noise * SkySurveyRule.Grain(cloud.Number, 2, tape.id)));
        double warm = Math.Clamp(SkyChemistryRule.WarmthK(ratio), 5, 120);
        Found(new TelescopeFind { kind = TelescopeFindKind.Warmth, number = cloud.Number, what = molecule.defName, figure = (float)warm }, tape.from, reader,
            firsts.Contains("warmth") ? null : "warmth", "PhobosRadioTelescope_LetterWarmth", molecule.label, TelescopeSky.CloudText(cloud.Number), warm.ToString("0"), chemistry: true);
        return true;
    }

    static bool AnotherGalaxy(SkyTape tape, Pawn reader)
    {
        if (tape.target < 0 || tape.target >= TelescopeSky.Galaxies.Count) return false;
        FarGalaxy galaxy = TelescopeSky.Galaxies[tape.target];
        bool news = false;
        if (!Has(TelescopeFindKind.Galaxy, galaxy.Number))
        {
            news = true;
            Found(new TelescopeFind { kind = TelescopeFindKind.Galaxy, number = galaxy.Number, figure = (float)galaxy.SpinKms, given = MakeName("r_galaxy", reader) }, tape.from, reader,
                firsts.Contains("galaxy") ? null : "galaxy", "PhobosRadioTelescope_LetterGalaxy", galaxy.MillionLightYears.ToString("0.#"), galaxy.SpinKms.ToString("0"), galaxy.AwayKms.ToString("0"));
        }
        if (Has(TelescopeFindKind.Arms, galaxy.Number) || !FarGalaxyRule.ArmsSeen(galaxy, TelescopeRule.BeamDegrees(tape.litMetres, SkySurveyRule.LineMHz))) return news;
        Found(new TelescopeFind { kind = TelescopeFindKind.Arms, number = galaxy.Number, figure = tape.litMetres }, tape.from, reader, firsts.Contains("arms") ? null : "arms",
            "PhobosRadioTelescope_LetterArms", TelescopeSky.GalaxyText(galaxy.Number), galaxy.Arms.ToString());
        return true;
    }

    static bool Timing(SkyTape tape, Pawn reader)
    {
        if (tape.target < 0 || tape.target >= TelescopeSky.Pulsars.Count || Timed(tape.target) >= 0.999f) return false;
        Pulsar pulsar = TelescopeSky.Pulsars[tape.target];
        double stands = PulsarRule.Stands(pulsar, tape.litMetres, tape.SystemK((PulsarRule.LowMHz + PulsarRule.HighMHz) / 2), tape.hours);
        int takes = PulsarRule.TapesToTime(stands);
        if (takes == 0) return false;
        timed[pulsar.Number] = Mathf.Min(1f, Timed(pulsar.Number) + 1f / takes + 0.0005f);
        int needed = TelescopeRulesDef.Current.clockPulsars;
        if (Timed(pulsar.Number) >= 0.999f && PulsarsTimed < needed)
            Messages.Message("PhobosRadioTelescope_PulsarTimed".Translate(TelescopeSky.PulsarText(pulsar.Number).Named("PULSAR"), PulsarsTimed.Named("DONE"), needed.Named("ALL")).Resolve(), reader,
                MessageTypeDefOf.PositiveEvent, historical: false);
        if (PulsarsTimed >= needed && !ClockMade)
            Found(new TelescopeFind { kind = TelescopeFindKind.Clock, figure = needed }, tape.from, reader, "clock", "PhobosRadioTelescope_LetterClock", needed.ToString());
        return true;
    }

    /// <summary>For the rock a radar drew: the first is a great find, and every one has its page.</summary>
    internal static void FoundRock(SkyRock rock, string telescope, Pawn finder)
    {
        Found(new TelescopeFind { kind = TelescopeFindKind.Rock, number = rock.shape, what = rock.Stuff?.defName ?? "", figure = rock.across, given = rock.name }, telescope, finder,
            firsts.Contains("rock") ? null : "rock", "PhobosRadioTelescope_LetterRock", rock.across.ToString("0.#"), rock.Stuff?.label ?? "?");
    }

    internal static void FoundOdd(string telescope, Pawn finder) =>
        Found(new TelescopeFind { kind = TelescopeFindKind.Odd, figure = TelescopeSky.Message.Pulses.Length, given = MakeName("r_odd", finder) }, telescope, finder, "odd", null);

    /// <summary>A page for the book, its points, and its letter: a great find's finishes a part of the project in hand.</summary>
    static void Found(TelescopeFind find, string telescope, Pawn finder, string? first, string? key, string a = "", string b = "", string c = "", string d = "", bool chemistry = false)
    {
        find.finder = finder.LabelShort;
        find.telescope = telescope;
        find.tick = Find.TickManager.TicksGame;
        find.great = first != null;
        book.Add(find);
        if (first != null) firsts.Add(first);
        string given = first != null ? GiveGreat(finder, chemistry) : Give(TelescopeRulesDef.Current.findPoints, finder, chemistry);
        finder.needs?.mood?.thoughts?.memories?.TryGainMemory(first != null ? TelescopeDefOf.PhobosRadio_FoundGreat : SkySurveyDefOf.PhobosRadio_FoundInSky);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioSky_Log".Translate(find.finder.Named("PAWN"), find.Label.Named("FINDING")).Resolve());
        string label = first != null ? "PhobosRadioTelescope_GreatLabel".Translate(find.Label.Named("FIND")).Resolve() : find.Label;
        if (key != null && (first != null || find.kind is TelescopeFindKind.Galaxy or TelescopeFindKind.Arms or TelescopeFindKind.Warmth))
        {
            string text = key.Translate(find.finder.Named("PAWN"), find.RenamableLabel.Named("NAME"), telescope.Named("TELESCOPE"), a.Named("A"), b.Named("B"), c.Named("C"), d.Named("D")).Resolve();
            Find.LetterStack.ReceiveLetter(label, text + "\n\n" + given, LetterDefOf.PositiveEvent, finder);
        }
        else if (key != null) Messages.Message("PhobosRadioTelescope_FoundMessage".Translate(find.finder.Named("PAWN"), find.Label.Named("FIND")).Resolve(), finder, MessageTypeDefOf.PositiveEvent, historical: false);
        TelescopeTales.Feat(find.kind.ToString());
        if (Seen.Wants("radio.telescope-find", finder, find.kind + (first != null ? " first" : "")))
            Seen.Note("radio.telescope-find", finder, find.Label, find.kind + (first != null ? " first" : ""), new[] { new KeyValuePair<string, double>("figure", find.figure) });
    }

    // ---- Research ----

    internal static float Share => RadioMod.Settings.telescopeResearch switch
    {
        TelescopeResearch.Off => 0f,
        TelescopeResearch.Trickle => TelescopeRulesDef.Current.trickleShare,
        _ => 1f,
    };

    /// <summary>Where points go: for chemistry a chemist's project, the one in hand if it is one, else any open one that is; otherwise the project in hand.</summary>
    static ResearchProjectDef? Project(bool chemistry)
    {
        ResearchProjectDef? now = Find.ResearchManager.GetProject() is { } project && JointResearch.Possible(project) ? project : null;
        if (!chemistry || now != null && ChemistsProjects.Is(now)) return now;
        ResearchProjectDef? best = null;
        foreach (ResearchProjectDef other in ChemistsProjects.All)
            if (!other.IsFinished && JointResearch.Possible(other) && (best == null || Left(other) < Left(best))) best = other;
        return best ?? now;
    }

    static float Left(ResearchProjectDef project) => project.Cost - Find.ResearchManager.GetProgress(project);

    /// <summary>Points, by the game's own call. With nothing to study they wait for the next tape.</summary>
    static string Give(float points, Pawn reader, bool chemistry)
    {
        if (Share <= 0f) return "";
        held += points * Share;
        if (Project(chemistry) is not { } project) return "PhobosRadioSky_PointsWait".Translate().Resolve();
        string great = "";
        while (heldGreat > 0 && Left(project) > 0f)
        {
            heldGreat--;
            great += Great(project, reader) + " ";
        }
        float goes = Mathf.Min(held, Left(project));
        held -= goes;
        float before = Find.ResearchManager.GetProgress(project);
        if (goes > 0f) Find.ResearchManager.AddProgress(project, goes, reader);
        // Test row 1341: which project a molecule's points went to, its progress before and after, and whether another was in hand.
        string whose = chemistry && Seen.On && ChemistsProjects.Is(project) ? "chemist" : "other";
        if (chemistry && goes > 0f && Seen.Wants("radio.telescope-chemistry", reader, whose))
            Seen.Note("radio.telescope-chemistry", reader, project.label, whose, new[]
            {
                new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", Find.ResearchManager.GetProgress(project)),
                new KeyValuePair<string, double>("gained", Find.ResearchManager.GetProgress(project) - before),
                new KeyValuePair<string, double>("otherInHand", Find.ResearchManager.GetProject() is { } inHand && inHand != project ? 1 : 0),
            });
        return great + "PhobosRadioSky_PointsGiven".Translate(goes.ToString("N0").Named("POINTS"), project.label.Named("PROJECT")).Resolve();
    }

    static string GiveGreat(Pawn reader, bool chemistry)
    {
        if (Share <= 0f) return "";
        if (Project(chemistry) is { } project) return Great(project, reader);
        heldGreat++;
        return "PhobosRadioTelescope_GreatWaits".Translate().Resolve();
    }

    static string Great(ResearchProjectDef project, Pawn reader)
    {
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        float goes = Mathf.Min(Mathf.Min(project.Cost * rules.greatShare, rules.greatMostPoints) * Share, Left(project));
        if (goes > 0f) Find.ResearchManager.AddProgress(project, goes, reader);
        return "PhobosRadioTelescope_GreatGiven".Translate(goes.ToString("N0").Named("POINTS"), project.label.Named("PROJECT")).Resolve();
    }

    // ---- In words ----

    internal static string MakeName(string root, Pawn finder)
    {
        for (int tries = 0; ; tries++)
        {
            GrammarRequest request = default;
            request.Includes.Add(root == "r_galaxy" ? SkySurveyDefOf.PhobosRadio_SkyNames : TelescopeDefOf.PhobosRadio_TelescopeNames);
            request.Rules.Add(new Rule_String("finder", finder.LabelShort));
            string name = GrammarResolver.Resolve(root, request, "PhobosRadio_TelescopeNames");
            if (tries >= 20 || book.All(found => found.given != name)) return name;
        }
    }

    public static string BeatText(Pulsar pulsar) => pulsar.Fast
        ? "PhobosRadioTelescope_BeatFast".Translate((1000 / pulsar.PeriodMs).ToString("0").Named("TIMES")).Resolve()
        : "PhobosRadioTelescope_BeatSlow".Translate((pulsar.PeriodMs / 1000).ToString("0.00").Named("SECONDS")).Resolve();

    public static string FarText(double lightYears) => (Math.Round(lightYears / 100) * 100).ToString("N0");
}

/// <summary>
/// Which research is a chemist's (Radio 0.193.0, HT7): what unlocks a drug, a medicine, or a recipe that makes one or works with chemfuel or neutroamine. Judged from the Defs once a session,
/// so any mod's projects count.
/// </summary>
public static class ChemistsProjects
{
    static HashSet<ResearchProjectDef>? all;

    public static IEnumerable<ResearchProjectDef> All => all ??= Work();
    public static bool Is(ResearchProjectDef project) => (all ??= Work()).Contains(project);

    static HashSet<ResearchProjectDef> Work()
    {
        var found = new HashSet<ResearchProjectDef>();
        foreach (ThingDef thing in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!Chemical(thing)) continue;
            Add(thing.researchPrerequisites);
            Add(thing.recipeMaker?.researchPrerequisites);
            if (thing.recipeMaker?.researchPrerequisite is { } one) found.Add(one);
        }
        foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            if (recipe.products == null || !recipe.products.Exists(product => product.thingDef is { } made && Chemical(made))) continue;
            Add(recipe.researchPrerequisites);
            if (recipe.researchPrerequisite is { } one) found.Add(one);
        }
        return found;

        void Add(List<ResearchProjectDef>? projects)
        {
            if (projects != null) found.UnionWith(projects);
        }

        static bool Chemical(ThingDef thing) => thing.IsDrug || thing.IsMedicine || thing.defName is "Chemfuel" or "Neutroamine" or "Penoxycyline";
    }
}
