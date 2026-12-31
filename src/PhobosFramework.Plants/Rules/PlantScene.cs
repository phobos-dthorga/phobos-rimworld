using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A colour, each part 0 to 1.</summary>
public readonly struct SceneColour
{
    public readonly double R, G, B, A;

    public SceneColour(double r, double g, double b, double a = 1) => (R, G, B, A) = (r, g, b, a);

    public SceneColour Faded(double by) => new(R, G, B, A * by);

    /// <summary>This colour with a share of another in it.</summary>
    public SceneColour Towards(SceneColour other, double share)
    {
        share = Math.Clamp(share, 0, 1);
        return new SceneColour(R + (other.R - R) * share, G + (other.G - G) * share, B + (other.B - B) * share, A + (other.A - A) * share);
    }
}

/// <summary>The little pictures the live layers are made of; all but the flames are white, for the game to tint.</summary>
public enum ScenePicture
{
    Solid,
    /// <summary>Full at the foot and clear at the top.</summary>
    GlowUp,
    /// <summary>Full in the middle and clear at the rim.</summary>
    GlowRound,
    Lump1,
    Lump2,
    Lump3,
    Lump4,
    Log,
    Flame1,
    Flame2,
    Puff,
    Bubble,
    Mark,
    Wheel,
    Grain,
    Frost,
    Crack,
    Ripple,
    Atom,
    Ring,
    /// <summary>A painted piece of its own: the piece says which.</summary>
    Painted,
}

/// <summary>One picture to draw: its middle, its size, its turn in degrees and its tint.</summary>
public readonly struct ScenePiece
{
    public readonly ScenePicture Picture;
    public readonly double X, Y, W, H, Turn;
    public readonly SceneColour Colour;

    /// <summary>A painted piece's texture, and whether it is turned round left to right.</summary>
    public readonly string? Path;
    public readonly bool Flip;

    public ScenePiece(ScenePicture picture, double x, double y, double w, double h, SceneColour colour, double turn = 0, string? path = null, bool flip = false) =>
        (Picture, X, Y, W, H, Colour, Turn, Path, Flip) = (picture, x, y, w, h, colour, turn, path, flip);
}

/// <summary>
/// The moving picture of a plant at work (Framework 0.424.0; BS9): from what the vessels hold and the devices do, the list of pieces to draw behind and over the
/// painting. It decides nothing and saves nothing. Game-free, so a test or a script can draw the very same picture the game shows.
/// </summary>
public sealed class PlantScene
{
    // Authored, all of them, by eye: how the true figures become something to look at.
    /// <summary>Heat begins to show at this many kelvin and is white at that: iron at 450 °C glows a little here and does not to the eye (said in the guide).</summary>
    const double GlowsFrom = 650, GlowsFull = 1450;
    const double LumpSize = 46, LumpStep = 35, GrainSize = 21, GrainStep = 19, LogLength = 78, FlameWidth = 92, MarkStep = 44;
    /// <summary>A device at full work moves its marks this far a second, and turns its wheel this many degrees.</summary>
    const double MarkSpeed = 70, WheelSpeed = 420, RiseSpeed = 0.45;
    const double FrostFromKelvin = PlantSpec.ZeroCelsius, FrostFullKelvin = PlantSpec.ZeroCelsius - 25;
    const double CracksFrom = 0.6;
    /// <summary>The sums know one heat for a whole heap; in sight its lumps differ by this many kelvin, so it looks like coals and not like paint.</summary>
    const double HeatSpread = 170;
    /// <summary>A reaction this fast, moles an hour for each litre, boils as hard as it can look.</summary>
    const double HardBoil = 1.5;
    /// <summary>A bed's turn at full work, seconds. True ones last about a minute, which is too slow to watch.</summary>
    const double TurnSeconds = 9;
    /// <summary>How far up a bed of sound pellets the gas it holds back has crept when its turn ends, and how much farther through worn ones: past 1, it slips through.</summary>
    const double HeldSound = 0.6, HeldWorn = 0.65;

