using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The radio call to a hostile faction, as the game's negotiation window (Radio 0.138.0; docs/development/radio-hf-planet.md, HP4): peace, paying
/// raiders to leave, or daring them. Presentation only: each choice is one call to <see cref="RadioParley"/>, and one that cannot be made says why.
/// </summary>
public static class ParleyDialog
{
    public static DiaNode Root(Pawn negotiator, Faction faction, FactionDoctorLink link)
    {
        string greeting = "PhobosRadioParley_Greeting".Translate(link.Settlement.LabelCap.Named("SETTLEMENT"), faction.Name.Named("FACTION"),
            LinkText.OutcomeLabel(RadioDiplomacy.Line(link)).Named("LINE")).Resolve();
        if (SpeechLines.Counts(link)) greeting += "\n\n" + RadioCallDialog.Words(link);
        if (RadioMorse.IsMorse(link.Mode)) greeting += "\n\n" + "PhobosRadioCall_ByMorse".Translate().Resolve();
        var root = new DiaNode(greeting);
        // Held, not stood on: they may sit in a vehicle at home (Radio 0.139.0).
        if (negotiator.MapHeld is { } map)
        {
            string chance = RadioParley.Chance(negotiator).ToStringPercent();
            root.options.Add(Option("PhobosRadioParley_AskPeace".Translate(RadioParley.PeacePrice(faction).Named("SILVER"), chance.Named("CHANCE")).Resolve(),
                RadioParley.PeaceRefusal(map, faction), () => RadioParley.AskPeace(negotiator, map, faction, link)));
            List<Pawn> raiders = RadioParley.Raiders(map, faction);
            root.options.Add(Option("PhobosRadioParley_PayOff".Translate(RadioParley.PayoffPrice(raiders).Named("SILVER"), chance.Named("CHANCE")).Resolve(),
                RadioParley.PayoffRefusal(map, faction, raiders), () => RadioParley.PayOff(negotiator, map, faction, link)));
            if (RadioParley.DareOn) root.options.Add(DareOption(negotiator, map, faction, link));
        }
        root.options.Add(new DiaOption("(" + "Disconnect".Translate() + ")") { resolveTree = true });
        return root;
    }

    /// <summary>Daring them asks once more: it cannot be taken back.</summary>
    static DiaOption DareOption(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        var option = new DiaOption("PhobosRadioParley_Dare".Translate().Resolve());
        if (RadioParley.DareRefusal(faction) is { } refused)
        {
            option.Disable(refused);
            return option;
        }
        var sure = new DiaNode("PhobosRadioParley_DareSure".Translate(faction.Name.Named("FACTION"), RadioRulesDef.Current.dareHours.max.Named("HOURS")).Resolve());
        sure.options.Add(Option("PhobosRadioParley_DareYes".Translate().Resolve(), null, () => RadioParley.Dare(negotiator, map, faction, link)));
        sure.options.Add(new DiaOption("GoBack".Translate()) { linkLateBind = () => Root(negotiator, faction, link) });
        option.link = sure;
        return option;
    }

    static DiaOption Option(string label, string? refused, System.Func<string> choose)
    {
        var option = new DiaOption(label);
        if (refused != null) option.Disable(refused);
        else option.linkLateBind = () => RadioCallDialog.ReplyNode(choose());
        return option;
    }
}
