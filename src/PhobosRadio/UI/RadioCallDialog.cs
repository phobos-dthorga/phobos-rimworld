using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.UI;

/// <summary>
/// The radio call to another faction, as the game's negotiation window (Radio 0.53.0; docs/development/radio-comms-console.md): a greeting
/// that says how good the line is, then what a radio call may ask: a trader caravan, military aid, a check-in. Presentation only: each
/// choice is one call to <see cref="RadioDiplomacy"/>, and a choice that cannot be made says why, in the game's own words where they exist.
/// </summary>
public static class RadioCallDialog
{
    /// <summary>
    /// What a tie-in adds to the call (Radio 0.54.0): an option for this colonist, faction and line, or null; given the call's own root
    /// to return to. What a faction sends needs none of this: a dispatch of D'thorga Framework's is on every call by itself (0.204.0).
    /// </summary>
    public delegate DiaOption? CallOption(Pawn negotiator, Faction faction, FactionDoctorLink link, System.Func<DiaNode> back);

    static readonly List<CallOption> extra = new();

    public static void Register(CallOption option)
    {
        if (!extra.Contains(option)) extra.Add(option);
    }

    /// <summary>What the faction said back, and the end of the call: for a tie-in's options too.</summary>
    public static DiaNode ReplyNode(string text) => Reply(text);

    /// <summary>Opens the call. <paramref name="hungUp"/> runs when the player closes it: whatever kept the line open ends then, not at a
    /// later game tick, so a paused game never sees a call the player already hung up (Radio 0.362.1).</summary>
    public static void Open(Pawn negotiator, Faction faction, FactionDoctorLink link, System.Action? hungUp = null)
    {
        var dialog = new Dialog_Negotiation(negotiator, faction,
            // Radio 0.138.0 (HP4): a hostile faction has its own talk.
            faction.HostileTo(Faction.OfPlayer) ? ParleyDialog.Root(negotiator, faction, link) : Root(negotiator, faction, link), radioMode: true);
        dialog.closeAction = (System.Action?)dialog.closeAction + hungUp + (() => Closed++);
        Find.WindowStack.Add(dialog);
    }

    /// <summary>How many calls the player has closed this session: the calls window reads its rows again when it changes, paused or not.</summary>
    public static int Closed { get; private set; }

    /// <summary>Opens a call made by a job at a desk or a vehicle: closing the call ends that job, so the caller is off the line at once.</summary>
    public static void OpenForJob(JobDriver driver, Faction faction, FactionDoctorLink link)
    {
        Job job = driver.job;
        Pawn pawn = driver.pawn;
        Open(pawn, faction, link, () =>
        {
            if (pawn.CurJob == job && !pawn.Destroyed) pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
        });
    }

    static DiaNode Root(Pawn negotiator, Faction faction, FactionDoctorLink link)
    {
        // Radio 0.92.0: a caller away from home asks for the colony nearest them; with no colony, only a check-in.
        Map? map = RadioDiplomacy.HomeFor(negotiator);
        LinkOutcome line = RadioDiplomacy.Line(link);
        string greeting = "PhobosRadioCall_Greeting".Translate(link.Settlement.LabelCap.Named("SETTLEMENT"), faction.Name.Named("FACTION"),
            LinkText.OutcomeLabel(line).Named("LINE")).Resolve();
        // Radio 0.177.0: while words are counted, how many get through, and what that means for a request; else the line's name says it.
        if (SpeechLines.Counts(link)) greeting += "\n\n" + Words(link);
        else if (line == LinkOutcome.Marginal) greeting += "\n\n" + "PhobosRadioCall_MarginalWarning".Translate(Percent(RadioRulesDef.Current.radioMishearChance).Named("CHANCE")).Resolve();
        else if (line == LinkOutcome.Clean) greeting += "\n\n" + "PhobosRadioCall_CleanLine".Translate().Resolve();
        // Radio 0.89.0: by weak-signal digital only short requests go through; nothing a tie-in adds, which may be talk.
        bool digital = RadioDigital.IsDigital(link.Mode);
        if (digital) greeting += "\n\n" + "PhobosRadioCall_DigitalOnly".Translate().Resolve();
        // Radio 0.137.0: by Morse the whole call goes through, a letter at a time.
        if (RadioMorse.IsMorse(link.Mode)) greeting += "\n\n" + "PhobosRadioCall_ByMorse".Translate().Resolve();
        if (map != null && map != negotiator.MapHeld) greeting += "\n\n" + "PhobosRadioCall_FromTheRoad".Translate(map.Parent.LabelCap.Named("HOME")).Resolve();
        // Radio 0.159.0: what they remember of our help, short of a favour; a favour owed is said where it is asked for.
        if (RadioFavours.Owed(faction) == 0 && RadioFavours.Remembered(faction) is > 0 and var held)
            greeting += "\n\n" + "PhobosRadioFavour_Greeting".Translate(faction.Name.Named("FACTION"), held.Named("HELD"), FavourRule.Worth.Named("WORTH")).Resolve();
        var root = new DiaNode(greeting);
        if (!digital && TalkThroughOption(negotiator, faction) is { } through) root.options.Add(through);
        if (!digital && MendOption(negotiator, faction, map) is { } mend) root.options.Add(mend);
        if (map != null)
        {
            root.options.Add(TraderOption(negotiator, map, faction, link));
            if (RadioMod.Settings.townGoods) root.options.Add(GoodsOption(negotiator, map, link));
            root.options.Add(AidOption(negotiator, map, faction, link));
        }
        // Radio 0.204.0: what they would send, by digital too, as a list suits a text line well; with no colony, help for something stuck all the same.
        var talk = new RadioDispatchTalk(negotiator, faction, link, () => Root(negotiator, faction, link));
        foreach (DispatchPage page in RadioDispatches.Pages(negotiator, faction, link)) root.options.Add(talk.Option(page));
        root.options.Add(CheckInOption(negotiator, faction, link));
        // Radio 0.138.0 (HP2): a regular call from a colony with stations; a caller on the road has none to take it, nor has one at a
        // vehicle's radio (0.139.0), which drives away.
        if (negotiator.Map is { } here && here == map && !digital && link.Our?.Thing is not Pawn) root.options.Add(SkedOption(negotiator, here, faction, link));
        if (!digital)
            foreach (CallOption add in extra)
                if (add(negotiator, faction, link, () => Root(negotiator, faction, link)) is { } option) root.options.Add(option);
        root.options.Add(new DiaOption("(" + "Disconnect".Translate() + ")") { resolveTree = true });
        return root;
    }