    static readonly SceneColour Dark = new(0.075, 0.07, 0.07), Ember = new(0.62, 0.07, 0.02), Orange = new(1, 0.42, 0.06), Yellow = new(1, 0.83, 0.38), White = new(1, 1, 0.93), Plain = new(1, 1, 1);
    static readonly SceneColour Wood = new(0.42, 0.28, 0.17), Soot = new(0.35, 0.31, 0.28), Iron = new(0.36, 0.37, 0.4), Rust = new(0.5, 0.3, 0.2), Ice = new(0.86, 0.95, 1);
    static readonly SceneColour Charcoal = new(0.23, 0.23, 0.26), TiredCharcoal = new(0.46, 0.42, 0.38), Blade = new(0.6, 0.64, 0.68, 0.85), BladeShadow = new(0.06, 0.08, 0.09, 0.62);

    readonly PlantRun run;
    readonly PlantViewSpec view;
    readonly Func<int, SceneColour> colourOf;
    readonly Func<string, bool>? fitted;
    /// <summary>How far each layer has moved on: kept, so a pump that slows does not make its marks jump back.</summary>
    readonly double[] moved;
    /// <summary>For each layer, how many turns its beds have taken: beds of one device keep step, as their layers count alike.</summary>
    readonly double[] turns;
    double seconds;

    public readonly List<ScenePiece> Behind = new(), Over = new();

    /// <param name="fitted">Whether an upgrade is fitted, by its defName; null for a machine with none.</param>
    public PlantScene(PlantRun run, PlantViewSpec view, Func<int, SceneColour> colourOf, Func<string, bool>? fitted = null)
    {
        this.run = run;
        this.view = view;
        this.colourOf = colourOf;
        this.fitted = fitted;
        moved = new double[view.layers.Count];
        turns = new double[view.layers.Count];
    }

    /// <summary>Moves the picture on and makes its pieces again. Nothing moves when no time has passed.</summary>
    public void Draw(double passed)
    {
        seconds += passed;
        Behind.Clear();
        Over.Clear();
        for (int i = 0; i < view.layers.Count; i++)
        {
            ViewLayer layer = view.layers[i];
            if ((layer.with != "" && !Has(layer.with)) || (layer.without != "" && Has(layer.without))) continue;
            double work = layer.device == "" ? 0 : run.Duty(run.Busiest(layer.device));
            moved[i] += passed * Pace(layer, work);
            if (layer.turn > 0 && work > 0) turns[i] += passed * (0.3 + 0.7 * work) / TurnSeconds;
            Layer(layer, layer.over ? Over : Behind, work, moved[i], layer.turn == 0 ? 0 : (turns[i] + layer.turn - 1) % 2, i * 37);
        }
    }

    bool Has(string upgrade) => fitted?.Invoke(upgrade) == true;

    double Pace(ViewLayer layer, double work) => layer.kind switch
    {
        // A trickle still creeps, so it can be told from nothing.
        ViewLayerKind.Flow => work <= 0 ? 0 : MarkSpeed * (0.25 + 0.75 * work),
        ViewLayerKind.Wheel => work <= 0 ? 0 : WheelSpeed * (0.2 + 0.8 * work),
        ViewLayerKind.Lumps => work * 1.5,
        _ => 1,
    };

