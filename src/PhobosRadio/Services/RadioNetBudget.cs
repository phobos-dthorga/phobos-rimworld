using System;
using System.Diagnostics.Metrics;
using System.Threading;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The radio net's time for links that can wait, shared by every map (fault-read 16 Dec 2026, F1). Until then each map's net spent up to
/// <see cref="RadioRulesDef.netBudgetMsPerTick"/> every tick, and since almost every link was queued every round, it spent all of it: the budget had
/// become the cost. Now every map draws on one pool, filled by <see cref="RadioRulesDef.netBudgetMsPerSecond"/> a game second and holding at most
/// the old figure a tick (<see cref="SpendingPool"/>).
/// <para>For recordings, it counts on D'thorga's meter (<c>DThorga.RimWorld</c>, which dotnet-counters reads beside the Framework's figures):
/// <c>radio.net.rounds</c>, the nets' rounds; <c>radio.net.waiting</c>, the links still queued as each round closed, summed, so its rate over the
/// rounds' rate is the queue a round leaves; <c>radio.net.worked</c>, the queued links worked out; and <c>radio.net.us</c>, the time spent on them
/// in microseconds. Cost: a few additions a round, and nothing at all unless a tool listens.</para>
/// </summary>
public static class RadioNetBudget
{
    static readonly SpendingPool pool = new();
    static Meter? meter;
    static bool tried;
    static long rounds, waiting, worked, microseconds;

    /// <summary>What a map's net may spend on queued links this tick, in milliseconds; 0 or less while the pool is empty.</summary>
    public static double Allowance(RadioRulesDef rules) =>
        pool.Fill(Find.TickManager.TicksGame, rules.netBudgetMsPerSecond, rules.netBudgetMsPerTick);

    /// <summary>What working links out cost, taken from the pool, and counted.</summary>
    public static void Spent(double ms, int links, RadioRulesDef rules)
    {
        pool.Spend(ms, rules.netBudgetMsPerSecond);
        if (links <= 0) return;
        Start();
        Interlocked.Add(ref worked, links);
        Interlocked.Add(ref microseconds, (long)(ms * 1000.0));
    }

    /// <summary>A net's round has closed with this many links still waiting to be worked out.</summary>
    public static void RoundClosed(int stillWaiting)
    {
        Start();
        Interlocked.Increment(ref rounds);
        if (stillWaiting > 0) Interlocked.Add(ref waiting, stillWaiting);
    }

    /// <summary>Opens the meter, once; a runtime without one leaves a single warning and nothing else.</summary>
    static void Start()
    {
        if (tried) return;
        tried = true;
        try
        {
            meter = new Meter(Phobos.Framework.Debug.GameMeter.MeterName);
            meter.CreateObservableCounter("radio.net.rounds", static () => Volatile.Read(ref rounds), "{round}", "Radio net rounds, every map");
            meter.CreateObservableCounter("radio.net.waiting", static () => Volatile.Read(ref waiting), "{link}", "Links still queued as each radio net round closed");
            meter.CreateObservableCounter("radio.net.worked", static () => Volatile.Read(ref worked), "{link}", "Queued radio links worked out");
            meter.CreateObservableCounter("radio.net.us", static () => Volatile.Read(ref microseconds), "us", "Time spent working queued radio links out");
        }
        catch (Exception error)
        {
            meter = null;
            Log.Warning("[PhobosRadio] The radio net's figures for outside tools could not be published: " + error.Message);
        }
    }
}
