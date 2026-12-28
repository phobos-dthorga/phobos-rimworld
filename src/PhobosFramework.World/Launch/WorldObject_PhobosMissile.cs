using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// A missile of ours in flight across the world (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB10 and TB11). It leaves from
/// its bay's tile the moment the bay's launch plays on the map, handed to the world by our own code and never by a projectile landing at a map's
/// border (the cross-map rules, 1). It flies by <see cref="BallisticRule"/>'s sums and strikes on arrival through <see cref="MissileStrikes"/>,
/// unless a missile defence has stopped it first (<see cref="MissileDefence"/>). Whose it is decides who it is hostile to: the player's own, or
/// another faction's, fired at the colony.
/// <para>Saved: its two tiles, its times, its load, its faction (the world object's own), what fired it, who saw it leave (Framework 0.973.0,
/// <see cref="LaunchWitnesses"/>) and, when stopped, when and by whom.</para>
/// <para>Cost: one comparison a tick against its arrival or its stopping; its place drawn on the world map while seen. A few at most.</para>
/// </summary>
public class WorldObject_PhobosMissile : WorldObject
{
    PlanetTile from = PlanetTile.Invalid, to = PlanetTile.Invalid;
    int launched, arrives, stoppedAt = -1;
    ThingDef? load;
    string stoppedBy = "", firedFrom = "", toName = "";
    Thing? holder;
    List<Faction> seenBy = new();

    static readonly List<WorldObject_PhobosMissile> inAir = new();

    /// <summary>Every missile of ours in the air now, of any side.</summary>
    public static IReadOnlyList<WorldObject_PhobosMissile> InAir
    {
        get
        {
            inAir.RemoveAll(static one => one.Destroyed || !Find.WorldObjects.Contains(one));
            return inAir;
        }
    }

    public PlanetTile From => from;
    public PlanetTile To => to;
    public int Launched => launched;
    public int Arrives => arrives;
    public ThingDef? Load => load;
    public PhobosLaunchLoadExtension? Figures => PhobosLaunchLoadExtension.Of(load);
    /// <summary>Whether a missile defence has engaged it; it will not arrive.</summary>
    public bool Stopped => stoppedAt >= 0;
    /// <summary>Its ground distance, in km.</summary>
    public double GroundKm => WorldScaleRule.Kilometres(WorldPlaces.TilesApart(from, to));
    /// <summary>Its share of the flight done now.</summary>
    public double Progress => BallisticRule.Progress(Find.TickManager.TicksGame, launched, arrives);
    /// <summary>How high it is now, in metres, by how it flies (Framework 0.766.0: a cruise missile stays low).</summary>
    public double HeightMetres => (Figures?.HeightKm(GroundKm, Progress) ?? BallisticRule.HeightKm(GroundKm, Progress)) * 1000.0;
    /// <summary>Whether it flies low all the way (Framework 0.766.0).</summary>
    public bool Cruising => Figures is { flight: LaunchFlight.Cruise };
    /// <summary>Ticks left before it arrives; never below 0.</summary>
    public int TicksLeft => Mathf.Max(0, arrives - Find.TickManager.TicksGame);
    /// <summary>Whether it is hostile to the player: another faction's, fired at the colony's side.</summary>
    public bool HostileToPlayer => Faction != null && Faction != Faction.OfPlayer && Faction.HostileTo(Faction.OfPlayer);
    /// <summary>Where it was fired from, as its firer would name it (a silo's label, a boat's name).</summary>
    public string FiredFrom => firedFrom;
    /// <summary>The silo or the boat that fired it, while it stands; null where that is not known (Framework 0.973.0).</summary>
    public Thing? Holder => holder is { Destroyed: false } ? holder : null;
    /// <summary>Whether this faction saw or heard it leave, so it knows where it came from (Framework 0.973.0).</summary>
    public bool SeenBy(Faction faction) => seenBy.Contains(faction);
    /// <summary>Every faction that did.</summary>
    public IReadOnlyList<Faction> Witnesses => seenBy;
    /// <summary>Where it is going, named once as it left (a town, or near one).</summary>
    public string ToName => toName;

