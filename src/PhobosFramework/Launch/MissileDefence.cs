using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>A hostile missile flying at the player's side, as a source reports it (Framework 0.747.0, TB21).</summary>
public sealed class IncomingMissile
{
    /// <summary>What the radar knows it by: the world object itself.</summary>
    public object Key = null!;
    public PlanetTile Target = PlanetTile.Invalid;
    public int ArrivesTick;
    /// <summary>Stops it at the given tick, by the named battery; it then never arrives.</summary>
    public Action<int, string> Stop = null!;
}

/// <summary>Another mod's missiles in flight, for our defence to meet (TB25: InterRim Ballistic Missile's, from the Radio Framework's tie-in,
/// Signals and Society 0.515.0). A source lists only warheads flying at the colony's side and not yet stopped; one it has been told to stop
/// must leave its list, or the next look would send more at it.</summary>
public interface IIncomingMissileSource
{
    /// <summary>Whether any could be in the air now: a cheap check, asked before <see cref="Collect"/>.</summary>
    bool Any { get; }
    void Collect(List<IncomingMissile> into);
}

/// <summary>
/// A missile defence of ours (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB20 to TB24; the hub's SB62). Every interceptor
/// bay on a map stands ready by itself; once a tick a map at most, while a hostile missile is in the air, the map's ready bays look at what
/// flies at the colony's side. A warhead is engaged only when the map's radar holds it (<see cref="Holds"/>, filled by the Radio Framework: with
/// nothing filling it, no warhead is ever held), it comes down within an interceptor's reach, and more of its flight is left than the
/// interceptor's fly-out, by <see cref="MissileDefenceRule"/>. Two are sent where two are ready, and it is stopped when they meet it. No dice.
/// <para>Cost: nothing while no hostile missile flies (the bays' rare tick asks a short list and stops). While one flies, every 250 ticks a map: its
/// ready bays (a short list kept as they spawn), each source's list, and one radar look per warhead.</para>
/// </summary>
public static class MissileDefence
{
    /// <summary>Whether this map's radar holds this missile now. Filled by the Radio Framework; null: nothing is held, and no battery fires.</summary>
    public static Func<Map, object, bool>? Holds;

    /// <summary>The name of a radar that gives this map its picture now, or null while none does (Framework 0.850.0; LC23d in
    /// docs/development/launch-control.md). Filled by the Radio Framework beside <see cref="Holds"/>; null: nobody says, and only that is known.</summary>
    public static Func<Map, string?>? RadarOn;

    static readonly List<IIncomingMissileSource> sources = new() { new OurMissiles() };
    static readonly Dictionary<Map, List<CompPhobosLaunchBay>> bays = new();
    static readonly Dictionary<Map, int> looked = new();
    static readonly List<IncomingMissile> incoming = new();

    public static void Register(IIncomingMissileSource source)
    {
        if (!sources.Contains(source)) sources.Add(source);
    }

    internal static void Add(CompPhobosLaunchBay bay, Map map)
    {
        // Maps of an earlier game, or since removed, are let go here: a bay spawning is rare.
        foreach (Map gone in bays.Keys.Where(static one => !Find.Maps.Contains(one)).ToList())
        {
            bays.Remove(gone);
            looked.Remove(gone);
        }
        if (!bays.TryGetValue(map, out List<CompPhobosLaunchBay>? list)) bays[map] = list = new List<CompPhobosLaunchBay>();
        if (!list.Contains(bay)) list.Add(bay);
    }

    internal static void Remove(CompPhobosLaunchBay bay, Map map)
    {
        if (bays.TryGetValue(map, out List<CompPhobosLaunchBay>? list)) list.Remove(bay);
    }

    /// <summary>Whether any hostile missile could be in the air now.</summary>
    public static bool AnyInAir
    {
        get
        {
            for (int i = 0; i < sources.Count; i++)
                if (sources[i].Any) return true;
            return false;
        }
    }

