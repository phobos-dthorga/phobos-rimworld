using Phobos.Framework;
using Phobos.Framework.Kit;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Launch control's one table of terms (Radio 0.547.0; LC65 and the lookup half of LC83 in docs/development/launch-control.md): each thing the
/// screen names has one name in each display mode, plain words in Plain, the trade's words in Engineer, and Operator between (the owner's card
/// of 23 Dec 2026: "Three sets, as proposed"). The mode is the Radio's own <b>Display mode</b> setting; no setting is added. Every text that
/// names one of these asks here, so the timeline, the planned launch, the steps and a boat's page say the same word.
/// <para>The words are in PhobosRadio_LaunchTerms.xml, three keys a term (<c>_Plain</c>, <c>_Operator</c>, <c>_Engineer</c>), each with the same
/// placeholders; tests/test_launch_terms.py holds them to that. Since Radio 0.550.0 (the rest of LC83) the words a player may not know have one explanation
/// each too (<c>_Explained</c>): their tips read it, and the guide's page "Reading launch control" lists the same words, held to this table by the same
/// test.</para>
/// </summary>
public static class LaunchTerms
{
    static readonly KitTerm BestTimeTerm = new("PhobosLaunchTerm_BestTime_Plain", "PhobosLaunchTerm_BestTime_Operator", "PhobosLaunchTerm_BestTime_Engineer");
    static readonly KitTerm IsBestTerm = new("PhobosLaunchTerm_IsBest_Plain", "PhobosLaunchTerm_IsBest_Operator", "PhobosLaunchTerm_IsBest_Engineer");
    static readonly KitTerm BestIsTerm = new("PhobosLaunchTerm_BestIs_Plain", "PhobosLaunchTerm_BestIs_Operator", "PhobosLaunchTerm_BestIs_Engineer");
    static readonly KitTerm OrderTerm = new("PhobosLaunchTerm_Order_Plain", "PhobosLaunchTerm_Order_Operator", "PhobosLaunchTerm_Order_Engineer");
    static readonly KitTerm PlanLineTerm = new("PhobosLaunchTerm_PlanLine_Plain", "PhobosLaunchTerm_PlanLine_Operator", "PhobosLaunchTerm_PlanLine_Engineer");
    static readonly KitTerm PlanLineHeldTerm = new("PhobosLaunchTerm_PlanLineHeld_Plain", "PhobosLaunchTerm_PlanLineHeld_Operator", "PhobosLaunchTerm_PlanLineHeld_Engineer");
    static readonly KitTerm WithLaunchTerm = new("PhobosLaunchTerm_WithLaunch_Plain", "PhobosLaunchTerm_WithLaunch_Operator", "PhobosLaunchTerm_WithLaunch_Engineer");
    static readonly KitTerm ThisLaunchTerm = new("PhobosLaunchTerm_ThisLaunch_Plain", "PhobosLaunchTerm_ThisLaunch_Operator", "PhobosLaunchTerm_ThisLaunch_Engineer");
    static readonly KitTerm HoldTerm = new("PhobosLaunchTerm_Hold_Plain", "PhobosLaunchTerm_Hold_Operator", "PhobosLaunchTerm_Hold_Engineer");
    static readonly KitTerm HoldNotTerm = new("PhobosLaunchTerm_HoldNot_Plain", "PhobosLaunchTerm_HoldNot_Operator", "PhobosLaunchTerm_HoldNot_Engineer");

