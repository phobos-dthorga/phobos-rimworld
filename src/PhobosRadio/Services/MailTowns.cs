using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the colony remembers of the places it writes to (Radio 0.219.0; docs/development/radio-mail.md, "Lists that can be searched, ordered and filtered"): which it
/// has marked with a star, and when it last wrote to each. Kept by a place's own number, so nothing here holds a place that is gone. For the list of towns in the
/// mail window: a world with hundreds of towns is gone through by the few that matter. Nothing here runs on a tick.
/// </summary>
public static class MailTowns
{
    static HashSet<int> starred = new();
    static Dictionary<int, int> written = new();
    static List<int>? starredSaved;

    /// <summary>Goes up whenever a star or a date changes.</summary>
    public static int Version { get; private set; }

    public static void Clear()
    {
        starred = new HashSet<int>();
        written = new Dictionary<int, int>();
        Version++;
    }

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) starredSaved = new List<int>(starred);
        Scribe_Collections.Look(ref starredSaved, "PhobosRadioMailStarred", LookMode.Value);
        Scribe_Collections.Look(ref written, "PhobosRadioMailWrittenTo", LookMode.Value, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        starred = new HashSet<int>(starredSaved ?? new List<int>());
        starredSaved = null;
        written ??= new Dictionary<int, int>();
        Version++;
    }

    public static bool Starred(WorldObject place) => starred.Contains(place.ID);

    public static void SetStarred(WorldObject place, bool on)
    {
        if (on ? starred.Add(place.ID) : starred.Remove(place.ID)) Version++;
    }

    /// <summary>When the colony last sent something to a place, in game ticks; null for never, or before this was kept.</summary>
    public static int? WrittenAt(WorldObject place) => written.TryGetValue(place.ID, out int tick) ? tick : null;

    internal static void Wrote(WorldObject place)
    {
        written[place.ID] = Find.TickManager.TicksGame;
        Version++;
    }
}
