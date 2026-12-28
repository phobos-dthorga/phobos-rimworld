using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Incidents;

/// <summary>
/// A quest that only keeps time (Framework 0.473.0; docs/development/radio-menus-clear.md, MC5, the owner's choice of 5 Dec 2026): something
/// that is there for a while, such as a rare station on the air, shown in the Quests tab with a countdown, and while a stage asks for it an
/// alert in the right-hand column that jumps to a place. It is accepted from the start and needs nothing of the player.
/// <para>It is built only of the game's own parts (one <see cref="QuestPart_Delay"/> per stage, then a <see cref="QuestPart_QuestEnd"/>),
/// so a save holds no class of ours in it. When its time runs out it closes itself with an unknown outcome, which the game ends without
/// reading the quest's Def: a quest left in a save after its mod is removed still closes by itself. The caller's service closes it earlier
/// with <see cref="End"/>.</para>
/// <para>Cost: one quest per event; the game ticks its parts, as for any quest.</para>
/// </summary>
public static class TimedQuests
{
    /// <summary>
    /// One stretch of the quest's time. Texts are shown as the game shows a quest's, with <c>{0}</c> standing for the time left: pass a
    /// translated text whose time placeholder was given <c>"{0}"</c>. An alert shows only for a stage that has one and a place to jump to.
    /// </summary>
    public readonly record struct Stage(int Ticks, string Expiry, string? AlertLabel = null, string? AlertExplanation = null);

    /// <summary>The game's text for a quest's time left, to give a translated text's time placeholder.</summary>
    public const string TimeLeft = "{0}";

    /// <summary>An alert turns urgent this long before its stage ends (agent default: one game hour).</summary>
    public const int UrgentTicks = GenDate.TicksPerHour;

    /// <summary>Makes the quest, accepted from the start, and adds it to the game; null when its Def is missing or it has no stage.</summary>
    public static Quest? Make(QuestScriptDef? root, string name, string description, IReadOnlyList<Stage> stages, GlobalTargetInfo jumpTo)
    {
        if (root == null || stages.Count == 0 || Find.QuestManager == null) return null;
        Quest quest = Quest.MakeRaw();
        quest.root = root;
        quest.name = name;
        quest.description = description;
        string enable = quest.InitiateSignal;
        for (int i = 0; i < stages.Count; i++)
        {
            Stage stage = stages[i];
            string done = "Quest" + quest.id + ".PhobosStage" + i;
            var delay = new QuestPart_Delay
            {
                inSignalEnable = enable,
                delayTicks = System.Math.Max(1, stage.Ticks),
                expiryInfoPart = stage.Expiry,
                // The game fills the tip with the date and hour the stage ends.
                expiryInfoPartTip = TimeLeft,
                ticksLeftAlertCritical = UrgentTicks,
            };
            if (stage.AlertLabel != null && jumpTo.IsValid)
            {
                delay.alertLabel = stage.AlertLabel;
                delay.alertExplanation = stage.AlertExplanation ?? stage.AlertLabel;
                delay.alertCulprits.Add(jumpTo);
            }
            delay.outSignalsCompleted.Add(done);
            quest.AddPart(delay);
            enable = done;
        }
        quest.AddPart(new QuestPart_QuestEnd { inSignal = enable, outcome = QuestEndOutcome.Unknown, sendLetter = false, playSound = false });
        quest.SetInitiallyAccepted();
        Find.QuestManager.Add(quest);
        return quest;
    }

    /// <summary>Closes the quest now, if it is still open: <paramref name="success"/> when the player did what it was for, else quietly.</summary>
    public static void End(Quest? quest, bool success)
    {
        if (quest == null || quest.Historical) return;
        quest.End(success ? QuestEndOutcome.Success : QuestEndOutcome.Unknown, sendLetter: false, playSound: success);
    }
}
