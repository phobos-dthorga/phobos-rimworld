using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using Phobos.Framework.Work;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Strikes;

/// <summary>
/// D'thorga's nuclear strike on one map (D'thorga Patches 0.9.0; in the Framework core since 0.757.0, docs/development/strategic-submarine-tubes.md,
/// TB9d): zones from ground zero (the map's centre) instead of "everything on the map". First every pawn, then every cell (craters, ash,
/// pollution, fires), then every building, item and plant, nearest first. A neighbouring map within the warhead's reach gets only the
/// thermal effects, at a fixed distance, unless <see cref="Full"/>. The target map holds the white screen until its fireball and blast zones
/// are done, then fades it.
/// <para>What a caller adds is a hook: D'thorga Patches' InterRim Ballistic Missile tie-in derives from it for that mod's damage context,
/// Dubs Rimatomics' dose and flash blindness, and the town memory an ally's assault reads; a warhead of ours runs it as it is
/// (<see cref="NuclearStrikes.Strike"/>).</para>
/// </summary>
public class NuclearStrikeWork : FrameWork
{
    readonly PhobosNuclearBlast zones;
    readonly PhobosNuclearStrikeRulesDef rules;
    readonly NuclearStrikeOptions options;
    readonly ThingDef? weapon;
    readonly float coreDamage;
    readonly float armourPenetration;
    readonly bool penetratesRoof;

    List<Thing>? things;
    float[] thingDistances = Array.Empty<float>();
    int nextThing;
    /// <summary>People and vehicles lead the list (Patches 0.50.0): they are struck first, then every cell's fire and scouring, then
    /// buildings, items and plants, so the flash reaches everyone at once rather than over hours of play.</summary>
    int peopleCount;
    IntVec3[] cells = Array.Empty<IntVec3>();
    float[] cellDistances = Array.Empty<float>();
    int nextCell;

    ShelterMode shelter;
    bool fragmentsLive;
    float fireBase;
    bool emp;
    bool pollution;
    /// <summary>Vehicles take their own route through the strike (Patches 0.32.0; nuclear-strike-effects.md, NK1 to NK9), where a mod has
    /// registered one with the Framework's large-blast hook and the option is on.</summary>
    bool vehicleRoute;
    ThingDef? ash;
    HediffDef? flashBlindness;

    bool heldRooms;
    CombatExtendedFragments.Override fragmentChange;

    bool fadeStarted;
    float fadeStartedAt = -1f;
    bool longMessageShown;

    /// <param name="coreDamage">The damage in the fireball, and the warhead's armour penetration (0 or less: 200, the missile mod's default).</param>
    /// <param name="penetratesRoof">A warhead that ignores every shelter.</param>
    public NuclearStrikeWork(Map map, PhobosNuclearBlast zones, PhobosNuclearStrikeRulesDef rules, NuclearStrikeOptions options, bool full,
        bool isTarget, Thing? launcher, string? sourceLabel, ThingDef? weapon, float coreDamage, float armourPenetration, bool penetratesRoof)
    {
        Map = map;
        PlaceLabel = map.Parent?.Label ?? "an unnamed map";
        this.zones = zones;
        this.rules = rules;
        this.options = options;
        this.weapon = weapon;
        this.coreDamage = coreDamage;
        this.armourPenetration = armourPenetration;
        this.penetratesRoof = penetratesRoof;
        Full = full;
        IsTarget = isTarget;
        Launcher = launcher;
        SourceLabel = sourceLabel;
    }

    public Map Map { get; }
    /// <summary>Fireball and blast zones on this map; otherwise only the thermal effects, at the neighbour distance.</summary>
    public bool Full { get; }
    public bool IsTarget { get; }
    public Thing? Launcher { get; }
    public string? SourceLabel { get; }
    protected NuclearStrikeOptions Options => options;
    protected PhobosNuclearBlast Zones => zones;

