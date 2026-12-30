using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Identity;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>Which of a hull's two crews someone is in; None for whoever is in neither.</summary>
public enum HullCrew
{
    None,
    Blue,
    Gold,
}

/// <summary>
/// A hull's two crews, Blue and Gold (Framework 0.935.0; YD22 of docs/development/strategic-submarine-yard.md): one takes her out while the other rests
/// and does her refit. Two lists of names kept with her watch bill, and an order that changes them over at her berth: the crew called comes aboard,
/// and the other goes ashore. Who stands which watch is still her bill's, worked from whoever is aboard, so nothing else needs to know of them.
/// </summary>
public static class HullCrews
{
    /// <summary>Everyone alive aboard her: in her open rooms, held in her closed ones and seated in her.</summary>
    public static List<Pawn> Aboard(VehiclePawn vehicle)
    {
        var people = new List<Pawn>();
        if (HullRooms.Of(vehicle) is { } rooms) people.AddRange(HullRooms.People(rooms).Select(static p => p.Pawn));
        foreach (Pawn pawn in vehicle.AllPawnsAboard)
            if (!people.Contains(pawn)) people.Add(pawn);
        return people.Where(static pawn => !pawn.Dead && pawn.RaceProps.Humanlike).ToList();
    }

    public static HullCrew Of(CompPhobosWatchBill comp, Pawn pawn) => In(comp.blueCrew, pawn) ? HullCrew.Blue : In(comp.goldCrew, pawn) ? HullCrew.Gold : HullCrew.None;

    /// <summary>A crew names people by the body they live in; whoever is awake in another for a while is still in it.</summary>
    static bool In(List<Pawn> crew, Pawn pawn) => crew.Any(held => held != null && Persons.SettledOf(held) == Persons.Of(pawn));

    static List<Pawn> List(CompPhobosWatchBill comp, HullCrew crew) => crew == HullCrew.Gold ? comp.goldCrew : comp.blueCrew;

    /// <summary>The living people of a crew who are still the colony's, each in the body they are awake in now.</summary>
    public static List<Pawn> Members(CompPhobosWatchBill comp, HullCrew crew) =>
        List(comp, crew).Select(static held => held == null ? null : Persons.AwakeBody(held)).Where(Ours).Select(static held => held!).ToList();

    static bool Ours(Pawn? pawn) => pawn is { Dead: false, Destroyed: false, IsColonist: true };

    /// <summary>Puts someone in a crew, or in neither. Nobody is in both.</summary>
    public static void Name(CompPhobosWatchBill comp, Pawn pawn, HullCrew crew)
    {
        foreach (List<Pawn> held in new[] { comp.blueCrew, comp.goldCrew }) held.RemoveAll(one => one == null || Persons.SettledOf(one) == Persons.Of(pawn));
        if (crew != HullCrew.None && Persons.Home(pawn) is { } home) List(comp, crew).Add(home);
        if (Seen.Wants("vehicles.hull-crews.named", comp.Vehicle)) Seen.Note("vehicles.hull-crews.named", comp.Vehicle, $"{comp.blueCrew.Count} in Blue, {comp.goldCrew.Count} in Gold");
    }

    /// <summary>Everyone who can be named: aboard her, on her map, and those already in a crew wherever they are.</summary>
    public static List<Pawn> Candidates(CompPhobosWatchBill comp)
    {
        var people = new List<Pawn>(Aboard(comp.Vehicle));
        if (comp.Vehicle.Spawned) people.AddRange(comp.Vehicle.Map.mapPawns.FreeColonistsSpawned);
        people.AddRange(comp.blueCrew);
        people.AddRange(comp.goldCrew);
        return Persons.Once(people.Where(static pawn => Ours(pawn) && pawn.RaceProps.Humanlike && pawn is not VehiclePawn && Persons.Home(pawn) != null).Distinct()).OrderBy(static pawn => pawn.LabelShort).ToList();
    }

    /// <summary>Why a crew cannot be called aboard now, or null.</summary>
    public static string? CallRefusal(CompPhobosWatchBill comp, HullCrew crew)
    {
        NamedArgument name = comp.Vehicle.LabelShort.Named("VEHICLE");
        if (Members(comp, crew).Count == 0) return "PhobosHullCrews_NobodyIn".Translate(Label(crew).Named("CREW")).Resolve();
        if (!comp.Vehicle.Spawned) return "PhobosHullRooms_NotHere".Translate(name).Resolve();
        if (HullYards.AtSea(comp.Vehicle)) return "PhobosHullCrews_AtSea".Translate(name).Resolve();
        return comp.Rooms is { } rooms ? HullRooms.BoardRefusal(rooms) : "PhobosHullRooms_NoPlan".Translate(name).Resolve();
    }