    // The words that are explained, in the order the guide's page lists them.
    public static readonly KitDefinedTerm BestTimeWord = new(new("PhobosLaunchTerm_BestTimeName_Plain", "PhobosLaunchTerm_BestTimeName_Operator", "PhobosLaunchTerm_BestTimeName_Engineer"), "PhobosLaunchTerm_BestTimeName_Explained");
    public static readonly KitDefinedTerm ThisLaunchWord = new(new("PhobosLaunchTerm_ThisLaunch_Plain", "PhobosLaunchTerm_ThisLaunch_Operator", "PhobosLaunchTerm_ThisLaunch_Engineer"), "PhobosLaunchTerm_ThisLaunch_Explained");
    public static readonly KitDefinedTerm OrderWord = new(new("PhobosLaunchTerm_Order_Plain", "PhobosLaunchTerm_Order_Operator", "PhobosLaunchTerm_Order_Engineer"), "PhobosLaunchTerm_Order_Explained");
    public static readonly KitDefinedTerm HoldWord = new(new("PhobosLaunchTerm_HoldName_Plain", "PhobosLaunchTerm_HoldName_Operator", "PhobosLaunchTerm_HoldName_Engineer"), "PhobosLaunchTerm_HoldName_Explained");
    public static readonly KitDefinedTerm HeadingWord = new(new("PhobosLaunchTerm_Heading_Plain", "PhobosLaunchTerm_Heading_Operator", "PhobosLaunchTerm_Heading_Engineer"), "PhobosLaunchTerm_Heading_Explained");
    public static readonly KitDefinedTerm InclinationWord = new(new("PhobosLaunchTerm_Inclination_Plain", "PhobosLaunchTerm_Inclination_Operator", "PhobosLaunchTerm_Inclination_Engineer"), "PhobosLaunchTerm_Inclination_Explained");
    public static readonly KitDefinedTerm SlotWord = new(new("PhobosLaunchTerm_Slot_Plain", "PhobosLaunchTerm_Slot_Operator", "PhobosLaunchTerm_Slot_Engineer"), "PhobosLaunchTerm_Slot_Explained");
    public static readonly KitDefinedTerm FootprintWord = new(new("PhobosLaunchTerm_Footprint_Plain", "PhobosLaunchTerm_Footprint_Operator", "PhobosLaunchTerm_Footprint_Engineer"), "PhobosLaunchTerm_Footprint_Explained");
    public static readonly KitDefinedTerm LongestGapWord = new(new("PhobosLaunchTerm_LongestGap_Plain", "PhobosLaunchTerm_LongestGap_Operator", "PhobosLaunchTerm_LongestGap_Engineer"), "PhobosLaunchTerm_LongestGap_Explained");

    /// <summary>Gives a place on the screen a word's tip: its name, what it means and what else it is called; after <paramref name="first"/>, where that
    /// place has something of its own to say.</summary>
    public static void TipOn(UnityEngine.Rect rect, KitDefinedTerm word, string? first = null)
    {
        KitTerms.TipOn(rect, word, Mode, first);
        if (Mouse.IsOver(rect) && Seen.Wants("radio.launch-control-words", null, Mode.ToString())) Seen.Note("radio.launch-control-words", null, KitTerms.Tip(word, Mode), Mode.ToString());
    }

    /// <summary>Whether the screen speaks plain words, which leave a satellite's inclination out.</summary>
    public static bool Plainly => Mode == KitWording.Plain;

    /// <summary>Where a geostationary satellite stands, as a noun: "position", or "slot".</summary>
    public static string Slot => KitTerms.Name(SlotWord, Mode);

    static KitWording Mode => (KitWording)(int)RadioMod.Settings.displayMode;

    /// <summary>The time that gives the most cover, as the head of its line: "Best time:".</summary>
    public static string BestTime => BestTimeTerm.Key(Mode).Translate().Resolve();

    /// <summary>Under a launch's time: that it is the best time for a place.</summary>
    public static string IsBest(NamedArgument place) => IsBestTerm.Key(Mode).Translate(place).Resolve();

    /// <summary>Under a launch's time once the player has moved it: when the best time is.</summary>
    public static string BestIs(NamedArgument hours) => BestIsTerm.Key(Mode).Translate(hours).Resolve();

    /// <summary>The switch for whether a satellite launches without the player: "Launch by itself".</summary>
    public static string Order => OrderTerm.Key(Mode).Translate().Resolve();

    /// <summary>A planned satellite launch in one line, with when it goes.</summary>
    public static string PlanLine(NamedArgument kind, NamedArgument place, NamedArgument where, NamedArgument hours) =>
        PlanLineTerm.Key(Mode).Translate(kind, place, where, hours).Resolve();

    /// <summary>The same for one that is waiting past its time, with how much longer it may.</summary>
    public static string PlanLineHeld(NamedArgument kind, NamedArgument place, NamedArgument where, NamedArgument hours) =>
        PlanLineHeldTerm.Key(Mode).Translate(kind, place, where, hours).Resolve();

    /// <summary>The head of the figures a launch being planned would give: "With this launch".</summary>
    public static string WithLaunch => WithLaunchTerm.Key(Mode).Translate().Resolve();

    /// <summary>The launch being planned, in two words, for a tip and a key: "this launch".</summary>
    public static string ThisLaunch => ThisLaunchTerm.Key(Mode).Translate().Resolve();

    /// <summary>How long a launch waits if it is not ready: "Wait up to 6 h", or that it does not wait.</summary>
    public static string Hold(int hours) =>
        (hours == 0 ? HoldNotTerm.Key(Mode).Translate() : HoldTerm.Key(Mode).Translate(hours.Named("HOURS"))).Resolve();
}
