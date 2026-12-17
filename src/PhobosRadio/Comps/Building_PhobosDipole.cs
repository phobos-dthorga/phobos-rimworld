using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Machines;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>A dipole's shape and its own mast's drawn scale (Radio 0.64.0), on each dipole Def.</summary>
public class DipoleExtension : DefModExtension
{
    public DipoleShape shape = DipoleShape.Flat;
    /// <summary>The standard pole's drawn height against the flat dipole's 10 m pole (0.8 for the 8 m masts of the V and the short).</summary>
    public float mastScale = 1f;
}

/// <summary>
/// A dipole drawn from its parts into the map's mesh (Radio 0.64.0; docs/development/radio-hf.md, the masts): the masts upright, the
/// wire, the coax and the small parts, laid out by <see cref="DipoleLayout"/>, with the mast its fitted upgrade names (the figure
/// <see cref="MastKindFigure"/>: 0 the guyed pole, 1 the telescopic mast, 2 the lattice tower). The Def's own picture is only the
/// placement ghost and the menu icon.
/// <para>Cost: printed with the map's mesh, as any building; nothing per frame. A picture for every dipole, mast and facing would hold
/// about 160 MB of graphics memory; the parts hold under 1 MB.</para>
/// <para>Damage (Signals and Society 0.507.0; docs/development/damage-marks.md): the game's scratches are off on these, as they fell on the
/// grass beneath the wire, and the shared mark of D'thorga Framework's CompPhobosDamageMarks is printed here on the masts, the tuner and the
/// feed box instead (<see cref="IPrintsDamageMarks"/>), so it follows every mast, shape and facing. Damage does nothing to the signal.</para>
/// </summary>
public class Building_PhobosDipole : Building, IPhobosUpgradePicture, IPrintsDamageMarks
{
    public const string MastKindFigure = "mastKind";
    const string Parts = "Phobos/Radio/Things/HfParts/";
    /// <summary>Each mast's drawn height in cells (the parts' own, compose_dipoles.py's MASTS): 10, 15 and 25 m, foreshortened.</summary>
    static readonly float[] MastCells = { 4.5f, 6f, 8f };
    /// <summary>The long wire's tuner on its post, cells tall as drawn (Radio 0.97.0; assets/phobos-radio/compose_dipoles.py's TUNER_CELLS).</summary>
    const double TunerCells = 1.4;
    static readonly string[] MastPaths = { "HfMastPole", "HfMastTelescopic", "HfMastLattice" };
    static readonly Color WireDark = new(0.09f, 0.09f, 0.10f);
    static readonly Color WireCore = new(0.50f, 0.52f, 0.54f);
    static readonly Color Coax = new(0.06f, 0.06f, 0.07f);
    static readonly Color Copper = new(0.45f, 0.27f, 0.17f);

    static readonly Dictionary<string, Material> materials = new();

    static Material Mat(string path) =>
        materials.TryGetValue(path, out Material? held) && held != null ? held : materials[path] = MaterialPool.MatFrom(Parts + path, ShaderDatabase.Cutout);

    /// <summary>A standing part's damage marks (Signals and Society 0.507.0; docs/development/damage-marks.md): its own picture's name with
    /// "_Damage", soot that fades, so drawn see-through rather than cut out.</summary>
    static Material DamageMat(string path)
    {
        string key = path + DamageSuffix;
        return materials.TryGetValue(key, out Material? held) && held != null ? held : materials[key] = MaterialPool.MatFrom(Parts + key, ShaderDatabase.Transparent);
    }

    const string DamageSuffix = "_Damage";
    /// <summary>How far above its part a damage mark is printed: over the part, under the next part drawn over it (pieces step 0.002 an order).</summary>
    const float DamageLift = 0.001f;

    static Material Tinted(string key, Color colour) =>
        materials.TryGetValue(key, out Material? held) && held != null ? held
            : materials[key] = MaterialPool.MatFrom(Parts + "HfWire", ShaderDatabase.Cutout, colour);

    static (double w, double h) SizeOf(Material mat, double widthCells)
    {
        Texture tex = mat.mainTexture;
        return tex == null ? (widthCells, widthCells) : (widthCells, widthCells * tex.height / tex.width);
    }

