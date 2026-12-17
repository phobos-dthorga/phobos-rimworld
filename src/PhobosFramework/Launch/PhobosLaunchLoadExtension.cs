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

/// <summary>What a strike's warhead does where it comes down (Framework 0.751.0; TB9, the owner's card tb-warhead-next: "variants of all of these").</summary>
public enum WarheadKind
{
    /// <summary>One blast at the middle; stopped by thick rock roof (TB6).</summary>
    Blast,
    /// <summary>Goes through thick rock roof and bursts below it, with a smaller blast (TB9a).</summary>
    Penetrator,
    /// <summary>Many small blasts spread over a wide ring, each stopped by thick rock roof where it falls (TB9c).</summary>
    Submunitions,
    /// <summary>Bursts high above: no blast, but its pulse knocks radios off the air and darkens the sky (TB9b, the pulse record's PU10).</summary>
    HighBurst,
    /// <summary>A nuclear warhead bursting on the ground at the middle (Framework 0.757.0, TB9d): D'thorga's strike, with its zones in a
    /// <see cref="Phobos.Framework.Strikes.PhobosNuclearBlast"/> on the same Def, its pulse, and fallout as the player chose.</summary>
    Nuclear,
}

/// <summary>
/// A load for a launch bay, on the load's own item (Framework 0.747.0, TB2): what it is, how far it reaches, and its warhead or its fly-out.
/// Data, so another mod adds a missile in XML. Every figure is authored unless its Def says otherwise. A high burst's pulse figures are a
/// <see cref="Phobos.Framework.Health.PhobosSkyBlackout"/> on the same Def, as a nuclear weapon's are; a nuclear warhead's zones are a
/// <see cref="Phobos.Framework.Strikes.PhobosNuclearBlast"/>.
/// </summary>
public class PhobosLaunchLoadExtension : DefModExtension
{
    public LaunchLoadKind kind = LaunchLoadKind.Strike;
    /// <summary>How far it reaches, in km: for a strike, the ground distance to its target; for an interceptor, how far from its battery it
    /// meets a warhead coming down.</summary>
    public float reachKm = 3000f;

    /// <summary>A strike's warhead (Framework 0.751.0); a plain blast unless the Def says otherwise.</summary>
    public WarheadKind warhead = WarheadKind.Blast;
    /// <summary>A strike's blast: its radius in cells, its damage at the middle and its kind (the game's bomb damage by default). For
    /// submunitions, each small blast's.</summary>
    public float blastRadius = 8f;
    public int blastDamage = 120;
    public DamageDef? blastDamageDef;
    /// <summary>Submunitions: how many small blasts, and the radius in cells of the ring they fall over, laid out by a fixed pattern (no dice).</summary>
    public int submunitions = 0;
    public float spreadRadius = 0f;
    /// <summary>A strike on a town with no map open: how many of its people it kills, settled by sums on the town's record (TB8).</summary>
    public int peopleKilled = 4;

    /// <summary>An interceptor's fly-out to the warhead, in ticks.</summary>
    public int flyoutTicks = 83;

    public DamageDef BlastDamage => blastDamageDef ?? DamageDefOf.Bomb;

    /// <summary>The load an item is, or null for an item that is none.</summary>
    public static PhobosLaunchLoadExtension? Of(ThingDef? def) => def?.GetModExtension<PhobosLaunchLoadExtension>();

    /// <summary>Every item that is a load of this kind, in the order Defs loaded.</summary>
    public static IEnumerable<ThingDef> AllOfKind(LaunchLoadKind kind)
    {
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            if (Of(def) is { } load && load.kind == kind) yield return def;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (reachKm <= 0f) yield return "reachKm must be above 0";
        if (kind == LaunchLoadKind.Strike && warhead is WarheadKind.Blast or WarheadKind.Penetrator or WarheadKind.Submunitions && blastRadius <= 0f) yield return "a strike needs a blastRadius above 0";
        if (kind == LaunchLoadKind.Strike && warhead == WarheadKind.Submunitions && (submunitions < 2 || spreadRadius <= 0f))
            yield return "submunitions need at least 2 and a spreadRadius above 0";
        if (kind == LaunchLoadKind.Intercept && flyoutTicks <= 0) yield return "an interceptor needs a flyoutTicks above 0";
    }
}
