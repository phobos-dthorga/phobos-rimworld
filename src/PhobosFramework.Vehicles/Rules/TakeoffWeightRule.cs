namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// The heaviest an aircraft is built to be: what its hover, its cruising height and the load on its hook are judged against (Framework 0.995.0;
/// docs/development/vehicle-real-figures-design.md, "Helicopters at their real weights"). A published maximum take-off weight counts everything
/// aboard. Without one it is worked out from what the design can carry: before 0.995.0 that left out the crew and the rounds in the guns, which
/// the weight now did count, so a gunship was overweight by being armed. Game-free and tested.
/// </summary>
public static class TakeoffWeightRule
{
    /// <summary>
    /// The heaviest, kilograms: <paramref name="given"/> where it is a real figure (above 0; NaN for none), else the empty mass, full cargo, fitted
    /// kits, full fuel, every seat taken and full guns together. A kit's weight is taken off the cargo room by whoever fits it, so it is added back.
    /// </summary>
    public static double Heaviest(double given, double empty, double cargo, double kits, double fuel, double people, double rounds) =>
        given > 0 ? given : empty + cargo + kits + fuel + people + rounds;

    /// <summary>What a gun's rounds weigh, kilograms: so many goods to a round, each weighing what its own item does.</summary>
    public static double RoundsKg(int rounds, double kgPerGood, double goodsPerRound) =>
        rounds <= 0 ? 0 : rounds * System.Math.Max(0, kgPerGood) * System.Math.Max(LeastGoodsPerRound, goodsPerRound);

    /// <summary>The least of a good one round may stand for: a gun whose figure is left at nothing still weighs its rounds.</summary>
    public const double LeastGoodsPerRound = 0.01;
}