    public int Total => things?.Count ?? 0;
    public int Vaporised { get; private set; }
    public int Wrecked { get; private set; }
    public int Damaged { get; private set; }
    public int Killed { get; private set; }
    public int Burned { get; private set; }
    public int Blinded { get; private set; }
    public int Irradiated { get; private set; }
    /// <summary>People the roof over them shadowed from the heat and flash (NK17).</summary>
    public int Shadowed { get; private set; }

    /// <summary>What stood over each person when the light, heat and dose arrived, judged before any roof is stripped (NK12, NK17).</summary>
    readonly Dictionary<Pawn, ShelterCover> covers = new();
    float sunGlow = 1f;
    /// <summary>The player's people dosed, with the dose where they stood, for the letter (NK13).</summary>
    readonly List<(Pawn pawn, float grays)> dosedPeople = new();
    public int Stunned { get; private set; }
    public int Wilted { get; private set; }
    public int Sheltered { get; private set; }
    public int Gone { get; private set; }
    public int Fires { get; private set; }
    public int Scoured { get; private set; }
    public int Polluted { get; private set; }
    public int RoofsStripped { get; private set; }
    public int VehiclesGone { get; private set; }
    public int VehiclesWrecked { get; private set; }
    public int VehiclesBattered { get; private set; }
    public int VehiclesUntouched { get; private set; }
    public int VehiclesPulsed { get; private set; }
    public int CrewKilled { get; private set; }
    public int CrewHurt { get; private set; }
    public int CrewDosed { get; private set; }
    public int VehiclesStruck => VehiclesGone + VehiclesWrecked + VehiclesBattered + VehiclesUntouched;
    public int Errors { get; private set; }
    public string? FirstError { get; private set; }
    public int Next => nextThing + nextCell;
    public int Count => Total + cells.Length;

    /// <summary>Read once, while the map is alive: a map that has been closed throws on its parent.</summary>
    public string PlaceLabel { get; }
    public override string Label => (Full ? "Strike on " : "Heat and fallout over ") + PlaceLabel;
    public override bool StillValid => Current.Game != null && !Map.Disposed && Map.Index >= 0 && Find.Maps.Contains(Map);
    public override int MinimumStepsPerSlice => StrikePaceRule.MinimumThingsPerSlice;
    public override bool Finished => things != null && nextThing >= things.Count && nextCell >= cells.Length;

    /// <summary>While the target map's screen is white, or fading back, the strike may take more of each frame.</summary>
    public override float BudgetMs
    {
        get
        {
            float normal = options.frameBudgetMs;
            bool white = IsTarget && (!fadeStarted || Time.realtimeSinceStartup - fadeStartedAt < StrikePaceRule.WhiteScreenSeconds);
            return white && options.whiteScreenBudget && normal < rules.whiteScreenBudgetMs ? rules.whiteScreenBudgetMs : normal;
        }
    }

    // ---- Hooks for a caller's own mods. ----

    /// <summary>Before anything is harmed, after people held off the map are brought out.</summary>
    protected virtual void BeforeStrike() { }
    /// <summary>Flash blindness, where a mod gives one (Dubs Rimatomics'); none in the game itself.</summary>
    protected virtual HediffDef? FlashBlindness => null;
    /// <summary>A dose by another mod's radiation where ours did not take it; true when given. <paramref name="strength"/> is 1 at the
    /// fireball's edge, times the warhead's dose factor and the shelter's share.</summary>
    protected virtual bool IrradiateOther(Pawn pawn, float strength) => false;
    /// <summary>Around each slice, beside the room hold and Combat Extended's fragments.</summary>
    protected virtual void OpenSlice() { }
    protected virtual void CloseSlice() { }
    /// <summary>The line written when the strike is done.</summary>
    protected virtual void Report(string line, bool warn)
    {
        if (warn) FrameworkMod.Logger.Warn(line); else FrameworkMod.Logger.Info(line);
    }

