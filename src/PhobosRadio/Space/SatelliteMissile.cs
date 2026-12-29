using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>The anti-satellite missile launcher's figures (Radio 0.421.0; docs/development/recon-satellites.md, RS23's missile). Every figure authored.</summary>
public class CompProperties_SatelliteMissileLauncher : CompProperties
{
    /// <summary>The launch looks: hot from its tube, cold from the silo once that upgrade is fitted (the owner's card: "Both, by launcher upgrade").</summary>
    public PhobosLaunchLookDef? hotLook;
    public PhobosLaunchLookDef? coldLook;
    public PhobosBuildingUpgradeDef? silo;
    /// <summary>
    /// The highest orbit it reaches, in metres [authored, near the reach of real direct-ascent tests: China's SC-19 test of 2007 met its target at
    /// about 865 km, after the Secure World Foundation's fact sheet; see docs/development/radar-and-air-defence.md's sources].
    /// </summary>
    public double reachMetres = 1_000_000;
    /// <summary>How long it takes to climb to its target, in ticks: about a quarter of an hour [authored].</summary>
    public int flightTicks = 600;
    /// <summary>The rising missile's picture, pointing up.</summary>
    [NoTranslate] public string bodyTexPath = "";

    public CompProperties_SatelliteMissileLauncher() => compClass = typeof(CompSatelliteMissileLauncher);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (hotLook == null) yield return "needs a hotLook";
        if (silo != null && coldLook == null) yield return "a silo upgrade needs a coldLook";
        if (!parentDef.comps.Any(c => c is CompProperties_Refuelable)) yield return "a missile launcher is loaded as fuel, so it needs a CompProperties_Refuelable";
    }
}

/// <summary>
/// A ground-to-orbit missile launcher (Radio 0.421.0; docs/development/recon-satellites.md, RS23's missile; the owner's cards of 12 Dec 2026). It fires
/// only at a hostile faction's recon satellite the colony knows of (with "Orbital objects are found only by radar", radar must have found it), so no
/// goodwill is lost: the war is already on. A colonist loads a missile as its fuel. The player picks the satellite; the launcher then fires the first
/// time that satellite is over its home with the flight's time still left in the pass, and the satellite is destroyed as the missile reaches it
/// (<see cref="GameComponent_PhobosWatchers"/> keeps the shot, so a save made in flight keeps it). No roll: it reaches what it is fired at.
/// A hot launch from its tube blasts round it (the Framework's backblast); the silo upgrade launches it cold, sparing whoever stands near.
/// <para>Since Radio 0.605.0 it may also be aimed at a place in orbit that a mod put there (docs/development/things-in-orbit.md, TO9 to TO13): what may be
/// struck, the hour's warning to anybody who is not an enemy and what follows are <see cref="OrbitStrikes"/>'; the order and the shot are the same.</para>
/// <para>Since Radio 0.606.0 the order may be given in advance, for an enemy that is on its way into orbit (TO15): it stands until that enemy comes, and
/// ends with a word where it does not.</para>
/// <para>Cost: nothing while no shot is ordered. Ordered, every 250 ticks: the target's kept pass over the home, and whether it is still hostile; an order
/// in advance asks whether that enemy is still coming.</para>
/// </summary>
public class CompSatelliteMissileLauncher : ThingComp
{
    // A recon satellite, or a place in orbit since Radio 0.605.0.
    WorldObject? target;
    /// <summary>When the hour given to the people of a place that is not an enemy's ends, in game ticks; 0 where none was given.</summary>
    int warnedUntil;
    /// <summary>What an order in advance waits for, by name; null where none was given. Never set together with a target.</summary>
    string? awaited;

    public CompProperties_SatelliteMissileLauncher Props => (CompProperties_SatelliteMissileLauncher)props;

    public WorldObject? Target => target;

    bool Warned => warnedUntil > 0;

    bool Loaded => parent.TryGetComp<CompRefuelable>() is { Fuel: >= 1f };

    bool Cold => Props.silo != null && parent.TryGetComp<CompPhobosBuildingUpgrades>()?.Has(Props.silo) == true;

    /// <summary>When it could fire at a satellite from here, and how long off that is, in ticks (0: now).</summary>
    public (InterceptChance Chance, int Ticks) ChanceAt(WorldObject_PhobosWatcherSatellite satellite)
    {
        if (parent.Map is not { } map || satellite.TrackOver(map.Tile) is not { } track) return (InterceptChance.NeverOver, 0);
        double clock = satellite.Clock;
        (double rises, double sets) = track.PassAt(clock);
        InterceptChance chance = InterceptRule.Chance(InterceptRule.InReach(satellite.HeightMetres, Props.reachMetres), true, track.Always, clock, rises, sets, Props.flightTicks);
        if (chance != InterceptChance.Later) return (chance, 0);
        // Too little left of the pass under way: the next one.
        if (rises <= clock) (rises, _) = track.PassAt(sets + 1);
        return (chance, (int)System.Math.Max(0, rises - clock));
    }

