using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>Power lines' figures in the player's words (Framework 0.455.0).</summary>
public static class LineText
{
    public static string Watts(float watts) => "PhobosLine_Watts".Translate(watts.ToString("N0").Named("WATTS")).Resolve();
}
