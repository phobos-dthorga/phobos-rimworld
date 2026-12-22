using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A strike being planned in launch control (LC23c in docs/development/launch-control.md, Radio 0.539.0): which missile, from which home or silo, or since
/// Radio 0.541.0 which boat and how many at once (LC28 and LC29), at which place and when, with the sums that follow: how far, how long it flies, and how much warning the target's radar would have. Never saved: it lives while
/// launch control is open, and becomes a <see cref="PhobosStrikeMission"/> once planned.
/// <para>Cost: the sums are worked out on each change and once every <see cref="ReadEvery"/> ticks while a strike's steps are shown: one distance, one look
/// for what stands on a tile, and one flight followed in <see cref="MissileWarningRule.Steps"/> steps.</para>
/// </summary>
public sealed class StrikeTrial
{
    const int ReadEvery = WorldComponent_PhobosMissions.LookTicks;
    int readTick = -99999;

    /// <summary>The missile.</summary>
    public ThingDef Load { get; private set; }
    /// <summary>The home it goes from; null for one from a boat.</summary>
    public Map? Home { get; private set; }
    /// <summary>The boat it goes from, or null.</summary>
    public Thing? Hull { get; private set; }
    /// <summary>The one silo it is kept to; null for any of its home.</summary>
    public IPhobosLaunchPoint? Only { get; private set; }
    /// <summary>The place it is aimed at; invalid until one is picked.</summary>
    public PlanetTile Target { get; private set; } = PlanetTile.Invalid;
    /// <summary>When it is to launch, in absolute ticks.</summary>
    public long LaunchTick { get; private set; }
    /// <summary>Raised with each change, so what was drawn from it is drawn again.</summary>
    public int Version { get; private set; }

    /// <summary>Why it cannot be aimed there, or null; null too while no place is picked.</summary>
    public string? Refusal { get; private set; }
    /// <summary>The faction it would turn into an enemy, or null.</summary>
    public Faction? StartsWarWith { get; private set; }
    /// <summary>How many of the missile go at once; more than one only from a boat.</summary>
    public int Missiles { get; private set; } = 1;
    /// <summary>How many decoys leave ahead of them; only from a boat.</summary>
    public int Decoys { get; private set; }
    /// <summary>How far it is from the furthest corner of her patrol box, in km, where that is further than the missile reaches; else null.</summary>
    public double? PartOutKm { get; private set; }
    public double Km { get; private set; }
    public int FlightTicks { get; private set; }
    /// <summary>The ticks of warning the target's radar has; null where it has none.</summary>
    public int? WarningTicks { get; private set; }

    /// <summary>The most of either kind in one salvo [authored]: as many as the largest boats had launch tubes.</summary>
    public const int MostTogether = 20;

    PlanetTile workedFrom = PlanetTile.Invalid;

    StrikeTrial(Map? home, Thing? hull, ThingDef load) => (Home, Hull, Load, LaunchTick) = (home, hull, load, Find.TickManager.TicksAbs);

    /// <summary>Where it is worked from: its home, or for a boat her patrol box or where she is now (LC25a).</summary>
    public PlanetTile FromTile => Hull != null ? PatrolBoxes.PlaceOf(Hull) : Home?.Tile ?? PlanetTile.Invalid;

    /// <summary>Where it goes from, in words.</summary>
    public string FromName => Hull != null ? SiloLines.FromBoat(Hull) : Only is { } only ? only.PadName : SiloLines.AnyAt(Home);

    /// <summary>How many plans it makes.</summary>
    public int Together => Missiles + Decoys;

    /// <summary>The decoy that may go ahead of it, one she carries before any other; null where it is a decoy itself, or there is none.</summary>
    public ThingDef? Decoy => Hull == null || IsDecoy(Load) ? null : Loads().Where(IsDecoy).OrderByDescending(kind => Aboard(Hull, kind)).FirstOrDefault();

    static bool IsDecoy(ThingDef load) => PhobosLaunchLoadExtension.Of(load) is { warhead: WarheadKind.Decoy };

    /// <summary>The order they leave her in (LC29).</summary>
    public string SalvoWords => Decoys > 0 && Decoy is { } decoy
        ? "PhobosLaunchCtl_SalvoOrder".Translate(Decoys.Named("DECOYS"), decoy.label.Named("DECOY"), Missiles.Named("COUNT"), Load.label.Named("KIND")).Resolve()
        : "PhobosLaunchCtl_SalvoPlain".Translate(Missiles.Named("COUNT"), Load.label.Named("KIND")).Resolve();

