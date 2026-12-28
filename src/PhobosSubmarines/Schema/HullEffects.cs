namespace Phobos.VehicleSystems;

/// <summary>What a worn system takes from a hull while its stage lasts. Name only what it takes: every figure left out takes nothing.</summary>
public class Effect_HullFault : VehicleSystemEffect
{
    public int rungsLost;
    public bool mastsDown;
    public float ears = 1f;
    public float plant = 1f;
    public float airServesFewer;
    public float louderDecibels;
    public float coolingLostWatts;
    /// <summary>For a stage that has failed, drawn as such; left out, it is a warning, which the attention alert says while it lasts.</summary>
    public bool severe;

    public override bool Severe => severe;
    public override HullFaults? Fault => new HullFaults(rungsLost, mastsDown, ears, plant, airServesFewer, louderDecibels, coolingLostWatts);
}
