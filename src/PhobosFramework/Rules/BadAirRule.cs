namespace Phobos.Framework.Rules;

/// <summary>
/// Whether the air of a place is bad enough to keep people out of it, and to send whoever is already there out (Framework 0.403.0;
/// docs/development/fire-smoke-and-bad-air.md). Shares are 0 to 1 of a full cell or room; the factors are what the person breathes of each
/// through what they wear. Leaving takes thicker air than staying out, so nobody goes in and out at the edge. Game-free.
/// </summary>
public static class BadAirRule
{
    /// <summary>Whether this much breathed smoke or carbon monoxide reaches its limit. A limit of 0 or less never counts.</summary>
    public static bool Reaches(float smoke, float smokeFactor, float smokeLimit, float carbonMonoxide, float carbonMonoxideFactor, float carbonMonoxideLimit) =>
        Reaches(smoke, smokeFactor, smokeLimit) || Reaches(carbonMonoxide, carbonMonoxideFactor, carbonMonoxideLimit);

    static bool Reaches(float share, float factor, float limit) => limit > 0f && share > 0f && factor > 0f && share * factor >= limit;
}
