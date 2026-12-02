using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// The colour a kind of channel use is drawn in on a station's Net tab (Radio 0.143.0), as a mod extension of its
/// <see cref="ChannelKindDef"/>, so another mod's kind brings its own. Looks only: nothing in play reads it.
/// </summary>
public class ChannelKindLook : DefModExtension
{
    /// <summary>A kind that names no colour is drawn in this pale blue.</summary>
    public static readonly Color Plain = new(0.48f, 0.65f, 0.78f);

    /// <summary>The kind's colour on the Net tab.</summary>
    public Color color = Plain;

    /// <summary>A kind's colour, or the plain one.</summary>
    public static Color Of(ChannelKindDef kind) => kind.GetModExtension<ChannelKindLook>()?.color ?? Plain;
}
