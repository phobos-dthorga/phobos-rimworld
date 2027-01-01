using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Phobos.Framework.Identity;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using Phobos.Framework.Work;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Her watch bill on her Def (Framework 0.817.0; PE1 to PE11 of docs/development/strategic-submarine-people.md). No figures: her posts
/// are her rooms' stations, read from her plans; her counts are the rule's.</summary>
public class CompProperties_PhobosWatchBill : CompProperties
{
    public CompProperties_PhobosWatchBill() => compClass = typeof(CompPhobosWatchBill);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosHullRooms>() == null) yield return "a watch bill needs hull rooms: her posts are her rooms' stations";
    }
}

/// <summary>
/// A hull's watch bill (Framework 0.817.0; SB32, SB20, PE1 to PE11): her crew in three sections of eight hours at her posts, her captain named on
/// her roster, and while she is closed the bill as sums. Saved: her captain, her two crews' names and the closed sums. Everything else is worked out again.
/// </summary>
public class CompPhobosWatchBill : ThingComp, IPhobosPostHost
{
    /// <summary>Her captain, named by the player (PE7); null for the default, whoever is best with people aboard.</summary>
    public Pawn? namedCaptain;
    /// <summary>The bill while closed (PE9): sections, the kinds left empty and her ears; -1 while open or never closed with people.</summary>
    public int closedSections = -1;
    public List<PostKind> closedEmpty = new();
    public double closedEars = 1;
    /// <summary>Her two crews, and whoever has been told to go ashore for the other (Framework 0.935.0, YD22; <see cref="HullCrews"/>).</summary>
    internal List<Pawn> blueCrew = new(), goldCrew = new(), goingAshore = new();

    public VehiclePawn Vehicle => (VehiclePawn)parent;
    public CompPhobosHullRooms? Rooms => parent.TryGetComp<CompPhobosHullRooms>();

    // Not saved: worked out again from her people and her plans at the next look.
    WatchBill? bill;
    List<Pawn> crew = new();
    int billAt = -99999;
    List<(string Room, CompProperties_PhobosPost Post)>? plannedPosts;

    /// <summary>How often her bill is worked out again on her open deck [A]: every 250 ticks, as her rooms' own look.</summary>
    const int BillTicks = 250;

    /// <summary>Every post her plans lay down, with the room it is in.</summary>
    public IReadOnlyList<(string Room, CompProperties_PhobosPost Post)> PlannedPosts => plannedPosts ??= ReadPlans();

    List<(string, CompProperties_PhobosPost)> ReadPlans()
    {
        var posts = new List<(string, CompProperties_PhobosPost)>();
        if (Rooms is not { } rooms) return posts;
        foreach (HullRoomSpec room in rooms.Props.rooms)
        {
            if (room.plan is not { } plan) continue;
            foreach (HullPieceSpec piece in plan.pieces)
            {
                if (piece.thing?.GetCompProperties<CompProperties_PhobosPost>() is not { } post) continue;
                int count = plan.rows.Sum(row => row.Count(c => c == piece.Mark));
                for (int i = 0; i < count; i++) posts.Add((room.key, post));
            }
        }
        return posts;
    }

    /// <summary>Where she is, as her posts care (PE2).</summary>
    public WatchState State
    {
        get
        {
            bool moored = Vehicle.Spawned && Moorings.PostOf(Vehicle) != null;
            LadderRung rung = Submersibles.CompOf(Vehicle)?.RungNow ?? new LadderRung(0, hidden: false, masts: true);
            return CrewPostRule.StateOf(moored, rung);
        }
    }

    public IReadOnlyList<PostNeed> PostsNeeded => NeedsFor(State);

    /// <summary>The posts a state needs on her, under way unless at her berth. A launch's fire control waits for her tubes' panel (TB16).</summary>
    public List<PostNeed> NeedsFor(WatchState state) => CrewPostRule.Needed(CrewPostRule.Default(state), state != WatchState.Berth, launching: false);

    /// <summary>Her captain (PE7): the one named, while they are alive and one of hers; else whoever is best with people among her crew.</summary>
    public Pawn? Captain
    {
        get
        {
            if (namedCaptain is { Dead: false } named && named.Faction == Faction.OfPlayer) return named;
            return HerWatch.People(this).Where(static p => p.skills != null)
                .OrderByDescending(static p => p.skills.GetSkill(SkillDefOf.Social).Level).ThenBy(Persons.Of).FirstOrDefault();
        }
    }

