using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.Framework.Space;
using Phobos.Framework.Upgrades;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a launch silo is called, holds and takes, in words (LC1, LC2 and LC5 in docs/development/launch-control.md), for the planner's menus, a plan's
/// line and its letters. It only reads; what matches a plan is the satellite kit's answer (<see cref="SpacePlans"/>).
/// </summary>
public static class SiloLines
{
    static CompSatelliteSilo? CompOf(Building? silo) => silo?.GetComp<CompSatelliteSilo>();

    /// <summary>"silo 3", or "silo 3 · Gamma" with the name the player gave it.</summary>
    public static string Name(Building? silo) => "PhobosSatSilo_Name".Translate((CompOf(silo)?.PadLabel ?? "?").Named("PAD")).Resolve();

    /// <summary>"silo 3 at Amber Eyrie"; the silo alone once it stands nowhere.</summary>
    public static string NameAndPlace(Building? silo) => silo?.Map?.Parent is { } place
        ? "PhobosSatSilo_NameAt".Translate(Name(silo).Named("SILO"), place.LabelCap.Named("PLACE")).Resolve() : Name(silo);

    /// <summary>A satellite and the parts fitted to it, by their labels.</summary>
    public static string Package(ThingDef? item, IReadOnlyCollection<string>? parts) => item == null ? "?" : parts is { Count: > 0 }
        ? "PhobosSatSilo_Package".Translate(item.label.Named("KIND"), Parts(parts).Named("PARTS")).Resolve() : item.label;

    static string Parts(IEnumerable<string> parts) =>
        parts.Select(static name => DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(name)?.label ?? name).ToCommaList(useAnd: true);

    /// <summary>What a mission sends up, in a few words: the package, and for a strike where it is aimed (Radio 0.539.0).</summary>
    public static string Goes(PhobosMission mission) => mission is PhobosStrikeMission strike
        ? "PhobosLaunchCtl_StrikeGoes".Translate(Package(strike.item, strike.fitted).Named("KIND"), strike.TargetName.Named("TARGET")).Resolve()
        : Package(mission.item, mission.fitted);

    /// <summary>What a silo holds, and what it takes where that is not any satellite.</summary>
    public static string Contents(Building silo)
    {
        if (CompOf(silo) is not { } comp) return "";
        string holds = comp.LoadedKind is not { } kind ? "PhobosSatSilo_Empty".Translate().Resolve()
            : (comp.LoadNoted ? "PhobosSatSilo_Holds" : "PhobosSatSilo_HoldsUnnoted").Translate(Package(kind, comp.LoadedFitted).Named("PACKAGE")).Resolve();
        return comp.Takes is { } takes && takes != comp.LoadedKind ? holds + ", " + "PhobosSatSilo_Takes".Translate(takes.label.Named("KIND")).Resolve() : holds;
    }

    /// <summary>
    /// A silo's row in a menu: its number and name, what it holds and takes, and why it cannot launch now. One that cannot is greyed but may still be
    /// picked [A]: a plan is for a later hour, and ten minutes of lightning now is no reason to refuse it.
    /// </summary>
    public static string MenuRow(Building silo, bool withPlace)
    {
        string row = (withPlace ? NameAndPlace(silo) : Name(silo)).CapitalizeFirst() + ": " + Contents(silo);
        return Satellites.LaunchRefusal(silo) is { } why ? (row + ". " + why).Colorize(ColoredText.SubtleGrayColor) : row;
    }