    /// <summary>Sends a missile of this load from one tile to another, now: its flight's length is the sums'. <paramref name="holder"/>: the silo or the boat that fires it,
    /// which whoever sees the launch learns of. Returns it, in the world.</summary>
    public static WorldObject_PhobosMissile Send(ThingDef load, PlanetTile from, PlanetTile to, Faction? faction, string firedFrom, Thing? holder = null)
    {
        var missile = (WorldObject_PhobosMissile)WorldObjectMaker.MakeWorldObject(LaunchWorldDefOf.PhobosFramework_Missile);
        missile.from = from;
        missile.to = to;
        missile.load = load;
        missile.firedFrom = firedFrom;
        missile.toName = WorldPlaces.Describe(to);
        missile.Tile = from;
        missile.SetFaction(faction);
        missile.launched = Find.TickManager.TicksGame;
        missile.arrives = missile.launched + (PhobosLaunchLoadExtension.Of(load)?.FlightTicks(missile.GroundKm) ?? BallisticRule.FlightTicks(missile.GroundKm));
        Find.WorldObjects.Add(missile);
        FrameworkMod.Logger.Info($"A missile ({load.defName}) left {WorldPlaces.Describe(from)} for {WorldPlaces.Describe(to)}: {missile.GroundKm:0} km, "
            + $"{missile.arrives - missile.launched} ticks, {faction?.Name ?? "no faction"}.");
        missile.holder = holder;
        missile.seenBy = LaunchWitnesses.Note(missile, holder);
        return missile;
    }

    /// <summary>A missile defence has engaged it (TB24): it is stopped at the tick its interceptors meet it, before it arrives.</summary>
    public void StopAt(int tick, string by)
    {
        if (Stopped) return;
        stoppedAt = Mathf.Min(tick, arrives - 1);
        stoppedBy = by;
    }

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        if (!inAir.Contains(this)) inAir.Add(this);
    }

    public override void PostRemove()
    {
        base.PostRemove();
        inAir.Remove(this);
    }

    protected override void Tick()
    {
        base.Tick();
        int now = Find.TickManager.TicksGame;
        if (Stopped && now >= stoppedAt)
        {
            MissileStrikes.Stopped(this, stoppedBy);
            Destroy();
            return;
        }
        if (now < arrives) return;
        MissileStrikes.Arrive(this);
        Destroy();
    }

    /// <summary>Its place over the globe: along the great circle between its tiles, lifted by its height.</summary>
    public override Vector3 DrawPos
    {
        get
        {
            if (!from.Valid || !to.Valid) return base.DrawPos;
            Vector3 a = Find.WorldGrid.GetTileCenter(from), b = Find.WorldGrid.GetTileCenter(to);
            float radius = a.magnitude;
            Vector3 along = Vector3.Slerp(a.normalized, b.normalized, (float)Progress);
            // Lifted a little for its height, only so it reads as flying: the globe's own scale would put a 750 km top far off the planet.
            // A cruise missile is drawn just above its ground track: it never leaves the air (Framework 0.766.0).
            float lift = Cruising ? 0.002f : 0.02f * (float)(4.0 * Progress * (1.0 - Progress));
            return along * (radius * (1f + lift));
        }
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = Stopped
            ? "PhobosMissile_InspectStopped".Translate(stoppedBy.Named("BY")).Resolve()
            : "PhobosMissile_InspectFlying".Translate(toName.Named("TO"), TicksLeft.ToStringTicksToPeriod().Named("TIME"),
                (HeightMetres / 1000.0).ToString("0").Named("KM")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref from, "PhobosMissileFrom", PlanetTile.Invalid);
        Scribe_Values.Look(ref to, "PhobosMissileTo", PlanetTile.Invalid);
        Scribe_Values.Look(ref launched, "PhobosMissileLaunched");
        Scribe_Values.Look(ref arrives, "PhobosMissileArrives");
        Scribe_Values.Look(ref stoppedAt, "PhobosMissileStoppedAt", -1);
        Scribe_Values.Look(ref stoppedBy, "PhobosMissileStoppedBy", "");
        Scribe_Values.Look(ref firedFrom, "PhobosMissileFiredFrom", "");
        Scribe_Values.Look(ref toName, "PhobosMissileToName", "");
        Scribe_Defs.Look(ref load, "PhobosMissileLoad");
        Scribe_References.Look(ref holder, "PhobosMissileHolder");
        Scribe_Collections.Look(ref seenBy, "PhobosMissileSeenBy", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        seenBy ??= new List<Faction>();
        seenBy.RemoveAll(static faction => faction == null);
    }
}

/// <summary>The world object of a missile in flight (Framework 0.747.0).</summary>
[DefOf]
public static class LaunchWorldDefOf
{
    public static WorldObjectDef PhobosFramework_Missile = null!;

    static LaunchWorldDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LaunchWorldDefOf));
}