    /// <param name="turn">Where a bed is: from 0 to 1 at work, from 1 to 2 at rest.</param>
    void Layer(ViewLayer layer, List<ScenePiece> to, double work, double on, double turn, int seed)
    {
        switch (layer.kind)
        {
            case ViewLayerKind.Space:
                Space(layer.box, run.VesselOf(layer.vessel).Kelvin, to);
                break;
            case ViewLayerKind.Lumps:
                Lumps(layer, run.VesselOf(layer.vessel), on, seed, to);
                break;
            case ViewLayerKind.Liquid:
                Liquid(layer, run.VesselOf(layer.vessel), work, seed, to);
                break;
            case ViewLayerKind.Fire:
                Fire(layer, run.Plant.Devices[run.Busiest(layer.device)], work, seed, to);
                break;
            case ViewLayerKind.Smoke:
                Smoke(layer, work, seed, to);
                break;
            case ViewLayerKind.Flow:
                Flow(layer, work, on, layer.turn == 0 ? 1 : Math.Clamp(12 * Math.Min(turn, 1 - turn), 0, 1), to);
                break;
            case ViewLayerKind.Wheel:
                to.Add(new ScenePiece(ScenePicture.Wheel, Middle(layer.box), Centre(layer.box), layer.box.w, layer.box.h, layer.pale ? Blade : BladeShadow, on % 360));
                break;
            case ViewLayerKind.Grains:
                Grains(layer, run.VesselOf(layer.vessel), seed, to);
                break;
            case ViewLayerKind.Sieve:
                Sieve(layer, turn, seed, to);
                break;
            case ViewLayerKind.Pellets:
                Pellets(layer, run.VesselOf(layer.vessel), seed, to);
                break;
            case ViewLayerKind.Drips:
                Drips(layer, work, seed, to);
                break;
            case ViewLayerKind.Frost:
                double cold = Frosted(run.VesselOf(layer.vessel).Kelvin);
                if (cold > 0) to.Add(Whole(ScenePicture.Frost, layer.box, Ice.Faded(0.85 * cold)));
                break;
            case ViewLayerKind.Cracks:
                Cracks(layer, to);
                break;
            case ViewLayerKind.Picture:
                to.Add(new ScenePiece(ScenePicture.Painted, Middle(layer.box), Centre(layer.box), layer.box.w, layer.box.h, Plain, 0, layer.picture, layer.flip));
                break;
        }
    }

    // ---- Heat ----

    /// <summary>How brightly a thing glows at a heat, 0 to 1.</summary>
    public static double Glow(double kelvin) => Math.Clamp((kelvin - GlowsFrom) / (GlowsFull - GlowsFrom), 0, 1);

    /// <summary>How white with frost a cold thing is, 0 to 1.</summary>
    public static double Frosted(double kelvin) => Math.Clamp((FrostFromKelvin - kelvin) / (FrostFromKelvin - FrostFullKelvin), 0, 1);

    /// <summary>The colour of that glow: ember red, orange, yellow, near white.</summary>
    public static SceneColour HotColour(double kelvin)
    {
        double glow = Glow(kelvin);
        return glow < 0.4 ? Ember.Towards(Orange, glow / 0.4) : glow < 0.75 ? Orange.Towards(Yellow, (glow - 0.4) / 0.35) : Yellow.Towards(White, (glow - 0.75) / 0.25);
    }

    /// <summary>A thing's own colour as it is at a heat.</summary>
    static SceneColour Heated(SceneColour own, double kelvin, double most = 0.85)
    {
        double glow = Glow(kelvin);
        return own.Towards(HotColour(kelvin), glow <= 0 ? 0 : most * Math.Sqrt(glow));
    }

    static void Space(ViewBox box, double kelvin, List<ScenePiece> to)
    {
        double glow = Glow(kelvin);
        // Hot air and far walls are lit by what burns: never past orange, or the yellow over the dark looks green.
        SceneColour lit = Ember.Towards(Orange, glow * 1.1);
        to.Add(Whole(ScenePicture.Solid, box, Dark.Towards(lit, glow * 0.4)));
        if (glow > 0) to.Add(Whole(ScenePicture.GlowUp, box, lit.Faded(0.6 * Math.Sqrt(glow))));
    }

    // ---- What vessels hold ----

    /// <summary>How much of a layer's box one phase fills.</summary>
    static double Level(ViewLayer layer, ProcessVessel vessel, MatterPhase phase)
    {
        double moles = vessel.Total(phase);
        if (moles <= 1e-6) return 0;
        double level = layer.fullMoles > 0 ? moles / layer.fullMoles : vessel.Store ? PlantReading.Full(vessel) : vessel.Filled();
        // A little always shows as a little.
        return Math.Clamp(level, 0.03, 1);
    }