    /// <summary>Why it cannot be ordered to fire at all now, or null.</summary>
    string? Refusal()
    {
        if (!Loaded) return "PhobosRadioMissile_NotLoaded".Translate().Resolve();
        if (parent.TryGetComp<CompPowerTrader>() is { PowerOn: false }) return "PhobosRadioMissile_NoPower".Translate().Resolve();
        if (awaited != null || Targets().Any() || OrbitStrikes.On && (OrbitStrikes.Known().Any() || OrbitThings.Coming() != null)) return null;
        return (OrbitStrikes.On ? "PhobosOrbitStrike_NothingKnown" : "PhobosRadioMissile_NoTargets").Translate().Resolve();
    }

    /// <summary>The satellites it may be aimed at: hostile factions' recon satellites the colony knows of, working or not, and none a missile is already on its way to.</summary>
    static IEnumerable<WorldObject_PhobosWatcherSatellite> Targets() =>
        Watchers.Known().Where(static one => one.Faction != null && one.Faction.HostileTo(Faction.OfPlayer) && GameComponent_PhobosWatchers.Current?.Shot(one) != true);

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        var fire = new Command_Action
        {
            defaultLabel = (OrbitStrikes.On ? "PhobosOrbitStrike_FireLabel" : "PhobosRadioMissile_FireLabel").Translate(),
            defaultDesc = (OrbitStrikes.On ? "PhobosOrbitStrike_FireDesc" : "PhobosRadioMissile_FireDesc").Translate((Props.reachMetres / 1000.0).ToString("#,0").Named("KM")),
            icon = TexCommand.Attack,
            action = () => Find.WindowStack.Add(new FloatMenu(Options())),
        };
        if (Refusal() is { } why) fire.Disable(why);
        yield return fire;
        if (target != null || awaited != null)
            yield return new Command_Action
            {
                defaultLabel = (Warned ? "PhobosOrbitStrike_CallOffLabel" : "PhobosRadioMissile_CancelLabel").Translate(),
                defaultDesc = Warned
                    ? "PhobosOrbitStrike_CallOffDesc".Translate(target!.LabelCap.Named("THING"), OrbitStrikes.CalledOffGoodwill.Named("GOODWILL"))
                    : "PhobosRadioMissile_CancelDesc".Translate((target?.Label ?? awaited).Named("SATELLITE")),
                icon = TexCommand.ClearPrioritizedWork,
                action = HoldFire,
            };
    }

    /// <summary>The player stands it down; one whose target was warned costs a little goodwill (TO12).</summary>
    void HoldFire()
    {
        if (target != null && Warned) OrbitStrikes.CalledOff(target, parent);
        Forget();
    }

    void Forget() => (target, warnedUntil, awaited) = (null, 0, null);

    List<FloatMenuOption> Options()
    {
        var options = new List<FloatMenuOption>();
        foreach (WorldObject_PhobosWatcherSatellite satellite in Targets())
        {
            (InterceptChance chance, int ticks) = ChanceAt(satellite);
            NamedArgument name = satellite.Label.Named("SATELLITE");
            string text = chance switch
            {
                InterceptChance.Now => "PhobosRadioMissile_OptionNow".Translate(name).Resolve(),
                InterceptChance.Later => "PhobosRadioMissile_OptionLater".Translate(name, ticks.ToStringTicksToPeriod().Named("TIME")).Resolve(),
                InterceptChance.TooHigh => "PhobosRadioMissile_OptionTooHigh".Translate(name).Resolve(),
                _ => "PhobosRadioMissile_OptionNever".Translate(name).Resolve(),
            };
            WorldObject_PhobosWatcherSatellite chosen = satellite;
            options.Add(chance is InterceptChance.Now or InterceptChance.Later
                ? new FloatMenuOption(text, () => Order(chosen))
                : new FloatMenuOption(text, null));
        }
        if (OrbitStrikes.On)
        {
            AddComing(options);
            AddPlaces(options);
        }
        if (options.Count == 0) options.Add(new FloatMenuOption(OrbitStrikes.On ? "PhobosOrbitStrike_NothingKnown".Translate() : "PhobosRadioMissile_NoTargets".Translate(), null));
        return options;
    }

    /// <summary>An enemy on its way into orbit: the order may be given now (TO15).</summary>
    void AddComing(List<FloatMenuOption> options)
    {
        if (OrbitThings.Coming() is not { } coming) return;
        NamedArgument name = coming.Name.Named("THING"), time = coming.Ticks.ToStringTicksToPeriod().Named("TIME");
        options.Add(awaited == null
            ? new FloatMenuOption("PhobosOrbitStrike_OptionComing".Translate(name, time), () => Await(coming))
            : new FloatMenuOption("PhobosOrbitStrike_OptionNo".Translate(name, "PhobosOrbitStrike_AlreadyAimed".Translate().Named("REASON")), null));
    }

    /// <summary>
    /// The places in orbit the colony knows of, enemies first (TO9). One that cannot be struck stays, greyed, with its reason; rocks and what no source
    /// speaks for share one line at the end.
    /// </summary>
    void AddPlaces(List<FloatMenuOption> options)
    {
        int rocks = 0;
        var places = new List<(int Rank, WorldObject Thing)>();
        foreach (WorldObject thing in OrbitStrikes.Known())
        {
            if (!OrbitStrikes.Target(thing)) rocks++;
            else
                places.Add((OrbitStrikes.Stand(thing, out _) switch
                {
                    OrbitStand.Hostile => 0,
                    OrbitStand.Nobody => 1,
                    OrbitStand.Unknown => 2,
                    OrbitStand.Peace => 3,
                    _ => 4,
                }, thing));
        }
        // A greyed line stands with its own kind, below the ones that can be picked.
        foreach ((int rank, WorldObject thing, string? why) in places.Select(x => (x.Rank, x.Thing, Why: WhyNot(x.Thing))).OrderBy(x => x.Why != null).ThenBy(x => x.Rank)
            .ThenBy(x => x.Thing.LabelCap))
        {
            NamedArgument name = thing.LabelCap.Named("THING");
            if (why != null)
            {
                options.Add(new FloatMenuOption("PhobosOrbitStrike_OptionNo".Translate(name, why.Named("REASON")), null));
                continue;
            }
            string text = (rank switch
            {
                0 => "PhobosOrbitStrike_OptionEnemy",
                1 => "PhobosOrbitStrike_OptionNobody",
                2 => "PhobosOrbitStrike_OptionUnknown",
                _ => "PhobosOrbitStrike_OptionPeace",
            }).Translate(name);
            if (OrbitStrikes.HitsLeft(thing) is { } hits) text += " " + "PhobosOrbitStrike_OptionHits".Translate(hits.Named("HITS"));
            WorldObject chosen = thing;
            options.Add(new FloatMenuOption(text, () => Choose(chosen)));
        }
        if (rocks > 0) options.Add(new FloatMenuOption("PhobosOrbitStrike_OptionRocks".Translate(rocks.Named("COUNT")), null));
    }

    /// <summary>Why a place cannot be picked now, or null.</summary>
    string? WhyNot(WorldObject thing)
    {
        if (OrbitStrikes.Never(thing) is { } never) return never;
        if (thing == target) return "PhobosOrbitStrike_AlreadyAimed".Translate().Resolve();
        if (GameComponent_PhobosWatchers.Current?.Shot(thing) == true) return "PhobosOrbitStrike_OnItsWay".Translate().Resolve();
        if (parent.Map is not { } map) return null;
        if (Waits(OrbitStrikes.Aim(map, thing, Props.reachMetres)) is { } waits) return waits;
        return OrbitStrikes.NeedsWarning(thing) && !GuardWatch.HasGuardStation(map) ? "PhobosOrbitStrike_NoGuardRadio".Translate().Resolve() : null;
    }

    /// <summary>What keeps the missile from leaving, as a reason; null where nothing does.</summary>
    string? Waits(OrbitAim aim) => aim switch
    {
        OrbitAim.TooFar => "PhobosOrbitStrike_TooFar".Translate((Props.reachMetres / 1000.0).ToString("#,0").Named("KM")).Resolve(),
        OrbitAim.NotSeen => "PhobosOrbitStrike_NotSeen".Translate().Resolve(),
        _ => null,
    };

    /// <summary>The player picks a place: an enemy's or nobody's at once, anybody else's only after a question, and then an hour's warning (TO11, TO12).</summary>
    void Choose(WorldObject thing)
    {
        if (!OrbitStrikes.NeedsWarning(thing))
        {
            Order(thing);
            return;
        }
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(OrbitStrikes.Question(thing), () =>
        {
            if (WhyNot(thing) != null || Refusal() != null) return;
            Order(thing, warn: true);
        }, destructive: true, "PhobosOrbitStrike_AskTitle".Translate(thing.LabelCap.Named("THING"))));
    }

    void Order(WorldObject satellite, bool warn = false)
    {
        // A place warned before and now passed over for another was threatened for nothing.
        HoldFire();
        target = satellite;
        warnedUntil = warn ? Find.TickManager.TicksGame + OrbitStrikes.WarningTicks : 0;
        if (warn) OrbitStrikes.CallOnGuard(satellite, parent);
        TellWhoIsNear();
        if (CanLeave()) Fire();
    }

    /// <summary>The order in advance: the missile waits for an enemy that is on its way (TO15).</summary>
    void Await(ComingToOrbit coming)
    {
        HoldFire();
        awaited = coming.Name;
        TellWhoIsNear();
        if (Seen.Wants("radio.orbit-strike-awaited", parent, "ordered"))
            Seen.Note("radio.orbit-strike-awaited", parent, coming.Name, "ordered", new[] { new KeyValuePair<string, double>("hoursAhead", coming.Ticks / (double)GenDate.TicksPerHour) });
    }

    /// <summary>
    /// An order in advance, each time it is looked at: kept while its enemy is on its way, an order like any other once it is here, and off with a word
    /// where it does not come (the player's ship got away, or paid).
    /// </summary>
    void LookForAwaited()
    {
        bool off = !OrbitStrikes.On;
        if (!off && OrbitThings.Coming() != null) return;
        string name = awaited!;
        awaited = null;
        if (off || OrbitThings.Came() is not { } came)
        {
            Messages.Message("PhobosOrbitStrike_Lost".Translate(name.Named("THING"), (off ? "PhobosOrbitStrike_LostOff" : "PhobosOrbitStrike_LostNotComing").Translate().Named("REASON")),
                parent, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        target = came;
        // Said once, since the crew counts on it: the missile that was to leave now cannot yet.
        string? waits = Refusal() ?? (parent.Map is { } map ? Waits(OrbitStrikes.Aim(map, came, Props.reachMetres)) : null);
        if (Seen.WantsResult("radio.orbit-strike-came", target == came && OrbitStrikes.Lost(came, warned: false) == null, parent))
            Seen.Result("radio.orbit-strike-came", target == came && OrbitStrikes.Lost(came, warned: false) == null, parent, came.LabelCap + ", " + (waits ?? "can leave"));
        if (waits != null)
            Messages.Message("PhobosOrbitStrike_CameWaits".Translate(came.LabelCap.Named("THING"), waits.Named("REASON")), parent, MessageTypeDefOf.CautionInput, historical: false);
    }

    /// <summary>Whoever stands where a hot launch would blast them is named by number as the order is given.</summary>
    void TellWhoIsNear()
    {
        List<Pawn> near = parent.TryGetComp<CompPhobosBackblast>()?.ColonistsInReach() ?? new List<Pawn>();
        if (!Cold && near.Count > 0)
            Messages.Message("PhobosRadioMissile_PeopleNear".Translate(near.Count.Named("COUNT")), parent, MessageTypeDefOf.CautionInput, historical: false);
    }

    /// <summary>Whether the missile can leave for its target this moment: the hour's warning over, and the target where it can be hit.</summary>
    bool CanLeave() => target switch
    {
        null => false,
        WorldObject_PhobosWatcherSatellite satellite => ChanceAt(satellite).Chance == InterceptChance.Now,
        _ => Find.TickManager.TicksGame >= warnedUntil && parent.Map is { } map && OrbitStrikes.Aim(map, target, Props.reachMetres) == OrbitAim.Now,
    };

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (awaited != null) LookForAwaited();
        if (target == null) return;
        if (target is WorldObject_PhobosWatcherSatellite satellite)
        {
            if (satellite.Destroyed || satellite.Faction == null || !satellite.Faction.HostileTo(Faction.OfPlayer) || !satellite.KnownToPlayer)
            {
                Messages.Message("PhobosRadioMissile_Called".Translate(satellite.Label.Named("SATELLITE")), parent, MessageTypeDefOf.NeutralEvent, historical: false);
                Forget();
                return;
            }
        }
        else if (OrbitStrikes.Lost(target, Warned) is { } why)
        {
            Messages.Message("PhobosOrbitStrike_Lost".Translate(target.LabelCap.Named("THING"), why.Named("REASON")), parent, MessageTypeDefOf.NeutralEvent, historical: false);
            Forget();
            return;
        }
        if (CanLeave() && Refusal() == null) Fire();
    }

    /// <summary>Spends the missile, keeps the shot, plays the launch, and blasts at a hot one.</summary>
    void Fire()
    {
        if (target == null || parent.Map is not { } map || GameComponent_PhobosWatchers.Current is not { } watchers) return;
        WorldObject aimed = target;
        bool warned = Warned;
        Forget();
        parent.TryGetComp<CompRefuelable>().ConsumeFuel(1f);
        watchers.Shoot(aimed, map, Find.TickManager.TicksGame + Props.flightTicks, warned);
        bool cold = Cold;
        Material? body = Props.bodyTexPath.NullOrEmpty() ? null : LaunchKit.BodyMaterial(Props.bodyTexPath);
        // Framework 0.636.0: the kit opens the hatch for a cold look and blasts for a hot one.
        LaunchKit.PlayFrom(parent, cold ? Props.coldLook! : Props.hotLook!, body);
        Messages.Message("PhobosRadioMissile_Launched".Translate(aimed.Label.Named("SATELLITE"), Props.flightTicks.ToStringTicksToPeriod().Named("TIME")),
            parent, MessageTypeDefOf.NeutralEvent, historical: false);
        string how = cold ? "cold" : "hot";
        if (Seen.Wants("radio.satellite-missile-launch", parent, how)) Seen.Note("radio.satellite-missile-launch", parent, aimed.Label, how);
    }

    public override string? CompInspectStringExtra()
    {
        if (awaited != null) return AwaitedLine(awaited);
        if (target == null) return null;
        if (target is not WorldObject_PhobosWatcherSatellite satellite) return PlaceLine(target);
        (InterceptChance chance, int ticks) = ChanceAt(satellite);
        return chance == InterceptChance.Later
            ? "PhobosRadioMissile_AimedLater".Translate(target.Label.Named("SATELLITE"), ticks.ToStringTicksToPeriod().Named("TIME")).Resolve()
            : "PhobosRadioMissile_AimedNow".Translate(target.Label.Named("SATELLITE")).Resolve();
    }

    /// <summary>The order in advance, with the time left, and what would keep the missile here if it came now.</summary>
    string AwaitedLine(string name)
    {
        int ticks = OrbitThings.Coming()?.Ticks ?? 0;
        string line = "PhobosOrbitStrike_AimedComing".Translate(name.Named("THING"), ticks.ToStringTicksToPeriod().Named("TIME")).Resolve();
        return (Refusal() ?? (OrbitThings.Eyes() == null ? "PhobosOrbitStrike_NotSeen".Translate().Resolve() : null)) is { } lacks ? line + "\n" + lacks : line;
    }

    /// <summary>What an order at a place in orbit waits for: the hour's warning, or whatever keeps the missile from leaving.</summary>
    string PlaceLine(WorldObject place)
    {
        NamedArgument name = place.LabelCap.Named("THING");
        int left = warnedUntil - Find.TickManager.TicksGame;
        if (left > 0) return "PhobosOrbitStrike_AimedWarned".Translate(name, left.ToStringTicksToPeriod().Named("TIME")).Resolve();
        string? waits = Refusal() ?? (parent.Map is { } map ? Waits(OrbitStrikes.Aim(map, place, Props.reachMetres)) : null);
        return waits == null ? "PhobosOrbitStrike_AimedNow".Translate(name).Resolve() : "PhobosOrbitStrike_AimedWaits".Translate(name, waits.Named("REASON")).Resolve();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        // The keys are from when only a satellite could be aimed at; a save holds a reference to any world object under them.
        Scribe_References.Look(ref target, "PhobosMissileTarget");
        Scribe_Values.Look(ref warnedUntil, "PhobosMissileWarnedUntil");
        Scribe_Values.Look(ref awaited, "PhobosMissileAwaited");
    }
}

/// <summary>
/// A missile on its way up at a satellite (Radio 0.421.0) or a place in orbit (0.605.0): what it was fired at, from which home, when it gets there, and
/// whether its people were warned. Saved.
/// </summary>
public class SatelliteMissileShot : IExposable
{
    public WorldObject? satellite;
    public Map? from;
    public int arrives;
    /// <summary>What it was called as the missile left, for a place that is gone when the missile gets there.</summary>
    public string what = "";
    public bool warned;

    public void ExposeData()
    {
        Scribe_References.Look(ref satellite, "satellite");
        Scribe_References.Look(ref from, "from");
        Scribe_Values.Look(ref arrives, "arrives");
        Scribe_Values.Look(ref what!, "what", "");
        Scribe_Values.Look(ref warned, "warned");
    }
}
