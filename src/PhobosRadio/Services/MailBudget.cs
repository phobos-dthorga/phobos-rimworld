using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The one budget for mail nobody asked for (Radio 0.582.0; docs/development/research-letters-and-payback.md, RW28; the owner, card 1, 29 Dec 2026). <b>Every letter that comes to the colony unasked
/// draws on it</b>: a town's, a stranger's, a notice, an offer of work, an apprentice, a researcher who writes first. Whoever would write asks <see cref="Room"/> first and sends it by
/// <see cref="Deliver"/>, or says <see cref="Wrote"/> where the world's post carries it.
/// <para><b>What never draws on it</b>: an answer to the colony's own letter, anything it subscribed to or paid for, its own people's and machines' post, and friends by letter, whose number and pace the
/// same setting already holds.</para>
/// <para>Cost: one number for each home, looked at only when somebody would write.</para>
/// </summary>
public static class MailBudget
{
    /// <summary>When each home's box is empty again, in absolute ticks, by the home's own number.</summary>
    static Dictionary<int, long> emptyAt = new();

    /// <summary>When the last two came to each home, for the test list's figure alone. Not saved: after a load the figure waits for two more.</summary>
    static readonly Dictionary<int, (long Last, long Before)> came = new();

    static long Now => Find.TickManager.TicksAbs;

    static long Every => (long)(MailBudgetRule.Days(RadioMod.Settings.mailBusy) * GenDate.TicksPerDay);

    internal static void Clear()
    {
        emptyAt = new Dictionary<int, long>();
        came.Clear();
    }

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref emptyAt, "PhobosRadioMailRoom", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) emptyAt ??= new Dictionary<int, long>();
    }

    /// <summary>Whether somebody may write to a home unasked now. False for no home at all.</summary>
    public static bool Room(MapParent? home, MailTurn turn = MailTurn.Waits)
    {
        if (home == null) return false;
        bool room = MailBudgetRule.Room(Now, emptyAt.GetValueOrDefault(home.ID), Every, turn);
        if (!room && Seen.Wants("radio.mail-budget", null, turn.ToString()))
            Seen.Note("radio.mail-budget", null, home.LabelCap, turn.ToString(), new[] { new KeyValuePair<string, double>("days", Days(home)) });
        return room;
    }

    /// <summary>A letter nobody asked for has been written to a home: it has had its share.</summary>
    public static void Wrote(MapParent? home)
    {
        if (home == null) return;
        long was = emptyAt.GetValueOrDefault(home.ID);
        bool over = !MailBudgetRule.Room(Now, was, Every, MailTurn.Waits);
        emptyAt[home.ID] = MailBudgetRule.After(Now, was, Every);
        (long Last, long Before) two = came.GetValueOrDefault(home.ID);
        came[home.ID] = (Now, two.Last);
        // Test row 3344: how long since the one before the last. One that goes anyway is noted as such, and holds to no limit.
        string variant = over ? nameof(MailTurn.Goes) : RadioMod.Settings.mailBusy.ToString();
        if ((over || two.Before > 0) && Seen.Wants("radio.mail-budget", null, variant))
            Seen.Note("radio.mail-budget", null, home.LabelCap, variant, new[] { new KeyValuePair<string, double>("sinceTwo", two.Before > 0 ? (Now - two.Before) / (double)GenDate.TicksPerDay : 0.0) });
    }

    /// <summary>Puts a letter nobody asked for in the mail and takes it from its home's share. The one way in for such a letter. Whether the mailbox kept it.</summary>
    public static bool Deliver(PhobosMessage letter, Func<Letter>? offer = null)
    {
        // A letter from somebody the player has shut out troubles nobody, and takes no share.
        if (!PhobosMail.Deliver(letter, offer)) return false;
        Wrote(letter.home);
        return true;
    }

    /// <summary>Days until a home has room for one that waits; nought when it has.</summary>
    public static double Days(MapParent home) => MailBudgetRule.Wait(Now, emptyAt.GetValueOrDefault(home.ID), Every) / (double)GenDate.TicksPerDay;
}