    /// <summary>The substance of one phase at a share of the way through all of it, in the plant's order.</summary>
    static int Pick(ProcessVessel vessel, MatterPhase phase, double share)
    {
        double left = Math.Clamp(share, 0, 0.9999) * vessel.Total(phase);
        int last = 0;
        for (int i = 0; i < vessel.Moles.Length; i++)
        {
            if (vessel.Substances[i].Phase != phase || vessel.Moles[i] <= 0) continue;
            last = i;
            left -= vessel.Moles[i];
            if (left < 0) return i;
        }
        return last;
    }

    /// <summary>The colour of everything of one phase, mixed; with none named, of all that is not gas.</summary>
    SceneColour Mixed(ProcessVessel vessel, MatterPhase? phase = null)
    {
        double all = phase is { } one ? vessel.Total(one) : vessel.Total(MatterPhase.Solid) + vessel.Total(MatterPhase.Liquid), r = 0, g = 0, b = 0;
        if (all <= 0) return Iron;
        for (int i = 0; i < vessel.Moles.Length; i++)
        {
            if (phase is { } only ? vessel.Substances[i].Phase != only : vessel.Substances[i].Phase == MatterPhase.Gas) continue;
            SceneColour own = colourOf(i);
            double share = vessel.Moles[i] / all;
            r += own.R * share;
            g += own.G * share;
            b += own.B * share;
        }
        return new SceneColour(r, g, b);
    }

    void Lumps(ViewLayer layer, ProcessVessel vessel, double on, int seed, List<ScenePiece> to)
    {
        double level = Level(layer, vessel, MatterPhase.Solid);
        if (level <= 0) return;
        ViewBox box = layer.box;
        int rows = Math.Max(1, (int)Math.Ceiling(box.h * level / LumpStep)), columns = Math.Max(1, (int)Math.Round(box.w / LumpStep));
        double step = box.w / columns, sink = on % 1 * LumpStep;
        int rowsGone = (int)on;
        // From the top down, so each lump lies on those behind it.
        for (int row = rows; row >= 0; row--)
        {
            // A heap sinks as it is drawn off at the foot: each row keeps its own lumps as it goes down.
            double y = box.y + box.h - LumpStep * (row + 0.42) + sink;
            if (y > box.y + box.h + LumpStep * 0.4 || y < box.y + box.h * (1 - level) - LumpStep * 0.2) continue;
            for (int column = 0; column < columns; column++)
            {
                int lump = seed + (row + rowsGone) * 53 + column * 7;
                double depth = 1 - (y - box.y) / box.h;
                // What was put in first lies at the foot, with some mixing: the plant's order of substances is from what goes in to what comes out.
                double share = 1 - Math.Clamp(depth / level, 0, 1) + 0.35 * (Random(lump) - 0.5);
                SceneColour own = colourOf(Pick(vessel, MatterPhase.Solid, share));
                own = new SceneColour(own.R * (0.86 + 0.18 * Random(lump + 1)), own.G * (0.86 + 0.18 * Random(lump + 1)), own.B * (0.86 + 0.18 * Random(lump + 1)));
                double size = LumpSize * (0.9 + 0.42 * Random(lump + 2)), x = box.x + step * (column + 0.5 + (((row + rowsGone) & 1) - 0.5) * 0.5) + (Random(lump + 3) - 0.5) * 12;
                x = Math.Clamp(x, box.x + size * 0.36, box.x + box.w - size * 0.36);
                to.Add(new ScenePiece(ScenePicture.Lump1 + (int)(4 * Random(lump + 4)), x, y + (Random(lump + 5) - 0.5) * 15, size, size,
                    Heated(own, vessel.Kelvin + HeatSpread * (Random(lump + 6) - 0.5)), (Random(lump + 7) - 0.5) * 50));
            }
        }
    }

    void Grains(ViewLayer layer, ProcessVessel vessel, int seed, List<ScenePiece> to)
    {
        SceneColour own = Heated(Rust.Towards(Iron, vessel.CatalystActivity), vessel.Kelvin, 0.8);
        Packed(layer, 1, seed, (_, _) => own, to);
    }