    static (double w, double h) TallAs(Material mat, double heightCells)
    {
        Texture tex = mat.mainTexture;
        return tex == null ? (heightCells / 2, heightCells) : (heightCells * tex.width / tex.height, heightCells);
    }

    public int MastKind => Mathf.Clamp((int)RadioUpgrades.Figure(this, MastKindFigure, 0f), 0, MastPaths.Length - 1);

    /// <summary>The picture of the mast it hangs from, and of the one it has with no upgrade: a packed antenna shows it (Radio 0.154.0).</summary>
    public string MastPath => Parts + MastPaths[MastKind];
    public static string StandardMastPath => Parts + MastPaths[0];

    /// <summary>
    /// A fan dipole's extra wires (Radio 0.88.0): one for each band its upgrades add, as long as that band's half wave, scaled from the
    /// dipole's own (its length times its frequency over theirs), longest first. Null with none.
    /// </summary>
    List<double>? FanLengths(int length, UpgradeView view)
    {
        if (this.TryGetComp<CompAntenna>() is not { } antenna || antenna.Props.bands.Count == 0) return null;
        List<double>? fans = null;
        float own = antenna.Props.bands[0].centreMHz;
        foreach (var band in DefDatabase<BandDef>.AllDefsListForReading)
        {
            if (string.IsNullOrEmpty(band.upgradeFigure) || view.Figure(band.upgradeFigure!, 0f) < 1f || antenna.Props.bands.Contains(band) || band.centreMHz <= own) continue;
            (fans ??= new List<double>()).Add(length * own / band.centreMHz);
        }
        if (fans == null) return null;
        fans.Sort((a, b) => b.CompareTo(a));
        if (Seen.Wants("radio.fan-dipole", this)) Seen.Note("radio.fan-dipole", this, fans.Count + " fan wires", def.defName);
        return fans;
    }

    /// <summary>One piece as drawn: its material, its texture's tint, where it goes, and for a part that stands (a mast, the tuner, the feed
    /// box) the damage marks laid over it while the antenna is damaged.</summary>
    readonly record struct Drawn(Material Material, Color Colour, DipolePiece Piece, Material? Damage = null);