    /// <summary>
    /// Calls a crew aboard: each of them here who can walk to her comes aboard, and everyone of the other crew goes ashore. Whoever is in neither
    /// crew stays where they are. Says what it did, and who is too far away or not fit to come.
    /// </summary>
    public static void Call(CompPhobosWatchBill comp, HullCrew crew)
    {
        if (CallRefusal(comp, crew) is { } why)
        {
            Messages.Message(why, comp.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        VehiclePawn vehicle = comp.Vehicle;
        List<Pawn> aboard = Aboard(vehicle), members = Members(comp, crew);
        var coming = new List<Pawn>();
        var missing = new List<Pawn>();
        foreach (Pawn pawn in members)
        {
            if (aboard.Contains(pawn)) continue;
            if (pawn.Map != vehicle.Map || pawn.Downed || pawn.InMentalState || !pawn.CanReach(vehicle, PathEndMode.Touch, Danger.Some))
            {
                missing.Add(pawn);
                continue;
            }
            Job job = JobMaker.MakeJob(HullRoomDefOf.PhobosHullRooms_Board, vehicle);
            job.playerForced = true;
            if (pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc)) coming.Add(pawn);
            else missing.Add(pawn);
        }
        comp.goingAshore.Clear();
        comp.goingAshore.AddRange(Members(comp, crew == HullCrew.Blue ? HullCrew.Gold : HullCrew.Blue).Where(aboard.Contains));
        int leaving = comp.goingAshore.Count;
        LookAshore(comp);
        string text = "PhobosHullCrews_Called".Translate(Label(crew).Named("CREW"), coming.Count.Named("COMING"), leaving.Named("LEAVING")).Resolve();
        if (missing.Count > 0) text += " " + "PhobosHullCrews_Missing".Translate(missing.Select(static pawn => pawn.LabelShort).ToCommaList(useAnd: true).Named("NAMES")).Resolve();
        Messages.Message(text, vehicle, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("vehicles.hull-crews.called", vehicle, crew.ToString()))
            Seen.Note("vehicles.hull-crews.called", vehicle, null, crew.ToString(), new[]
            {
                new KeyValuePair<string, double>("coming", coming.Count), new KeyValuePair<string, double>("leaving", leaving), new KeyValuePair<string, double>("missing", missing.Count),
            });
    }

    /// <summary>
    /// Each rare tick while a crew is going ashore: whoever is seated in her gets out, whoever is in a room walks to its way out, and a closed room
    /// with one of them in it is opened. Someone drafted, asleep or being tended is asked again later; the order ends when they are out, or when she sails or
    /// dives with some of them still aboard, which is said.
    /// </summary>
    internal static void LookAshore(CompPhobosWatchBill comp)
    {
        if (comp.goingAshore.Count == 0) return;
        HashSet<Pawn> aboard = Aboard(comp.Vehicle).ToHashSet();
        comp.goingAshore.RemoveAll(pawn => !Ours(pawn) || !aboard.Contains(pawn));
        if (comp.goingAshore.Count == 0)
        {
            Seen.Note("vehicles.hull-crews.ashore", comp.Vehicle);
            return;
        }
        bool atSea = HullYards.AtSea(comp.Vehicle);
        if (atSea || comp.Rooms is not { } rooms || !comp.Vehicle.Spawned || HullRooms.BoardRefusal(rooms) != null)
        {
            if (atSea)
                Messages.Message("PhobosHullCrews_StillAboard".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), comp.goingAshore.Select(static pawn => pawn.LabelShort).ToCommaList(useAnd: true).Named("NAMES")).Resolve(),
                    comp.Vehicle, MessageTypeDefOf.NeutralEvent, historical: false);
            comp.goingAshore.Clear();
            return;
        }
        foreach (Pawn pawn in comp.goingAshore.ToList())
        {
            if (comp.Vehicle.AllPawnsAboard.Contains(pawn))
            {
                comp.Vehicle.DisembarkPawn(pawn);
                continue;
            }
            if (!pawn.Spawned)
            {
                foreach (HullRoomSpec room in rooms.Props.rooms)
                {
                    if (HullRooms.LedgerIfAny(rooms, room.key) is not { closed: true } ledger || !ledger.Held.Contains(pawn)) continue;
                    if (HullRooms.OpenRefusal(rooms, room.key) == null) HullRooms.Open(rooms, room.key);
                    break;
                }
                continue;
            }
            if (pawn.Downed || pawn.Drafted || pawn.InMentalState || !pawn.Awake() || pawn.CurJobDef == HullDefOf.PhobosHull_ThroughHatch) continue;
            if (WayOut(rooms, pawn.Map) is not { } hatch || !pawn.CanReach(hatch, PathEndMode.Touch, Danger.Some)) continue;
            Job job = JobMaker.MakeJob(HullDefOf.PhobosHull_ThroughHatch, hatch);
            job.playerForced = true;
            pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }
    }

    /// <summary>The hatch to take from a room to get out: out of her, or toward the room people come aboard by.</summary>
    static Building_PhobosHullHatch? WayOut(CompPhobosHullRooms rooms, Map map) =>
        HullRooms.HatchTo(map, HullPlanRule.Outside) ?? (HullRooms.Boarding(rooms) is { } first ? HullRooms.HatchTo(map, first.key) : null);

    public static string Label(HullCrew crew) => (crew == HullCrew.Gold ? "PhobosHullCrews_Gold" : "PhobosHullCrews_Blue").Translate().Resolve();
}

