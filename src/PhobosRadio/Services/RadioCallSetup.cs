using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a call to another faction takes before the other side answers (Radio 0.137.0; docs/development/radio-hf-planet.md): the beam antenna it goes
/// through turned to them at its rotator's pace, and a call by Morse keyed and copied by hand. One place, so a call from a desk
/// and one from a hand-held wait alike. Since Radio 0.177.0 a weak voice line takes a while too, as things are said again (<see cref="SpeechLines"/>). Nothing to wait for opens the call at once. Presentation asks <see cref="WaitTicks"/>; nothing is kept.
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
        int wait = WaitTicks(link, Find.TickManager.TicksGame);
        RadioOnAir.Hold(caller, link.Our, link.Band, wait + FactionCallOnTheGo.OnTheLineTicks + RadioCallsOnTheGo.LookTicks);
        if (wait <= 0) return;
        bool turning = beam != null && beam.TurnTicks() > 0;
        string text = turning
            ? "PhobosRadioCall_TurningBeam".Translate(caller.LabelShort.Named("PAWN"), beam!.parent.LabelShort.Named("ANTENNA"),
                link.Settlement.LabelCap.Named("SETTLEMENT"), wait.ToStringTicksToPeriod().Named("TIME")).Resolve()
            : (RadioMorse.IsMorse(link.Mode) ? "PhobosRadioCall_Keying" : "PhobosRadioSpeech_SayingAgain").Translate(caller.LabelShort.Named("PAWN"), link.Settlement.LabelCap.Named("SETTLEMENT"),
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

    /// <summary>How long until they answer, in ticks, for a call begun at <paramref name="begun"/>: the beam's turn, or the keying or the saying again, whichever is longer.</summary>
    public static int WaitTicks(FactionDoctorLink link, int begun)
    {
        int waited = Find.TickManager.TicksGame - begun;
        if (waited >= MostTicks) return 0;
        int keying = (RadioMorse.IsMorse(link.Mode) ? RadioRulesDef.Current.morseCallTicks : SpeechLines.RequestTicks(link)) - waited;
        return Mathf.Max(0, keying, link.Our?.Beam?.TurnTicks() ?? 0);
    }
}
