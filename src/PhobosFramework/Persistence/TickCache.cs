using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Persistence;

/// <summary>
/// Answers kept a while by game tick (Framework 0.399.0; the owner's card of 1 Dec 2026, "stale caches", after a sweep found about ten
/// hand-made caches, each resetting its own way). An answer is used only while it is younger than the cache's age and not from a later tick
/// than now, so loading an earlier save never hands back an answer from the later timeline. Every cache is emptied when a game starts or loads,
/// so nothing from one game reaches the next. Over its size it starts again, as the hand-made ones did. Never saved: derived state only.
/// <para>Cost: a dictionary lookup per ask; nothing per tick.</para>
/// </summary>
public sealed class TickCache<TKey, TValue> : TickCaches.IEmptied where TKey : notnull
{
    readonly Dictionary<TKey, (int Tick, TValue Value)> held = new();
    readonly int maxAgeTicks;
    readonly int maxCount;

    public TickCache(int maxAgeTicks, int maxCount = 256)
    {
        this.maxAgeTicks = maxAgeTicks;
        this.maxCount = maxCount;
        TickCaches.Register(this);
    }

    /// <summary>The kept answer while it is fresh (younger than <paramref name="maxAge"/>, or the cache's own age); false when there is none.</summary>
    public bool TryGet(TKey key, out TValue value, int? maxAge = null)
    {
        int now = Find.TickManager.TicksGame;
        if (held.TryGetValue(key, out var kept) && now >= kept.Tick && now - kept.Tick < (maxAge ?? maxAgeTicks))
        {
            value = kept.Value;
            return true;
        }
        value = default!;
        return false;
    }

    /// <summary>The kept answer while fresh, else one worked out now and kept.</summary>
    public TValue Get(TKey key, Func<TKey, TValue> workOut)
    {
        if (TryGet(key, out TValue value)) return value;
        value = workOut(key);
        Set(key, value);
        return value;
    }

    /// <summary>Keeps an answer as of now.</summary>
    public void Set(TKey key, TValue value)
    {
        if (held.Count > maxCount) held.Clear();
        held[key] = (Find.TickManager.TicksGame, value);
    }

    /// <summary>Every kept answer still fresh (younger than <paramref name="maxAge"/>, or the cache's own age): for a reader that looks over
    /// them all, such as who a vehicle's radio passes on now.</summary>
    public IEnumerable<KeyValuePair<TKey, TValue>> Fresh(int? maxAge = null)
    {
        int now = Find.TickManager.TicksGame;
        int age = maxAge ?? maxAgeTicks;
        foreach (var entry in held)
        {
            if (now >= entry.Value.Tick && now - entry.Value.Tick < age) yield return new KeyValuePair<TKey, TValue>(entry.Key, entry.Value.Value);
        }
    }

    public void Forget(TKey key) => held.Remove(key);

    public void Empty() => held.Clear();
}

/// <summary>Every <see cref="TickCache{TKey, TValue}"/>, emptied together when a game starts or loads.</summary>
public static class TickCaches
{
    public interface IEmptied
    {
        void Empty();
    }

    static readonly List<IEmptied> all = new();

    internal static void Register(IEmptied cache)
    {
        lock (all) all.Add(cache);
    }

    public static void EmptyAll()
    {
        lock (all) foreach (IEmptied cache in all) cache.Empty();
    }
}

/// <summary>Empties every tick cache as a game starts or loads (Framework 0.399.0).</summary>
public sealed class GameComponent_PhobosTickCaches : GameComponent
{
    public GameComponent_PhobosTickCaches(Game game) => TickCaches.EmptyAll();

    public override void StartedNewGame() => TickCaches.EmptyAll();

    public override void LoadedGame() => TickCaches.EmptyAll();
}
