using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Services;

/// <summary>
/// What there is to hear in this world's sky (Radio 0.193.0; docs/development/radio-huge-telescopes.md): its pulsars, its clouds of molecules and the other galaxies, made once from the world's
/// seed and kept for the session. A cloud and a galaxy can be listened to once their strip of the sky has been mapped, by any telescope.
/// </summary>
public static class TelescopeSky
{
    static int seed;
    static Galaxy? of;
    static IReadOnlyList<Pulsar> pulsars = Array.Empty<Pulsar>();
    static IReadOnlyList<MoleculeCloud> clouds = Array.Empty<MoleculeCloud>();
    static IReadOnlyList<FarGalaxy> galaxies = Array.Empty<FarGalaxy>();
    static OddMessage? message;

    static void Make()
    {
        Galaxy galaxy = SkySurvey.Galaxy;
        if (ReferenceEquals(of, galaxy)) return;
        (of, seed, message) = (galaxy, SkySurvey.GalaxySeed, null);
        (pulsars, clouds, galaxies) = (PulsarRule.Of(seed, galaxy), SkyChemistryRule.Of(seed, galaxy), FarGalaxyRule.Of(seed, galaxy));
    }

    public static IReadOnlyList<Pulsar> Pulsars { get { Make(); return pulsars; } }
    public static IReadOnlyList<MoleculeCloud> Clouds { get { Make(); return clouds; } }
    public static IReadOnlyList<FarGalaxy> Galaxies { get { Make(); return galaxies; } }
    public static OddMessage Message { get { Make(); return message ??= OddMessageRule.Of(seed); } }

    public static bool CloudKnown(int cloud) => StripKnown(Clouds[cloud].Direction);
    public static bool GalaxyKnown(int galaxy) => StripKnown(Galaxies[galaxy].Direction);
    static bool StripKnown(Vec3 direction) => SkySurvey.Weights[SkySurveyRule.RowOf(direction)] > 0f;

    /// <summary>Whether a cloud holds a molecule. Nobody is told before a telescope has heard it.</summary>
    public static bool Holds(int cloud, SkyMoleculeDef molecule)
    {
        Make();
        return SkyChemistryRule.Holds(seed, cloud, molecule.defName, molecule.chance);
    }

    /// <summary>How many times over the noise a molecule would stand in a cloud that held it.</summary>
    public static double Stands(MoleculeCloud cloud, SkyMoleculeDef molecule, float topMHz, double hours, Func<double, double> systemK) =>
        SkyChemistryRule.Stands(molecule.Notes, cloud.Strength, topMHz, hours, systemK);

    /// <summary>Where a thing stands in the sky; null for a strip, which goes all the way round.</summary>
    public static Vec3? DirectionOf(SkyJob job) => job.Subject switch
    {
        TelescopeSubject.Chemistry when job.Target >= 0 && job.Target < Clouds.Count => Clouds[job.Target].Direction,
        TelescopeSubject.Galaxy when job.Target >= 0 && job.Target < Galaxies.Count => Galaxies[job.Target].Direction,
        TelescopeSubject.Pulsar when job.Target >= 0 && job.Target < Pulsars.Count => Pulsars[job.Target].Direction,
        TelescopeSubject.Odd => OddSignal.Direction,
        _ => null,
    };

    /// <summary>All there is of a subject for a telescope to choose from, the best first.</summary>
    public static IEnumerable<SkyJob> Jobs(ITelescope telescope, TelescopeSubject subject)
    {
        switch (subject)
        {
            case TelescopeSubject.Survey:
                foreach (int row in Strips(telescope)) yield return new SkyJob(subject, row);
                break;
            case TelescopeSubject.Chemistry:
                // A molecule nobody has found yet, in any cloud, before one that is already in the book.
                for (int pass = 0; pass < 2; pass++)
                    foreach (SkyMoleculeDef molecule in DefDatabase<SkyMoleculeDef>.AllDefsListForReading)
                    {
                        if (molecule.LowestMHz > telescope.Figures.topMHz || TelescopeFinds.Known(molecule) != (pass == 1)) continue;
                        for (int cloud = 0; cloud < Clouds.Count; cloud++)
                            if (CloudKnown(cloud)) yield return new SkyJob(subject, cloud, molecule.defName);
                    }
                break;
            case TelescopeSubject.Galaxy:
                for (int i = 0; i < Galaxies.Count; i++)
                    if (GalaxyKnown(i)) yield return new SkyJob(subject, i);
                break;
            case TelescopeSubject.Pulsar:
                // The strongest first: they take the fewest tapes.
                foreach (Pulsar pulsar in Pulsars)
                    if (TelescopeFinds.Has(TelescopeFindKind.Pulsar, pulsar.Number)) yield return new SkyJob(subject, pulsar.Number);
                break;
            case TelescopeSubject.Odd:
                if (OddSignal.Listening) yield return new SkyJob(subject);
                break;
        }
    }

    /// <summary>The strips in reach: the least known first, and among equals the nearest to overhead.</summary>
    static List<int> Strips(ITelescope telescope)
    {
        var rows = new List<int>();
        for (int row = 0; row < SkySurveyRule.Rows; row++)
            if (Telescopes.StripInReach(telescope, row)) rows.Add(row);
        float up = Find.WorldGrid.LongLatOf(telescope.TelescopeTile).y;
        rows.Sort((a, b) =>
        {
            int known = TelescopeFinds.Weights[a].CompareTo(TelescopeFinds.Weights[b]);
            return known != 0 ? known : Math.Abs(SkySurveyRule.HeightDegrees(a) - up).CompareTo(Math.Abs(SkySurveyRule.HeightDegrees(b) - up));
        });
        return rows;
    }

    // ---- In words ----

    public static string JobText(SkyJob job) => job.Subject switch
    {
        TelescopeSubject.Survey => "PhobosRadioTelescope_JobSurvey".Translate(SkySurvey.HeightText(Math.Max(0, job.Target)).Named("STRIP")).Resolve(),
        TelescopeSubject.Chemistry => "PhobosRadioTelescope_JobChemistry".Translate((DefDatabase<SkyMoleculeDef>.GetNamedSilentFail(job.Molecule)?.label ?? "?").Named("MOLECULE"),
            CloudText(job.Target).Named("CLOUD")).Resolve(),
        TelescopeSubject.Galaxy => "PhobosRadioTelescope_JobGalaxy".Translate(GalaxyText(job.Target).Named("GALAXY")).Resolve(),
        TelescopeSubject.Pulsar => "PhobosRadioTelescope_JobPulsar".Translate(PulsarText(job.Target).Named("PULSAR")).Resolve(),
        TelescopeSubject.Odd => "PhobosRadioTelescope_JobOdd".Translate().Resolve(),
        _ => "PhobosRadioTelescope_JobAstronomer".Translate().Resolve(),
    };

    /// <summary>A cloud of molecules, by its number: so there is something to call it before anybody names what is in it.</summary>
    public static string CloudText(int cloud) => "PhobosRadioTelescope_Cloud".Translate((cloud + 1).Named("NUMBER")).Resolve();

    public static string GalaxyText(int galaxy) => TelescopeFinds.Of(TelescopeFindKind.Galaxy, galaxy)?.RenamableLabel ?? "PhobosRadioTelescope_FarGalaxy".Translate((galaxy + 1).Named("NUMBER")).Resolve();

    public static string PulsarText(int pulsar) => TelescopeFinds.Of(TelescopeFindKind.Pulsar, pulsar)?.RenamableLabel ?? Pulsars[pulsar].Code;
}
