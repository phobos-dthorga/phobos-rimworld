using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The engines of an aircraft of the player's that stopped in the air for want of fuel, and their relighting (Framework 0.989.0; AM7 in
/// docs/development/airmanship.md): frozen fuel, a blocked filter, a ruined pump, a dry side tank or an empty one. Such an engine does not run again as soon as
/// fuel reaches it: it is relit, one after another, where the air is thick enough to light it and something turns it (<see cref="RelightRule"/>). One
/// kept by the comp, which saves how far each is; null inside while no engine needs it.
/// <para>An engine stops so only between places: over a map, engines stop and run as they always have. One that comes in over a map still stopped is relit
/// there. On the ground engines start as engines do, and it is all forgotten. A ruined engine needs repairing, not relighting.</para>
/// <para>Under the player's "Stopped engines must be relit in the air": off, an engine runs again as soon as fuel reaches it.</para>
/// <para>Cost: a field read each update; between places, the check on each engine that the count of working engines makes too.</para>
/// </summary>
public sealed class EngineRelights
{
    /// <summary>The turbine system's quantity: what the battery can give to light it. A vehicle without it is taken to have enough.</summary>
    const string TurbineStart = "turbineStart";

    [Flags]
    enum Said
    {
        Nothing = 0,
        FuelBack = 1,
        NothingTurns = 2,
    }

    /// <summary>The vehicle's systems these engines are part of: given as this is made, never saved here.</summary>
    readonly CompPhobosVehicleSystems comp;
    /// <summary>The hours of work each engine that stopped has had, in the engines' order, below 0 for one that needs none; null while none does. Saved.</summary>
    List<float>? done;
    Said said;
    /// <summary>When it was last worked on, and whether an engine could be then: time counts only from there. Derived, never saved.</summary>
    int workedAt;
    bool working;

