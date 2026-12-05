using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Time on a telescope for others (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT17): now and then a friendly faction asks for some hours of one. They bring their own question and
/// take the answer with them; the colony has their thanks.
/// <para>Cost: one random number a game hour while a telescope stands.</para>
/// </summary>
public static class TelescopeGuests
{
    /// <summary>The game tick before which nobody asks again.</summary>
    static int quietUntil;

    public static void Clear() => quietUntil = 0;

    public static void ExposeData() => Scribe_Values.Look(ref quietUntil, "PhobosTelescopeGuestsQuiet");

    public static void Hourly()
    {
        if (Find.TickManager.TicksGame < quietUntil || !Rand.MTBEventOccurs(TelescopeRulesDef.Current.guestDays, GenDate.TicksPerDay, GenDate.TicksPerHour)) return;
        Ask();
    }

    /// <summary>Those that work and listen for no other guest.</summary>
    internal static IEnumerable<ITelescope> Free => Telescopes.All.Where(telescope => telescope.Stopped == null && telescope.State.guestHours <= 0f);

    /// <summary>Somebody asks. False when nobody friendly would, or every telescope is busy.</summary>
    internal static bool Ask()
    {
        ITelescope? free = Free.RandomElementWithFallback();
        // Somebody who pays the colony for research is the likelier to ask (TelescopeCommissions).
        Find.FactionManager.AllFactionsVisible.Where(faction => !faction.IsPlayer && !faction.defeated && !faction.temporary && faction.def.humanlikeFaction
            && !faction.HostileTo(Faction.OfPlayer) && faction.def.techLevel >= TechLevel.Industrial)
            .TryRandomElementByWeight(static faction => TelescopeCommissions.For(faction!) == null ? 1f : TelescopeRulesDef.Current.commissionWeight, out Faction? asks);
        if (free == null || asks == null || LetterMaker.MakeLetter(DefDatabase<LetterDef>.GetNamed("PhobosRadio_TelescopeGuestLetter")) is not ChoiceLetter_PhobosTelescopeGuest letter) return false;
        quietUntil = Find.TickManager.TicksGame + 5 * GenDate.TicksPerDay;
        letter.Set(asks, free);
        Find.LetterStack.ReceiveLetter(letter);
        return true;
    }

    internal static void Promise(Faction faction, ITelescope telescope)
    {
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        telescope.State.guest = faction.Name;
        telescope.State.guestHours = rules.guestHours;
        faction.TryAffectGoodwillWith(Faction.OfPlayer, rules.guestGoodwill, canSendMessage: true, canSendHostilityLetter: false);
        TelescopeCommissions.MoveOn(faction);
        if (Seen.Wants("radio.telescope-guest")) Seen.Note("radio.telescope-guest", null, faction.Name + ", " + telescope.TelescopeLabel);
    }
}

/// <summary>A friendly faction asks for some hours of a telescope. The question waits two days.</summary>
public class ChoiceLetter_PhobosTelescopeGuest : ChoiceLetter_PhobosOffer
{
    Faction? faction;

    /// <summary>The telescope they asked about. Not saved: any that is free will do once the game was loaded again.</summary>
    ITelescope? asked;

    public void Set(Faction from, ITelescope telescope)
    {
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        (faction, asked, relatedFaction) = (from, telescope, from);
        EndsAt(Find.TickManager.TicksGame + 2 * GenDate.TicksPerDay);
        radioMode = true;
        lookTargets = new LookTargets(telescope.Where);
        Label = "PhobosRadioTelescope_GuestLabel".Translate(from.Name.Named("FACTION"));
        Text = "PhobosRadioTelescope_GuestText".Translate(from.Name.Named("FACTION"), telescope.TelescopeLabel.Named("TELESCOPE"), rules.guestHours.ToString("0").Named("HOURS"),
            rules.guestGoodwill.Named("GOODWILL"));
        if (TelescopeCommissions.For(from) is { } research && TelescopeCommissions.Points(research) is > 0f and var points)
            Text += "\n\n" + "PhobosRadioTelescope_GuestCommission".Translate(research.label.Named("PROJECT"), points.ToString("N0").Named("POINTS"));
    }

    protected override bool StillOpen => faction != null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            ITelescope? free = asked != null && TelescopeGuests.Free.Contains(asked) ? asked : TelescopeGuests.Free.FirstOrDefault();
            yield return Answer("PhobosRadioTelescope_GuestYes".Translate(), () => TelescopeGuests.Promise(faction!, free!),
                free == null || faction!.HostileTo(Faction.OfPlayer) ? "PhobosRadioTelescope_GuestGone".Translate().Resolve() : null);
            yield return Answer("PhobosRadioTelescope_GuestNo".Translate());
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref faction, "PhobosTelescopeGuestFaction");
        LoadOldEnd("PhobosTelescopeGuestExpires");
    }
}
