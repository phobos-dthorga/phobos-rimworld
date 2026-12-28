using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a porthole shows (Framework 0.424.0; BS10): a few dozen molecules standing for all that a vessel holds, in their true shares. They move faster when hotter
/// and the heavier ones slower, as the square root of heat over mass says; the gas's share of the crowd follows its pressure; and a flash marks each reaction, orange where
/// heat is given and blue where it is taken. It explains and changes nothing. Places are 0 to 1 of the window, from its top left. Game-free.
/// </summary>
public sealed class PortholeScene
{
    // Authored: how many are shown, and how fast one gram a mole at 1 kelvin would cross the window.
    const int MostMolecules = 46, LeastMolecules = 3;
    const double FullBar = 40, Crossing = 0.021, MostFlashes = 10, FlashSeconds = 0.7, FlashesAtSpeed = 4;
    /// <summary>An atom's size in the window, for one as large as carbon's.</summary>
    const double AtomSize = 0.05, LatticeStep = 0.145;

    static readonly SceneColour Other = new(0.75, 0.5, 0.75), Gives = new(1, 0.55, 0.12), Takes = new(0.35, 0.65, 1);

    /// <summary>The colours chemists' models use, after Corey, Pauling and Koltun, each a little muted.</summary>
    static readonly Dictionary<string, SceneColour> Elements = new(StringComparer.Ordinal)
    {
        ["H"] = new(0.94, 0.94, 0.94), ["C"] = new(0.32, 0.32, 0.34), ["N"] = new(0.25, 0.42, 0.95), ["O"] = new(0.9, 0.2, 0.16), ["Ar"] = new(0.4, 0.85, 0.85),
        ["S"] = new(0.95, 0.85, 0.2), ["Cl"] = new(0.35, 0.85, 0.3), ["Ca"] = new(0.45, 0.8, 0.42), ["Na"] = new(0.65, 0.4, 0.9), ["P"] = new(1, 0.55, 0.1), ["Fe"] = new(0.85, 0.45, 0.2),
    };

    readonly PlantRun run;
    readonly int vessel;
    readonly double[] travelled = new double[MostMolecules];
    readonly double[] flashes = new double[(int)MostFlashes];
    /// <summary>Which place in the crystal each solid takes, so what has changed lies scattered among what has not.</summary>
    int[] places = Array.Empty<int>();
    double seconds, owed;
    int next;
    bool lastGives;

    public readonly List<ScenePiece> Pieces = new();
    /// <summary>For each substance in sight, how many molecules stand for it: the key beside the window.</summary>
    public readonly int[] Shown;

    public PortholeScene(PlantRun run, int vessel)
    {
        this.run = run;
        this.vessel = vessel;
        Shown = new int[run.Plant.Substances.Count];
        Array.Fill(flashes, -100);
    }

    /// <param name="aspect">The window's width over its height, so an atom is round.</param>
    public void Draw(double passed, double aspect)
    {
        seconds += passed;
        Pieces.Clear();
        ProcessVessel space = run.Plant.Vessels[vessel];
        Crowd(space);
        Lattice();
        int molecule = 0, solid = 0;
        for (int s = 0; s < Shown.Length; s++)
        {
            Substance substance = run.Plant.Substances[s];
            // A gas flies; what is liquid jostles; what is solid trembles where it stands.
            double pace = substance.Phase == MatterPhase.Gas ? 1 : substance.Phase == MatterPhase.Liquid ? 0.22 : 0.012;
            for (int i = 0; i < Shown[s]; i++, molecule++)
            {
                travelled[molecule] += passed * pace * Crossing * Math.Sqrt(space.Kelvin * 28 / substance.MolarMass);
                Molecule(substance, molecule, substance.Phase == MatterPhase.Solid ? places[solid++] : -1, aspect);
            }
        }
        Flashes(passed, aspect);
    }

    /// <summary>Shares the crowd out: each substance by its moles, at least one for any that is there at all to speak of.</summary>
    void Crowd(ProcessVessel space)
    {
        Array.Clear(Shown, 0, Shown.Length);
        double all = space.AllMoles();
        if (all <= 1e-9) return;
        bool condensed = space.Total(MatterPhase.Liquid) + space.Total(MatterPhase.Solid) > 1e-9;
        int crowd = condensed ? MostMolecules : Math.Clamp((int)Math.Round(MostMolecules * Math.Sqrt(space.Bar() / FullBar)), LeastMolecules, MostMolecules);
        int left = crowd;
        for (int s = 0; s < Shown.Length; s++)
        {
            double share = space.Moles[s] / all;
            if (share < 0.004) continue;
            Shown[s] = Math.Min(left, Math.Max(1, (int)(share * crowd)));
            left -= Shown[s];
        }
        // What rounding left over goes to whatever there is most of.
        int most = 0;
        for (int s = 1; s < Shown.Length; s++)
        {
            if (space.Moles[s] > space.Moles[most]) most = s;
        }
        Shown[most] += left;
    }

