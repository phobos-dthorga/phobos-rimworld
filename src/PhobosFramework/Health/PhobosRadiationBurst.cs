using Verse;

namespace Phobos.Framework.Health;

/// <summary>What a burst's radiation comes from, each with its own setting.</summary>
public enum RadiationBurstKind
{
    /// <summary>A fission or fusion weapon: a prompt dose, and fallout where the weapon says so.</summary>
    Nuclear,
    /// <summary>Antimatter: a prompt dose of gamma rays from annihilation, and no fallout (a sci-fi extrapolation).</summary>
    Antimatter,
}

/// <summary>
/// Marks a weapon whose blast gives a prompt radiation dose through D'thorga Medical's model (Framework 0.358.0;
/// docs/development/radiation-bursts.md; owner, 27 Nov 2026). Added by XML to a ThingDef that explodes (a projectile, or anything with the
/// game's explosive comp), to an IRBM warhead, or to a DMS Legion support type; another modder adds it to theirs the same way. Every figure
/// is authored; the shape of the fall-off is the real one (<see cref="Rules.RadiationBurstRule"/>).
/// </summary>
public class PhobosRadiationBurst : DefModExtension
{
    public RadiationBurstKind kind = RadiationBurstKind.Nuclear;
    /// <summary>The edge of the burst, in cells, inside which everyone in the open takes <see cref="graysAtEdge"/>. 0: the thing's own
    /// explosion radius.</summary>
    public float edgeRadius;
    /// <summary>The dose in the open at the edge, in grays.</summary>
    public float graysAtEdge = 10f;
    /// <summary>How far, in cells, air takes to cut the dose to about a third, beyond the inverse square.</summary>
    public float airLength = 60f;
    /// <summary>The same dose everywhere on the map, with no centre: a burst from orbit.</summary>
    public bool wholeMap;
    /// <summary>Whether built roofs and walls shield (false for rays that pass through them); rock always does.</summary>
    public bool buildingsShield = true;
    /// <summary>Whether the burst leaves fallout (zero for none), and the days Dubs Rimatomics' fallout condition lasts with it, for its sky
    /// and plants, when active. Our own fallout on the ground fades by the 7:10 rule until it is negligible, not on a set day (Framework 0.390.0).</summary>
    public FloatRange falloutDays = FloatRange.Zero;
    /// <summary>The fallout's dose rate in the open at the first hour, in grays an hour, falling by the 7:10 rule (Framework 0.364.0): on the
    /// plume's axis at ground zero, more on a hot spot and less away from it (Framework 0.390.0).</summary>
    public float falloutGraysPerHour;
    /// <summary>How the fallout lies on the ground (Framework 0.390.0); the default when not written.</summary>
    public PhobosFalloutPattern? falloutPattern;
    /// <summary>Only while the thing's refuelable store holds at least one unit: a boiler that holds its nuclear charges as fuel gives no
    /// dose when it blows up empty.</summary>
    public bool onlyWithFuel;
    /// <summary>For a weapon whose yield the player sets (Dubs Rimatomics' warhead, Framework 0.504.0): the yield these figures are written
    /// for. A blast of another yield scales the dose at the edge, the fallout's rate and its days by its yield over this one, as a prompt dose
    /// and the fission products both grow about in step with the yield. 0: the figures stand as written.</summary>
    public float referenceYield;

    /// <summary>Whether this thing holds what the burst needs (its fuel, where <see cref="onlyWithFuel"/> asks).</summary>
    public bool Armed(Thing? thing) => !onlyWithFuel || (thing?.TryGetComp<RimWorld.CompRefuelable>() is { } fuel && fuel.Fuel >= 1f);

    /// <summary>This burst for a blast of <paramref name="yield"/>: itself where it names no <see cref="referenceYield"/>, else a copy scaled by
    /// the yield over the reference (Framework 0.504.0).</summary>
    public PhobosRadiationBurst ForYield(float yield)
    {
        if (referenceYield <= 0f || yield <= 0f || yield == referenceYield) return this;
        float factor = yield / referenceYield;
        var scaled = (PhobosRadiationBurst)MemberwiseClone();
        scaled.graysAtEdge = graysAtEdge * factor;
        scaled.falloutGraysPerHour = falloutGraysPerHour * factor;
        scaled.falloutDays = new FloatRange(falloutDays.min * factor, falloutDays.max * factor);
        scaled.referenceYield = 0f;
        return scaled;
    }
}
