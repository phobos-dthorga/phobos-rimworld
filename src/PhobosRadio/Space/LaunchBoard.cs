using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What one pad on launch control's board stands for: the launch point, and the mission it serves next, if any.</summary>
public sealed record LaunchBoardPad(IPhobosLaunchPoint Point, PhobosMission? Next, MissionStanding? Standing);

/// <summary>
/// Launch control's pad board (LC19 and LC20 in docs/development/launch-control.md, Radio 0.538.0): a group for each home with launch points and each boat
/// with launch tubes, a tile for each point with what it holds and takes, its lamps, its propellant and the mission it serves next. A service: it reads and
/// builds, and the window draws (<see cref="UI.Window_LaunchControl"/>).
/// <para>Cost: nothing while launch control is shut. Open, every <see cref="ReadEvery"/> ticks: each shown point's checks once (nine silos: nine reads of a
/// refuelable, a power comp, a roof check over the pad and the weather), and each mission's standing once. The boats are found again every
/// <see cref="BoatsEvery"/> ticks, once for everything that asks (<see cref="Boats"/>), since that walks the player's pawns.</para>
/// </summary>
public sealed class LaunchBoard
{
    /// <summary>How often the board is read while it is shown, in ticks: the missions' own look.</summary>
    public const int ReadEvery = WorldComponent_PhobosMissions.LookTicks;
    /// <summary>How often the boats are found again, in ticks (authored): an hour.</summary>
    const int BoatsEvery = GenDate.TicksPerHour;

    readonly List<KitBoardGroup> groups = new();
    readonly List<List<LaunchBoardPad>> pads = new();
    int readTick = -99999;
    /// <summary>The colony or boat it was last read for; null for everything.</summary>
    object? readFor;
    bool readOnce;

    static List<Thing> boats = new();
    static int boatsTick = -99999;
    static Game? boatsOf;

    /// <summary>The player's hulls with launch points, found again once an hour, or sooner with <paramref name="again"/> (as launch control opens).</summary>
    public static IReadOnlyList<Thing> Boats(bool again = false)
    {
        int now = Find.TickManager.TicksGame;
        if (again || boatsOf != Current.Game || now - boatsTick >= BoatsEvery || now < boatsTick) (boats, boatsTick, boatsOf) = (LaunchPoints.Hulls(), now, Current.Game);
        return boats;
    }

    /// <summary>The groups as the board draws them.</summary>
    public IReadOnlyList<KitBoardGroup> Groups => groups;

    /// <summary>The pad at a place on the board, or null.</summary>
    public LaunchBoardPad? At(KitBoardPlace? place) =>
        place is { } at && at.Group < pads.Count && at.Index < pads[at.Group].Count ? pads[at.Group][at.Index] : null;

    /// <summary>The place on the board of a point, or null.</summary>
    public KitBoardPlace? PlaceOf(IPhobosLaunchPoint? point)
    {
        if (point == null) return null;
        for (int g = 0; g < pads.Count; g++)
            for (int i = 0; i < pads[g].Count; i++)
                if (pads[g][i].Point.Owner == point.Owner && pads[g][i].Point.Slot == point.Slot) return new KitBoardPlace(g, i);
        return null;
    }

    /// <summary>Every pad shown, in board order.</summary>
    public IEnumerable<LaunchBoardPad> All => pads.SelectMany(static group => group);

    /// <summary>Forgets what it read, so the next <see cref="Read"/> reads again: after a button changed something.</summary>
    public void Stale() => readTick = -99999;

    /// <summary>
    /// Reads the board again where it is due: with <paramref name="only"/>, that colony's pads alone (the narrow board on its map, LC17); otherwise every
    /// home's and every boat's.
    /// </summary>
    public void Read(Map? only) => Read(only, null);

    /// <summary>The same with one boat's tubes alone, for the tab on her caravan (LC31).</summary>
    public void ReadBoat(Thing boat) => Read(null, boat);

    void Read(Map? only, Thing? hull)
    {
        int now = Find.TickManager.TicksGame;
        object? wanted = (object?)hull ?? only;
        if (readOnce && now - readTick < ReadEvery && now >= readTick && readFor == wanted) return;
        (readTick, readFor, readOnce) = (now, wanted, true);
        groups.Clear();
        pads.Clear();
        List<PhobosMission> missions = WorldComponent_PhobosMissions.Current?.Missions.OrderBy(static mission => mission.tick).ToList() ?? new List<PhobosMission>();
        var standings = new Dictionary<PhobosMission, MissionStanding>();
        foreach (PhobosMission mission in missions)
            if (mission.kind != null) standings[mission] = mission.kind.Worker.Look(mission);
        foreach (Map map in Find.Maps)
        {
            if (hull != null || !map.IsPlayerHome || only != null && map != only) continue;
            IReadOnlyList<IPhobosLaunchPoint> points = LaunchPoints.On(map);
            if (points.Count == 0) continue;
            Add(map.Parent?.LabelCap ?? "?", points.OrderBy(static point => point.PadNumber), missions, standings);
        }
        if (only == null)
            foreach (Thing boat in hull != null ? new[] { hull } : Boats())
                if (LaunchPoints.Of(boat).Any()) Add(boat.LabelShortCap, LaunchPoints.Of(boat).OrderBy(static point => point.PadNumber), missions, standings);
        if (hull == null && Seen.Wants("radio.launch-control-board") && pads.Sum(static group => group.Count) is > 0 and var count)
            Seen.Note("radio.launch-control-board", null, count + " pads in " + pads.Count + " groups", null,
                new[] { new KeyValuePair<string, double>("pads", count), new KeyValuePair<string, double>("groups", pads.Count) });
    }