    public bool Crew(Pawn pawn) => pawn.Faction == Faction.OfPlayer && !Persons.Same(pawn, Captain);

    /// <summary>Her bill now, on her open deck: worked out again at most every 250 ticks.</summary>
    public WatchBill Bill
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (bill == null || now - billAt >= BillTicks)
            {
                (bill, crew) = HerWatch.Work(this, State);
                billAt = now;
            }
            return bill;
        }
    }

    /// <summary>Who stands which section, in the order the bill was worked: the bill's hands are their places in this list.</summary>
    public IReadOnlyList<Pawn> BillCrew
    {
        get
        {
            _ = Bill;
            return crew;
        }
    }

    public PostKind? KindFor(Pawn pawn)
    {
        int id = BillCrew.ToList().IndexOf(pawn);
        if (id < 0) return null;
        WatchBill now = Bill;
        int section = now.SectionOf(id);
        if (section < 0) return null;
        foreach (WatchSlot slot in now.Slots)
        {
            if (slot.Hand == id) return slot.Kind;
        }
        return null;
    }

    public Verse.AI.Job Through(Thing way) => JobMaker.MakeJob(HullDefOf.PhobosHull_ThroughHatch, way);

    public Thing? WayTo(Map from, PostKind kind)
    {
        if (Rooms is not { } rooms || rooms.KeyOf(from) is not { } here) return null;
        foreach ((string room, CompProperties_PhobosPost post) in PlannedPosts)
        {
            if (post.kind == kind && room != here && HullRooms.HatchTo(from, room) is { } hatch) return hatch;
        }
        return null;
    }

    /// <summary>The bill invalidated: her people or her place changed.</summary>
    public void Forget() => bill = null;

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (goingAshore.Count > 0) HullCrews.LookAshore(this);
        if (parent.IsHashIntervalTick(GenDate.TicksPerHour)) HerWatch.ClosedLook(this);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        foreach (Gizmo gizmo in HerWatch.Gizmos(this)) yield return gizmo;
    }

    public override string CompInspectStringExtra() => HerWatch.Inspect(this);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref namedCaptain, "PhobosCrew_Captain", saveDestroyedThings: Persons.SavesDead(namedCaptain));
        Scribe_Values.Look(ref closedSections, "PhobosCrew_ClosedSections", -1);
        Scribe_Collections.Look(ref closedEmpty, "PhobosCrew_ClosedEmpty", LookMode.Value);
        Scribe_Values.Look(ref closedEars, "PhobosCrew_ClosedEars", 1);
        // With minds that can be kept, somebody dead who is kept is still in their crew when they wake.
        bool kept = Persons.Answerer != null;
        if (kept && Scribe.mode == LoadSaveMode.Saving)
            foreach (List<Pawn> crew in new[] { blueCrew, goldCrew }) crew.RemoveAll(static pawn => pawn == null || (pawn.Dead || pawn.Destroyed) && !Persons.SavesDead(pawn));
        Scribe_Collections.Look(ref blueCrew, "PhobosCrew_Blue", kept, LookMode.Reference);
        Scribe_Collections.Look(ref goldCrew, "PhobosCrew_Gold", kept, LookMode.Reference);
        Scribe_Collections.Look(ref goingAshore, "PhobosCrew_GoingAshore", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        closedEmpty ??= new List<PostKind>();
        blueCrew ??= new List<Pawn>();
        goldCrew ??= new List<Pawn>();
        goingAshore ??= new List<Pawn>();
        foreach (List<Pawn> crew in new[] { blueCrew, goldCrew, goingAshore }) crew.RemoveAll(static pawn => pawn == null);
    }
}

/// <summary>
/// Everything her watch bill does (Framework 0.817.0): who her crew are, the bill worked from them, the closed sums, her ears in the finding
/// sums (PE10), the dive her empty posts refuse (PE11), and the window's lines and orders. Her posts on a map are found through the hatches
/// there, whose hull is hers.
/// </summary>
public static class HerWatch
{
    static readonly ConditionalWeakTable<Map, CompPhobosWatchBill?[]> hostOf = new();

    /// <summary>Hooks her bill into the core's posts (from the mod's start).</summary>
    public static void Register()
    {
        PostHosts.Register(HostOn);
        Persons.Moved += Follow;
        Phobos.Framework.Settling.MindLines.RegisterRoomPlan(RoomPlan);
    }

