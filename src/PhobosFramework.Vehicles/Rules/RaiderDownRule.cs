namespace Phobos.Framework.Rules;

/// <summary>What becomes of a raiders' aircraft that has come down over a map.</summary>
public enum RaiderDown
{
    /// <summary>Nothing is left of it.</summary>
    Lost,
    /// <summary>A hull to take apart, never to fly again.</summary>
    Hull,
    /// <summary>It stands where it stopped, badly hurt, for whoever claims it.</summary>
    Prize,
}

/// <summary>Why, for the words and the evidence.</summary>
public enum RaiderDownWhy
{
    /// <summary>It hit something too hard, or stopped where nothing can stand.</summary>
    Smashed,
    /// <summary>Its fuel caught, and it burnt out.</summary>
    Burning,
    /// <summary>Too little of it holds together to fly again.</summary>
    Broken,
    /// <summary>Some of its people could still use their hands, and wrecked it.</summary>
    TheirPeople,
    /// <summary>Its owners are no enemies of ours: they gave it up, and it is not ours to take.</summary>
    Friends,
    /// <summary>It stopped whole, with nobody fit to wreck it.</summary>
    Nobody,
}

/// <summary>
/// What a raiders' aircraft that has come down leaves (D'thorga Framework 0.947.0; docs/development/aircraft-attack-runs.md, AR47; owner, 28 Dec 2026,
/// by card: "A mix of all three depending on circumstances? Chance only comes into it as a last choice"). What happened to it decides, so no chance is
/// needed. Asked in the order things happen: the ground, the fire, what is left of it, and then its people. Game-free.
/// </summary>
public static class RaiderDownRule
{
    /// <param name="rests">It came to rest where it can stand, and hit nothing too hard on the way.</param>
    /// <param name="burning">Fuel from its broken tanks has caught, or it was on fire already.</param>
    /// <param name="holdsTogether">Its airframe and its controls are still enough to fly by, once mended.</param>
    /// <param name="hostile">Its owners are our enemies.</param>
    /// <param name="fitToWreckIt">How many of its own people, aboard or close by, are awake and can use their hands.</param>
    public static (RaiderDown Fate, RaiderDownWhy Why) For(bool rests, bool burning, bool holdsTogether, bool hostile, int fitToWreckIt)
    {
        if (!rests) return (RaiderDown.Lost, RaiderDownWhy.Smashed);
        if (burning) return (RaiderDown.Hull, RaiderDownWhy.Burning);
        if (!holdsTogether) return (RaiderDown.Hull, RaiderDownWhy.Broken);
        if (!hostile) return (RaiderDown.Hull, RaiderDownWhy.Friends);
        if (fitToWreckIt > 0) return (RaiderDown.Hull, RaiderDownWhy.TheirPeople);
        return (RaiderDown.Prize, RaiderDownWhy.Nobody);
    }
}
