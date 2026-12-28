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
    /// <summary>A small satellite on a missile's upper stage, put in orbit over where it is fired (Framework 0.766.0, TB19), through
    /// <see cref="OrbitLoads"/>.</summary>
    Orbit,
    /// <summary>A lockout chamber fitted in a tube (Framework 0.766.0, TB19): it is never fired, and lets a party out while the boat is under.</summary>
    Chamber,
}

/// <summary>How a strike flies (Framework 0.766.0, TB19).</summary>
public enum LaunchFlight
{
    /// <summary>Up above the air and down again, by <see cref="Rules.BallisticRule"/>.</summary>
    Ballistic,
    /// <summary>Low and slow all the way, under the radar's horizon until it is near, by <see cref="Rules.MissileCruiseRule"/>.</summary>
    Cruise,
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
    /// <summary>Carries nothing (Framework 0.766.0, TB19): it flies as a missile does, so a radar and a defence take it for one, and comes down
    /// harmlessly. A missile defence spends its interceptors on it as on a warhead (TB24).</summary>
    Decoy,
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
    /// <summary>A decoy (Framework 0.767.0, the owner's card tb-decoy-war): the goodwill a faction not at war with the colony loses when
    /// ours comes down on it. It harms nobody, so it starts no war by itself.</summary>
    public int goodwillLost = 0;

    /// <summary>An interceptor's fly-out to the warhead, in ticks.</summary>
    public int flyoutTicks = 83;

    /// <summary>How a strike flies (Framework 0.766.0): ballistic unless the Def says cruise.</summary>
    public LaunchFlight flight = LaunchFlight.Ballistic;
    /// <summary>A cruise missile's speed over the ground, in km an hour, and the height it flies at, in metres.</summary>
    public float cruiseKmh = 880f;
    public float cruiseHeightMetres = 50f;

    /// <summary>How many of this load one of a boat's tubes holds (Framework 0.766.0): one, or several small ones in a canister. A land silo
    /// always holds one.</summary>
    public int perTube = 1;

    /// <summary>A lockout chamber (Framework 0.766.0): the deepest it works at, in metres; how many people go out at each cycle, and the ticks a
    /// cycle takes (flooding, opening, draining); and how far, in cells, those going out can swim to stand on something.</summary>
    public float lockoutDepthMetres = 40f;
    public int perCycle = 4;
    public int cycleTicks = 1250;
    public int swimCells = 50;

    public DamageDef BlastDamage => blastDamageDef ?? DamageDefOf.Bomb;

    /// <summary>Whether it is fired at all: a strike, an interceptor or a satellite. A chamber stays in its tube.</summary>
    public bool Fired => kind != LaunchLoadKind.Chamber;

    /// <summary>The game ticks its flight takes over this ground distance, by how it flies.</summary>
    public int FlightTicks(double groundKm) => flight == LaunchFlight.Cruise
        ? Rules.MissileCruiseRule.FlightTicks(groundKm, cruiseKmh)
        : Rules.BallisticRule.FlightTicks(groundKm);

    /// <summary>How high it is, in km, at a share of its flight over this ground distance, by how it flies.</summary>
    public double HeightKm(double groundKm, double progress) => flight == LaunchFlight.Cruise
        ? cruiseHeightMetres / 1000.0
        : Rules.BallisticRule.HeightKm(groundKm, progress);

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
        if (flight == LaunchFlight.Cruise && (cruiseKmh <= 0f || cruiseHeightMetres <= 0f)) yield return "a cruise missile needs a cruiseKmh and cruiseHeightMetres above 0";
        if (perTube < 1) yield return "perTube must be at least 1";
        if (kind == LaunchLoadKind.Chamber && (perCycle < 1 || cycleTicks < 1 || swimCells < 1 || lockoutDepthMetres <= 0f))
            yield return "a chamber needs a perCycle, cycleTicks, swimCells and lockoutDepthMetres above 0";
    }
}
