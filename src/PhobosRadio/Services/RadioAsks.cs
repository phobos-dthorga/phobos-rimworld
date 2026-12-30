using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

// Who asks the colony for something, and when (Radio 0.614.0; docs/development/world/storyteller-timers.md, ST12 to ST17, slice st-s1; the
// owner's rule in src/AGENTS.md: when something of ours happens is the storyteller's). Until then each of these rolled its own chance every
// game hour. Each is now an ordinary small event any storyteller may pick for a home, and can fire only while somebody truly could ask. How
// often each comes is its Def's chance (Defs/Radio/Asks.xml; the owner's card of 30 Dec 2026: "A fair share").

/// <summary>
/// Somebody asks the colony for something: what each such event says is only whether they could, and their asking.
/// <para>Cost: nothing until a storyteller picks among its small events; then each kind's <see cref="Could"/>, once.</para>
/// </summary>
public abstract class IncidentWorker_PhobosAsk : IncidentWorker
{
    /// <summary>Whether somebody could ask this home now, with the player's settings as they are.</summary>
    protected abstract bool Could(Map home);

    /// <summary>They ask. False when nobody could after all. A call nobody at home heard was still made, and is the event.</summary>
    protected abstract bool Asks(Map home);

    protected sealed override bool CanFireNowSub(IncidentParms parms) => parms.target is Map { IsPlayerHome: true } home && Could(home);

    protected sealed override bool TryExecuteWorker(IncidentParms parms)
    {
        if (parms.target is not Map home || !Asks(home)) return false;
        if (Seen.Wants("radio.ask-picked", null, def.defName)) Seen.Note("radio.ask-picked", null, def.label, def.defName);
        return true;
    }
}

/// <summary>A friendly town out of the radio's reach sends a runner for a colonist's skill (RN46; <see cref="RadioRunners"/>).</summary>
public sealed class IncidentWorker_PhobosRunnerAsks : IncidentWorker_PhobosAsk
{
    protected override bool Could(Map home) => RadioNeighbours.On && RadioRunners.CouldSend(home) != null;
    protected override bool Asks(Map home) => RadioRunners.Send(home);
}

/// <summary>A neighbour asks by radio for the colony's best doctor or mechanic for an hour (<see cref="RadioNeighbours"/>).</summary>
public sealed class IncidentWorker_PhobosNeighbourAsks : IncidentWorker_PhobosAsk
{
    protected override bool Could(Map home) => RadioNeighbours.On && RadioNeighbours.CouldAsk(home);
    protected override bool Asks(Map home) => RadioNeighbours.AskHome(home);
}

/// <summary>A neighbour asks the colony's station to pass a message on to another it cannot reach (RN25; <see cref="RadioRegionalNet"/>).</summary>
public sealed class IncidentWorker_PhobosPassTrafficOn : IncidentWorker_PhobosAsk
{
    protected override bool Could(Map home) => RadioNeighbours.On && RadioRegionalNet.CouldAsk(home);
    protected override bool Asks(Map home) => RadioRegionalNet.AskHome(home);
}

/// <summary>A town far across the planet calls by HF (HP3; <see cref="RadioFarCalls"/>). The player's setting is a share of its chance.</summary>
public sealed class IncidentWorker_PhobosFarCall : IncidentWorker_PhobosAsk
{
    public override float ChanceFactorNow(IIncidentTarget target) => RadioFarCalls.Share;
    protected override bool Could(Map home) => RadioFarCalls.Share > 0f && RadioFarCalls.CouldCall(home);
    protected override bool Asks(Map home) => RadioFarCalls.Call(home);
}

/// <summary>A friendly faction asks for some hours of a telescope (HT17; <see cref="TelescopeGuests"/>).</summary>
public sealed class IncidentWorker_PhobosTelescopeTimeAsked : IncidentWorker_PhobosAsk
{
    protected override bool Could(Map home) => TelescopeGuests.CouldAsk;
    protected override bool Asks(Map home) => TelescopeGuests.Ask();
}
