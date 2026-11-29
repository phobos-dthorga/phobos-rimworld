using System.Linq;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

// Breaks on the air (life on the air, slice 4, Radio 0.80.0; docs/development/radio-life-on-the-air.md, RN13): two of the game's own minor
// breaks, open only to a colonist with a hand-held in touch. Each starts the break's own mental state (a sad wander) as the game does, then
// adds what was said on the air. Cost: only when the game picks a break.

/// <summary>A minor break that happens on the radio: only for a colonist able to talk, on a hand-held in touch, with colonists talking on
/// the radio by themselves allowed.</summary>
public abstract class MentalBreakWorker_PhobosOnAir : MentalBreakWorker
{
    public override bool BreakCanOccur(Pawn pawn) =>
        RadioAir.Live && pawn.IsColonist && pawn.Spawned && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Talking) && RadioAdvice.InTouch(pawn)
        && base.BreakCanOccur(pawn);

    public override bool TryStart(Pawn pawn, string reason, bool causedByMood)
    {
        if (!base.TryStart(pawn, reason, causedByMood)) return false;
        OnAir(pawn);
        return true;
    }

    protected abstract void OnAir(Pawn pawn);
}

/// <summary>A rant on the open channel: everyone else in touch on the map hears it, and minds.</summary>
public class MentalBreakWorker_PhobosRantOnAir : MentalBreakWorker_PhobosOnAir
{
    protected override void OnAir(Pawn pawn)
    {
        int heard = 0;
        foreach (Pawn other in pawn.Map.mapPawns.FreeColonistsSpawned.Where(p => p != pawn && RadioAdvice.InTouch(p)).ToList())
        {
            other.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioWorldDefOf.PhobosRadio_HeardRantOnRadio, pawn);
            heard++;
        }
        string text = "PhobosRadioWorld_Rant".Translate(RadioOperators.Name(pawn).Named("NAME"), heard.Named("COUNT")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, pawn, MessageTypeDefOf.NegativeEvent, historical: false);
        if (Seen.Wants("radio.break-on-air", pawn, "rant")) Seen.Note("radio.break-on-air", pawn, heard + " heard", "rant");
    }
}

/// <summary>The lonely call into the dark: now and then someone answers, a new radio friend; rarely a stranger who heard comes to join.</summary>
public class MentalBreakWorker_PhobosLonelyCall : MentalBreakWorker_PhobosOnAir
{
    protected override void OnAir(Pawn pawn)
    {
        Map map = pawn.Map;
        string name = RadioOperators.Name(pawn);
        if (Rand.Chance(WorldRule.LonelyJoinChance))
        {
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.Misc, map);
            if (IncidentDefOf.WandererJoin.Worker.TryExecute(parms))
            {
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioWorldDefOf.PhobosRadio_LonelyCallAnswered);
                RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_LonelyJoin".Translate(name.Named("NAME")).Resolve());
                if (Seen.Wants("radio.break-on-air", pawn, "lonely joined")) Seen.Note("radio.break-on-air", pawn, null, "lonely joined");
                return;
            }
        }
        if (Rand.Chance(WorldRule.LonelyAnswerChance) && RadioFriends.Of(pawn) == null && RadioFriends.FriendInReach(pawn, map) is { } friend)
        {
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioWorldDefOf.PhobosRadio_LonelyCallAnswered);
            string answered = "PhobosRadioWorld_LonelyAnswered".Translate(name.Named("NAME"), friend.LabelShort.Named("FRIEND")).Resolve();
            RadioLog.Add(RadioLogKind.World, answered);
            Messages.Message(answered, pawn, MessageTypeDefOf.PositiveEvent, historical: false);
            if (Seen.Wants("radio.break-on-air", pawn, "lonely answered")) Seen.Note("radio.break-on-air", pawn, friend.LabelShort, "lonely answered");
            return;
        }
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_LonelyUnanswered".Translate(name.Named("NAME")).Resolve());
        if (Seen.Wants("radio.break-on-air", pawn, "lonely")) Seen.Note("radio.break-on-air", pawn, null, "lonely");
    }
}