    /// <summary>The player's boats a strike may be planned from, among those the board found (once an hour).</summary>
    public static List<Thing> Boats() => LaunchBoard.Boats().Where(static boat => boat.Faction == Faction.OfPlayer && LaunchPoints.Of(boat).Any(static point => point is IPhobosStrikePoint)).ToList();

    /// <summary>How many of a missile a boat's tubes hold.</summary>
    public static int Aboard(Thing hull, ThingDef load) =>
        LaunchPoints.Of(hull).Where(point => point.Held == load).Sum(point => PatrolBoxes.BoatOf(hull)?.CountIn(point.Slot) ?? 1);

    /// <summary>A new one, from the first home with a strike silo and with what a silo there holds, else from the first boat with launch tubes; null with neither.</summary>
    public static StrikeTrial? New()
    {
        if (Silos().FirstOrDefault() is not { } first || first.Owner.Map is not { } home)
            return Boats().FirstOrDefault() is { } boat && (LoadAboard(boat) ?? Loads().FirstOrDefault()) is { } carried ? new StrikeTrial(null, boat, carried) : null;
        ThingDef? load = Silos().FirstOrDefault(point => point.Owner.Map == home && point.Held != null)?.Held ?? first.ChosenLoad ?? Loads().FirstOrDefault();
        return load == null ? null : new StrikeTrial(home, null, load);
    }

    /// <summary>The first missile a boat holds, one with a warhead before a decoy; null with none.</summary>
    static ThingDef? LoadAboard(Thing boat) => Loads().Where(load => Aboard(boat, load) > 0).OrderBy(static load => IsDecoy(load) ? 1 : 0).FirstOrDefault();

    /// <summary>Every silo of the colony's homes a strike may be planned from, home by home and by number.</summary>
    public static IEnumerable<IPhobosStrikePoint> Silos() =>
        Find.Maps.Where(static map => map.IsPlayerHome).SelectMany(static map => LaunchPoints.On(map).OfType<IPhobosStrikePoint>().OrderBy(static point => point.PadNumber))
            .Where(static point => Loads().Any(point.CanTake));

    /// <summary>Every missile there is for a strike.</summary>
    public static IEnumerable<ThingDef> Loads() => PhobosLaunchLoadExtension.AllOfKind(LaunchLoadKind.Strike);

    PhobosLaunchLoadExtension Figures => PhobosLaunchLoadExtension.Of(Load)!;

    public double ReachKm => Figures.reachKm;

    /// <summary>Whether its boat, home or silo is gone.</summary>
    public bool Gone => Hull != null ? LaunchPoints.HullOf(Hull) == null || Hull.Faction != Faction.OfPlayer : Home == null || !Find.Maps.Contains(Home) || !Silos().Any(point => point.Owner.Map == Home) || Only != null && !Only.Owner.Spawned;

    /// <summary>Whether it could be planned as it stands.</summary>
    public bool Aimed => Target.Valid && Refusal == null;

    public string TargetName => Target.Valid ? Find.WorldObjects.MapParentAt(Target)?.LabelCap ?? Framework.WorldMap.WorldPlaces.Describe(Target) : "";