/// <summary>Her two crews named and called (Framework 0.935.0; YD22): a row for each person with the crew they are in, and an order for each crew. Presentation only:
/// every press is one call to <see cref="HullCrews"/>.</summary>
public sealed class Window_PhobosHullCrews : KitPanel
{
    const float Line = 30f, Choice = 74f, Between = 6f;

    readonly CompPhobosWatchBill comp;
    readonly KitScroll scroll = new();

    Window_PhobosHullCrews(CompPhobosWatchBill comp) => this.comp = comp;

    protected override Vector2 WantedSize => new(520f, 600f);
    protected override string Title => "PhobosHullCrews_Title".Translate(comp.Vehicle.LabelShortCap.Named("VEHICLE")).Resolve();

    public static void Show(CompPhobosWatchBill comp) => Open(new Window_PhobosHullCrews(comp));

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (comp.Vehicle == null || comp.Vehicle.Destroyed || comp.Vehicle.Faction != Faction.OfPlayer)
        {
            Close();
            return;
        }
        body.yMin += KitText.Quiet(body, "PhobosHullCrews_How".Translate().Resolve()) + 8f;
        float half = (body.width - Between) / 2f;
        CallButton(new Rect(body.x, body.y, half, Line), HullCrew.Blue);
        CallButton(new Rect(body.x + half + Between, body.y, half, Line), HullCrew.Gold);
        body.yMin += Line + 10f;
        List<Pawn> aboard = HullCrews.Aboard(comp.Vehicle);
        Rect view = scroll.Begin(body);
        float y = 0f;
        int index = 0;
        foreach (Pawn pawn in HullCrews.Candidates(comp))
        {
            var row = new Rect(0f, y, view.width, Line);
            KitRows.Row(row, index++);
            HullCrew now = HullCrews.Of(comp, pawn);
            float choices = Choice * 2f + Between;
            string where = aboard.Contains(pawn) ? "PhobosHullCrews_Aboard".Translate().Resolve() : pawn.Map == comp.Vehicle.Map ? "" : "PhobosHullCrews_Away".Translate().Resolve();
            KitText.Cut(new Rect(row.x + 6f, y, view.width - choices - 100f, Line), pawn.LabelShortCap);
            KitText.Cut(new Rect(view.width - choices - 90f, y, 84f, Line), where, GameFont.Tiny, KitColours.Dim, TextAnchor.MiddleRight);
            Crew(new Rect(view.width - choices, y + 2f, Choice, Line - 4f), pawn, HullCrew.Blue, now);
            Crew(new Rect(view.width - Choice, y + 2f, Choice, Line - 4f), pawn, HullCrew.Gold, now);
            y += Line;
        }
        scroll.End(y);
    }

    void CallButton(Rect rect, HullCrew crew)
    {
        string label = "PhobosHullCrews_Call".Translate(HullCrews.Label(crew).Named("CREW")).Resolve();
        if (HullCrews.CallRefusal(comp, crew) is { } why)
        {
            KitRows.Unusable(rect, label, why);
            return;
        }
        TooltipHandler.TipRegion(rect, "PhobosHullCrews_CallDesc".Translate(HullCrews.Label(crew).Named("CREW")).Resolve());
        if (Widgets.ButtonText(rect, label)) HullCrews.Call(comp, crew);
    }

    /// <summary>One crew's choice for one person: lit when they are in it, and pressed again takes them out.</summary>
    void Crew(Rect rect, Pawn pawn, HullCrew crew, HullCrew now)
    {
        if (KitRows.Switch(rect, HullCrews.Label(crew), now == crew)) HullCrews.Name(comp, pawn, now == crew ? HullCrew.None : crew);
    }
}
