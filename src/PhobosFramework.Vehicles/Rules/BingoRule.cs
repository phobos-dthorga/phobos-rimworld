namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// The one bingo-fuel rule (UA7, Framework 0.539.0; docs/development/autonomous-aircraft.md): the fuel an aircraft must have aboard for a
/// flight, as a margin over what Vehicle Framework says the distance burns, with tiles held in reserve and the number of legs. Gathers what
/// rounds, the way home and holding over a tile each kept by itself; every caller keeps its own figures. Game-free and tested.
/// </summary>
public readonly record struct BingoRule(double Margin, double ReserveTiles)
{
    /// <summary>A round's leg: exactly its fuel (the owner's answer on the Decisions page, 26 Nov 2026).</summary>
    public static readonly BingoRule Round = new(1.0, 0);

    /// <summary>The way home after a job on a tile: the airdrop's 15% in hand (authored, Framework 0.288.0).</summary>
    public static readonly BingoRule Return = new(1.15, 0);

    /// <summary>Holding over a tile: the way home's margin and a lap's two tiles over it, so it turns before the margin is gone (authored).</summary>
    public static readonly BingoRule Hold = new(1.15, 2);

    /// <summary>The distance whose fuel is asked of Vehicle Framework: the flight's tiles and the reserve.</summary>
    public double Tiles(double distance) => distance + ReserveTiles;

    /// <summary>The fuel needed aboard, given what <see cref="Tiles"/> burns, for <paramref name="legs"/> legs.</summary>
    public double Needed(double burn, int legs = 1) => burn * Margin * legs;

    /// <summary>Whether there is fuel aboard for it; an aircraft that burns nothing always has.</summary>
    public bool Enough(double aboard, double burn, int legs = 1) => burn <= 0 || aboard >= Needed(burn, legs);

    /// <summary>Whether it is time to turn for home: the fuel left is no more than the way back needs (a holding aircraft's look).</summary>
    public bool Bingo(double aboard, double burn) => aboard <= Needed(burn);
}
