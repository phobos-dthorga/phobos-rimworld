using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// The VLF band's figures in the rules Def (Radio 0.496.0; docs/development/submarine-signals.md, VL2 to VL5 and VL9 to VL10). Every one is the
/// agent's [A] for the owner to tune unless its line names a source.
/// </summary>
public class VlfFigures
{
    /// <summary>
    /// The sky's noise near 20 kHz as ITU-R P.372 gives it, Fa in dB above kT₀ [A: authored, as P.372's figure for it was not read; the
    /// recommendation's text says the noise near 10 kHz varies little by season, hour or place, so one figure and no storm term].
    /// </summary>
    public float skyNoiseFaDb = 150f;
    /// <summary>The duct's height, the D layer's, in km [S: 60 to 90 km, Wikipedia's Very low frequency; the middle taken].</summary>
    public float ductHeightKm = 70f;
    /// <summary>The loss along the duct, dB per 1,000 km [S: 2 to 3 dB; the middle taken, one figure for day and night, land and sea].</summary>
    public float lossDbPer1000Km = 2.5f;
    /// <summary>Sea water's conductivity in S/m [A: a common textbook figure; at 5 S/m every depth shrinks by about a tenth].</summary>
    public float seaSiemensPerMetre = 4f;
    /// <summary>
    /// How far the sky's noise stands above a receiver's own under water, dB, for the depth rule's crossover [A: authored so a hull loop at 19.8 kHz hears to
    /// the sources' "a few tens of metres"].
    /// </summary>
    public float skyExcessDb = 80f;
    /// <summary>How many times a station sends each item, since nobody can say they missed it [A].</summary>
    public int sendsEach = 3;
    /// <summary>The game hours between one sending of an item and the next, so a caravan on the move hears one at a halt [A].</summary>
    public int hoursBetweenSends = 8;
    /// <summary>The most a VLF item may hold, in bytes: a few lines, as the real "familygrams" were held to [A].</summary>
    public int mostBytes = 400;
}

/// <summary>
/// A VLF transmitter (Radio 0.496.0; docs/development/submarine-signals.md, VL7 and VL8). A building with this comp sends the colony's VLF timetable; it
/// is never a radio of the net, and no band list holds VLF. Every figure in a Def's comment names its source or says it is authored.
/// </summary>
public class CompProperties_VlfStation : CompProperties
{
    /// <summary>What its aerial radiates, in watts: the real station's figure on its scale, apart from the game power it draws.</summary>
    public float radiatedWatts = 40000f;
    /// <summary>Its frequency, kHz.</summary>
    public float frequencyKHz = 17.2f;
    /// <summary>How wide its tuned aerial is, Hz: it sends no mode wider [S: 50 to 100 Hz for the great aerials].</summary>
    public float antennaBandwidthHz = 60f;
    /// <summary>The modes it sends in. A mode wider than its aerial is refused at start-up.</summary>
    public List<ModeDef> modes = new();
    /// <summary>The band it sends on.</summary>
    public BandDef? band;
    /// <summary>
    /// Its aerial arrays (Radio 0.497.0, VL8) [S: Cutler has two]: each radiates its share of <see cref="radiatedWatts"/>, so with one of two out of use
    /// it sends at half the power (3 dB less) rather than not at all.
    /// </summary>
    public int arrays = 1;
    /// <summary>
    /// What heating one array draws, in the game's watts, on top of sending (Radio 0.497.0, VL8) [A: more than sending, as at Cutler; S for that]. 0 for a
    /// station without heaters, whose ice is not modelled [A: the record sets icing for the great station only].
    /// </summary>
    public float deIceWatts;
    /// <summary>Whether it has a Morse key, so a colonist is called to send Morse by hand, tape otherwise (Radio 0.498.0, the owner's card vl-morse-key).</summary>
    public bool keyed;
    /// <summary>The share of its draw it takes standing by, with fill traffic off and nothing waiting (Radio 0.497.0, VL11) [A].</summary>
    public float standbyShare = 0.1f;

