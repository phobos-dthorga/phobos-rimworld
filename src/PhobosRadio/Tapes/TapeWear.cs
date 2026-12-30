using System.Collections.Generic;
using Phobos.Framework.Identity;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Tapes;

/// <summary>
/// How worn each recording is, and who has heard it (Framework 0.466.0; docs/development/radio-care-mail.md, CL21). Kept by the recording's key and never on the tape, so every copy shares
/// the wear and a copy cannot be played as if new. Saved with the game.
/// <para>Cost: nothing until a tape is played or its freshness is shown.</para>
/// </summary>
public static class TapeWear
{
    static GameComponent_PhobosTapes? Kept => RememberedPart.Of<GameComponent_PhobosTapes>(Current.Game);

    /// <summary>How stale a recording is now, 0 for fresh.</summary>
    public static float Stale(string key) => Kept is { } kept && kept.wear.TryGetValue(key, out TapeWearEntry? entry)
        ? TapeWearRule.StaleNow(entry.stale, (GenTicks.TicksAbs - entry.at) / (float)GenDate.TicksPerDay) : 0f;

    /// <summary>What a playing of it is worth now: 1 for fresh, never under a fifth.</summary>
    public static float Worth(string key) => TapeWearRule.Worth(Stale(key));

    /// <summary>Whether this person has heard this recording before.</summary>
    public static bool HeardBy(string key, Pawn listener) => Kept?.heard.Contains(Persons.TextOf(listener) + "|" + key) == true;

    /// <summary>It has been played through to somebody.</summary>
    public static void Played(string key, Pawn listener)
    {
        if (Kept is not { } kept || key.Length == 0) return;
        kept.wear[key] = new TapeWearEntry { stale = TapeWearRule.AfterPlay(Stale(key)), at = GenTicks.TicksAbs };
        kept.heard.Add(Persons.TextOf(listener) + "|" + key);
    }

    /// <summary>For testing: every recording as if it had rested this many days longer (a minus makes them staler).</summary>
    public static int Age(float days)
    {
        if (Kept is not { } kept) return 0;
        foreach (TapeWearEntry entry in kept.wear.Values) entry.at -= (long)(days * GenDate.TicksPerDay);
        return kept.wear.Count;
    }
}

/// <summary>One recording's wear: how stale it was when last played, and when that was, as a tick since the world began.</summary>
public sealed class TapeWearEntry : IExposable
{
    public float stale;
    public long at;

    public void ExposeData()
    {
        Scribe_Values.Look(ref stale, "PhobosTape_Stale");
        Scribe_Values.Look(ref at, "PhobosTape_At");
    }
}

/// <summary>The wear of every recording and who has heard which, with the game. Nothing here runs on a tick.</summary>
public sealed class GameComponent_PhobosTapes : GameComponent
{
    internal Dictionary<string, TapeWearEntry> wear = new();
    internal HashSet<string> heard = new();
    bool storageTaught;

    public GameComponent_PhobosTapes(Game game) { }

    /// <summary>
    /// Storage set up before tapes existed leaves them out, so nobody would shelve one: once a game, whatever takes all three of the game's plain books takes tapes and wallets too. The
    /// player's own changes after that stand. Reading policies are never taught: nobody reads a tape.
    /// </summary>
    public override void FinalizeInit()
    {
        if (storageTaught) return;
        storageTaught = true;
        foreach (Map map in Find.Maps)
            foreach (IHaulDestination place in map.haulDestinationManager.AllHaulDestinationsListForReading)
            {
                if (place.GetStoreSettings()?.filter is not { } allows || !allows.Allows(ThingDefOf.TextBook) || !allows.Allows(ThingDefOf.Schematic) || !allows.Allows(ThingDefOf.Novel)) continue;
                foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                    if (def.thingClass != null && typeof(IPhobosNotRead).IsAssignableFrom(def.thingClass)) allows.SetAllow(def, true);
            }
    }

    public override void ExposeData()
    {
        // A recording rested until it is fresh again needs no entry.
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            var fresh = new List<string>();
            foreach (KeyValuePair<string, TapeWearEntry> each in wear)
                if (TapeWearRule.StaleNow(each.Value.stale, (GenTicks.TicksAbs - each.Value.at) / (float)GenDate.TicksPerDay) < 0.005f) fresh.Add(each.Key);
            foreach (string key in fresh) wear.Remove(key);
        }
        Scribe_Collections.Look(ref wear, "PhobosTapes_Wear", LookMode.Value, LookMode.Deep);
        Scribe_Collections.Look(ref heard, "PhobosTapes_Heard", LookMode.Value);
        Scribe_Values.Look(ref storageTaught, "PhobosTapes_StorageTaught");
        wear ??= new Dictionary<string, TapeWearEntry>();
        heard ??= new HashSet<string>();
    }
}