    void Add(string label, IEnumerable<IPhobosLaunchPoint> points, List<PhobosMission> missions, Dictionary<PhobosMission, MissionStanding> standings)
    {
        var tiles = new List<KitPadTile>();
        var group = new List<LaunchBoardPad>();
        foreach (IPhobosLaunchPoint point in points)
        {
            // The mission it serves next: the soonest that chose this pad, or is kept to it.
            PhobosMission? next = null;
            MissionStanding? standing = null;
            foreach (PhobosMission mission in missions)
            {
                bool mine = standings.TryGetValue(mission, out MissionStanding stands) && stands.Point is { } on && on.Owner == point.Owner && on.Slot == point.Slot;
                if (!mine && !mission.IsPinned(point)) continue;
                (next, standing) = (mission, stands);
                break;
            }
            var pad = new LaunchBoardPad(point, next, standing);
            group.Add(pad);
            tiles.Add(TileOf(pad));
        }
        groups.Add(new KitBoardGroup(label, tiles));
        pads.Add(group);
    }

    /// <summary>A pad as a tile: what it holds and takes, its lamps, its propellant, and its next mission with a countdown.</summary>
    static KitPadTile TileOf(LaunchBoardPad pad)
    {
        IPhobosLaunchPoint point = pad.Point;
        long nowAbs = Find.TickManager.TicksAbs;
        PhobosMission? next = pad.Next;
        bool heldHere = next != null && next.heldSince >= 0;
        bool limitRuns = next != null && LaunchControlRule.LimitRuns(next.heldSince, (long)next.holdLimitHours * GenDate.TicksPerHour, nowAbs);
        var lamps = new List<KitLamp>();
        foreach (LaunchCheck check in point.Checks())
            lamps.Add(new KitLamp(check.Shown, (KitLampState)LaunchControlRule.Lamp(check.Passed, heldHere, limitRuns), check.Why));
        var pills = new List<KitTilePill>
        {
            new(point.Held is { } held ? SiloLines.Package(held, point.HeldParts) : "PhobosLaunchCtl_Empty".Translate().Resolve(), point.Held != null ? KitColours.Good : KitColours.Quiet),
        };
        // One tube may hold several of a load (LC24a).
        if (PatrolBoxes.BoatOf(point.Owner)?.CountIn(point.Slot) is > 1 and var inside) pills.Add(new KitTilePill("PhobosLaunchCtl_InTube".Translate(inside.Named("COUNT")).Resolve(), KitColours.Good));
        if (point.ChosenLoad is { } takes) pills.Add(new KitTilePill("PhobosLaunchCtl_Takes".Translate(takes.label.Named("KIND")).Resolve(), KitColours.Quiet));
        // A pad a mission is kept to while it holds another kind (LC5): amber, with the mismatch in words.
        string? mismatch = next != null && next.IsPinned(point) ? SiloLines.Mismatch(next) : null;
        if (mismatch != null) pills.Add(new KitTilePill("PhobosLaunchCtl_Mismatch".Translate().Resolve(), KitColours.Caution));
        var meters = new List<KitTileMeter>();
        if (point.Owner is ThingWithComps owner)
            foreach (ThingComp comp in owner.AllComps)
                if (comp is IPhobosLaunchNeeds need && meters.Count < KitPadTile.MostMeters)
                    meters.Add(new KitTileMeter("PhobosLaunchCtl_Propellant".Translate().Resolve(), need.Share, need.Ready ? KitColours.Good : KitColours.Caution, need.ShortSays()));
        // An interceptor silo serves no plan (LC23d): it says it fires by itself, and which radar it waits on.
        string? foot = null, radar = null;
        if (point is CompPhobosLaunchBay { Props.loads: LaunchLoadKind.Intercept } bay)
        {
            foot = (bay.ReadyToIntercept && MissileDefence.Waiting(bay.parent.Map) == null ? "PhobosLaunchCtl_InterceptReady" : "PhobosLaunchCtl_InterceptNotReady").Translate().Resolve();
            radar = MissileDefence.RadarOn?.Invoke(bay.parent.Map);
            pills.Add(radar != null ? new KitTilePill(radar, KitColours.Quiet) : new KitTilePill("PhobosLaunchCtl_NoRadar".Translate().Resolve(), KitColours.Caution));
            if (Seen.Wants("radio.launch-control-defence", bay.parent, radar != null ? "radar" : "none"))
                Seen.Note("radio.launch-control-defence", bay.parent, foot + " " + radar, radar != null ? "radar" : "none");
        }
        KitCountdown? countdown = null;
        if (next != null)
        {
            int toGame = Find.TickManager.TicksGame - (int)nowAbs;
            foot = SiloLines.Goes(next).CapitalizeFirst();
            countdown = next.heldSince >= 0
                ? new KitCountdown((int)(next.tick + toGame), pad.Standing?.Says, (int)(next.heldSince + toGame), (int)(next.heldSince + (long)next.holdLimitHours * GenDate.TicksPerHour + toGame))
                : new KitCountdown((int)(next.tick + toGame));
        }
        string tip = point.PadName.CapitalizeFirst() + (mismatch != null ? "\n\n" + mismatch : "") + (pad.Standing is { } stands ? "\n\n" + stands.Says : "")
            + (radar != null ? "\n\n" + "PhobosLaunchCtl_InterceptRadar".Translate(radar.Named("RADAR")).Resolve() : "");
        return new KitPadTile(point.PadName.CapitalizeFirst(), point.Held?.uiIcon ?? point.Owner.def.uiIcon, lamps, meters, pills, foot ?? "PhobosLaunchCtl_NoMission".Translate().Resolve(), tip)
        {
            Countdown = countdown,
        };
    }
}
