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
/// placeholders; tests/test_launch_terms.py holds them to that. The tips that say a term's other names, and the guide's list of them, are slice
/// lc-s11's.</para>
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