    /// <summary>The choice to talk a town through it by radio (Radio 0.159.0), naming who would, or no one when nobody can: the request's letter shows
    /// it too.</summary>
    public static string TalkThroughLabel(Pawn? helper) => (helper == null
        ? "PhobosRadioWoM_ByRadio".Translate(RadioRulesDef.Current.neighbourGoodwill.Named("GOODWILL"))
        : "PhobosRadioWoM_ByRadioWho".Translate(helper.LabelShort.Named("COLONIST"), RadioRulesDef.Current.neighbourGoodwill.Named("GOODWILL"))).Resolve();

    /// <summary>A town of theirs waits for our help (Radio 0.159.0): someone could talk them through it on the radio. Null with no such request.</summary>
    static DiaOption? TalkThroughOption(Pawn negotiator, Faction faction)
    {
        if (RadioRunners.OpenToRadio(faction) is not { skill: { } skill } request) return null;
        (Pawn? helper, string? refused) = RadioRunners.ByRadio(faction, skill, request.minLevel, negotiator);
        if (request.Talking) refused = "PhobosRadioWoM_ByRadioAlready".Translate(request.talker!.LabelShort.Named("COLONIST")).Resolve();
        var option = new DiaOption(TalkThroughLabel(helper));
        if (refused != null)
        {
            option.Disable(refused);
            return option;
        }
        option.action = () =>
        {
            if (RadioRunners.Talk(request, negotiator) is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
        };
        option.resolveTree = true;
        return option;
    }

    /// <summary>A town of theirs is silent (Radio 0.208.0; LR4): someone could talk its people through the mending. Null with none silent.</summary>
    static DiaOption? MendOption(Pawn negotiator, Faction faction, Map? map)
    {
        if (map == null || TownHappenings.CallOffer(faction, map.Tile, negotiator) is not { } offer) return null;
        var option = new DiaOption((offer.Helper == null
            ? "PhobosRadioCall_MendTown".Translate(offer.Town.LabelCap.Named("TOWN"), offer.Parts.Named("PARTS"), RadioRulesDef.Current.neighbourGoodwill.Named("GOODWILL"))
            : "PhobosRadioCall_MendTownWho".Translate(offer.Helper.LabelShort.Named("COLONIST"), offer.Town.LabelCap.Named("TOWN"), offer.Parts.Named("PARTS"), RadioRulesDef.Current.neighbourGoodwill.Named("GOODWILL"))).Resolve());
        if (offer.Refused != null)
        {
            option.Disable(offer.Refused);
            return option;
        }
        option.action = () =>
        {
            if (TownHappenings.TalkThrough(offer.Town, negotiator) is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
        };
        option.resolveTree = true;
        return option;
    }

    static DiaOption TraderOption(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        int cost = -Faction.OfPlayer.CalculateAdjustedGoodwillChange(faction, -RadioDiplomacy.TraderGoodwill(link));
        string time = RadioDiplomacy.TravelTicks(link.Settlement.Tile, map.Tile).ToStringTicksToPeriod();
        int owed = RadioFavours.Owed(faction);
        var option = new DiaOption((owed > 0 ? "PhobosRadioFavour_Trader".Translate(owed.Named("OWED"), time.Named("TIME"))
            : "PhobosRadioCall_Trader".Translate(cost.Named("GOODWILL"), time.Named("TIME"))).Resolve());
        // Radio 0.503.0: a faction at peace may be asked for a merchant of ours that allows it, so the list opens if any kind may be asked.
        List<TraderKindDef> requestable = faction.def.caravanTraderKinds.Where(k => k.requestable).ToList();
        if (!requestable.Any(k => RadioDiplomacy.TraderRefusal(map, faction, k) == null) && RadioDiplomacy.TraderRefusal(map, faction) is { } refused)
        {
            option.Disable(refused);
            return option;
        }
        var kinds = new DiaNode("ChooseTraderKind".Translate(faction.leader));
        foreach (TraderKindDef kind in requestable)
        {
            TraderKindDef chosen = kind;
            var pick = new DiaOption(kind.LabelCap);
            if (RadioDiplomacy.TraderRefusal(map, faction, kind) is { } kindRefused)
                pick.Disable(kindRefused);
            else if (kind.TitleRequiredToTrade != null && (negotiator.royalty == null || kind.TitleRequiredToTrade.seniority > negotiator.GetCurrentTitleSeniorityIn(faction)))
                pick.Disable("PhobosRadioCall_TitleNeeded".Translate(kind.TitleRequiredToTrade.GetLabelCapFor(negotiator).Named("TITLE")).Resolve());
            else pick.linkLateBind = () => Reply(RadioDiplomacy.RequestTrader(negotiator, map, faction, chosen, link, asFavour: true));
            kinds.options.Add(pick);
        }
        kinds.options.Add(new DiaOption("GoBack".Translate()) { linkLateBind = () => Root(negotiator, faction, link) });
        option.link = kinds;
        return option;
    }

    /// <summary>Ordering goods from the settlement on the line (Radio 0.341.0, MD17): its window opens as the call ends.</summary>
    static DiaOption GoodsOption(Pawn negotiator, Map map, FactionDoctorLink link)
    {
        Settlement town = link.Settlement;
        var option = new DiaOption("PhobosRadioGoods_CallOption".Translate(town.LabelCap.Named("TOWN")).Resolve());
        if (TownGoods.FirstOpen(town).Refused is { } refused) option.Disable(refused);
        else
        {
            option.action = () => KitWindow.Open(new Dialog_PhobosTownGoods(town, map, negotiator));
            option.resolveTree = true;
        }
        return option;
    }

    static DiaOption AidOption(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        int cost = -Faction.OfPlayer.CalculateAdjustedGoodwillChange(faction, -RadioDiplomacy.AidGoodwill(link));
        var option = new DiaOption("RequestMilitaryAid".Translate(cost));
        if (RadioDiplomacy.AidRefusal(map, faction) is { } refused) option.Disable(refused);
        else option.linkLateBind = () => Reply(RadioDiplomacy.RequestAid(negotiator, map, faction, link));
        return option;
    }

    static DiaOption CheckInOption(Pawn negotiator, Faction faction, FactionDoctorLink link)
    {
        var option = new DiaOption("PhobosRadioCall_CheckIn".Translate(RadioRulesDef.Current.radioCheckInGoodwill.Named("GOODWILL")).Resolve());
        if (RadioDiplomacy.CheckInRefusal(faction) is { } refused) option.Disable(refused);
        else option.linkLateBind = () => Reply(RadioDiplomacy.CheckIn(negotiator, faction, link));
        return option;
    }

    static DiaOption SkedOption(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        if (RadioSkeds.With(faction) is { } sked)
            return new DiaOption("PhobosRadioSked_Stop".Translate(RadioRulesDef.Current.skedEveryDays.ToString("0.#").Named("DAYS"),
                RadioSkeds.HourOf(sked).Named("HOUR"), sked.kept.Named("KEPT")).Resolve()) { linkLateBind = () => Reply(RadioSkeds.Stop(faction)) };
        return new DiaOption("PhobosRadioSked_Agree".Translate(RadioRulesDef.Current.skedEveryDays.ToString("0.#").Named("DAYS")).Resolve())
        {
            linkLateBind = () => Reply(RadioSkeds.Agree(negotiator, map, faction, link)),
        };
    }

    /// <summary>What the faction said back, and the end of the call.</summary>
    static DiaNode Reply(string text)
    {
        var node = new DiaNode(text);
        node.options.Add(new DiaOption("OK".Translate()) { resolveTree = true });
        return node;
    }

    /// <summary>How many words get through (Radio 0.177.0), and how often a request is misheard where that is one time in a hundred or more.</summary>
    public static string Words(FactionDoctorLink link)
    {
        string text = "PhobosRadioSpeech_Greeting".Translate(SpeechLines.InHundred(link.MarginDb).Named("WORDS")).Resolve();
        float chance = (float)SpeechLines.MishearChance(link);
        return chance < SpeechLines.WorthSaying ? text : text + " " + "PhobosRadioSpeech_Misheard".Translate(Percent(chance).Named("CHANCE")).Resolve();
    }

    static string Percent(float share) => (share * 100f).ToString("0") + "%";
}
