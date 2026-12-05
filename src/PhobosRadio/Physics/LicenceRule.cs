namespace Phobos.Radio.Physics;

/// <summary>
/// Who carries a radio licence (Radio 0.228.0; docs/development/identity-cards.md, ID13), game-free. The colony's own earn theirs by hours on the
/// air; a stranger has one or not by their people's tech level and a chance seeded by their ID number, so the same person always has the same
/// answer and nothing needs saving. Every figure is the agent's, for the owner to revise.
/// </summary>
public static class LicenceRule
{
    /// <summary>
    /// The share of a people's folk who hold a licence, by tech level as the game numbers them (Neolithic 2, Medieval 3, Industrial 4, Spacer 5,
    /// Ultra 6, Archotech 7): none before industry, a quarter of an industrial people, more where radios are everywhere (agent's figures).
    /// </summary>
    public static float StrangerShare(int techLevel) => techLevel switch
    {
        <= 3 => 0f,
        4 => 0.25f,
        5 => 0.35f,
        _ => 0.4f,
    };

    /// <summary>Whether a stranger of this ID number and tech level holds a licence: the same answer each time it is asked.</summary>
    public static bool StrangerHolds(int id, int techLevel)
    {
        float share = StrangerShare(techLevel);
        return share > 0f && Roll(id) < share;
    }

    /// <summary>A number from 0 to just under 1, the same for the same ID (murmur3's finaliser, as the QSL rules use).</summary>
    public static float Roll(int id)
    {
        uint x = (uint)id ^ 0x9E3779B9u;
        x ^= x >> 16;
        x *= 0x85EBCA6Bu;
        x ^= x >> 13;
        x *= 0xC2B2AE35u;
        x ^= x >> 16;
        return x % 10000 / 10000f;
    }
}