    /// <summary>
    /// Its pieces with a set of upgrades (Radio 0.167.0): the mast each names, its fan wires, and what else they add. The map and the upgrades' window both
    /// draw these.
    /// </summary>
    List<Drawn> Pieces(UpgradeView view)
    {
        var ext = def.GetModExtension<DipoleExtension>() ?? new DipoleExtension();
        int kind = Mathf.Clamp((int)view.Figure(MastKindFigure, 0f), 0, MastPaths.Length - 1);
        Material mast = Mat(MastPaths[kind]);
        float mastCells = MastCells[kind] * (kind == 0 ? ext.mastScale : 1f);
        Texture tex = mast.mainTexture;
        double mastWidth = tex == null ? mastCells / 3 : mastCells * tex.width / tex.height;
        int length = def.size.x;
        // Radio 0.194.0 (RU8): superconducting coils in their flasks, and the cooler at the antenna's foot.
        bool cold = view.Figure(RadioUpgrades.ColdCoils, 0f) >= 1f;
        Material feed = Mat("HfFeed"), coil = Mat(cold ? "HfColdCoil" : "HfCoil"), insulator = Mat("HfInsulator"), peg = Mat("HfPeg"), tuner = Mat("HfAutoTuner");
        double foot = kind == 2 ? DipoleLayout.TowerFoot : DipoleLayout.Foot;
        bool upright = this.TryGetComp<CompAntenna>() is { } antenna && AntennaFigures.With(antenna, view).FedUpright;
        bool more = view.Figure(RadioUpgrades.GainAddedDb, 0f) > 0f;
        var extras = new DipoleExtras(Hats: more && ext.shape == DipoleShape.Short, Reflector: view.Figure(RadioUpgrades.ReflectorWires, 0f) >= 1f, UprightFeed: upright,
            Radials: more && ext.shape == DipoleShape.InvertedL, Counterpoise: more && ext.shape == DipoleShape.LongWire, Cooler: cold && ext.shape == DipoleShape.Short);
        List<DipolePiece> pieces = DipoleLayout.Pieces(ext.shape, length, mastCells, mastWidth, foot, Rotation.IsHorizontal, SizeOf(feed, 0.32), SizeOf(coil, cold ? 0.62 : 0.42),
            SizeOf(insulator, 0.26), TallAs(peg, 0.32), FanLengths(length, view),
            upright || ext.shape is DipoleShape.LongWire or DipoleShape.InvertedL ? TallAs(tuner, TunerCells) : null, extras);
        var drawn = new List<Drawn>(pieces.Count);
        foreach (DipolePiece piece in pieces)
        {
            (Material material, Color colour) = piece.Part switch
            {
                "mast" => (mast, Color.white),
                "feed" => (feed, Color.white),
                "coil" => (coil, Color.white),
                "insulator" => (insulator, Color.white),
                "peg" => (peg, Color.white),
                "tuner" => (tuner, Color.white),
                "cooler" => (Mat("HfCooler"), Color.white),
                "coax" => (Tinted("coax", Coax), Coax),
                "ground" => (Tinted("ground", Copper), Copper),
                _ => (Tinted("wireDark", WireDark), WireDark),
            };
            Material? damage = piece.Part switch
            {
                "mast" => DamageMat(MastPaths[kind]),
                "feed" => DamageMat("HfFeed"),
                "tuner" => DamageMat("HfAutoTuner"),
                _ => null,
            };
            drawn.Add(new Drawn(material, colour, piece, damage));
        }
        return drawn;
    }

    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        foreach (Drawn drawn in Pieces(view).OrderBy(d => d.Piece.Order))
        {
            DipolePiece piece = drawn.Piece;
            pieces.Add(new UpgradePiece(piece.Part is "wire" or "coax" or "ground" ? null : drawn.Material.mainTexture, new Vector2((float)piece.X, (float)piece.Z),
                new Vector2((float)piece.Width, (float)piece.Height), (float)piece.AngleDegrees, drawn.Colour));
        }
        return true;
    }

    public override void Print(SectionLayer layer)
    {
        int kind = MastKind;
        if (kind > 0 && Seen.Wants("radio.hf-mast", this, MastPaths[kind]))
            Seen.Note("radio.hf-mast", this, def.label + " on " + MastPaths[kind], MastPaths[kind]);
        Vector3 centre = DrawPos;
        float baseAlt = AltitudeLayer.BuildingOnTop.AltitudeFor(), groundAlt = AltitudeLayer.FloorEmplacement.AltitudeFor();
        // Signals and Society 0.507.0 (the owner's pick of 17 Dec 2026): marks on the parts that stand, below half its hit points, as D'thorga
        // Framework's shared damage marks say (its one mark, watched by CompPhobosDamageMarks, which has the mesh made again when it changes).
        bool damaged = GetComp<CompPhobosDamageMarks>() is { } marks && marks.IsShown(0);
        foreach (Drawn drawn in Pieces(UpgradeView.Now(this)))
        {
            DipolePiece piece = drawn.Piece;
            // Radio 0.167.0: wires laid on the ground lie under whatever stands there.
            var at = new Vector3(centre.x + (float)piece.X, piece.Part == "ground" ? groundAlt : baseAlt + piece.Order * 0.002f, centre.z + (float)piece.Z);
            var size = new Vector2((float)piece.Width, (float)piece.Height);
            // The game turns a plane clockwise by its angle; the layout's angles run anticlockwise from east.
            float rot = -(float)piece.AngleDegrees;
            Printer_Plane.PrintPlane(layer, at, size, drawn.Material, rot);
            if (damaged && drawn.Damage != null)
                Printer_Plane.PrintPlane(layer, at + new Vector3(0, DamageLift, 0), size, drawn.Damage, rot);
            if (piece.Part == "wire")
                Printer_Plane.PrintPlane(layer, at + new Vector3(0, 0.001f, 0), new Vector2(size.x, size.y * 0.4f), Tinted("wireCore", WireCore), rot);
        }
    }
}