    protected override void Start()
    {
        shelter = ShelterRule.Effective(options.shelter, penetratesRoof);
        fragmentsLive = CombatExtendedFragments.Live(options.fragments);
        fireBase = rules.FireChance(options.fires);
        flashBlindness = FlashBlindness;
        emp = options.emp && zones.emp;
        pollution = options.pollution && zones.pollution && ModsConfig.BiotechActive;
        vehicleRoute = options.vehicles && LargeBlasts.Any;
        ash = OptionalMods.ThingDefNamed("Filth_Ash");
        // People a mod keeps off the map (a base's reserve) come out first, so the flash reaches them too (Patches 0.50.0; owner, 28 Nov 2026).
        HeldPawns.BringOut(Map, "a nuclear strike");
        BeforeStrike();
        sunGlow = GenCelestial.CurCelestialSunGlow(Map);
        // Light, heat and the dose arrive before the blast: what stood overhead is judged before any roof falls.
        if (options.shadowAndShelter) JudgeCovers();
        if (Full) StripRoofs();
        SnapshotThings();
        SnapshotCells();
    }

    float DistanceTo(IntVec3 cell) => Full ? (cell - Map.Center).LengthHorizontal : rules.neighbourDistance;

    StrikeZone ZoneAt(float distance) => Full ? StrikeRule.Zone(distance, zones.fireballRadius, zones.blastRadius) : StrikeZone.Thermal;

    bool IsSheltered(IntVec3 cell, StrikeZone zone)
    {
        if (zone == StrikeZone.Fireball) return false;
        RoofDef? roof = Map.roofGrid.RoofAt(cell);
        return ShelterRule.Sheltered(shelter, roof != null, roof?.isNatural ?? false, roof?.isThickRoof ?? false);
    }

    /// <summary>A thing's shelter is its own cell's, except where a large-blast taker judges it whole: a vehicle is sheltered only when
    /// every cell it stands on is (NK5), so a long truck half under an overhang is not.</summary>
    bool IsShelteredThing(Thing thing, StrikeZone zone)
    {
        if (vehicleRoute && thing is Pawn && LargeBlasts.TakerFor(thing) is { } taker) return taker.Sheltered(thing, cell => IsSheltered(cell, zone));
        return IsSheltered(thing.Position, zone);
    }