    /// <summary>Somebody lives in another body now (Framework 0.1033.0): a captain and a crew are the same people there. Their places aboard are the body's.</summary>
    static void Follow(PersonMove move)
    {
        foreach (VehiclePawn vehicle in VehicleSystems.EveryVehicle())
        {
            if (vehicle.GetComp<CompPhobosWatchBill>() is not { } comp) continue;
            // Somebody who loses their body to another keeps their place aboard by number, and has it again when they wake (Framework 0.1065.0).
            string captain = "vehicles.captain." + vehicle.thingIDNumber, blue = "vehicles.blue." + vehicle.thingIDNumber, gold = "vehicles.gold." + vehicle.thingIDNumber;
            if (move.Displaced != PersonTable.Nobody)
            {
                if (comp.namedCaptain == move.To) Persons.KeepPlace(move.Displaced, captain);
                if (comp.blueCrew.Contains(move.To)) Persons.KeepPlace(move.Displaced, blue);
                if (comp.goldCrew.Contains(move.To)) Persons.KeepPlace(move.Displaced, gold);
            }
            comp.namedCaptain = Persons.After(move, comp.namedCaptain);
            Persons.Change(comp.blueCrew, move);
            Persons.Change(comp.goldCrew, move);
            if (Persons.TakePlace(move.Person, captain)) comp.namedCaptain ??= move.To;
            if (Persons.TakePlace(move.Person, blue) && !comp.blueCrew.Contains(move.To)) comp.blueCrew.Add(move.To);
            if (Persons.TakePlace(move.Person, gold) && !comp.goldCrew.Contains(move.To)) comp.goldCrew.Add(move.To);
            comp.goingAshore.RemoveAll(pawn => pawn == move.From);
            comp.Forget();
        }
    }

    /// <summary>
    /// The rest line at opening (PE22, slice sub-pe-s3): her closed bill's sections, as last worked while every room of hers was closed. They are
    /// still there as the first room opens (they are cleared at the next look). A room of hers closed while another stood open held people
    /// who stood no watch: they slept a night a day, as with no bill.
    /// </summary>
    static Phobos.Framework.Settling.MindPlan RoomPlan(Phobos.Framework.Settling.IPhobosHeldRoom ledger, Phobos.Framework.Settling.MindPlan plan)
    {
        if ((ledger.ParentHolder as IPhobosRoomHost)?.RoomHost?.TryGetComp<CompPhobosWatchBill>() is not { closedSections: >= 0 } comp) return plan;
        return plan with { Sections = comp.closedSections };
    }

    /// <summary>The bill whose rooms this map is one of, found once per map through its hatches.</summary>
    /// <summary>The boat whose room this map is, or null (Framework 0.1071.0).</summary>
    public static VehiclePawn? BoatOf(Map map) => (HostOn(map) as CompPhobosWatchBill)?.Vehicle;

    static IPhobosPostHost? HostOn(Map map)
    {
        CompPhobosWatchBill?[] found = hostOf.GetValue(map, static _ => new CompPhobosWatchBill?[1]);
        if (found[0] is { parent.Destroyed: false } known) return known;
        foreach (Building_PhobosHullHatch hatch in HullRooms.Hatches(map))
        {
            if (hatch.host?.TryGetComp<CompPhobosWatchBill>() is { } bill)
            {
                found[0] = bill;
                return bill;
            }
        }
        return null;
    }

    /// <summary>Everyone of hers aboard, each once: on her open rooms' maps, seated in her, and held in her closed rooms. Somebody with a body resting aboard while
    /// they are awake in another is the one hand they are.</summary>
    public static IEnumerable<Pawn> People(CompPhobosWatchBill comp) => Persons.Once(Bodies(comp));