    /// <summary>The map's ready bays look at what flies at the colony's side, at most once a tick.</summary>
    public static void Look(Map map)
    {
        int now = Find.TickManager.TicksGame;
        if (looked.TryGetValue(map, out int last) && last == now) return;
        looked[map] = now;
        if (!bays.TryGetValue(map, out List<CompPhobosLaunchBay>? all)) return;
        all.RemoveAll(static bay => bay.parent.Destroyed || !bay.parent.Spawned);
        List<CompPhobosLaunchBay> ready = all.Where(static bay => bay.ReadyToIntercept).ToList();
        if (ready.Count == 0) return;
        incoming.Clear();
        foreach (IIncomingMissileSource source in sources)
        {
            if (!source.Any) continue;
            try
            {
                source.Collect(incoming);
            }
            catch (Exception error)
            {
                FrameworkMod.Logger.WarnOnce($"A source of incoming missiles ({source.GetType().Name}) failed: {error.Message}");
            }
        }
        foreach (IncomingMissile missile in incoming.OrderBy(static one => one.ArrivesTick))
        {
            if (ready.Count == 0) break;
            if (Holds == null || !Holds(map, missile.Key)) continue;
            double km = WorldScaleRule.Kilometres(WorldPlaces.TilesApart(map.Tile, missile.Target));
            int left = missile.ArrivesTick - now;
            List<CompPhobosLaunchBay> able = ready.Where(bay => MissileDefenceRule.Answer(km, bay.Figures!.reachKm, left, bay.Figures!.flyoutTicks, 1)
                == DefenceAnswer.Engage).ToList();
            int sent = MissileDefenceRule.Sent(able.Count);
            if (sent == 0) continue;
            int meets = 0;
            var names = new List<string>();
            for (int i = 0; i < sent; i++)
            {
                CompPhobosLaunchBay bay = able[i];
                bay.FireInterceptor();
                ready.Remove(bay);
                meets = Math.Max(meets, (int)MissileDefenceRule.Meets(now, bay.Figures!.flyoutTicks, missile.ArrivesTick));
                names.Add(bay.parent.LabelShort);
            }
            string by = map.Parent?.LabelCap ?? names[0];
            missile.Stop(meets, by);
            Messages.Message("PhobosMissile_Engaged".Translate(sent.Named("COUNT"), by.Named("PLACE")), new LookTargets(able.Take(sent).Select(static bay => bay.parent)),
                MessageTypeDefOf.NeutralEvent, historical: false);
            FrameworkMod.Logger.Info($"{sent} interceptor{(sent == 1 ? "" : "s")} from {by} sent at a missile {km:0} km off, {left} ticks before it arrives.");
            if (Seen.Wants("framework.missile-engaged", null, sent.ToString()))
                Seen.Note("framework.missile-engaged", null, by, sent.ToString(),
                    new[] { new KeyValuePair<string, double>("sent", sent), new KeyValuePair<string, double>("ticksLeft", left) });
        }
    }

    /// <summary>The letter for a missile a defence stopped (Framework 0.759.0): one for every source, ours and another mod's, so a stopped
    /// warhead reads the same whoever made it. <paramref name="theirs"/>: it was hostile to the player, so its stopping is good news.</summary>
    public static void TellStopped(string place, string by, GlobalTargetInfo at, bool theirs)
    {
        Find.LetterStack.ReceiveLetter(
            "PhobosMissile_StoppedLabel".Translate(),
            (theirs ? "PhobosMissile_StoppedTheirs" : "PhobosMissile_StoppedOurs").Translate(place.Named("PLACE"), by.Named("BY")),
            theirs ? LetterDefOf.PositiveEvent : LetterDefOf.NegativeEvent, at);
        FrameworkMod.Logger.Info($"A missile bound for {place} was stopped by {by}.");
    }

    /// <summary>Why no interceptor of this map could fire now, whatever flew at it, for its inspect line and its lamp: no radar gives the map its picture.
    /// Null while one does.</summary>
    public static string? Waiting(Map? map) => Holds == null || map != null && RadarOn != null && RadarOn(map) == null ? "PhobosMissile_NoRadar".Translate().Resolve() : null;

    /// <summary>Our own missiles hostile to the player, flying.</summary>
    sealed class OurMissiles : IIncomingMissileSource
    {
        public bool Any
        {
            get
            {
                IReadOnlyList<WorldObject_PhobosMissile> all = WorldObject_PhobosMissile.InAir;
                for (int i = 0; i < all.Count; i++)
                    if (all[i].HostileToPlayer && !all[i].Stopped) return true;
                return false;
            }
        }

        public void Collect(List<IncomingMissile> into)
        {
            foreach (WorldObject_PhobosMissile missile in WorldObject_PhobosMissile.InAir)
            {
                if (!missile.HostileToPlayer || missile.Stopped) continue;
                WorldObject_PhobosMissile one = missile;
                into.Add(new IncomingMissile { Key = one, Target = one.To, ArrivesTick = one.Arrives, Stop = one.StopAt });
            }
        }
    }
}