    /// <summary>
    /// The ground its towers and wire stand on behind the hut, in cells across and back (fault-read 16 Dec 2026, F8): it must lie open, unbuilt and
    /// unroofed, or the station is off the air. Drawn north of the hut, as its picture is. (0,0) for an aerial on the hut itself.
    /// </summary>
    public IntVec2 aerialField = IntVec2.Zero;

    /// <summary>
    /// The building its towers and wire are, for a hall whose towers are a building of their own (Radio 0.514.0; the owner's card vlf-tower-passing,
    /// 17 Dec 2026: "Split the hall from the towers"). They stand north of the hall, centred across it, as <see cref="TowersRect"/> says: off the air
    /// until they are built there, and while a roof covers them. Null for a station with an aerial field instead.
    /// </summary>
    public ThingDef? towers;

    /// <summary>Whether its towers are a building of their own, north of its hall.</summary>
    public bool HasTowers => towers != null;

    /// <summary>Whether ice on its arrays is modelled: only where it has heaters to shed it.</summary>
    public bool Ices => deIceWatts > 0f;

    public CompProperties_VlfStation() => compClass = typeof(CompVlfStation);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (band is not { Vlf: true }) yield return $"{parentDef.defName}: a VLF station's band must be a VLF band";
        if (modes.Count == 0) yield return $"{parentDef.defName}: a VLF station needs a mode";
        foreach (ModeDef mode in modes)
        {
            if (!Physics.VlfRule.Fits(mode.bandwidthHz, antennaBandwidthHz)) yield return $"{parentDef.defName}: {mode.defName} is wider than its aerial ({antennaBandwidthHz} Hz)";
            if (mode.modem == null && mode.wordsPerMinute <= 0) yield return $"{parentDef.defName}: {mode.defName} needs a modem or a Morse speed to time a message";
        }
        if (radiatedWatts <= 0 || frequencyKHz <= 0) yield return $"{parentDef.defName}: radiatedWatts and frequencyKHz must be positive";
        if (parentDef.GetCompProperties<CompProperties_Power>() == null) yield return $"{parentDef.defName}: a VLF station needs a power comp";
        if (arrays < 1) yield return $"{parentDef.defName}: a VLF station needs at least one array";
        if (deIceWatts < 0f || standbyShare is < 0f or > 1f) yield return $"{parentDef.defName}: deIceWatts must not be negative, standbyShare between 0 and 1";
        if (parentDef.tickerType == TickerType.Never) yield return $"{parentDef.defName}: a VLF station needs a rare ticker to set its draw and watch its arrays";
        if (aerialField.x < 0 || aerialField.z < 0) yield return $"{parentDef.defName}: aerialField must not be negative";
        if (HasTowers && aerialField != IntVec2.Zero) yield return $"{parentDef.defName}: a station has towers of its own or a field behind it, not both";
        if (towers is { rotatable: true } || parentDef.rotatable && HasTowers) yield return $"{parentDef.defName}: a hall and its towers stand north and south, so neither turns";
    }

    /// <summary>
    /// The ground its towers and wire stand on, behind the hut: its towers' own footprint, or its aerial field; centred across the hut, starting just
    /// past its far (north) edge. Empty for neither.
    /// </summary>
    public CellRect TowersRect(CellRect hut)
    {
        IntVec2 size = towers?.size ?? aerialField;
        return new CellRect(hut.minX + (hut.Width - size.x) / 2, hut.maxZ + 1, size.x, size.z);
    }

    /// <summary>The cells of <see cref="TowersRect"/>.</summary>
    public List<IntVec3> AerialCells(CellRect hut)
    {
        CellRect rect = TowersRect(hut);
        var cells = new List<IntVec3>(rect.Area);
        for (int z = rect.minZ; z <= rect.maxZ; z++)
            for (int x = rect.minX; x <= rect.maxX; x++) cells.Add(new IntVec3(x, 0, z));
        return cells;
    }
}

/// <summary>
/// A carried VLF receiver (Radio 0.496.0, VL6): a thing with this extension, in a caravan's goods or anyone's pack, lets a caravan of the colony's hear its VLF
/// stations at a halt. A station's own receiver is an upgrade (the <c>vlfReceiver</c> figure).
/// </summary>
public class VlfReceiverExtension : DefModExtension
{
}
