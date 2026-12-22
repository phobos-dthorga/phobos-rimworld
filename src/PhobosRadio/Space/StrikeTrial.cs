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
/// A strike being planned in launch control (LC23c in docs/development/launch-control.md, Radio 0.539.0): which missile, from which home or silo, at which
/// place and when, with the sums that follow: how far, how long it flies, and how much warning the target's radar would have. Never saved: it lives while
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
    /// <summary>The home it goes from.</summary>
    public Map Home { get; private set; }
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
    public double Km { get; private set; }
    public int FlightTicks { get; private set; }
    /// <summary>The ticks of warning the target's radar has; null where it has none.</summary>
    public int? WarningTicks { get; private set; }

    StrikeTrial(Map home, ThingDef load) => (Home, Load, LaunchTick) = (home, load, Find.TickManager.TicksAbs);

    /// <summary>A new one, from the first home with a strike silo and with what a silo there holds; null with no such silo.</summary>
    public static StrikeTrial? New()
    {
        if (Silos().FirstOrDefault() is not { } first || first.Owner.Map is not { } home) return null;
        ThingDef? load = Silos().FirstOrDefault(point => point.Owner.Map == home && point.Held != null)?.Held ?? first.ChosenLoad ?? Loads().FirstOrDefault();
        return load == null ? null : new StrikeTrial(home, load);
    }

    /// <summary>Every silo of the colony's homes a strike may be planned from, home by home and by number.</summary>
    public static IEnumerable<IPhobosStrikePoint> Silos() =>
        Find.Maps.Where(static map => map.IsPlayerHome).SelectMany(static map => LaunchPoints.On(map).OfType<IPhobosStrikePoint>().OrderBy(static point => point.PadNumber))
            .Where(static point => Loads().Any(point.CanTake));

    /// <summary>Every missile there is for a strike.</summary>
    public static IEnumerable<ThingDef> Loads() => PhobosLaunchLoadExtension.AllOfKind(LaunchLoadKind.Strike);

    PhobosLaunchLoadExtension Figures => PhobosLaunchLoadExtension.Of(Load)!;

    public double ReachKm => Figures.reachKm;

    /// <summary>Whether its home or silo is gone.</summary>
    public bool Gone => !Find.Maps.Contains(Home) || !Silos().Any(point => point.Owner.Map == Home) || Only != null && !Only.Owner.Spawned;

    /// <summary>Whether it could be planned as it stands.</summary>
    public bool Aimed => Target.Valid && Refusal == null;

    public string TargetName => Target.Valid ? Find.WorldObjects.MapParentAt(Target)?.LabelCap ?? Framework.WorldMap.WorldPlaces.Describe(Target) : "";

    public float HoursAway => Math.Max(0f, (LaunchTick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour);

    public void SetLoad(ThingDef load) => Change(() => Load = load);
    public void SetTarget(PlanetTile target) => Change(() => Target = target);
    public void Shift(int hours) => Change(() => LaunchTick = Math.Max(Find.TickManager.TicksAbs, LaunchTick + (long)hours * GenDate.TicksPerHour));

    /// <summary>Any silo of a home, or one of its silos.</summary>
    public void SetFrom(Map home, IPhobosLaunchPoint? only) => Change(() => (Home, Only) = (home, only));

    void Change(Action change)
    {
        change();
        Version++;
        Work();
    }

    /// <summary>Works its sums out again where due: what stands at the target may change while the panel is open.</summary>
    public void Follow()
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= ReadEvery || now < readTick) Work();
    }

    void Work()
    {
        readTick = Find.TickManager.TicksGame;
        (Refusal, StartsWarWith, Km, FlightTicks, WarningTicks) = (null, null, 0.0, 0, null);
        if (!Target.Valid) return;
        Refusal = MissileOrders.Refusal(Home.Tile, Figures, Target);
        if (Refusal != null) return;
        StartsWarWith = MissileOrders.WouldStartWar(Figures, Target);
        Km = MissileOrders.Km(Home.Tile, Target);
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
        if (!Aimed || Home.Parent == null || MissionWorker_Strike.Plan(Load, Home.Parent, Only, Target, Math.Max(LaunchTick, Find.TickManager.TicksAbs), StartsWarWith != null) is not { } mission) return null;
        mission.holdLimitHours = holdHours;
        mission.order = order;
        if (Seen.Wants("radio.strike-planned", Only?.Owner)) Seen.Note("radio.strike-planned", Only?.Owner, Load.label + " at " + mission.targetName);
        return mission;
    }
}
