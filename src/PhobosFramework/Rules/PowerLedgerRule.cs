namespace Phobos.Framework.Rules;

/// <summary>
/// What one power net holds, summed once (Framework 0.722.0; docs/development/machine-systems.md, MS7): the power its sources give, what
/// its users draw, and its batteries' charge, in watts and watt-days as the game counts them.
/// </summary>
public readonly record struct PowerNetSums(double Supply, double Draw, double Stored, double StoredMax, int Batteries)
{
    /// <summary>The batteries' charge as a share of what they hold, or null with none.</summary>
    public double? BatteryShare => Batteries > 0 && StoredMax > 0 ? Stored / StoredMax : null;

    /// <summary>Whether the batteries could take more charge: there are some, and they are not full.</summary>
    public bool BatteriesHaveRoom => Batteries > 0 && StoredMax > 0 && Stored < StoredMax * PowerLedgerRule.FullShare;
}

/// <summary>
/// The power-net ledger's arithmetic, game-free (Framework 0.722.0; docs/development/machine-systems.md, MS7): one sum a net, read by
/// every machine on it, so a generator, a battery bank and a machine that sheds before flat read the same figures.
/// </summary>
public static class PowerLedgerRule
{
    /// <summary>The share of their charge from which batteries count as full and take no more (authored: rounding in the game's own
    /// charging leaves a full bank a hair short).</summary>
    public const double FullShare = 0.999;

    /// <summary>
    /// The share of a net's supply that is used, 0 to 1: everything while its batteries are taking charge (the game puts all surplus into
    /// them), else what its users draw over what its sources give. Each source on the net is taken to carry that same share of its own
    /// output [A: the game shares a net's load among its sources by nothing; an even share is the plainest].
    /// </summary>
    public static double LoadShare(PowerNetSums sums)
    {
        if (!(sums.Supply > 0)) return 0;
        if (sums.BatteriesHaveRoom && sums.Supply > sums.Draw) return 1;
        double share = sums.Draw / sums.Supply;
        return share < 0 ? 0 : share > 1 ? 1 : share;
    }

    /// <summary>
    /// What a net's users want from one source after every other source on it (Framework 0.722.1): their draw less the supply the others
    /// give, that is, all the supply but <paramref name="ownOutput"/>, the source's own share of it. Never below nothing. A vehicle's
    /// generator set reads it, governed to give only what is wanted.
    /// </summary>
    public static double NeedFromOthers(PowerNetSums sums, double ownOutput)
    {
        double others = sums.Supply - (ownOutput > 0 ? ownOutput : 0);
        double need = sums.Draw - (others > 0 ? others : 0);
        return need > 0 ? need : 0;
    }
}