    /// <summary>Why the silo a plan is kept to does not hold what the plan wants, as a sentence; null while it does, while the silo is gone, or for a plan
    /// any silo may serve.</summary>
    public static string? Mismatch(PhobosMission launch)
    {
        if (launch.pinned is not Building { Spawned: true } silo || CompOf(silo) is not { } comp || launch.item is not { } wants) return null;
        NamedArgument name = Name(silo).CapitalizeFirst().Named("SILO"), wanted = Package(wants, launch.fitted).Named("WANTED");
        switch (SpacePlans.Fit(comp, wants, launch.fitted))
        {
            case PackageFit.Empty:
                return (comp.Takes is { } takes && takes != wants ? "PhobosSatSilo_MismatchTakes".Translate(name, takes.label.Named("KIND"), wanted)
                    : "PhobosSatSilo_MismatchEmpty".Translate(name, wanted)).Resolve();
            case PackageFit.OtherItem:
                return "PhobosSatSilo_MismatchKind".Translate(name, Package(comp.LoadedKind, comp.LoadedFitted).Named("HELD"), wanted).Resolve();
            case PackageFit.OtherParts:
                (List<string> missing, List<string> extra) = PackageRule.Differences(comp.LoadedFitted, launch.fitted);
                string says = "PhobosSatSilo_MismatchParts".Translate(name, wants.label.Named("KIND")).Resolve();
                if (missing.Count > 0) says += " " + "PhobosSatSilo_PartsMissing".Translate(Parts(missing).Named("PARTS")).Resolve();
                if (extra.Count > 0) says += " " + "PhobosSatSilo_PartsExtra".Translate(Parts(extra).Named("PARTS")).Resolve();
                return says;
            default:
                return null;
        }
    }

    /// <summary>The silos a plan could move to: those of the same home, so its orbit stays the same, that hold exactly what it wants.</summary>
    public static List<Building> Matching(PhobosMission launch, IEnumerable<Building> silos) => silos
        .Where(silo => silo != launch.pinned && silo.Map.Parent == launch.home && SpacePlans.Matches(CompOf(silo), launch.item, launch.fitted)).ToList();

    /// <summary>Where a trial goes from: "any silo at Amber Eyrie", "silo 3 at Amber Eyrie", or a boat (<see cref="FromBoat"/>).</summary>
    public static string From(TrialSatellite trial) => trial.Hull is { } hull ? FromBoat(hull)
        : trial.Silo is { } silo ? NameAndPlace(silo) : AnyAt(trial.Home);

    /// <summary>A boat's name, and whether plans from her are worked from her patrol box or from where she is now (LC25a).</summary>
    public static string FromBoat(Thing boat) => (PatrolBoxes.UsesBox(boat) ? "PhobosLaunchCtl_FromBox" : "PhobosLaunchCtl_FromHere").Translate(boat.LabelShortCap.Named("BOAT")).Resolve();

    /// <summary>"any silo at Amber Eyrie".</summary>
    public static string AnyAt(Map? home) => "PhobosSatSilo_AnyAt".Translate((home?.Parent?.LabelCap ?? "?").Named("PLACE")).Resolve();

    /// <summary>What is there to launch where a trial goes from: its silo's contents, each of its home's silos, or the satellites aboard.</summary>
    public static string ContentsOf(TrialSatellite trial, IEnumerable<Building> silos) => trial.Hull is { } hull
        ? "PhobosSatSilo_Aboard".Translate(SatelliteChoices.Aboard(hull).Select(static held => held.label).ToCommaList(useAnd: true).Named("KINDS")).Resolve()
        : trial.Silo is { } one ? Contents(one).CapitalizeFirst()
        : string.Join("\n", silos.Where(silo => silo.Map == trial.Home).Select(static silo => Name(silo).CapitalizeFirst() + ": " + Contents(silo)));

    /// <summary>Why nothing where a trial goes from holds what it tries, or null: another place holds that kind, or none does.</summary>
    public static string? TrialNote(TrialSatellite trial, IReadOnlyList<Building> silos)
    {
        NamedArgument kind = trial.Kind.label.Named("KIND");
        if (trial.Hull is { } hull) return SatelliteChoices.Aboard(hull).Contains(trial.Kind) ? null : "PhobosSatSilo_NoneAboard".Translate(kind).Resolve();
        if (trial.Silo != null ? CompOf(trial.Silo)?.LoadedKind == trial.Kind : silos.Any(silo => silo.Map == trial.Home && CompOf(silo)?.LoadedKind == trial.Kind)) return null;
        Building? other = silos.FirstOrDefault(silo => CompOf(silo)?.LoadedKind == trial.Kind);
        return other == null ? "PhobosSatSilo_NoneHolds".Translate(kind).Resolve()
            : "PhobosSatSilo_OtherHolds".Translate(NameAndPlace(other).CapitalizeFirst().Named("SILO")).Resolve();
    }
}
