using System.Collections.Generic;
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
}
