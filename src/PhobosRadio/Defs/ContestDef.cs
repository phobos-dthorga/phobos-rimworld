using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A radio contest (Radio 0.119.0; docs/development/radio-contests-and-expeditions.md): its name, the bands it runs on, how long, and the
/// authored field it is placed against. A modder adds a contest in XML.
/// </summary>
public class ContestDef : Def
{
    /// <summary>The bands contacts count on (real contests leave out the WARC bands).</summary>
    public List<BandDef> bands = new();
    public float durationDays = 2f;
    /// <summary>How many entrants the placing is against, and the score at the middle of the field (authored).</summary>
    public int field = 200;
    public float middleScore = 60f;
    /// <summary>How much the crowd raises HF's noise on its bands while it runs, in dB (authored), when the setting allows.</summary>
    public float crowdingDb = 3f;
    /// <summary>
    /// Whether it is announced only while the colony has a home in orbit with a station on its bands (Radio 0.264.0, OH9 [A]): the VHF and
    /// UHF contest, which a home on the ground would work little of across the world map, so ground play is unchanged.
    /// </summary>
    public bool onlyWithHomeInOrbit;

    /// <summary>Whether its contacts go by the sky's bounce: any HF band, worked from the ground.</summary>
    public bool Skywave => bands.Any(static band => band.path == BandPath.Hf);
}
