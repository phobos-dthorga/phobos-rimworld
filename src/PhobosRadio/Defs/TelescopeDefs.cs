using System.Collections.Generic;
using Phobos.Radio.Physics;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>What a telescope is, whatever holds it: a building's comp or a world site's Def (Radio 0.193.0; docs/development/radio-huge-telescopes.md).</summary>
public class TelescopeFigures
{
    /// <summary>How much of it is lit at once, in metres: its area and its sharpness.</summary>
    public float litMetres = 13f;
    /// <summary>How far from straight up it looks, in degrees.</summary>
    public float reachDegrees = 59.5f;
    /// <summary>The highest note its receivers take, in MHz.</summary>
    public float topMHz = 24500f;
    /// <summary>What its pit keeps out of the colony's own noise, in dB.</summary>
    public float shieldDb;
    /// <summary>What its radar sends, in watts, for the sums.</summary>
    public float radarWatts = 20000f;
    /// <summary>How much an hour of its radar adds to how easily a gravship of the colony's is found, where a mod keeps count of that (Radio 0.195.0).</summary>
    public float radarSeen = 320f;
    /// <summary>How hard the wind may blow before it lies face up and waits, in km/h; 0 for one no wind moves.</summary>
    public float stowsAtKmh;

    public IEnumerable<string> ConfigErrors()
    {
        if (litMetres <= 0f || reachDegrees is <= 0f or > 90f || topMHz < SkySurveyRule.LineMHz) yield return "a telescope needs litMetres, reachDegrees (to 90) and topMHz (1,421 or more)";
    }
}

/// <summary>One note of a molecule, in XML.</summary>
public class SkyNote
{
    public float mhz;
    /// <summary>How warm it stands in an ordinary cloud, in kelvin; below 0 for a dark one, which is colder than the sky behind it.</summary>
    public float kelvin;
}

/// <summary>An atom of a molecule's model, in XML: what it is and where it sits, as far apart as atoms are, in ångström.</summary>
public class SkyAtom
{
    public string element = "C";
    public Vector3 at;
}

/// <summary>
/// A molecule a telescope can find between the stars (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT7). A mod may add its own. Which clouds hold it is drawn from the
/// world's seed and its defName, so one more molecule moves none of the others.
/// </summary>
public class SkyMoleculeDef : Def
{
    /// <summary>What it is made of, as a chemist writes it.</summary>
    public string formula = "";
    public List<SkyNote> notes = new();
    /// <summary>How likely a cloud is to hold it.</summary>
    public float chance = 0.4f;
    /// <summary>Above 0 for a maser: so many bright needles in place of one hump.</summary>
    public int needles;
    /// <summary>Its notes are split in five, as ammonia's are.</summary>
    public bool five;
    /// <summary>Its first two notes give the cloud's warmth.</summary>
    public bool thermometer;
    /// <summary>It comes in a left and a right hand.</summary>
    public bool hands;
    public List<SkyAtom> atoms = new();
    /// <summary>Which atoms hold to which, each a pair of places in the list above.</summary>
    public List<IntVec2> bonds = new();
    /// <summary>What is nice about it, in a sentence or two, for its page.</summary>
    [MustTranslate] public string words = "";

    List<MoleculeNote>? sums;
    public List<MoleculeNote> Notes => sums ??= notes.ConvertAll(static note => new MoleculeNote(note.mhz, note.kelvin));
    public bool Dark => notes.Count > 0 && notes[0].kelvin < 0f;

    /// <summary>Its lowest note: a telescope that takes none of them cannot hear it.</summary>
    public float LowestMHz
    {
        get
        {
            float lowest = float.MaxValue;
            foreach (SkyNote note in notes) lowest = Mathf.Min(lowest, note.mhz);
            return lowest;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (notes.Count == 0 || notes.Exists(note => note.mhz <= 0f || note.kelvin == 0f)) yield return "needs notes, each with mhz and kelvin";
        if (formula.NullOrEmpty() || words.NullOrEmpty()) yield return "needs a formula and words";
        if (thermometer && notes.Count < 2) yield return "a thermometer needs two notes";
        if (bonds.Exists(bond => bond.x < 0 || bond.z < 0 || bond.x >= atoms.Count || bond.z >= atoms.Count)) yield return "has a bond to an atom it has not";
    }
}

/// <summary>
/// Other things that fall from the sky, held until their warning has run while a telescope's radar watches (Radio 0.193.0, HT10). By name, so an incident of a mod that is not loaded is no
/// error, and by part of a name, so another author's meteorite is seen coming with nothing done for it.
/// </summary>
public class SkyFallDef : Def
{
    public List<string> incidents = new();
    public List<string> namesWith = new();
    /// <summary>What it shows a radar, in square metres.</summary>
    public float squareMetres = 1f;

    public bool Covers(string incident) => incidents.Contains(incident) || namesWith.Exists(part => incident.Contains(part, System.StringComparison.OrdinalIgnoreCase));

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (incidents.Count == 0 && namesWith.Count == 0) yield return "lists nothing that falls";
        if (squareMetres <= 0f) yield return "shows a radar nothing";
    }
}