    void Sieve(ViewLayer layer, double turn, int seed, List<ScenePiece> to)
    {
        double health = run.HealthOf(run.Spec.Part(layer.part)), crept = HeldSound + HeldWorn * (1 - health);
        SceneColour own = TiredCharcoal.Towards(Charcoal, health), held = colourOf(run.SubstanceOf(layer.substance));
        // At work the gas creeps up from the foot; at rest the bed is let down, and it goes out all along at once.
        double front = turn < 1 ? crept * turn : crept, left = turn < 1 ? 1 : Math.Max(0, 1 - 1.8 * (turn - 1));
        Packed(layer, 1, seed, (up, chance) => own.Towards(held, 0.78 * left * Math.Clamp((front - up) / 0.14 + 0.4 * chance, 0, 1)), to);
    }

    void Pellets(ViewLayer layer, ProcessVessel vessel, int seed, List<ScenePiece> to)
    {
        double moles = vessel.Total(MatterPhase.Solid) + vessel.Total(MatterPhase.Liquid);
        if (moles <= 1e-6) return;
        double level = Math.Clamp(layer.fullMoles > 0 ? moles / layer.fullMoles : PlantReading.Full(vessel), 0.06, 1);
        SceneColour own = Mixed(vessel);
        Packed(layer, level, seed, (_, _) => own, to);
    }

