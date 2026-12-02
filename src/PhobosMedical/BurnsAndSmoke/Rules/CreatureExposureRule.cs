using System;

namespace Phobos.BurnsAndSmoke.Rules;

/// <summary>
/// What a fire's air and burns do to creatures that are not people (Medical 0.43.0; docs/development/fire-smoke-and-bad-air.md). Small animals
/// breathe faster for their size, so carbon monoxide reaches their blood sooner, which is why miners carried canaries. Insects carry no oxygen
/// in their blood, so carbon monoxide as such hardly touches them: smoke in their breathing holes and air with nothing left in it do. Game-free.
/// </summary>
public static class CreatureExposureRule
{
    /// <summary>How much faster than a person an animal of this body size (a person is 1) takes up a gas: the quarter-power scaling of breathing
    /// per body mass (Kleiber), held within the limits.</summary>
    public static float UptakeFactor(float bodySize, float least, float most)
    {
        if (bodySize <= 0f) return most;
        float factor = (float)Math.Pow(bodySize, -0.25);
        return factor < least ? least : factor > most ? most : factor;
    }

    /// <summary>The age in human years that the burn score reads: the same share of a person's life as this is of the animal's.</summary>
    public static float HumanYears(float ageYears, float lifeExpectancy, float humanLifeExpectancy) =>
        lifeExpectancy <= 0f ? ageYears : ageYears * humanLifeExpectancy / lifeExpectancy;

    /// <summary>What an insect breathes of a fire's air, 0 to 1: the worse of the smoke around it and the air used up, each past what it shrugs off.</summary>
    public static float InsectBreathed(float smoke, float smokeFloor, float spentAir, float spentAirFloor, float factor)
    {
        float worse = Math.Max(Past(smoke, smokeFloor), Past(spentAir, spentAirFloor));
        return worse * factor;
    }

    static float Past(float share, float floor)
    {
        if (share <= floor || floor >= 1f) return 0f;
        return share >= 1f ? 1f : (share - floor) / (1f - floor);
    }
}