/// <summary>The figures of the huge telescopes' play, all authored unless said (Radio 0.193.0; docs/development/radio-huge-telescopes.md).</summary>
public class TelescopeRulesDef : Def
{
    /// <summary>How long a telescope listens to fill a tape, in hours, and how long one takes to work out at a bench, for somebody who researches at the ordinary speed.</summary>
    public float tapeHours = 6f;
    public float readHours = 0.5f;
    /// <summary>The points a tape gives, and the share of them when it shows nothing new.</summary>
    public float tapePoints = 100f;
    public float nothingNewShare = 0.5f;
    /// <summary>How many tapes may wait at a home, or aboard a valley: then its telescopes stop.</summary>
    public int mostTapes = 12;
    /// <summary>A great find, a first of its kind: the part of the project in hand it finishes, and the most points (the owner's answer of 4 Dec 2026: half, to 2,000).</summary>
    public float greatShare = 0.5f;
    public float greatMostPoints = 2000f;
    /// <summary>Any other find, in points.</summary>
    public float findPoints = 60f;
    /// <summary>The share of all of it when the setting says a trickle.</summary>
    public float trickleShare = 0.25f;
    /// <summary>How many of its own looks along a strip are worth taking.</summary>
    public int mostLooks = 3;
    /// <summary>How many pulsars make a clock.</summary>
    public int clockPulsars = 4;

    /// <summary>The part of an hour a radar on watch sends, so what is left for listening; the least warning worth giving, and the most, in hours.</summary>
    public float radarShare = 0.25f;
    public float rockLeastHours = 0.4f;
    public float rockMostHours = 60f;
    /// <summary>How long before a solar flare a telescope hears the Sun stir, in hours.</summary>
    public float flareHours = 5f;

    /// <summary>The chance, each hour somebody cooks at a powered stove near a listening telescope with no quiet hours, that the oven spoils the tape.</summary>
    public float ovenChance = 0.06f;
    /// <summary>How many tapes are worked out before the odd one may be heard, and its chance in a tape of the sky from then on.</summary>
    public int oddAfterTapes = 16;
    public float oddChance = 0.06f;
    /// <summary>How many tapes on it each step takes: to be sure of it, and to gather its pulses.</summary>
    public int oddSureTapes = 1;
    public int oddReadTapes = 3;
    /// <summary>When somebody comes after it was answered, in days, and how likely they are to be friendly.</summary>
    public FloatRange oddVisitDays = new(4f, 12f);
    public float oddFriendlyChance = 0.5f;

    /// <summary>What the pulsar clock does: the share of the radar's doubt about numbers that is left, the nights of logging a pirate station it saves. A caravan in touch by
    /// radio is sure of its way (way-finding, Radio 0.493.0), which needs no figure here.</summary>
    public float clockBlurShare = 0.5f;
    public int clockNightsSaved = 1;

    /// <summary>The mean time between two requests by a friendly faction for time on a telescope, in days, what it gives them, and how many hours of listening it takes.</summary>
    public float guestDays = 24f;
    public int guestGoodwill = 8;
    public float guestHours = 12f;

    // The ties with other mods (Radio 0.195.0), each of use only with that mod.
    /// <summary>How many times likelier a faction is to ask for hours when it pays the colony for research, and what they add to that research, in points.</summary>
    public float commissionWeight = 4f;
    public float commissionPoints = 600f;
    /// <summary>The gravdata the pulsar clock gives a ship's black box in a day.</summary>
    public float gravdataPerDay = 12f;
    /// <summary>The chance that a tape of the sky has an old beacon of some ruins on it.</summary>
    public float ruinsChance = 0.05f;
    /// <summary>How far the price of what a rock is made of falls when it lands (0.2: to 1 ÷ 1.2 of what it was), and for how many days.</summary>
    public float rockPriceFall = 0.2f;
    public float rockPriceDays = 15f;
    /// <summary>How near a telescope a ritual spot must be for the stars to be read there through cloud, in cells.</summary>
    public float riteCells = 30f;
    /// <summary>For how many days colonists talk about a find, and newspapers print it.</summary>
    public float talkDays = 3f;
    public float newsDays = 10f;

    /// <summary>The valley's dish on 70 cm, for bounces, in dBi: 65% of the perfect figure for 200 m [the sum].</summary>
    public float valleyBounceDbi = 57.4f;

    static TelescopeRulesDef? current;
    public static TelescopeRulesDef Current => current ??= DefDatabase<TelescopeRulesDef>.AllDefsListForReading is { Count: > 0 } all ? all[0] : new TelescopeRulesDef();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (tapeHours <= 0f || readHours <= 0f || mostTapes < 1) yield return "needs tapeHours, readHours and mostTapes above 0";
    }
}

/// <summary>
/// Things on the world map that hide, and that a huge telescope hears all the same (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"). By name, so what a mod that is not
/// loaded would put there is no error. Another mod may add its own.
/// </summary>
public class SkySenderDef : Def
{
    /// <summary>The defNames of the world objects that send.</summary>
    public List<string> worldObjects = new();
    /// <summary>When they are first heard. {TELESCOPE}, {COUNT} and {KM}, how wide a patch each is somewhere in.</summary>
    [MustTranslate] public string letterLabel = "";
    [MustTranslate] public string letterText = "";
    /// <summary>When they are heard from somewhere else than before. {TELESCOPE}.</summary>
    [MustTranslate] public string movedMessage = "";

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (worldObjects.Count == 0) yield return "lists no worldObjects that send";
        if (letterLabel.NullOrEmpty() || letterText.NullOrEmpty()) yield return "needs a letterLabel and a letterText";
    }
}
