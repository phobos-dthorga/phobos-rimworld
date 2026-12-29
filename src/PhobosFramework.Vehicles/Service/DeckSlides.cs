using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Vehicles nobody chained down, sliding across a ship's deck when she is jolted (Framework 0.993.0; docs/development/secured-aboard.md, SA6, SA9). One goes as many
/// cells as the crew are thrown, a cell at a time by its whole footprint, in the same moment they are: it strikes people and goes on, and a wall, a door, a machine or
/// another vehicle ends it with damage to both. Hitched vehicles go as one. Anybody's vehicles slide; one that is chained, in the air, or a hull still in its frames does
/// not. The blow grows with weight and with how far it slid (<see cref="DeckSlideRule"/>); a building takes at most part of its full hit points, a person all of it.
/// <para>Cost: nothing until a jolt; then one walk over that map's vehicles. Nothing of a slide is saved: it is over before the tick is.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class DeckSlides
{
    static DeckSlides() => ShipJolts.Listen("Vehicles on a ship's deck", Jolted);

    /// <summary>One line's slide, for the message and the logbook.</summary>
    sealed class Slide
    {
        public VehiclePawn Lead = null!;
        /// <summary>What jolted the ship, as the notes for testing name it.</summary>
        public string Cause = "";
        public int Cells;
        public string IntoName = "";
        public readonly List<string> Struck = new();
        /// <summary>Who it has struck: once each, however much of it passes over them.</summary>
        public readonly HashSet<Pawn> People = new();
        /// <summary>Whether somebody or something of the player's was struck by it.</summary>
        public bool HurtOurs;
    }

    static void Jolted(ShipJolt jolt)
    {
        if (!VehicleSystemsMod.Settings.looseVehiclesSlide || jolt.Step == IntVec3.Zero) return;
        var slides = new List<Slide>();
        foreach (List<VehiclePawn> line in Loose(jolt.Map).OrderByDescending(l => l.Max(v => Ahead(v, jolt.Step))).ToList())
        {
            // A vehicle further along may have been struck, and lost, by the time its turn comes.
            if (line.Any(v => v.Destroyed || !v.Spawned || v.Map != jolt.Map)) continue;
            double g = jolt.GAt(line[0].Position);
            int cells = DeckSlideRule.Cells(g, jolt.CellsFor(g));
            if (cells > 0) slides.Add(Go(line, jolt, g, cells));
        }
        Tell(jolt, slides);
    }

    /// <summary>The lines of vehicles a jolt moves on this map: each a vehicle, with all it tows behind it.</summary>
    static IEnumerable<List<VehiclePawn>> Loose(Map map)
    {
        var heads = new HashSet<VehiclePawn>();
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (pawn is not VehiclePawn vehicle || !ShipJolts.Aboard(map, vehicle.Position)) continue;
            VehiclePawn head = CompPhobosHitch.HeadOf(vehicle);
            if (!heads.Add(head)) continue;
            var line = new List<VehiclePawn> { head };
            line.AddRange(CompPhobosHitch.Behind(head));
            // One of them held holds them all.
            if (line.Any(v => !v.Spawned || Held(v))) continue;
            yield return line;
        }
    }

    static bool Held(VehiclePawn vehicle) => OnMapFlight.Airborne(vehicle)
        || vehicle.GetComp<CompPhobosDeckChains>() is { Chained: true } && NoteHeld(vehicle)
        || vehicle.GetComp<CompPhobosHullYard>() is { MoveRefusal: not null };

    static bool NoteHeld(VehiclePawn vehicle)
    {
        Seen.Note("vehicles.deck.chains-held", vehicle);
        return true;
    }

    static int Ahead(VehiclePawn vehicle, IntVec3 step) => vehicle.Position.x * step.x + vehicle.Position.z * step.z;

    static Slide Go(List<VehiclePawn> line, ShipJolt jolt, double g, int cells)
    {
        Map map = jolt.Map;
        IntVec3 step = jolt.Step;
        var slide = new Slide { Lead = line[0], Cause = jolt.Cause.ToString().ToLowerInvariant() };
        double kilograms = line.Sum(CompPhobosSling.LoadKilograms);
        while (slide.Cells < cells)
        {
            foreach (VehiclePawn vehicle in line)
            {
                CellRect next = vehicle.VehicleRect(vehicle.Position + step, vehicle.Rotation);
                if (!next.InBounds(map)) return Done(slide, line, map);
                if ((BrakeOverrun.Blocker(vehicle, next, map, line) ?? DoorIn(next, map)) is { } blocker)
                {
                    // What it stops against feels the speed it has by now: parked against it, next to none.
                    Strike(slide, vehicle, blocker, step, OverrunRule.ImpactDamage(DeckSlideRule.Speed(g, slide.Cells), kilograms));
                    return Done(slide, line, map);
                }
                foreach (IntVec3 cell in next)
                {
                    if (!cell.Walkable(map)) return Done(slide, line, map);
                }
            }
            double damage = OverrunRule.ImpactDamage(DeckSlideRule.Speed(g, slide.Cells + 1), kilograms);
            foreach (VehiclePawn vehicle in line)
            {
                foreach (Pawn pawn in BrakeOverrun.InTheWay(vehicle.VehicleRect(vehicle.Position + step, vehicle.Rotation), map))
                {
                    if (slide.People.Add(pawn)) Strike(slide, vehicle, pawn, step, damage);
                }
            }
            if (line.Any(v => v.Destroyed || !v.Spawned)) return Done(slide, line, map);
            foreach (VehiclePawn vehicle in line) VehicleShift.MoveOneCell(vehicle, vehicle.Position + step);
            foreach (VehiclePawn vehicle in line) vehicle.GetComp<CompPhobosHitch>()?.MovedAsOne(step);
            slide.Cells++;
        }
        return Done(slide, line, map);
    }

    /// <summary>A door in these cells: it stops a slide as a wall does, open or shut, so no vehicle ends up standing in one.</summary>
    static Thing? DoorIn(CellRect cells, Map map)
    {
        foreach (IntVec3 cell in cells)
        {
            if (cell.GetEdifice(map) is Building_Door door) return door;
        }
        return null;
    }

    /// <summary>A blow to what it struck, and half of it to the vehicle. Nobody did it, so no faction is blamed.</summary>
    static void Strike(Slide slide, VehiclePawn vehicle, Thing hit, IntVec3 step, double damage)
    {
        string name = hit.LabelShort;
        slide.HurtOurs |= hit.Faction == Faction.OfPlayer;
        double dealt = hit is Building ? DeckSlideRule.ToBuilding(damage, hit.MaxHitPoints) : damage;
        if (hit is Pawn and not VehiclePawn) slide.Struck.Add(name);
        else slide.IntoName = name;
        if (!hit.Destroyed) hit.TakeDamage(new DamageInfo(DamageDefOf.Blunt, (float)dealt));
        BrakeOverrun.HurtFront(vehicle, step, (float)damage);
    }

    /// <summary>Whether it slid at all. One parked against a wall only knocks on it, at every jolt: no word of that.</summary>
    static bool Moved(Slide slide) => slide.Cells > 0 || slide.Struck.Count > 0;

    static Slide Done(Slide slide, List<VehiclePawn> line, Map map)
    {
        string struck = string.Join(", ", slide.Struck.Append(slide.IntoName).Where(n => !n.NullOrEmpty()));
        foreach (VehiclePawn vehicle in line)
        {
            if (!Moved(slide) || vehicle.Destroyed || vehicle.GetComp<CompPhobosVehicleSystems>() is not { } systems) continue;
            VehicleStory.Log(systems, struck.Length > 0 ? DeckChainDefOf.PhobosLog_SlidDeckInto : DeckChainDefOf.PhobosLog_SlidDeck, subject: struck, value: slide.Cells);
        }
        if (slide.Lead.Spawned)
        {
            // Shown true in play: its whole body stands clear of walls, doors and other vehicles where it stopped.
            bool clear = line.All(v => !v.Spawned || (BrakeOverrun.Blocker(v, v.OccupiedRect(), map, line) ?? DoorIn(v.OccupiedRect(), map)) is null);
            if (Seen.WantsResult("vehicles.deck.slide-clear", clear, slide.Lead, slide.Cause))
                Seen.Result("vehicles.deck.slide-clear", clear, slide.Lead, slide.Lead.def.defName, slide.Cause, new KeyValuePair<string, double>[] { new("cells", slide.Cells) });
        }
        return slide;
    }

    /// <summary>One message for one jolt: what slid, how far and into what. Only when something of the player's was in it.</summary>
    static void Tell(ShipJolt jolt, List<Slide> slides)
    {
        List<Slide> told = slides.Where(s => Moved(s) && (s.Lead.Faction == Faction.OfPlayer || s.HurtOurs)).ToList();
        if (told.Count == 0) return;
        string how = jolt.Cause switch
        {
            JoltCause.Burn => "PhobosDeckChains_MsgBurn",
            JoltCause.Ramming => "PhobosDeckChains_MsgRamming",
            _ => "PhobosDeckChains_MsgLanding",
        };
        const int most = 4;
        IEnumerable<string> lines = told.Take(most).Select(Line);
        if (told.Count > most) lines = lines.Append("PhobosDeckChains_MsgMore".Translate((told.Count - most).Named("COUNT")).Resolve());
        VehicleNotices.Send(how.Translate(string.Join("; ", lines).Named("VEHICLES")).Resolve(), new LookTargets(told.Select(s => (Thing)s.Lead).Where(t => t.Spawned)),
            MessageTypeDefOf.NegativeEvent);
        foreach (Slide slide in told)
        {
            if (!Seen.Wants("vehicles.deck.slid", slide.Lead, slide.Cause)) continue;
            Seen.Note("vehicles.deck.slid", slide.Lead, slide.IntoName, slide.Cause, new KeyValuePair<string, double>[]
            {
                new("cells", slide.Cells), new("g", jolt.GAt(slide.Lead.PositionHeld)), new("people", slide.Struck.Count),
            });
        }
    }

    static string Line(Slide slide)
    {
        NamedArgument name = slide.Lead.LabelShort.Named("VEHICLE"), cells = slide.Cells.Named("CELLS");
        string struck = string.Join(", ", slide.Struck.Append(slide.IntoName).Where(n => !n.NullOrEmpty()));
        return struck.Length == 0 ? "PhobosDeckChains_MsgSlid".Translate(name, cells).Resolve() : "PhobosDeckChains_MsgSlidInto".Translate(name, cells, struck.Named("THINGS")).Resolve();
    }
}
