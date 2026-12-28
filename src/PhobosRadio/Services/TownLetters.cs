using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Towns that write what really happened to them (Radio 0.269.0; docs/development/radio-mail-answers.md, MA17): whatever a town remembers of the colony's years as it happens (a storm
/// that took its mast, a set it bought, new owners) is written to the colony by a town that has had mail from it, friendly and talking, as a letter of its news. What it says is
/// what its card and the map show, since it is the same remembered event. The letter keeps the event as data, for the replies that change a town (<see cref="TownReplies"/>).
/// <para>Cost: one look along the short list of ties when something happens in a town, which is a few times a day across the world.</para>
/// </summary>
public static class TownLetters
{
    /// <summary>Names kept beside a town's letter: what happened, by its Def, and whether it broke something.</summary>
    public const string FactEvent = "event", FactBroke = "broke";

    /// <summary>Something has just happened in a town and is remembered: it writes of it to the colony, if it writes to the colony at all.</summary>
    internal static void Happened(Settlement town, TownEvent happened)
    {
        if (Current.ProgramState != ProgramState.Playing || !Writes(town) || TownPost.Nearest(town) is not { } home) return;
        bool broke = happened.def.breaks != TownBreaks.None;
        // News asks nothing, so it only takes room to spare, and a call still tells what was not written; news that ends something goes whatever there is (Radio 0.582.0, RW28).
        if (!MailBudget.Room(home.Parent, broke ? MailTurn.Goes : MailTurn.Spare)) return;
        string data = MailFactsRule.Set("", FactEvent, new[] { happened.def.defName });
        if (broke) data = MailFactsRule.Set(data, FactBroke, new[] { "1" });
        // It is told now, as a call would tell it.
        happened.told = true;
        string words = happened.Words(town).CapitalizeFirst();
        var message = new PhobosMessage(AskedDefOf.PhobosRadio_TownNews, broke ? MailGrade.Priority : MailGrade.Routine,
            "PhobosRadioTownLetter_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve(), "PhobosRadioTownLetter_Words".Translate(words.Named("WHAT")).Resolve())
        {
            data = data, isSealed = CodeBooks.Between(town, home.Parent),
        };
        MailBudget.Deliver(message.From(town).To(home.Parent));
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTownLetter_Log".Translate(town.Label.Named("TOWN"), words.Named("WHAT")).Resolve());
        string variant = broke ? "broke" : "other";
        if (Seen.Wants("radio.town-letter", null, variant)) Seen.Note("radio.town-letter", null, town.LabelCap + ": " + words, variant);
    }

    /// <summary>Whether a town writes of itself to the colony: one that has had mail from it, of a faction that talks and is not at war with it.</summary>
    public static bool Writes(Settlement town) => town is { Destroyed: false, Faction: { IsPlayer: false } faction } && !faction.HostileTo(Faction.OfPlayer) && FactionDoctors.Talks(faction)
        && MailTies.Of(town) != null;
}
