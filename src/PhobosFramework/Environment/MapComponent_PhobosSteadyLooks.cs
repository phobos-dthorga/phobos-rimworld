using System.Collections.Generic;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Environment;

/// <summary>
/// A comp that is looked at once every 250 ticks whatever its building does with its own ticks (Framework 0.420.0). For a comp added to
/// another author's building: some buildings pass their rare tick on to their comps only when they have work of their own (Vanilla Nutrient
/// Paste Expanded's dripper stops at an empty paste pipe), and some never tick at all. The comp joins <c>MapRegistry&lt;ISteadyLook&gt;</c>
/// in PostSpawnSetup and leaves it in PostDeSpawn.
/// </summary>
public interface ISteadyLook
{
    /// <summary>The look. It must not spawn or remove things that are themselves looked at.</summary>
    void SteadyLook();
    /// <summary>The line the timing report counts it under, or null for none (Framework 0.958.0): a works says whether it is working or at rest.</summary>
    string? TimingLabel => null;
}

/// <summary>Gives every <see cref="ISteadyLook"/> on a map its turn, a few each tick, so a hospital of them costs no more at once than one.
/// With none on the map it reads one list and stops. Nothing is saved.</summary>
public sealed class MapComponent_PhobosSteadyLooks : MapComponent
{
    public MapComponent_PhobosSteadyLooks(Map map) : base(map)
    {
    }

    public override void MapComponentTick()
    {
        IReadOnlyList<ISteadyLook> looks = MapRegistry<ISteadyLook>.On(map);
        for (int i = SteadyLookRule.First(Find.TickManager.TicksGame); i < looks.Count; i += SteadyLookRule.Round) looks[i].SteadyLook();
    }
}