    /// <summary>Grains lying close in a box up to a level.</summary>
    /// <param name="colour">A grain's colour by how far up the box it lies and a chance of its own, both 0 to 1.</param>
    static void Packed(ViewLayer layer, double level, int seed, Func<double, double, SceneColour> colour, List<ScenePiece> to)
    {
        ViewBox box = layer.box;
        double size = layer.grain > 0 ? layer.grain : GrainSize, step = size * GrainStep / GrainSize;
        int rows = Math.Max(1, (int)Math.Ceiling(box.h * level / step)), columns = Math.Max(1, (int)(box.w / step));
        double across = box.w / (columns + 0.4);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int grain = seed + row * 41 + column * 3;
                double light = 0.82 + 0.25 * Random(grain), y = box.y + box.h - step * (row + 0.5);
                SceneColour own = colour((box.y + box.h - y) / box.h, Random(grain + 1) - 0.5);
                to.Add(new ScenePiece(ScenePicture.Grain, box.x + across * (column + 0.5 + (row & 1) * 0.4), y, size, size, new SceneColour(own.R * light, own.G * light, own.B * light)));
            }
        }
    }

    void Liquid(ViewLayer layer, ProcessVessel vessel, double work, int seed, List<ScenePiece> to)
    {
        double level = Level(layer, vessel, MatterPhase.Liquid);
        if (level <= 0) return;
        ViewBox box = layer.box;
        double h = box.h * level, top = box.y + box.h - h;
        SceneColour own = Heated(Mixed(vessel, MatterPhase.Liquid), vessel.Kelvin, 0.4);
        to.Add(new ScenePiece(ScenePicture.Solid, Middle(box), top + h / 2, box.w, h, own.Faded(0.88)));
        to.Add(new ScenePiece(ScenePicture.GlowUp, Middle(box), top + h / 2, box.w, h, new SceneColour(0, 0.03, 0.06, 0.4)));
        double boil = Rate(layer, work);
        double wave = 2 + 5 * boil;
        to.Add(new ScenePiece(ScenePicture.Ripple, Middle(box) + Math.Sin(seconds * 1.3 + seed) * wave, top + 3, box.w, 8 + wave, White.Towards(own, 0.35).Faded(0.7)));
        int bubbles = (int)Math.Round(boil * Math.Max(box.w / 11, box.w * h / 2800));
        for (int i = 0; i < bubbles; i++)
        {
            double up = Part(seconds * (RiseSpeed + 0.5 * Random(seed + i)) + Random(seed + i + 50)), size = 6 + 10 * Random(seed + i + 90) * (0.5 + up);
            double x = box.x + size + (box.w - 2 * size) * Random(seed + i + 130) + Math.Sin(seconds * 3 + i) * 3;
            to.Add(new ScenePiece(ScenePicture.Bubble, x, box.y + box.h - size - up * (h - size), size, size, White.Faded(0.75 * Math.Sin(Math.PI * Math.Min(1, up * 1.15)) + 0.05)));
        }
    }

    /// <summary>How hard a layer's reaction or device goes, 0 to 1, as it looks.</summary>
    double Rate(ViewLayer layer, double work)
    {
        double speed = layer.reaction == "" ? 0 : Math.Abs(run.Plant.Speeds[run.Spec.Vessel(layer.vessel), run.Spec.reactions.IndexOf(layer.reaction)]) / run.VesselOf(layer.vessel).Litres / HardBoil;
        return Math.Clamp(Math.Sqrt(Math.Max(speed, work)), 0, 1);
    }

    void Drips(ViewLayer layer, double work, int seed, List<ScenePiece> to)
    {
        double rate = Rate(layer, work);
        if (rate <= 0.01) return;
        ViewBox box = layer.box;
        SceneColour own = (layer.substance != "" ? colourOf(run.SubstanceOf(layer.substance)) : Ice).Towards(White, 0.25);
        int drops = Math.Max(2, (int)Math.Round(rate * box.w / 9));
        for (int i = 0; i < drops; i++)
        {
            // Each falls faster as it goes, and the next hangs from another place.
            double beat = seconds * (0.55 + 0.35 * Random(seed + i)) + Random(seed + i + 40), fall = Part(beat);
            double x = box.x + 6 + (box.w - 12) * Random(seed + i * 17 + (int)beat * 5), size = 9 + 5 * Random(seed + i + 80);
            to.Add(new ScenePiece(ScenePicture.Atom, x, box.y + box.h * fall * fall, size, size * (1 + 0.8 * fall), own.Faded(0.9 * Math.Min(1, 5 * fall))));
        }
    }

    // ---- What devices do ----

    void Fire(ViewLayer layer, ProcessDevice burner, double work, int seed, List<ScenePiece> to)
    {
        ViewBox box = layer.box;
        double kelvin = burner.To >= 0 ? run.Plant.Vessels[burner.To].Kelvin : 1000, foot = box.y + box.h;
        double fuel = burner.From >= 0 ? PlantReading.Full(run.Plant.Vessels[burner.From]) : 1;
        if (work > 0.01) to.Add(new ScenePiece(ScenePicture.GlowRound, Middle(box), foot - 10, box.w * 1.05, box.h * 1.5, Orange.Towards(Yellow, work * 0.5).Faded(0.32 + 0.3 * work)));
        // A stick or two shows while there is any fuel at all; a full store lays two rows.
        int logs = fuel <= 0 ? 0 : (int)Math.Ceiling(Math.Min(1, 0.25 + fuel * 1.5) * 2 * Math.Floor(box.w / (LogLength * 0.82)));
        int across = Math.Max(1, (int)Math.Floor(box.w / (LogLength * 0.82)));
        for (int i = 0; i < logs; i++)
        {
            int row = i / across, place = i % across;
            double x = box.x + LogLength * 0.5 + place * (box.w - LogLength) / Math.Max(1, across - 1) + (row == 0 ? 0 : LogLength * 0.3 * (place < across / 2 ? 1 : -1));
            SceneColour own = Heated(Wood, work > 0.01 ? Math.Max(kelvin, 950) - 250 * Random(seed + i) : 300, 0.75);
            to.Add(new ScenePiece(ScenePicture.Log, x, foot - 14 - row * 24, LogLength, 30, own, (Random(seed + i + 9) - 0.5) * 12));
        }
        if (work <= 0.01) return;
        int flames = Math.Max(2, (int)Math.Round(box.w / (FlameWidth * 0.55)));
        for (int i = 0; i < flames; i++)
        {
            double beat = seconds * (5 + 3 * Random(seed + i)) + i * 2.1, lick = 0.82 + 0.13 * Math.Sin(beat) + 0.08 * Math.Sin(beat * 2.3);
            double h = box.h * (0.4 + 0.55 * work) * lick * (0.75 + 0.35 * Random(seed + i + 20)), x = box.x + FlameWidth * 0.4 + (box.w - FlameWidth * 0.8) * i / (flames - 1);
            to.Add(new ScenePiece(((int)beat + i) % 2 == 0 ? ScenePicture.Flame1 : ScenePicture.Flame2, x + Math.Sin(beat * 0.7) * 4, foot - 12 - h / 2, FlameWidth * (0.8 + 0.2 * lick), h,
                new SceneColour(1, 1, 1, 0.82)));
        }
    }

    void Smoke(ViewLayer layer, double work, int seed, List<ScenePiece> to)
    {
        if (work <= 0.01) return;
        ViewBox box = layer.box;
        SceneColour own = layer.substance == "" ? Soot : colourOf(run.SubstanceOf(layer.substance));
        int puffs = Math.Max(4, (int)(box.h / 46));
        for (int i = 0; i < puffs; i++)
        {
            double up = Part(seconds * RiseSpeed * (0.8 + 0.4 * work) + (double)i / puffs + 0.08 * Random(seed + i)), size = box.w * (0.65 + 0.5 * up);
            double x = Middle(box) + (Random(seed + i + 30) - 0.5) * Math.Max(0, box.w - size) + Math.Sin(seconds * 1.7 + i * 2) * box.w * 0.06;
            to.Add(new ScenePiece(ScenePicture.Puff, x, box.y + box.h * (1 - up), size, size, own.Faded(0.5 * (0.4 + 0.6 * work) * Math.Sin(Math.PI * Math.Min(1, 0.08 + up * 0.92))), i * 60 + seconds * 12));
        }
    }

    /// <param name="open">How far the valve before it is open, 0 to 1.</param>
    void Flow(ViewLayer layer, double work, double on, double open, List<ScenePiece> to)
    {
        if (work <= 0 || open <= 0) return;
        var path = new List<(double x, double y)>(layer.path.Count);
        foreach (ViewPoint point in layer.path) path.Add((point.x, point.y));
        ProcessDevice device = run.Plant.Devices[run.Busiest(layer.device)];
        SceneColour own = layer.substance != "" ? colourOf(run.SubstanceOf(layer.substance)) : device.From >= 0 ? Mixed(run.Plant.Vessels[device.From], MatterPhase.Gas) : Iron;
        double length = SchematicRule.Length(path);
        foreach (double at in SchematicRule.MarkDistances(length, MarkStep, on))
        {
            (double x, double y) = SchematicRule.PointAlong(path, at);
            (double bx, double by) = SchematicRule.PointAlong(path, Math.Max(0, at - 6));
            (double ax, double ay) = SchematicRule.PointAlong(path, Math.Min(length, at + 6));
            double ends = Math.Min(1, Math.Min(at, length - at) / 18);
            to.Add(new ScenePiece(ScenePicture.Mark, x, y, 30, 22, own.Towards(White, 0.45).Faded(0.9 * ends * open), Math.Atan2(ay - by, ax - bx) * 180 / Math.PI));
        }
    }

    void Cracks(ViewLayer layer, List<ScenePiece> to)
    {
        double worn = (CracksFrom - run.HealthOf(run.Spec.Part(layer.part))) / CracksFrom;
        if (worn <= 0) return;
        double kelvin = layer.vessel == "" ? 300 : run.VesselOf(layer.vessel).Kelvin;
        to.Add(Whole(ScenePicture.Crack, layer.box, new SceneColour(0.05, 0.04, 0.04).Towards(Orange.Towards(Yellow, 0.35), Glow(kelvin) * 2).Faded(0.6 + 0.4 * worn)));
    }

    // ---- Small sums ----

    static double Middle(ViewBox box) => box.x + box.w / 2;
    static double Centre(ViewBox box) => box.y + box.h / 2;
    static ScenePiece Whole(ScenePicture picture, ViewBox box, SceneColour colour) => new(picture, Middle(box), Centre(box), box.w, box.h, colour);
    static double Part(double value) => value - Math.Floor(value);

    /// <summary>The same number from 0 to 1 for the same seed, always.</summary>
    internal static double Random(int seed)
    {
        unchecked
        {
            uint x = (uint)seed * 2654435761u + 1013904223u;
            x ^= x >> 15;
            x *= 2246822519u;
            x ^= x >> 13;
            return x / 4294967296.0;
        }
    }
}