    void Lattice()
    {
        int solids = 0;
        for (int s = 0; s < Shown.Length; s++)
        {
            if (run.Plant.Substances[s].Phase == MatterPhase.Solid) solids += Shown[s];
        }
        if (places.Length == solids) return;
        places = new int[solids];
        var order = new double[solids];
        for (int i = 0; i < solids; i++) (places[i], order[i]) = (i, PlantScene.Random(i * 5 + 900));
        Array.Sort(order, places);
    }

    /// <summary>A place that goes to and fro between two walls, as far as it has travelled.</summary>
    static double Bounce(double travelled)
    {
        double at = travelled - 2 * Math.Floor(travelled / 2);
        return at <= 1 ? at : 2 - at;
    }

    /// <param name="place">A solid's place in its crystal, counted from the foot; -1 for what is free to move.</param>
    void Molecule(Substance substance, int i, int place, double aspect)
    {
        double way = PlantScene.Random(i * 11 + 3) * 2 * Math.PI, gone = travelled[i];
        double x = 0.05 + 0.9 * Bounce(PlantScene.Random(i * 11 + 4) * 2 + gone * Math.Cos(way) / aspect), y = 0.07 + 0.86 * Bounce(PlantScene.Random(i * 11 + 5) * 2 + gone * Math.Sin(way));
        double turn = PlantScene.Random(i * 11 + 6) * 2 * Math.PI + gone * 4;
        if (place >= 0)
        {
            // A solid is a crystal: row on row from the foot, each molecule trembling where it stands, more the hotter it is.
            int across = Math.Max(1, (int)(aspect * 0.94 / LatticeStep)), row = place / across;
            double beat = gone * 160 + i * 2.4;
            x = 0.5 + (place % across - (across - 1) / 2.0 + ((row & 1) - 0.5) * 0.4) * LatticeStep / aspect + Math.Sin(beat) * 0.004 / aspect;
            y = 0.92 - row * LatticeStep + Math.Cos(beat * 1.3) * 0.004;
            turn = (row & 1) * Math.PI / 4 + Math.Sin(beat * 0.6) * 0.08;
        }
        // The middle atom is the one there is fewest of, carbon before any other, as in carbonate and urea; the rest stand round it, two of a kind side by side.
        string middle = "";
        int fewest = int.MaxValue, atoms = 0;
        foreach ((string element, int count) in substance.Atoms)
        {
            atoms += count;
            if (element != "H" && (count < fewest || (count == fewest && element == "C"))) (middle, fewest) = (element, count);
        }
        if (middle == "") middle = "H";
        // A large molecule or a lump of mineral is drawn smaller, with six of its atoms at most round the middle.
        double size = AtomSize * (atoms > 7 ? 0.75 : 1), reach = size * (atoms == 2 ? 0.62 : 0.78);
        int around = Math.Min(6, atoms - 1), placed = 0;
        if (atoms == 2) Atom(middle, x - Math.Cos(turn) * reach / 2 / aspect, y - Math.Sin(turn) * reach / 2, size, aspect);
        foreach ((string element, int count) in substance.Atoms)
        {
            for (int n = element == middle ? 1 : 0; n < count && placed < around; n++, placed++)
            {
                double at = turn + (atoms == 2 ? 0 : placed * 2 * Math.PI / around * (substance.Formula == "H2O" ? 0.6 : 1)), far = atoms == 2 ? reach / 2 : reach;
                Atom(element, x + Math.Cos(at) * far / aspect, y + Math.Sin(at) * far, size, aspect);
            }
        }
        if (atoms != 2) Atom(middle, x, y, size * 1.12, aspect);
    }

    void Atom(string element, double x, double y, double size, double aspect)
    {
        size *= element == "H" ? 0.68 : element is "Ca" or "Ar" ? 1.25 : 1;
        Pieces.Add(new ScenePiece(ScenePicture.Atom, x, y, size / aspect, size, Elements.TryGetValue(element, out SceneColour colour) ? colour : Other));
    }

    void Flashes(double passed, double aspect)
    {
        double fastest = 0;
        for (int r = 0; r < run.Plant.Reactions.Count; r++)
        {
            double speed = run.Plant.Speeds[vessel, r];
            if (Math.Abs(speed) <= Math.Abs(fastest)) continue;
            fastest = speed;
            lastGives = run.Plant.Reactions[r].Heat(run.Plant.Vessels[vessel].Kelvin) * speed < 0;
        }
        owed += passed * Math.Min(MostFlashes / FlashSeconds * 0.8, FlashesAtSpeed * Math.Sqrt(Math.Abs(fastest)));
        if (Math.Abs(fastest) < 1e-6) owed = 0;
        for (; owed >= 1; owed--) flashes[next++ % flashes.Length] = seconds;
        for (int i = 0; i < flashes.Length; i++)
        {
            double age = (seconds - flashes[i]) / FlashSeconds;
            if (age is < 0 or >= 1) continue;
            int place = i * 29 + (int)(flashes[i] * 7);
            double size = 0.07 + 0.16 * age;
            Pieces.Add(new ScenePiece(ScenePicture.Ring, 0.08 + 0.84 * PlantScene.Random(place), 0.1 + 0.8 * PlantScene.Random(place + 1), size / aspect, size,
                (lastGives ? Gives : Takes).Faded(1 - age)));
        }
    }
}
