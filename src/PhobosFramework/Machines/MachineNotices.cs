using Phobos.Framework.Machines;
using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

// Framework 0.631.0 (docs/development/machine-systems.md, slice 2b, MS6's messages): the message and letter effects, moved into the core from
// D'thorga Framework's vehicles so a building's machine says what a vehicle's does. They keep their namespace and names, so the 70 Defs that
// name them read as before. What each side does differently (a vehicle's attention alert and its hot-air wording, its rules' cooldowns) is
// asked of the host through IMachineNotices.
namespace Phobos.VehicleSystems;

/// <summary>What a machine's messages and letters ask of the thing that carries them (Framework 0.631.0). A host without it says nothing.</summary>
public interface IMachineNotices
{
    /// <summary>Whether the notice of this key may be sent now, and if so marks it sent.</summary>
    bool MayNotify(string key, float cooldownHours);

    /// <summary>How long the same message waits before it is sent again, in hours.</summary>
    float MessageCooldownHours { get; }

    /// <summary>How long the same letter waits before it is sent again, in hours.</summary>
    float LetterCooldownHours { get; }

    /// <summary>Which wording to use: the plain one, or the one blaming the heat around the machine where the side tells them apart.</summary>
    string Words(string plain, string hotAir);

    /// <summary>A warning stage's words, said by the side's standing alert while it holds rather than as a message (seen in play there).</summary>
    void SaidByAlert(MachineContext context);
}

/// <summary>Which stage's words a standing alert says while it holds (Framework 0.585.0 for vehicles; in the core from 0.631.0, for buildings too).</summary>
public static class MachineAttention
{
    /// <summary>A warning stage (worth a look, not one that stops or harms the machine) is said by the alert, not by a message when it starts.</summary>
    public static bool AlertSays(StageSpec stage) => stage.notable && !stage.Severe;

    /// <summary>
    /// A stage's words filled in, wherever they are said: a message, a letter or a standing alert. This one place names the three things a stage
    /// text may ask for: {VEHICLE} and {MACHINE}, both the machine's short label, and {SYSTEM}, the system's own label. A text shared by vehicles
    /// and buildings then reads the same from each (Framework 0.958.1: the shared hydraulics body says {MACHINE}, the vehicles' alert named only
    /// {VEHICLE} and {SYSTEM}, and the buildings' alert only the first two, so a vehicle low on hydraulic fluid broke "Vehicles need attention").
    /// </summary>
    public static TaggedString Words(string key, string machineLabel, string systemLabel) =>
        key.Translate(machineLabel.Named("VEHICLE"), machineLabel.Named("MACHINE"), systemLabel.Named("SYSTEM"));

    /// <summary>The quantity stage of this system that holds this effect, or null (a vehicle's part condition's effect, which keeps its message).</summary>
    public static StageSpec? StageOf(MachineSystemState state, MachineEffect effect)
    {
        foreach (QuantitySpec quantity in state.Spec.quantities)
        {
            foreach (StageSpec stage in quantity.stages)
            {
                if (stage.effects.Contains(effect)) return stage;
            }
        }
        return null;
    }
}

/// <summary>A message when the stage starts, at most once in the host's cooldown. Key arguments: {VEHICLE} and {MACHINE}, both the machine's
/// short label, and {SYSTEM}, the worn system's own label (Framework 0.935.0). A warning stage's words are said by the side's standing alert while it holds instead ("Vehicles need attention", "Machine needs
/// seeing to"); only a stage that stops or harms the machine, or a vehicle part condition's, still sends them as a message.</summary>
public class Effect_Message : MachineEffect
{
    public string message = "";
    /// <summary>Framework 0.266.1: said instead when the air around a vehicle is hotter than weather can make it (a fire, a furnace), for a part
    /// that heats toward the air. Its own words name the heat as the cause. Empty: the plain message.</summary>
    public string hotAirMessage = "";
    public MessageTypeDef? type;
    /// <summary>Framework 0.646.0 (docs/development/notices.md): the kind of notice it is sent as, so the player sets how loud it is on the Senders page; none sends the game's plain message.</summary>
    public PhobosNoticeKindDef? notice;
    public override bool Consequential => false;

    public override void OnEnter(MachineContext context)
    {
        Thing thing = context.Host.Thing;
        if (thing.Faction != Faction.OfPlayer || context.Host is not IMachineNotices notices) return;
        if (MachineAttention.StageOf(context.Machine, this) is { } stage && MachineAttention.AlertSays(stage))
        {
            notices.SaidByAlert(context);
            return;
        }
        if (!notices.MayNotify(context.StageKey, notices.MessageCooldownHours)) return;
        string key = notices.Words(message, hotAirMessage);
        string text = MachineAttention.Words(key, thing.LabelShort, context.Machine.Spec.label);
        if (notice != null) PhobosNotices.Send(notice, text, thing);
        else Messages.Message(text, thing, type ?? MessageTypeDefOf.NegativeEvent);
    }
}

/// <summary>A letter when the stage starts, for the rare and costly (a seized engine). Key arguments: {VEHICLE}, {MACHINE} and {SYSTEM}.</summary>
public class Effect_Letter : MachineEffect
{
    public string label = "";
    public string text = "";
    /// <summary>Framework 0.266.1: the letter's text when the air around a vehicle is fire-hot, as <see cref="Effect_Message.hotAirMessage"/>.</summary>
    public string hotAirText = "";
    public LetterDef? letter;
    /// <summary>Framework 0.646.0: the kind of notice it is sent as, at the grade of a letter until the player chooses; none sends the game's plain letter.</summary>
    public PhobosNoticeKindDef? notice;

    public override void OnEnter(MachineContext context)
    {
        Thing thing = context.Host.Thing;
        if (thing.Faction != Faction.OfPlayer || context.Host is not IMachineNotices notices) return;
        if (!notices.MayNotify(context.StageKey + ":letter", notices.LetterCooldownHours)) return;
        string name = thing.LabelShort, system = context.Machine.Spec.label;
        TaggedString title = MachineAttention.Words(label, name, system), body = MachineAttention.Words(notices.Words(text, hotAirText), name, system);
        if (notice != null) PhobosNotices.Send(notice, title, thing, words: body, grade: MailGrade.Priority);
        else Find.LetterStack.ReceiveLetter(title, body, letter ?? LetterDefOf.NegativeEvent, thing);
    }
}
