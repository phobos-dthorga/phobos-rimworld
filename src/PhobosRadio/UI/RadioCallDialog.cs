using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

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
    /// to return to. The vehicles tie-in adds the allied supply drop.
    /// </summary>
    public delegate DiaOption? CallOption(Pawn negotiator, Faction faction, FactionDoctorLink link, System.Func<DiaNode> back);

    static readonly List<CallOption> extra = new();

    public static void Register(CallOption option)
    {
        if (!extra.Contains(option)) extra.Add(option);
    }

    /// <summary>What the faction said back, and the end of the call: for a tie-in's options too.</summary>
    public static DiaNode ReplyNode(string text) => Reply(text);

    public static void Open(Pawn negotiator, Faction faction, FactionDoctorLink link)
    {
        Find.WindowStack.Add(new Dialog_Negotiation(negotiator, faction,
            // Radio 0.138.0 (HP4): a hostile faction has its own talk.
            faction.HostileTo(Faction.OfPlayer) ? ParleyDialog.Root(negotiator, faction, link) : Root(negotiator, faction, link), radioMode: true));
    }

    static DiaNode Root(Pawn negotiator, Faction faction, FactionDoctorLink link)
    {
        // Radio 0.92.0: a caller away from home asks for the colony nearest them; with no colony, only a check-in.
        Map? map = RadioDiplomacy.HomeFor(negotiator);
        LinkOutcome line = RadioDiplomacy.Line(link);
        string greeting = "PhobosRadioCall_Greeting".Translate(link.Settlement.LabelCap.Named("SETTLEMENT"), faction.Name.Named("FACTION"),
            LinkText.OutcomeLabel(line).Named("LINE")).Resolve();
        if (line == LinkOutcome.Marginal) greeting += "\n\n" + "PhobosRadioCall_MarginalWarning".Translate(Percent(RadioRulesDef.Current.radioMishearChance).Named("CHANCE")).Resolve();
        else if (line == LinkOutcome.Clean) greeting += "\n\n" + "PhobosRadioCall_CleanLine".Translate().Resolve();
        // Radio 0.89.0: by weak-signal digital only short requests go through; nothing a tie-in adds, which may be talk.
        bool digital = RadioDigital.IsDigital(link.Mode);
        if (digital) greeting += "\n\n" + "PhobosRadioCall_DigitalOnly".Translate().Resolve();
        // Radio 0.137.0: by Morse the whole call goes through, a letter at a time.
        if (RadioMorse.IsMorse(link.Mode)) greeting += "\n\n" + "PhobosRadioCall_ByMorse".Translate().Resolve();
        if (map != null && map != negotiator.MapHeld) greeting += "\n\n" + "PhobosRadioCall_FromTheRoad".Translate(map.Parent.LabelCap.Named("HOME")).Resolve();
        var root = new DiaNode(greeting);
        if (map != null)
        {
            root.options.Add(TraderOption(negotiator, map, faction, link, line));
            root.options.Add(AidOption(negotiator, map, faction, link, line));
        }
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

    static DiaOption TraderOption(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link, LinkOutcome line)
    {
        int cost = -Faction.OfPlayer.CalculateAdjustedGoodwillChange(faction, -RadioDiplomacy.TraderGoodwill(line));
        var option = new DiaOption("PhobosRadioCall_Trader".Translate(cost.Named("GOODWILL"),
            RadioDiplomacy.TravelTicks(link.Settlement.Tile, map.Tile).ToStringTicksToPeriod().Named("TIME")).Resolve());
        if (RadioDiplomacy.TraderRefusal(map, faction) is { } refused)
        {
            option.Disable(refused);
            return option;
        }
        var kinds = new DiaNode("ChooseTraderKind".Translate(faction.leader));
        foreach (TraderKindDef kind in faction.def.caravanTraderKinds.Where(k => k.requestable))
        {
            TraderKindDef chosen = kind;
            var pick = new DiaOption(kind.LabelCap);
            if (kind.TitleRequiredToTrade != null && (negotiator.royalty == null || kind.TitleRequiredToTrade.seniority > negotiator.GetCurrentTitleSeniorityIn(faction)))
                pick.Disable("PhobosRadioCall_TitleNeeded".Translate(kind.TitleRequiredToTrade.GetLabelCapFor(negotiator).Named("TITLE")).Resolve());
            else pick.linkLateBind = () => Reply(RadioDiplomacy.RequestTrader(negotiator, map, faction, chosen, link));
            kinds.options.Add(pick);
        }
        kinds.options.Add(new DiaOption("GoBack".Translate()) { linkLateBind = () => Root(negotiator, faction, link) });
        option.link = kinds;
        return option;
    }

    static DiaOption AidOption(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link, LinkOutcome line)
    {
        int cost = -Faction.OfPlayer.CalculateAdjustedGoodwillChange(faction, -RadioDiplomacy.AidGoodwill(line));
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

    static string Percent(float share) => (share * 100f).ToString("0") + "%";
}