    /// <summary>Each person's cover when the flash came (NK12, NK17): the roof over them and, under a built one, whether the room is
    /// walled mostly with stone. Vehicles take their own route and are left out.</summary>
    void JudgeCovers()
    {
        IReadOnlyList<Pawn> pawns = Map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (vehicleRoute && LargeBlasts.TakerFor(pawn) != null) continue;
            covers[pawn] = ShelterCovers.Of(pawn);
        }
    }

    ShelterCover CoverOf(Pawn pawn) => options.shadowAndShelter && covers.TryGetValue(pawn, out ShelterCover cover) ? cover : ShelterCover.Open;

    /// <summary>Built roofs everywhere, and every roof within the fireball, mountain or not: one pass before anything falls.</summary>
    void StripRoofs()
    {
        RoofGrid roofs = Map.roofGrid;
        foreach (IntVec3 cell in Map.AllCells)
        {
            RoofDef? roof = roofs.RoofAt(cell);
            if (roof == null) continue;
            if (roof.isNatural && DistanceTo(cell) > zones.fireballRadius) continue;
            roofs.SetRoof(cell, null);
            RoofsStripped++;
        }
    }

    void SnapshotThings()
    {
        List<Thing> all = Map.listerThings.AllThings;
        var chosen = new List<Thing>(all.Count);
        var distances = new List<float>(all.Count);
        for (int i = 0; i < all.Count; i++)
        {
            Thing thing = all[i];
            ThingCategory category = thing.def.category;
            if (!thing.Spawned || (category != ThingCategory.Pawn && category != ThingCategory.Building && category != ThingCategory.Item
                && category != ThingCategory.Plant)) continue;
            float distance = DistanceTo(thing.Position);
            if (IsShelteredThing(thing, ZoneAt(distance)))
            {
                Sheltered++;
                // Rock stops the blast but not all of the dose: what gets through, by its mass (NK12).
                if (options.shadowAndShelter && options.radiation && thing is Pawn sheltered && covers.ContainsKey(sheltered) && !sheltered.Dead)
                {
                    float strength = StrikeRule.Strength(distance, zones.fireballRadius, zones.reach);
                    if (Irradiate(sheltered, strength * RadiationShelterRule.DosePass(CoverOf(sheltered)))) Irradiated++;
                }
                continue;
            }
            chosen.Add(thing);
            distances.Add(distance);
        }
        // People and vehicles first, each part by distance (Patches 0.50.0).
        var people = new List<(Thing thing, float distance)>();
        var rest = new List<(Thing thing, float distance)>();
        for (int i = 0; i < chosen.Count; i++) (chosen[i] is Pawn ? people : rest).Add((chosen[i], distances[i]));
        people.Sort((x, y) => x.distance.CompareTo(y.distance));
        rest.Sort((x, y) => x.distance.CompareTo(y.distance));
        peopleCount = people.Count;
        things = new List<Thing>(chosen.Count);
        thingDistances = new float[chosen.Count];
        int n = 0;
        foreach ((Thing thing, float distance) in people) { things.Add(thing); thingDistances[n++] = distance; }
        foreach ((Thing thing, float distance) in rest) { things.Add(thing); thingDistances[n++] = distance; }
    }

    void SnapshotCells()
    {
        bool anyCellWork = fireBase > 0f || (Full && (ash != null || pollution));
        if (!anyCellWork) return;
        var list = new List<IntVec3>(Map.cellIndices.NumGridCells);
        foreach (IntVec3 cell in Map.AllCells) list.Add(cell);
        IntVec3[] ordered = list.ToArray();
        var keys = new float[ordered.Length];
        for (int i = 0; i < ordered.Length; i++) keys[i] = DistanceTo(ordered[i]);
        if (Full) Array.Sort(keys, ordered);
        cells = ordered;
        cellDistances = keys;
    }

    protected internal sealed override void BeginSlice()
    {
        OpenSlice();
        heldRooms = options.holdRoomRebuilds && RoomRebuildHold.TryHold(Map);
        fragmentChange = CombatExtendedFragments.Apply(options.fragments);
    }

    protected internal sealed override void EndSlice()
    {
        CombatExtendedFragments.Restore(fragmentChange);
        fragmentChange = default;
        if (heldRooms) RoomRebuildHold.Release(Map);
        heldRooms = false;
        CloseSlice();
        if (IsTarget && !fadeStarted && SecondsSinceStart >= rules.holdWhiteMaxSeconds) StartFade();
        if (!longMessageShown && !Finished && SecondsSinceStart >= StrikePaceRule.LongBlastSeconds && options.messages)
        {
            longMessageShown = true;
            Messages.Message("PhobosStrike_StillRunning".Translate(PlaceLabel.Named("PLACE")), MessageTypeDefOf.NeutralEvent, historical: false);
        }
    }

    protected internal override void Step()
    {
        try
        {
            // People and vehicles, then every cell (fires, scouring), then buildings, items and plants (Patches 0.50.0).
            if (things != null && nextThing < peopleCount)
            {
                int index = nextThing++;
                HitThing(things[index], thingDistances[index]);
                return;
            }
            if (nextCell < cells.Length)
            {
                int index = nextCell++;
                HitCell(cells[index], cellDistances[index]);
                return;
            }
            if (things != null && nextThing < things.Count)
            {
                int index = nextThing++;
                float distance = thingDistances[index];
                if (IsTarget && !fadeStarted && distance > zones.blastRadius) StartFade();
                HitThing(things[index], distance);
                return;
            }
            if (IsTarget && !fadeStarted) StartFade();
        }
        catch (Exception error)
        {
            Errors++;
            FirstError ??= error.ToString();
        }
    }

    void StartFade()
    {
        fadeStarted = true;
        fadeStartedAt = Time.realtimeSinceStartup;
        ScreenFader.StartFade(Color.clear, StrikePaceRule.WhiteScreenSeconds);
    }

    DamageInfo Damage(DamageDef def, float amount, float penetration) => new(def, amount, penetration, -1f, Launcher, null, weapon);

    void HitThing(Thing thing, float distance)
    {
        if (thing.Destroyed || !thing.Spawned || thing.Map != Map)
        {
            Gone++;
            return;
        }
        StrikeZone zone = ZoneAt(distance);
        if (thing is Pawn pawn)
        {
            if (vehicleRoute && LargeBlasts.TakerFor(pawn) is { } taker) HitVehicle(taker, pawn, distance, zone);
            else HitPawn(pawn, distance, zone);
        }
        else if (zone == StrikeZone.Thermal) HeatThing(thing, distance);
        else Vaporise(thing, zone);
    }

    /// <summary>
    /// A vehicle, through its own route (Patches 0.32.0; nuclear-strike-effects.md, NK1 to NK9; owner, 22 Nov 2026): the blast described as
    /// strengths from 0 to 1, 1 at the fireball's edge, by the same falloff and factors people take; the vehicle's taker does the rest. Those
    /// killed aboard are treated as the strike treats any death; those left aboard take the radiation dose people in the open take, cut by
    /// the share the hull lets through.
    /// </summary>
    void HitVehicle(ILargeBlastTaker taker, Pawn vehicle, float distance, StrikeZone zone)
    {
        float strength = StrikeRule.Strength(distance, zones.fireballRadius, zones.reach);
        float factor = zone == StrikeZone.Blast ? rules.pawnBlastFactor : rules.pawnThermalBlastFactor;
        var hit = new LargeBlastHit
        {
            Band = zone switch { StrikeZone.Fireball => LargeBlastBand.Fireball, StrikeZone.Blast => LargeBlastBand.Blast, _ => LargeBlastBand.Thermal },
            Wind = strength * factor,
            Heat = strength,
            PulseAmount = emp ? rules.empAmount : 0f,
            Launcher = Launcher,
            Weapon = weapon,
        };
        LargeBlastOutcome outcome = taker.Take(vehicle, hit);
        if (outcome.Gone) VehiclesGone++;
        else if (outcome.Wrecked) VehiclesWrecked++;
        else if (outcome.Battered) VehiclesBattered++;
        else VehiclesUntouched++;
        if (outcome.Pulsed)
        {
            VehiclesPulsed++;
            Stunned++;
        }
        CrewHurt += outcome.Hurt;
        bool vaporise = options.corpses == CorpseMode.Vaporised && zone != StrikeZone.Thermal;
        foreach (Pawn dead in outcome.Killed)
        {
            CrewKilled++;
            AfterDeath(dead, vaporise);
        }
        if (!options.radiation || zone == StrikeZone.Fireball) return;
        foreach ((Pawn pawn, float share) in outcome.Inside)
        {
            if (!pawn.Dead && Irradiate(pawn, strength * share)) CrewDosed++;
        }
    }

    void Vaporise(Thing thing, StrikeZone zone)
    {
        if (!thing.def.destroyable) return;
        ThingHit hit = zone == StrikeZone.Fireball
            ? ThingHit.Vanish
            : HitRule.Choose(false, thing.def.category == ThingCategory.Building, true, thing.def.useHitPoints, true, thing.HitPoints,
                float.MaxValue, options.rubble, fragmentsLive);
        Apply(thing, hit, Damage(DamageDefOf.Bomb, coreDamage, armourPenetration));
    }

    /// <summary>Beyond the blast: plants wilt, buildings and items take what the blast still carries, powered things stop.</summary>
    void HeatThing(Thing thing, float distance)
    {
        if (thing is Plant plant)
        {
            if (!plant.LeaflessNow)
            {
                plant.MakeLeafless(Plant.LeaflessCause.Poison, sendMessage: false);
                Wilted++;
            }
            return;
        }
        if (Full)
        {
            float amount = StrikeRule.Falloff(distance, zones.reach) * rules.buildingThermalFactor;
            if (amount > 0f)
            {
                ThingHit hit = HitRule.Choose(false, thing.def.category == ThingCategory.Building, true, thing.def.useHitPoints,
                    thing.def.destroyable, thing.HitPoints, amount, options.rubble, fragmentsLive);
                Apply(thing, hit, Damage(DamageDefOf.Bomb, amount, 0f));
            }
        }
        Pulse(thing);
    }

    void Apply(Thing thing, ThingHit hit, DamageInfo damage)
    {
        switch (hit)
        {
            case ThingHit.Vanish:
                BlastHeldThings.Empty(thing);
                thing.Destroy(DestroyMode.Vanish);
                Vaporised++;
                break;
            case ThingHit.KillFinalize:
                BlastHeldThings.KillPawns(thing);
                thing.Destroy(DestroyMode.KillFinalize);
                Wrecked++;
                break;
            default:
                thing.TakeDamage(damage);
                Damaged++;
                break;
        }
    }

    void HitPawn(Pawn pawn, float distance, StrikeZone zone)
    {
        if (zone == StrikeZone.Fireball)
        {
            DamageInfo core = Damage(DamageDefOf.Bomb, coreDamage, armourPenetration);
            if (pawn.RaceProps.body != null) core.SetHitPart(pawn.RaceProps.body.corePart);
            pawn.TakeDamage(core);
            AfterDeath(pawn, vaporise: options.corpses == CorpseMode.Vaporised);
            return;
        }
        float falloff = StrikeRule.Falloff(distance, zones.reach);
        ShelterCover cover = CoverOf(pawn);
        bool shadowed = RadiationShelterRule.Shadowed(cover);
        if (shadowed) Shadowed++;
        float blast = falloff * (zone == StrikeZone.Blast ? rules.pawnBlastFactor : rules.pawnThermalBlastFactor);
        // Overpressure goes through body armour (Patches 0.50.0): at penetration 0, Combat Extended's armour stopped the whole blast, so
        // soldiers in armour walked out of the blast zone unhurt at Boomursh (28 Nov 2026). The warhead's own penetration, as its core hit has.
        if (blast > 0f) pawn.TakeDamage(Damage(DamageDefOf.Bomb, blast, BlastPenetration));
        // The heat came before the blast and a roof shadowed it, even one the blast then took away (NK17).
        if (!pawn.Dead && !shadowed) Burn(pawn, falloff * rules.burnFactor);
        if (pawn.Dead)
        {
            AfterDeath(pawn, vaporise: zone == StrikeZone.Blast && options.corpses == CorpseMode.Vaporised);
            return;
        }
        float strength = StrikeRule.Strength(distance, zones.fireballRadius, zones.reach);
        if (!shadowed) Blind(pawn, strength);
        // The dose is cut by the mass over and around them (NK12).
        if (options.radiation && Irradiate(pawn, strength * RadiationShelterRule.DosePass(cover))) Irradiated++;
        Pulse(pawn);
    }

    /// <summary>The warhead's penetration, or the missile mod's own default (200) where it names none.</summary>
    float BlastPenetration => armourPenetration > 0f ? armourPenetration : 200f;

    void AfterDeath(Pawn pawn, bool vaporise)
    {
        if (!pawn.Dead) return;
        Killed++;
        if (vaporise && pawn.Corpse is { Spawned: true } corpse) corpse.Destroy();
    }

    /// <summary>Burns spread over the skin in several hits, so D'thorga Medical's burn load and shock see a burned body, not one part.</summary>
    void Burn(Pawn pawn, float total)
    {
        int hits = StrikeRule.BurnHits(total, rules.maxBurnPerHit, rules.maxBurnHits);
        if (hits == 0) return;
        float each = total / hits;
        for (int i = 0; i < hits && !pawn.Dead; i++)
        {
            DamageInfo burn = Damage(DamageDefOf.Burn, each, rules.burnArmourPenetration);
            burn.SetBodyRegion(BodyPartHeight.Undefined, BodyPartDepth.Outside);
            pawn.TakeDamage(burn);
        }
        Burned++;
    }

    /// <summary>The strike's dose at this strength (1 at the fireball's edge): to D'thorga Medical's radiation model in grays when it is on,
    /// otherwise to a caller's own (<see cref="IrradiateOther"/>). True when a dose was given.</summary>
    bool Irradiate(Pawn pawn, float strength)
    {
        // A warhead may carry more dose for its size than the strike's own figure (an enhanced-radiation weapon, Patches 0.47.0).
        float grays = rules.radiationGraysAtFireballEdge * zones.doseFactor * strength;
        bool given = RadiationDoses.Give(pawn, grays, "strike") || IrradiateOther(pawn, zones.doseFactor * strength);
        if (given && options.shadowAndShelter && RadiationDoseLetter.Tells(pawn)) dosedPeople.Add((pawn, grays));
        return given;
    }

    /// <summary>Flash blindness on each eye where a mod gives it, more likely nearer the fireball.</summary>
    void Blind(Pawn pawn, float strength)
    {
        if (flashBlindness == null || pawn.health?.hediffSet == null || pawn.health.hediffSet.HasHediff(flashBlindness)) return;
        // Worse and longer at night, when the pupils are open (NK18).
        float byLight = options.shadowAndShelter ? StrikeShelterRule.FlashChanceFactor(sunGlow) : 1f;
        if (!Rand.Chance(strength * rules.flashBlindChance * byLight)) return;
        bool any = false;
        foreach (BodyPartRecord part in pawn.health.hediffSet.GetNotMissingParts().ToList())
        {
            if (!part.def.tags.Contains(BodyPartTagDefOf.SightSource)) continue;
            Hediff blind = HediffMaker.MakeHediff(flashBlindness, pawn, part);
            if (options.shadowAndShelter) blind.Severity = StrikeShelterRule.FlashSeverity(sunGlow);
            pawn.health.AddHediff(blind, part);
            any = true;
        }
        if (any) Blinded++;
    }

    /// <summary>The pulse stops powered buildings and stuns mechanoids, through the game's own EMP damage.</summary>
    void Pulse(Thing thing)
    {
        if (!emp || thing.Destroyed || !thing.Spawned) return;
        bool stunnable = thing is Pawn pawn ? pawn.RaceProps.IsMechanoid : thing.TryGetComp<CompStunnable>() != null;
        if (!stunnable) return;
        thing.TakeDamage(new DamageInfo(DamageDefOf.EMP, rules.empAmount, 0f, -1f, Launcher));
        Stunned++;
    }

    void HitCell(IntVec3 cell, float distance)
    {
        StrikeZone zone = ZoneAt(distance);
        if (IsSheltered(cell, zone)) return;
        if (zone == StrikeZone.Fireball)
        {
            TerrainGrid terrain = Map.terrainGrid;
            if (terrain.CanRemoveTopLayerAt(cell))
            {
                terrain.RemoveTopLayer(cell, doLeavings: false);
                Scoured++;
            }
            if (ash != null) FilthMaker.TryMakeFilth(cell, Map, ash);
            Pollute(cell);
            return;
        }
        if (zone == StrikeZone.Blast)
        {
            if (ash != null && Rand.Chance(rules.blastAshChance)) FilthMaker.TryMakeFilth(cell, Map, ash);
            if (Rand.Chance(rules.blastPollutionChance)) Pollute(cell);
        }
        float chance = StrikeRule.FireChance(fireBase, distance, Full ? zones.blastRadius : 0f, zones.reach, rules.fireEdgeFactor);
        if (chance > 0f && Rand.Chance(chance) && FireUtility.TryStartFireIn(cell, Map, rules.fireSize, Launcher)) Fires++;
    }

    /// <summary>The doses the player's people took, on one letter (NK13), told by the Framework's shared letter (Patches 0.47.0).</summary>
    void TellDoses()
    {
        if (dosedPeople.Count == 0) return;
        RadiationDoseLetter.Send(dosedPeople, "PhobosStrike_DoseLetterLabel".Translate());
        dosedPeople.Clear();
    }

    void Pollute(IntVec3 cell)
    {
        if (!pollution || Map.pollutionGrid.IsPolluted(cell)) return;
        Map.pollutionGrid.SetPolluted(cell, true, silent: true);
        Polluted++;
    }

    protected internal override void Finish()
    {
        if (IsTarget && !fadeStarted) StartFade();
        string line = Label + ": " + Total + " things and " + cells.Length + " cells in "
            + SecondsSinceStart.ToString("0.0") + " s over " + Frames + " frame" + (Frames == 1 ? "" : "s") + " (" + WorkMs.ToString("0") + " ms of work)"
            + ": vaporised " + Vaporised + ", wrecked " + Wrecked + ", damaged " + Damaged + ", killed " + Killed + ", burned " + Burned
            + ", blinded " + Blinded + ", irradiated " + Irradiated + ", shadowed " + Shadowed + ", stunned " + Stunned + ", plants wilted " + Wilted
            + ", sheltered " + Sheltered + " (" + shelter + "), already gone " + Gone + ", roofs stripped " + RoofsStripped
            + ", ground scoured " + Scoured + ", cells polluted " + Polluted + ", fires " + Fires
            + (VehiclesStruck > 0 ? "; vehicles: gone " + VehiclesGone + ", wrecked " + VehiclesWrecked + ", battered " + VehiclesBattered
                + ", untouched " + VehiclesUntouched + ", pulsed " + VehiclesPulsed + "; people aboard: killed " + CrewKilled + ", hurt " + CrewHurt
                + ", dosed " + CrewDosed : "")
            + (Errors > 0 ? ", " + Errors + " error" + (Errors == 1 ? "" : "s") + " swallowed; the first: " + FirstError : "") + ".";
        Report(line, Errors > 0);
        TellDoses();
        if (longMessageShown)
        {
            Messages.Message("PhobosStrike_Spent".Translate(PlaceLabel.Named("PLACE")), MessageTypeDefOf.NeutralEvent, historical: false);
        }
    }

    protected internal override void Dropped()
    {
        if (IsTarget && !fadeStarted) StartFade();
        Report(Label + " was dropped at " + Next + " of " + Count + ".", false);
    }
}