    public EngineRelights(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>Whether an engine that stopped in the air has to be relit: the player's setting, where faults stop engines at all.</summary>
    public static bool On => WorldGlide.On && VehicleSystemsMod.Settings.enginesNeedRelight;

    /// <summary>Whether any engine still has to be relit, its fuel back or not.</summary>
    public bool Any => done != null;

    AerialVehicleInFlight? Flight => comp.Vehicle.ParentHolder as AerialVehicleInFlight;

    bool Aloft => comp.Vehicle.Spawned ? OnMapFlight.Airborne(comp.Vehicle) : Flight is { Flying: true };

    /// <summary>Whether this engine stopped in the air and has not been relit.</summary>
    public bool Out(int engine) => done != null && engine >= 0 && engine < done.Count && done[engine] >= 0 && Aloft;

    CruiseSpec? Spec => comp.Props.loadout?.Cruise;

    /// <summary>How long one of its engines takes, hours.</summary>
    double HoursEach => RelightRule.HoursEach(Spec?.lift ?? CruiseLift.Propeller);

    /// <summary>The height below which its engines can be relit, metres over the sea; without end where there is no such height.</summary>
    double Below => Spec?.RelightMetres ?? double.PositiveInfinity;

    /// <summary>The height it keeps down to so that an engine with fuel again can be relit, metres; not a number while none waits for that.</summary>
    public double KeepBelow
    {
        get
        {
            if (done == null || double.IsPositiveInfinity(Below) || comp.Powertrain is not { } train) return double.NaN;
            for (int i = 0; i < done.Count && i < train.EngineRoles.Count; i++)
                if (done[i] >= 0 && EngineStops.Cause(comp, train, i) == EngineStop.None) return Below;
            return double.NaN;
        }
    }

    void Forget()
    {
        done = null;
        said = Said.Nothing;
        working = false;
    }

    /// <summary>
    /// At each update, and more often while it glides (<see cref="WorldGlide.Tick"/>): notes each engine that has stopped, and works on those whose fuel is back.
    /// True when one was relit.
    /// </summary>
    public bool Update()
    {
        if (done == null && comp.Vehicle.Spawned) return false;
        AerialVehicleInFlight? flight = Flight;
        bool between = flight is { Flying: true } && comp.Vehicle.Faction == Faction.OfPlayer;
        if (done == null && !between) return false;
        if (comp.Powertrain is not { } train || !On || !Aloft || (done != null && done.Count != train.EngineRoles.Count))
        {
            Forget();
            return false;
        }
        if (between) NoteStopped(train);
        return done != null && Work(flight, train);
    }

    void NoteStopped(Powertrain train)
    {
        for (int i = 0; i < train.EngineRoles.Count; i++)
        {
            if (EngineStops.Cause(comp, train, i) is EngineStop.None or EngineStop.Wrecked) continue;
            done ??= Enumerable.Repeat(-1f, train.EngineRoles.Count).ToList();
            done[i] = 0f;
        }
    }

    /// <summary>What each engine waits for, in the engines' order; one that needs no relight reads as without fuel.</summary>
    RelightWait[] Waits(AerialVehicleInFlight? flight, Powertrain train)
    {
        var waits = new RelightWait[done!.Count];
        bool another = train.Engines().working > 0, air = Spec is not { } spec || RelightRule.AirTurns(spec.lift);
        double metres = Metres(flight), start = comp.TryGetQuantity(TurbineStart, out float power) ? power : 1;
        for (int i = 0; i < waits.Length; i++)
            waits[i] = RelightRule.Judge(done[i] >= 0 && EngineStops.Cause(comp, train, i) == EngineStop.None, metres, Below, air, another, start);
        return waits;
    }

    /// <summary>How high it flies over the sea, metres; not a number over a map or where no cruising height is worked out, which bars nothing.</summary>
    double Metres(AerialVehicleInFlight? flight) => flight == null ? double.NaN
        : WorldGlide.Of(flight) is { } glide ? glide.MetresNow(flight) : CruiseHeight.Current(comp.Vehicle)?.HeightMetres ?? double.NaN;

    bool Work(AerialVehicleInFlight? flight, Powertrain train)
    {
        int now = Find.TickManager.TicksGame;
        double hours = working ? (now - workedAt) / (double)GenDate.TicksPerHour : 0;
        RelightWait[] waits = Waits(flight, train);
        Tell(flight, waits);
        List<float> before = done!.ToList();
        int lit = RelightRule.Work(done!, waits, hours, HoursEach);
        workedAt = now;
        working = Array.IndexOf(waits, RelightWait.Ready) >= 0;
        if (lit == 0) return false;
        bool gliding = WorldGlide.Of(flight) != null;
        if (Seen.On) NoteRelit(train, before, Metres(flight), gliding ? "glide" : flight != null ? "powered" : "map");
        bool more = done!.Any(static each => each >= 0);
        if (!more) Forget();
        // Gliding, the glide tells of it as it ends (WorldGlide.FlyOn). After that, once for all of them.
        if (!gliding && !more)
        {
            (int runs, int engines) = train.Engines();
            Messages.Message("PhobosRelight_MsgRelit".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), runs.Named("WORKING"), engines.Named("ENGINES")).Resolve(), Look(flight),
                MessageTypeDefOf.PositiveEvent);
        }
        return true;
    }

    LookTargets Look(AerialVehicleInFlight? flight) => flight != null ? new GlobalTargetInfo(flight) : new LookTargets(comp.Vehicle);

    /// <summary>For the test list: each engine relit, and whether it runs, read back from the game, below the height it had to be.</summary>
    void NoteRelit(Powertrain train, List<float> before, double metres, string how)
    {
        for (int i = 0; i < before.Count; i++)
        {
            if (before[i] < 0 || done![i] >= 0) continue;
            bool held = EngineStops.Why(comp, train, i) == EngineStop.None && !(metres > Below);
            if (Seen.WantsResult("aircraft.engine-relit", held, comp.Vehicle, how))
                Seen.Result("aircraft.engine-relit", held, comp.Vehicle, comp.EngineFeeds.EngineLabel(i), how, new KeyValuePair<string, double>[]
                    { new("metres", Given(metres)), new("below", Given(Below)), new("runs", train.Engines().working) });
        }
    }

    /// <summary>A height as a figure of the test list's: 0 where there is none.</summary>
    static double Given(double metres) => double.IsNaN(metres) || double.IsInfinity(metres) ? 0 : metres;

    // ---- Words ----

    /// <summary>Tells once that fuel reaches its stopped engines again and what happens next, and once that nothing can turn them.</summary>
    void Tell(AerialVehicleInFlight? flight, RelightWait[] waits)
    {
        RelightWait? best = Best(waits);
        if (best is not { } wait) return;
        Said what = wait == RelightWait.Turn ? Said.NothingTurns : Said.FuelBack;
        if ((said & what) != 0) return;
        said |= what;
        if (Seen.Wants("aircraft.relight-waits", comp.Vehicle, wait.ToString()))
            Seen.Note("aircraft.relight-waits", comp.Vehicle, Named(waits), wait.ToString(), new KeyValuePair<string, double>[] { new("metres", Given(Metres(flight))) });
        NamedArgument who = comp.Vehicle.LabelShort.Named("VEHICLE"), which = Named(waits).Named("ENGINES");
        string text = wait switch
        {
            RelightWait.Height => "PhobosRelight_MsgHeight".Translate(who, which, Below.ToString("N0").Named("METRES")).Resolve(),
            RelightWait.Turn => "PhobosRelight_MsgTurn".Translate(who, which).Resolve(),
            _ => "PhobosRelight_MsgRelighting".Translate(who, which).Resolve(),
        };
        Messages.Message(text, Look(flight), wait == RelightWait.Turn ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent);
    }

    /// <summary>The nearest any engine with fuel is to being relit; null where none has fuel.</summary>
    static RelightWait? Best(RelightWait[] waits)
    {
        RelightWait? best = null;
        foreach (RelightWait wait in waits) if (wait != RelightWait.Feed && (best is not { } so || wait < so)) best = wait;
        return best;
    }

    /// <summary>The engines with fuel that still wait, by their labels: "engine 1 and engine 2".</summary>
    string Named(RelightWait[] waits)
    {
        var labels = new List<string>();
        for (int i = 0; i < waits.Length; i++) if (waits[i] != RelightWait.Feed) labels.Add(comp.EngineFeeds.EngineLabel(i));
        return labels.ToCommaList(useAnd: true);
    }

    /// <summary>The line its inspect text adds between places while an engine with fuel waits to be relit, or null.</summary>
    public string? Inspect(AerialVehicleInFlight flight)
    {
        if (done == null || comp.Powertrain is not { } train || done.Count != train.EngineRoles.Count) return null;
        RelightWait[] waits = Waits(flight, train);
        return Best(waits) switch
        {
            RelightWait.Ready => "PhobosRelight_Inspect".Translate(comp.EngineFeeds.EngineLabel(RelightRule.Next(done, waits)).Named("ENGINE")).Resolve(),
            RelightWait.Height => "PhobosRelight_InspectHeight".Translate(Below.ToString("N0").Named("METRES")).Resolve(),
            RelightWait.Turn => "PhobosRelight_InspectTurn".Translate().Resolve(),
            _ => null,
        };
    }

    /// <summary>What an engine with fuel again still waits for, for the Systems tab.</summary>
    public string WaitsFor(int engine)
    {
        if (done == null || comp.Powertrain is not { } train || engine >= done.Count || done.Count != train.EngineRoles.Count) return "";
        AerialVehicleInFlight? flight = Flight;
        RelightWait[] waits = Waits(flight, train);
        switch (waits[engine])
        {
            case RelightWait.Height:
                return "PhobosRelight_WaitsHeight".Translate(Below.ToString("N0").Named("METRES"), Metres(flight).ToString("N0").Named("HEIGHT")).Resolve();
            case RelightWait.Turn:
                return "PhobosRelight_WaitsTurn".Translate().Resolve();
            default:
                NamedArgument time = Math.Max(1, (int)Math.Round(RelightRule.HoursLeft(done, waits, engine, HoursEach) * GenDate.TicksPerHour)).ToStringTicksToPeriod().Named("TIME");
                return (RelightRule.Next(done, waits) == engine ? "PhobosRelight_WaitsNow".Translate(time) : "PhobosRelight_WaitsTurnNext".Translate(time)).Resolve();
        }
    }

    /// <summary>What comes after its fuel is back, for an engine that still has none, or null: nothing more, on the ground or with the setting off.</summary>
    public string? Afterwards(int engine) => !Out(engine) ? null
        : double.IsPositiveInfinity(Below) ? "PhobosRelight_Afterwards".Translate().Resolve()
        : "PhobosRelight_AfterwardsBelow".Translate(Below.ToString("N0").Named("METRES")).Resolve();

    internal void ExposeData()
    {
        // Nothing at all in the save of a vehicle no engine of which needs it.
        if (Scribe.mode == LoadSaveMode.Saving && done == null) return;
        Scribe_Collections.Look(ref done, "PhobosVehicleSystems_Relight", LookMode.Value);
        Scribe_Values.Look(ref said, "PhobosVehicleSystems_RelightSaid");
    }
}
