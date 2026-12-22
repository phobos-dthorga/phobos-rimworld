namespace Phobos.Radio.Physics;

/// <summary>What a listening post last made of a town's net (Radio 0.545.0).</summary>
public enum NetBusyness
{
    /// <summary>Nothing out of the ordinary heard.</summary>
    Usual,
    /// <summary>Far busier than usual: they gather.</summary>
    Busy,
    /// <summary>Quiet after being busy: ready, or given up.</summary>
    Lull,
}

/// <summary>
/// What a listening post has to tell of a plan (Radio 0.545.0; docs/development/rtg-carried.md, RC21; the owner's card rc-post-stages of 22 Dec 2026,
/// "Gathering, then the quiet after it"). A lull means something only to whoever heard the net busy before it.
/// </summary>
public static class ListeningPostRule
{
    /// <summary>What a post that makes the net out would tell that is new, or null for nothing: so a stage already told is never listened for again.</summary>
    public static NetBusyness? News(bool gathering, bool ready, NetBusyness told)
    {
        if (gathering) return told == NetBusyness.Busy ? null : NetBusyness.Busy;
        return ready && told == NetBusyness.Busy ? NetBusyness.Lull : null;
    }
}