/// <summary>What a building held when a blast took it (moved from D'thorga Patches' IrbmSweep in Framework 0.757.0).</summary>
public static class BlastHeldThings
{
    /// <summary>A container's contents vanish with it, as in Dubs Rimatomics' nuke; a living pawn inside (a sleeper in a casket) is killed
    /// first, so it dies rather than being sent off the map alive.</summary>
    public static void Empty(Thing thing)
    {
        KillPawns(thing);
        if (thing is IThingHolder holder) holder.GetDirectlyHeldThings()?.ClearAndDestroyContents();
    }

    /// <summary>Whoever is alive inside dies with the building (owner, 9 Nov 2026: a casket is no blast shelter). Without this a wrecked casket
    /// would throw its sleeper out alive beside the crater, past the point the blast has already looked. What else it held is left to it.</summary>
    public static void KillPawns(Thing thing)
    {
        if (thing is not IThingHolder holder) return;
        ThingOwner? owner = holder.GetDirectlyHeldThings();
        if (owner == null || owner.Count == 0) return;
        foreach (Thing held in owner.ToList())
        {
            if (held is not Pawn { Dead: false } pawn) continue;
            try
            {
                pawn.Kill(null);
            }
            catch (Exception error)
            {
                FrameworkMod.Logger.Warn("A pawn in " + thing.LabelShort + " could not be killed: " + error.Message);
            }
        }
    }
}