    static IEnumerable<Pawn> Bodies(CompPhobosWatchBill comp)
    {
        var seen = new HashSet<Pawn>();
        if (comp.Rooms is { } rooms)
        {
            foreach ((string _, Map map) in rooms.OpenRooms())
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                    if (seen.Add(pawn)) yield return pawn;
            }
            foreach (string key in rooms.RoomKeys)
            {
                if (HullRooms.LedgerIfAny(rooms, key) is not { closed: true } ledger) continue;
                foreach (Thing thing in ledger.Held)
                    if (thing is Pawn { IsColonist: true, Dead: false } held && seen.Add(held)) yield return held;
            }
        }
        foreach (Pawn pawn in comp.Vehicle.AllPawnsAboard)
            if (pawn.IsColonist && !pawn.Dead && seen.Add(pawn)) yield return pawn;
    }

    /// <summary>Her bill for a state, from her people but her captain, and her planned posts (PE9: the same sums open or closed).</summary>
    public static (WatchBill Bill, List<Pawn> Crew) Work(CompPhobosWatchBill comp, WatchState state)
    {
        Pawn? captain = comp.Captain;
        List<Pawn> crew = People(comp).Where(p => !Persons.Same(p, captain) && p.RaceProps.Humanlike).OrderBy(Persons.Of).ToList();
        var posts = comp.PlannedPosts.Select(static p => p.Post).ToList();
        var hands = new List<WatchHand>(crew.Count);
        for (int i = 0; i < crew.Count; i++) hands.Add(Watches.Hand(i, crew[i], posts));
        return (WatchBillRule.Bill(hands, comp.NeedsFor(state)), crew);
    }

    /// <summary>
    /// Each hour: while every room of hers is closed with people held, her bill is worked as sums and saved (PE9), for her window, her ears and
    /// the rest line at opening. Open, the saved sums are cleared, since the live bill speaks for her.
    /// </summary>
    public static void ClosedLook(CompPhobosWatchBill comp)
    {
        if (comp.Rooms is not { } rooms) return;
        bool anyOpen = rooms.OpenRooms().Any();
        if (anyOpen)
        {
            comp.closedSections = -1;
            comp.closedEmpty.Clear();
            comp.closedEars = 1;
            return;
        }
        (WatchBill bill, List<Pawn> crew) = Work(comp, comp.State);
        if (crew.Count == 0)
        {
            comp.closedSections = -1;
            return;
        }
        comp.closedSections = bill.Sections;
        comp.closedEmpty = bill.Empty();
        comp.closedEars = WatchBillRule.Ears(bill);
        if (Seen.Wants("watch.closed-sums", comp.Vehicle, bill.Full ? "full" : "short"))
        {
            Seen.Note("watch.closed-sums", comp.Vehicle, bill.Sections + " sections, " + comp.closedEmpty.Count + " kinds empty", bill.Full ? "full" : "short",
                values: new[] { new KeyValuePair<string, double>("sections", bill.Sections) });
        }
    }

    /// <summary>Whether she is closed now with her bill as sums.</summary>
    static bool ClosedSums(CompPhobosWatchBill comp) => comp.closedSections >= 0 && comp.Rooms is { } rooms && !rooms.OpenRooms().Any();

    /// <summary>
    /// Her ears in the finding sums (PE10): whoever stands sonar on the watch now, or closed the mean of the three watches; a vessel with no
    /// watch bill, or none of her people aboard, hears as before (1).
    /// </summary>
    public static float Ears(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosWatchBill>() is not { } comp) return 1f;
        if (ClosedSums(comp)) return (float)comp.closedEars;
        WatchBill bill = comp.Bill;
        if (comp.BillCrew.Count == 0 || bill.Sections <= 0) return 1f;
        int hour = vehicle.Spawned ? GenLocalDate.HourOfDay(vehicle) : GenLocalDate.HourOfDay(vehicle.Tile);
        return (float)WatchBillRule.Ears(bill, WatchBillRule.SectionOnWatch(hour, bill.Sections));
    }

    /// <summary>
    /// Why she cannot go to this rung for want of hands (PE11), or null: under, nobody of hers can stand the helm or the ballast panel, so she
    /// is held at her depth. Never a refusal to sail; with none of her people aboard at all, the vehicle's own crew check speaks instead.
    /// </summary>
    public static string? DiveRefusal(VehiclePawn vehicle, LadderRung to)
    {
        if (to.DepthMetres <= 0 || vehicle.GetComp<CompPhobosWatchBill>() is not { } comp) return null;
        (WatchBill bill, List<Pawn> crew) = Work(comp, CrewPostRule.StateOf(false, to));
        if (crew.Count == 0) return null;
        PostKind? empty = bill.Empty().Cast<PostKind?>().FirstOrDefault(static k => k is PostKind.Helm or PostKind.Ballast);
        if (empty is not PostKind kind) return null;
        if (Seen.Wants("watch.dive-refused", vehicle, kind.ToString())) Seen.Note("watch.dive-refused", vehicle, kind.ToString(), kind.ToString());
        return "PhobosWatch_NoHandsToDive".Translate(vehicle.LabelShort.Named("VEHICLE"), PostLabel(kind).Named("POST")).Resolve();
    }

    /// <summary>Everyone who could turn a launch key aboard her: her people in her rooms and seated in her (PE8), those on watch first.</summary>
    public static List<Pawn> KeyCandidates(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosWatchBill>() is not { } comp) return vehicle.AllPawnsAboard;
        List<Pawn> people = People(comp).ToList();
        var states = people.Select(static p => !Phobos.Framework.Launch.TwoKeys.AbleIfWoken(p) ? KeyState.Unable
            : p.CurJobDef == WatchDefOf.PhobosWatch_StandWatch ? KeyState.OnWatch
            : p.Awake() ? KeyState.Awake : KeyState.Asleep).ToList();
        return WatchBillRule.KeyHolders(states, people.Count).Select(i => people[i]).ToList();
    }

    // ---- The window: words and orders. Presentation; every change is one service call. ----

    static string PostLabel(PostKind kind) => (kind switch
    {
        PostKind.Helm => "PhobosWatch_PostHelm".Translate(),
        PostKind.Ballast => "PhobosWatch_PostBallast".Translate(),
        PostKind.Sonar => "PhobosWatch_PostSonar".Translate(),
        PostKind.Plot => "PhobosWatch_PostPlot".Translate(),
        PostKind.FireControl => "PhobosWatch_PostFireControl".Translate(),
        PostKind.Signals => "PhobosWatch_PostSignals".Translate(),
        _ => "PhobosWatch_PostPlant".Translate(),
    }).Resolve();

    static string CostLabel(PostKind kind) => kind switch
    {
        PostKind.Helm or PostKind.Ballast => "PhobosWatch_CostCreep".Translate().Resolve(),
        PostKind.Sonar => "PhobosWatch_CostDeaf".Translate().Resolve(),
        PostKind.Plant => "PhobosWatch_CostPlant".Translate().Resolve(),
        _ => "PhobosWatch_CostIdle".Translate().Resolve(),
    };

    public static string Inspect(CompPhobosWatchBill comp)
    {
        var lines = new List<string>();
        if (comp.Captain is { } captain) lines.Add("PhobosWatch_CaptainLine".Translate(captain.LabelShort.Named("CAPTAIN")).Resolve());
        int sections;
        List<PostKind> empty;
        if (ClosedSums(comp))
        {
            sections = comp.closedSections;
            empty = comp.closedEmpty;
        }
        else
        {
            WatchBill bill = comp.Bill;
            if (comp.BillCrew.Count == 0) return string.Join("\n", lines);
            sections = bill.Sections;
            empty = bill.Empty();
        }
        lines.Add(sections >= WatchBillRule.Sections
            ? "PhobosWatch_Full".Translate(sections.Named("SECTIONS"), WatchBillRule.HoursOn(sections).Named("HOURS")).Resolve()
            : "PhobosWatch_Short".Translate(sections.Named("SECTIONS"), WatchBillRule.HoursOn(sections).Named("HOURS")).Resolve());
        foreach (PostKind kind in empty)
            lines.Add("PhobosWatch_EmptyPost".Translate(PostLabel(kind).Named("POST"), CostLabel(kind).Named("COST")).Resolve());
        if (!AnyTender(comp))
        {
            lines.Add("PhobosWatch_NoTender".Translate(TenderSkill.Named("SKILL")).Resolve());
            if (Seen.Wants("watch.no-tender", comp.Vehicle)) Seen.Note("watch.no-tender", comp.Vehicle, comp.BillCrew.Count + " crew");
        }
        return string.Join("\n", lines);
    }

    /// <summary>The Medicine skill a crew member needs to count as one who can tend wounds aboard (PE32 [A]: after real boats' one trained hand).</summary>
    public const int TenderSkill = 6;

    /// <summary>
    /// Whether anyone of hers aboard can tend wounds (Framework 0.835.0; PE32, slice sub-pe-s6): Medicine not disabled, at <see cref="TenderSkill"/>
    /// or more. There is no hospital to send for at sea, so her inspect text says so when nobody can, as the game warns of a caravan with no food.
    /// </summary>
    public static bool AnyTender(CompPhobosWatchBill comp)
    {
        foreach (Pawn? pawn in comp.BillCrew.Append(comp.Captain))
        {
            if (pawn?.skills?.GetSkill(SkillDefOf.Medicine) is not { } medicine || medicine.TotallyDisabled) continue;
            if (medicine.Level >= TenderSkill) return true;
        }
        return comp.BillCrew.Count == 0 && comp.Captain == null;
    }

    static readonly Texture2D FillIcon = SystemIcons.For("Phobos/VehicleSystems/Watch/FillWatches");
    static readonly Texture2D CaptainIcon = SystemIcons.For("Phobos/VehicleSystems/Watch/Captain");

    public static IEnumerable<Gizmo> Gizmos(CompPhobosWatchBill comp)
    {
        var fill = new Command_Action
        {
            defaultLabel = "PhobosWatch_Fill".Translate(),
            defaultDesc = "PhobosWatch_FillDesc".Translate(),
            icon = FillIcon,
            action = () => Fill(comp),
        };
        if (FillRefusal(comp) is { } why) fill.Disable(why);
        yield return fill.In(BarFamilyDefOf.PhobosBar_Aboard, "hull.watches");
        Pawn? captain = comp.Captain;
        var name = new Command_Action
        {
            defaultLabel = captain == null ? "PhobosWatch_NameCaptain".Translate().Resolve() : "PhobosWatch_CaptainButton".Translate(captain.LabelShort.Named("CAPTAIN")).Resolve(),
            defaultDesc = "PhobosWatch_NameCaptainDesc".Translate(),
            icon = CaptainIcon,
            action = () => Find.WindowStack.Add(new FloatMenu(CaptainChoices(comp))),
        };
        if (!People(comp).Any()) name.Disable("PhobosWatch_NobodyAboard".Translate().Resolve());
        yield return name.In(BarFamilyDefOf.PhobosBar_Aboard, "hull.captain");
    }

    static List<FloatMenuOption> CaptainChoices(CompPhobosWatchBill comp)
    {
        var options = new List<FloatMenuOption>
        {
            new("PhobosWatch_CaptainDefault".Translate().Resolve(), () => NameCaptain(comp, null)),
        };
        foreach (Pawn pawn in People(comp).Where(static p => p.RaceProps.Humanlike && Persons.Home(p) != null))
            options.Add(new FloatMenuOption(pawn.LabelShort, () => NameCaptain(comp, pawn)));
        return options;
    }

    /// <summary>Why her watches cannot be filled now, or null: she needs some of her people aboard, in her rooms.</summary>
    public static string? FillRefusal(CompPhobosWatchBill comp) =>
        comp.BillCrew.Count == 0 ? "PhobosWatch_NobodyAboard".Translate().Resolve() : null;

    /// <summary>
    /// Paints her bill into her crew's schedules (PE4): each person's section's hours as Watch, their sleep before it, the rest Anything.
    /// Someone the bill has no post for keeps their schedule. Says what it did.
    /// </summary>
    public static void Fill(CompPhobosWatchBill comp)
    {
        comp.Forget();
        WatchBill bill = comp.Bill;
        IReadOnlyList<Pawn> crew = comp.BillCrew;
        int painted = 0;
        for (int i = 0; i < crew.Count; i++)
        {
            int section = bill.SectionOf(i);
            if (section < 0) continue;
            Watches.Paint(crew[i], section, bill.Sections);
            painted++;
        }
        Messages.Message("PhobosWatch_Filled".Translate(painted.Named("COUNT"), bill.Sections.Named("SECTIONS"), WatchBillRule.HoursOn(bill.Sections).Named("HOURS")),
            new LookTargets(crew), MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("watch.filled", comp.Vehicle, bill.Full ? "full" : "short"))
        {
            Seen.Note("watch.filled", comp.Vehicle, painted + " painted", bill.Full ? "full" : "short",
                values: new[] { new KeyValuePair<string, double>("painted", painted), new KeyValuePair<string, double>("sections", bill.Sections) });
        }
    }

    /// <summary>Names her captain (PE7), or with null goes back to whoever is best with people. Says who it is now.</summary>
    public static void NameCaptain(CompPhobosWatchBill comp, Pawn? pawn)
    {
        // Somebody with no body of their own cannot be named: the one they borrow is another's.
        Pawn? home = pawn == null ? null : Persons.Home(pawn);
        if (pawn != null && home == null) return;
        comp.namedCaptain = home;
        comp.Forget();
        if (comp.Captain is { } captain)
        {
            Messages.Message("PhobosWatch_CaptainNamed".Translate(captain.LabelShort.Named("CAPTAIN"), comp.Vehicle.LabelShort.Named("VEHICLE")),
                captain, MessageTypeDefOf.NeutralEvent, historical: false);
            if (Seen.Wants("watch.captain", comp.Vehicle, pawn == null ? "default" : "named")) Seen.Note("watch.captain", comp.Vehicle, captain.LabelShort, pawn == null ? "default" : "named");
        }
    }
}
