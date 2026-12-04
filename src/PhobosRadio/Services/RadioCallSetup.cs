using Phobos.Framework.Interface;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a caller waits for before the other side answers.</summary>
public enum CallStep { None, TurningBeam, Keying, SayingAgain }

/// <summary>A call's wait at one moment: what for, how long it has been, and about how long is left, in ticks (Radio 0.200.2).</summary>
public readonly record struct CallWait(FactionDoctorLink Link, CallStep Step, int Waited, int Left);

/// <summary>
/// What a call to another faction takes before the other side answers (Radio 0.137.0; docs/development/radio-hf-planet.md): the beam antenna it goes
/// through turned to them at its rotator's pace, and a call by Morse keyed and copied by hand. One place, so a call from a desk
/// and one from a hand-held wait alike. Since Radio 0.177.0 a weak voice line takes a while too, as things are said again (<see cref="SpeechLines"/>). Nothing to wait for opens the call at once. Presentation asks <see cref="WaitTicks"/>; nothing is kept.
/// Since Radio 0.200.2 <see cref="Now"/> also says what the wait is for, so the bar over the caller, their job's line, the message as the call begins and a
/// hand-held's button tell the same thing.
/// </summary>
public static class RadioCallSetup
{
    /// <summary>The longest a caller waits, whatever the beam does, in ticks (agent default): a beam that cannot turn does not hold them for ever.</summary>
    public const int MostTicks = 5000;

    /// <summary>The call begins: its beam starts to turn to them, and the player is told when that, Morse or a weak line takes a while.</summary>
    public static void Begin(Pawn caller, FactionDoctorLink link)
    {
        CompYagi? beam = link.Our?.Beam;
        beam?.CallTo(link.Settlement.Tile, RadioRulesDef.Current.callBeamTicks);
        CallWait now = Now(link, Find.TickManager.TicksGame);
        int wait = now.Left;
        RadioOnAir.Hold(caller, link.Our, link.Band, wait + FactionCallOnTheGo.OnTheLineTicks + RadioCallsOnTheGo.LookTicks);
        if (wait <= 0) return;
        bool turning = beam != null && beam.TurnTicks() > 0;
        string text = now.Step == CallStep.TurningBeam
            ? "PhobosRadioCall_TurningBeam".Translate(caller.LabelShort.Named("PAWN"), beam!.parent.LabelShort.Named("ANTENNA"),
                link.Settlement.LabelCap.Named("SETTLEMENT"), wait.ToStringTicksToPeriod().Named("TIME")).Resolve()
            : (now.Step == CallStep.Keying ? "PhobosRadioCall_Keying" : "PhobosRadioSpeech_SayingAgain").Translate(caller.LabelShort.Named("PAWN"), link.Settlement.LabelCap.Named("SETTLEMENT"),
                wait.ToStringTicksToPeriod().Named("TIME")).Resolve();
        Messages.Message(text, new LookTargets(caller), MessageTypeDefOf.SilentInput, historical: false);
        if (turning && Seen.Wants("radio.call-beam", beam!.parent)) Seen.Note("radio.call-beam", beam.parent, link.Settlement.LabelCap);
    }

    /// <summary>A call that came in is taken for this long (Radio 0.138.0): its antenna is theirs, and its beam turns to the caller.</summary>
    public static void Answer(Pawn taker, FactionDoctorLink link, int ticks)
    {
        link.Our?.Beam?.CallTo(link.Settlement.Tile, ticks);
        RadioOnAir.Hold(taker, link.Our, link.Band, ticks);
    }

    /// <summary>How long until they answer, in ticks, for a call begun at <paramref name="begun"/>.</summary>
    public static int WaitTicks(FactionDoctorLink link, int begun) => Now(link, begun).Left;

    /// <summary>What a call begun at <paramref name="begun"/> waits for now, and how long: the beam's turn, or the keying or the saying again, whichever is
    /// longer, and never past <see cref="MostTicks"/> in all.</summary>
    public static CallWait Now(FactionDoctorLink link, int begun)
    {
        int waited = Find.TickManager.TicksGame - begun;
        bool morse = RadioMorse.IsMorse(link.Mode);
        int talking = (morse ? RadioRulesDef.Current.morseCallTicks : SpeechLines.RequestTicks(link)) - waited;
        int turning = link.Our?.Beam?.TurnTicks() ?? 0;
        int left = Mathf.Min(Mathf.Max(talking, turning), MostTicks - waited);
        if (left <= 0) return new CallWait(link, CallStep.None, waited, 0);
        return new CallWait(link, turning > talking ? CallStep.TurningBeam : morse ? CallStep.Keying : CallStep.SayingAgain, waited, left);
    }

    /// <summary>What the caller is doing while they wait and how long is left, as a job's line; empty with nothing to wait for.</summary>
    public static string Line(CallWait now)
    {
        NamedArgument town = now.Link.Settlement.LabelCap.Named("SETTLEMENT");
        string? doing = now.Step switch
        {
            CallStep.TurningBeam => "PhobosRadioCall_DoingTurning".Translate((now.Link.Our?.Beam?.parent.LabelShort ?? "?").Named("ANTENNA"), town).Resolve(),
            CallStep.Keying => "PhobosRadioCall_DoingKeying".Translate(town).Resolve(),
            CallStep.SayingAgain => "PhobosRadioCall_DoingSayingAgain".Translate(town).Resolve(),
            _ => null,
        };
        return doing == null ? "" : JobWait.Line(doing, now.Left);
    }
}
