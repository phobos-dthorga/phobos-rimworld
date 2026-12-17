using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// When each of the colony's boats last heard home (Radio 0.508.0; docs/development/submarine-signals.md, VL16): the ELF line's heartbeat, or a VLF broadcast or letter,
/// by the hull that heard it. <b>Honest data, from what she really heard</b>: a boat deep below the bell, or out of reach, hears nothing and her silence grows. It is
/// what a sealed standing order (SB50, TB17) is opened by.
/// <para>Cost: one entry a hull, written when VLF traffic or the line is heard, and once a game hour a look at each of the player's caravans that says whether a
/// fitted receiver is listening (Radio 0.509.0: so a colony with no ELF line still starts a boat's silence). Saved, by the hull's id.</para>
/// </summary>
public sealed class GameComponent_PhobosHomeHeard : GameComponent
{
    Dictionary<int, int> lastHeard = new();
    Dictionary<int, int> firstListened = new();
    /// <summary>The next game hour to note who listens; not saved, worked out again after a load.</summary>
    int nextHour;

    public GameComponent_PhobosHomeHeard(Game game) { }

    public static GameComponent_PhobosHomeHeard? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosHomeHeard>();

    /// <summary>These hulls heard home now.</summary>
    public void Heard(IEnumerable<Thing> hulls)
    {
        int now = Find.TickManager.TicksGame;
        foreach (Thing hull in hulls) lastHeard[hull.thingIDNumber] = now;
    }

    /// <summary>These hulls are listening now, heard or not: the first time counts as where their silence starts.</summary>
    public void Listening(IEnumerable<Thing> hulls)
    {
        int now = Find.TickManager.TicksGame;
        foreach (Thing hull in hulls)
            if (!firstListened.ContainsKey(hull.thingIDNumber)) firstListened[hull.thingIDNumber] = now;
    }

    /// <summary>Once a game hour, every hull with a receiver fitted that is listening counts as listening, whether or not anything is sent: "no word by radio"
    /// holds for a colony with VLF alone, or nothing on the air at all.</summary>
    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now < nextHour) return;
        nextHour = now + GenDate.TicksPerHour;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled && VlfEars.Of(caravan) is { Receiver: true, Hulls: { Count: > 0 } hulls }) Listening(hulls);
    }

    /// <summary>The game tick a hull last heard home, or -1 for never.</summary>
    public int LastHeardTick(Thing hull) => lastHeard.TryGetValue(hull.thingIDNumber, out int tick) ? tick : -1;

    /// <summary>The game tick a hull began listening, or -1 for never.</summary>
    public int ListeningSinceTick(Thing hull) => firstListened.TryGetValue(hull.thingIDNumber, out int tick) ? tick : -1;

    /// <summary>Whether a hull has heard nothing from home for <paramref name="hours"/> game hours since it began listening; false for one that never listened.</summary>
    public bool Silent(Thing hull, double hours)
    {
        int since = ListeningSinceTick(hull);
        return since >= 0 && Physics.ElfRule.Silent(LastHeardTick(hull), since, Find.TickManager.TicksGame, hours, GenDate.TicksPerHour);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref lastHeard, "PhobosHomeHeard_Last", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref firstListened, "PhobosHomeHeard_Since", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            lastHeard ??= new Dictionary<int, int>();
            firstListened ??= new Dictionary<int, int>();
        }
    }
}
