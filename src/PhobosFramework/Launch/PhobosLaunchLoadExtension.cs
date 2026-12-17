using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>What a load in a launch bay does (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB2).</summary>
public enum LaunchLoadKind
{
    /// <summary>A missile with a warhead, fired at a place on the world map.</summary>
    Strike,
    /// <summary>An interceptor, fired by itself at a hostile missile the radar holds.</summary>
    Intercept,
}

/// <summary>
/// A load for a launch bay, on the load's own item (Framework 0.747.0, TB2): what it is, how far it reaches, and its warhead or its fly-out.
/// Data, so another mod adds a missile in XML. Every figure is authored unless its Def says otherwise.
/// </summary>
public class PhobosLaunchLoadExtension : DefModExtension
{
    public LaunchLoadKind kind = LaunchLoadKind.Strike;
    /// <summary>How far it reaches, in km: for a strike, the ground distance to its target; for an interceptor, how far from its battery it
    /// meets a warhead coming down.</summary>
    public float reachKm = 3000f;

    /// <summary>A strike's blast: its radius in cells, its damage at the middle and its kind (the game's bomb damage by default).</summary>
    public float blastRadius = 8f;
    public int blastDamage = 120;
    public DamageDef? blastDamageDef;
    /// <summary>A strike on a town with no map open: how many of its people it kills, settled by sums on the town's record (TB8).</summary>
    public int peopleKilled = 4;

    /// <summary>An interceptor's fly-out to the warhead, in ticks.</summary>
    public int flyoutTicks = 83;

    public DamageDef BlastDamage => blastDamageDef ?? DamageDefOf.Bomb;

    /// <summary>The load an item is, or null for an item that is none.</summary>
    public static PhobosLaunchLoadExtension? Of(ThingDef? def) => def?.GetModExtension<PhobosLaunchLoadExtension>();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (reachKm <= 0f) yield return "reachKm must be above 0";
        if (kind == LaunchLoadKind.Strike && blastRadius <= 0f) yield return "a strike needs a blastRadius above 0";
        if (kind == LaunchLoadKind.Intercept && flyoutTicks <= 0) yield return "an interceptor needs a flyoutTicks above 0";
    }
}