    public float HoursAway => Math.Max(0f, (LaunchTick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour);

    public void SetLoad(ThingDef load) => Change(() =>
    {
        Load = load;
        if (Decoy == null) Decoys = 0;
    });
    public void SetTarget(PlanetTile target) => Change(() => Target = target);
    public void Shift(int hours) => Change(() => LaunchTick = Math.Max(Find.TickManager.TicksAbs, LaunchTick + (long)hours * GenDate.TicksPerHour));

    /// <summary>Any silo of a home, or one of its silos.</summary>
    public void SetFrom(Map home, IPhobosLaunchPoint? only) => Change(() => (Home, Only, Hull, Missiles, Decoys) = (home, only, null, 1, 0));

    /// <summary>From a boat's tubes, with a missile she holds.</summary>
    public void SetHull(Thing hull) => Change(() =>
    {
        (Home, Only, Hull, Missiles, Decoys) = (null, null, hull, 1, 0);
        if (Aboard(hull, Load) == 0 && LoadAboard(hull) is { } held) Load = held;
    });

    /// <summary>How many missiles and decoys go at once from a boat.</summary>
    public void SetSalvo(int missiles, int decoys) => Change(() =>
        (Missiles, Decoys) = (Math.Clamp(missiles, 1, MostTogether), Decoy == null ? 0 : Math.Clamp(decoys, 0, MostTogether)));

    void Change(Action change)
    {
        change();
        Version++;
        Work();
    }

    /// <summary>Works its sums out again where due: what stands at the target may change while the panel is open, and a boat sails on.</summary>
    public void Follow()
    {
        int now = Find.TickManager.TicksGame;
        if (FromTile != workedFrom) Change(static () => { });
        else if (now - readTick >= ReadEvery || now < readTick) Work();
    }

    void Work()
    {
        readTick = Find.TickManager.TicksGame;
        (Refusal, StartsWarWith, Km, FlightTicks, WarningTicks, PartOutKm) = (null, null, 0.0, 0, null, null);
        PlanetTile from = workedFrom = FromTile;
        if (!Target.Valid) return;
        Refusal = MissileOrders.Refusal(from, Figures, Target);
        // The decoys go to the same place, and may not reach as far.
        if (Refusal == null && Decoys > 0 && Decoy is { } decoy && MissileOrders.Refusal(from, PhobosLaunchLoadExtension.Of(decoy), Target) is { } why)
            Refusal = "PhobosLaunchCtl_DecoyRefused".Translate(why.Named("WHY")).Resolve();
        if (Refusal != null) return;
        StartsWarWith = MissileOrders.WouldStartWar(Figures, Target);
        Km = MissileOrders.Km(from, Target);
        if (PatrolBoxes.BoatOf(Hull)?.Patrol is { } box && PatrolBoxes.FurthestKm(box, Target) is var furthest && furthest > ReachKm) PartOutKm = furthest;
        FlightTicks = Figures.FlightTicks(Km);
        WarningTicks = RadioMissiles.WarningAt(Target, Figures, Km);
        if (Seen.Wants("radio.strike-aimed"))
            Seen.Note("radio.strike-aimed", null, TargetName, null, new[]
            {
                new KeyValuePair<string, double>("km", Km), new KeyValuePair<string, double>("flightTicks", FlightTicks), new KeyValuePair<string, double>("warningTicks", WarningTicks ?? 0),
            });
    }

    /// <summary>Plans it, held for at most <paramref name="holdHours"/>; the player has agreed to any war it starts. Null when it cannot be aimed there.</summary>
    public PhobosStrikeMission? Plan(int holdHours, bool order)
    {
        if (!Aimed) return null;
        long tick = Math.Max(LaunchTick, Find.TickManager.TicksAbs);
        if (Hull != null) return PlanSalvo(Hull, tick, holdHours, order);
        if (Home?.Parent is not { } home || MissionWorker_Strike.Plan(Load, home, Only, Target, tick, StartsWarWith != null) is not { } mission) return null;
        mission.holdLimitHours = holdHours;
        mission.order = order;
        if (Seen.Wants("radio.strike-planned", Only?.Owner)) Seen.Note("radio.strike-planned", Only?.Owner, Load.label + " at " + mission.targetName);
        return mission;
    }

    /// <summary>Each of a salvo is a plan of its own, at one time and place, the decoys first (LC29a); the first of the missiles is given back.</summary>
    PhobosStrikeMission? PlanSalvo(Thing hull, long tick, int holdHours, bool order)
    {
        PhobosStrikeMission? first = null;
        if (Decoy is { } decoy)
            for (int i = 0; i < Decoys; i++) One(decoy);
        for (int i = 0; i < Missiles; i++) first = One(Load) is { } planned ? first ?? planned : first;
        string variant = Decoys > 0 ? "decoys" : "plain";
        if (first != null && Seen.Wants("radio.strike-planned-boat", hull, variant))
            Seen.Note("radio.strike-planned-boat", hull, SalvoWords + " at " + first.targetName, variant, new[] { new KeyValuePair<string, double>("missiles", Missiles), new KeyValuePair<string, double>("decoys", Decoys) });
        return first;

        PhobosStrikeMission? One(ThingDef load)
        {
            if (MissionWorker_Strike.Plan(load, hull, null, Target, tick, StartsWarWith != null) is not { } mission) return null;
            mission.holdLimitHours = holdHours;
            mission.order = order;
            return mission;
        }
    }
}
