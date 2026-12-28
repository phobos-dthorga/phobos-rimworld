namespace Phobos.Radio.Physics;

/// <summary>How a town is doing, for what a stranger there could truly have (Radio 0.582.0, RW35).</summary>
public enum TownTimes
{
    Any,
    /// <summary>Doing better than usual.</summary>
    Good,
    /// <summary>Not in hard times.</summary>
    NotHard,
    /// <summary>Doing badly, besieged, or hit not long ago.</summary>
    Hard,
}

/// <summary>What is true of a town when a stranger hands a letter in there: its size (0 a village to 3 a city), its times, how far it is from the home written to, and how good its doctor is.</summary>
public readonly record struct TownFacts(int Size, bool Good, bool Hard, double Tiles, int Doctor);

/// <summary>
/// Whether a stranger's letter is true (Radio 0.582.0; docs/development/research-letters-and-payback.md, RW35; the owner, card 4, 29 Dec 2026: "From who really wrote"). Each letter says which kinds of town
/// have what it promises; whoever writes from one of those tells the truth, and whoever writes from anywhere else does not. The postmark names the town, so a careful reader can tell. Game-free, no dice.
/// </summary>
public static class StrangerRule
{
    /// <summary>Whether a town is of one kind that has it: every condition holds.</summary>
    /// <param name="withinTiles">How near it must be; nought for any distance.</param>
    /// <param name="doctor">How good its doctor must be at least; nought for no matter.</param>
    public static bool Is(TownFacts town, int leastSize, int mostSize, TownTimes times, float withinTiles, int doctor) =>
        town.Size >= leastSize && town.Size <= mostSize && (withinTiles <= 0f || town.Tiles <= withinTiles) && town.Doctor >= doctor
        && times switch { TownTimes.Good => town.Good && !town.Hard, TownTimes.NotHard => !town.Hard, TownTimes.Hard => town.Hard, _ => true };
}
