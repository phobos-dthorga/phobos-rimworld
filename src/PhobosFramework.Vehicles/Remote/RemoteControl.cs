using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// A vehicle's link to whatever drives it from afar, as its source reports it: whether it has one, where that station stands, and (Framework
/// 0.280.0, step 6) whether the station also has the vehicle's picture, so an operator can watch and aim its guns.
/// </summary>
public readonly record struct RemoteLink(bool Linked, IntVec3 Station, bool Picture = false)
{
    /// <summary>
    /// Why it has no link, in-world and as a whole sentence, when its source can say (Framework 0.314.0): the lost-link letter says it. A
    /// property rather than a fourth position, so a source built against an older Framework still loads.
    /// </summary>
    public string? Why { get; init; }

    /// <summary>What a gun's accuracy is multiplied by when it is aimed through this picture (Framework 0.422.0): 1 for a clear one, less for one a weak signal
    /// leaves coarse.</summary>
    public float PictureAim { get; init; } = 1f;

    /// <summary>
    /// How long a signal takes to the station and back, in seconds (Framework 0.687.0; signal delay LT3), 0 where the source cannot say. Shown with the
    /// weapons it slows; the source decides what it does, through the next two figures.
    /// </summary>
    public double RoundTripSeconds { get; init; }

    /// <summary>The pace of aiming by hand through this link (Framework 0.687.0, LT3): 1 as now, 0.5 when the delay makes it take twice as long.</summary>
    public float DelayAimPace { get; init; } = 1f;

    /// <summary>
    /// What a gun's accuracy against a moving target is multiplied by through this picture, the delay's loss and the coarse picture's together under
    /// their floor (Framework 0.687.0, LT3); null where the source gives none, which means <see cref="PictureAim"/>. A still target keeps
    /// <see cref="PictureAim"/>.
    /// </summary>
    public float? PictureAimMoving { get; init; }
}

/// <summary>
/// Whatever can drive a vehicle with nobody aboard (Framework 0.278.0; docs/development/autonomous-vehicles.md, step 3): the Radio
/// Framework's stations today, a route or a mechanitor later. This part never names the radio; a source registers itself.
/// </summary>
public interface IRemoteControlSource
{
    /// <summary>Whether this vehicle carries this source's kit and it works, so it can be driven by it.</summary>
    bool Fitted(VehiclePawn vehicle);
    /// <summary>
    /// Whether the kit is on the vehicle at all, working or not (Framework 0.284.0): a kit carried but not working (its power shed, its
    /// part shot away) is a lost link, with the lost-link letter, rather than a kit taken off. A source that cannot tell says
    /// <see cref="Fitted"/>.
    /// </summary>
    bool Carried(VehiclePawn vehicle) => Fitted(vehicle);
    /// <summary>
    /// Why the kit it carries does not work now, as a whole sentence in-world (its power, its part), or null where it cannot say (Framework
    /// 0.396.0): the disabled button and the inspect text show it, so a kit that stops never goes quiet.
    /// </summary>
    string? WhyNotWorking(VehiclePawn vehicle) => null;
    /// <summary>The vehicle's link now. Read from what the source already worked out; nothing is worked out here.</summary>
    RemoteLink LinkOf(VehiclePawn vehicle);
    /// <summary>The player asked for the vehicle to be driven, or let it go: the source works its link out again at once.</summary>
    void WantChanged(VehiclePawn vehicle);
    /// <summary>The icon of the button that asks for it, or null for ours.</summary>
    Texture2D? Icon { get; }
    /// <summary>
    /// Its name, saved with a vehicle it drives (Framework 0.281.0), so a vehicle with two kits knows which one drives it. Stable once a save
    /// holds it.
    /// </summary>
    string Key => GetType().Name;
    /// <summary>
    /// Whether it is asked for with the "Drive from a station" button and has a picture to watch through (a station: the radio), rather than
    /// buttons of its own (the route level). Remote guns answer only to such a source.
    /// </summary>
    bool StationToggle => true;
    /// <summary>Whether its setting lets it drive now.</summary>
    bool Enabled => RemoteControl.On;
    /// <summary>The start of its letters' text keys (Framework 0.282.0): a station's, a route's or a mechanitor's own words for a lost link.</summary>
    string TextPrefix => "PhobosRemote_";
}

/// <summary>The sources, and whether the setting lets any vehicle be driven from afar.</summary>
public static class RemoteControl
{
    static readonly List<IRemoteControlSource> sources = new();

    /// <summary>Adds a source, once; called from its start-up.</summary>
    public static void Register(IRemoteControlSource source)
    {
        if (!sources.Contains(source)) sources.Add(source);
    }

    /// <summary>The setting "Remote control of vehicles by radio" (on by default; the risk is moderate). Live.</summary>
    public static bool On => VehicleSystemsMod.Settings.remoteControl;

    /// <summary>The first source whose kit this vehicle carries, or null.</summary>
    public static IRemoteControlSource? SourceFor(VehiclePawn vehicle)
    {
        foreach (var source in sources) if (source.Fitted(vehicle)) return source;
        return null;
    }

    /// <summary>The source of this name, if the vehicle carries its kit (Framework 0.281.0).</summary>
    public static IRemoteControlSource? SourceFor(VehiclePawn vehicle, string key)
    {
        foreach (var source in sources) if (source.Key == key && source.Fitted(vehicle)) return source;
        return null;
    }

    /// <summary>
    /// The station-driven source whose kit is on this vehicle, working or not (Framework 0.396.0), so its button can stay and say why it
    /// cannot be pressed rather than vanish.
    /// </summary>
    public static IRemoteControlSource? CarriedStationSource(VehiclePawn vehicle) => CarriedSource(vehicle, null);

    /// <summary>Why this source's kit on the vehicle does not work, as a whole sentence; never null (Framework 0.396.0).</summary>
    public static string WhyKitDown(IRemoteControlSource source, VehiclePawn vehicle) =>
        source.WhyNotWorking(vehicle) ?? "PhobosRemote_KitDownUnknown".Translate().Resolve();

    /// <summary>The station-driven source whose kit this vehicle carries (the radio's), or null (Framework 0.281.0).</summary>
    public static IRemoteControlSource? StationSource(VehiclePawn vehicle)
    {
        foreach (var source in sources) if (source.StationToggle && source.Fitted(vehicle)) return source;
        return null;
    }

    /// <summary>
    /// The source of this name (a station's when the name is empty) whose kit is on the vehicle, working or not (Framework 0.284.0), so a
    /// vehicle whose kit fails keeps its source and acts on a lost link.
    /// </summary>
    public static IRemoteControlSource? CarriedSource(VehiclePawn vehicle, string? key)
    {
        foreach (var source in sources)
        {
            if (key.NullOrEmpty() ? !source.StationToggle : source.Key != key) continue;
            if (source.Carried(vehicle)) return source;
        }
        return null;
    }

    /// <summary>
    /// Whether the player has asked for this vehicle to be driven from a station, with the setting on: a station source asks its link for
    /// it. A vehicle on a route answers no here (Framework 0.281.0), so it asks no radio channel.
    /// </summary>
    public static bool Wanted(VehiclePawn vehicle) => vehicle.GetComp<CompPhobosRemoteControl>() is { WantedByStation: true };

    /// <summary>
    /// Whether the vehicle's own crew can drive it, as Vehicle Framework counts them (VehiclePawn.HasEnoughOperators), read without our
    /// answer to that check: every seat that drives is filled, or it needs nobody. Then remote control stands aside.
    /// </summary>
    public static bool CrewDrives(VehiclePawn vehicle)
    {
        if ((vehicle.MovementPermissions & VehiclePermissions.Autonomous) != 0) return true;
        var any = false;
        foreach (var handler in vehicle.handlers)
        {
            if ((handler.role.HandlingTypes & HandlingType.Movement) == 0) continue;
            if (!handler.RoleFulfilled) return false;
            any = true;
        }
        return any;
    }
}

/// <summary>
/// Lets a vehicle be driven from afar by whatever source carries its kit (the Radio Framework's stations): its two buttons, its
/// lost-link choice and letters. It takes no figures; a source gives it to the vehicles that carry the kit, so XML seldom names it.
/// </summary>
public class CompProperties_PhobosRemoteControl : CompProperties
{
    public CompProperties_PhobosRemoteControl() => compClass = typeof(CompPhobosRemoteControl);
}

/// <summary>
/// A vehicle that can be driven from afar (Framework 0.278.0; docs/development/autonomous-vehicles.md, step 3): the player's ask, its
/// state with its link, what it does when the link is lost (the owner's choice, per vehicle, hold by default), and the letters. Its
/// source gives it to the vehicles that carry the kit. It looks at its link on the vehicle's rare tick, every 250 ticks, and at once when
/// the player asks; Vehicle Framework's move check reads <see cref="Drives"/> through <see cref="RemoteControlOperatorsPatch"/>.
/// </summary>
public sealed class CompPhobosRemoteControl : VehicleComp
{
    bool wanted;
    /// <summary>Which source drives it (Framework 0.281.0): a source's <see cref="IRemoteControlSource.Key"/>; empty for a station's, as
    /// saves from before this knew only the radio.</summary>
    string? drivenBy;
    /// <summary>Whether that source's setting let it drive at the last look: what the move check reads. Never saved.</summary>
    bool? enabled;
    LostLinkChoice choice = LostLinkChoice.Hold;
    RemoteState state = RemoteState.Off;
    int lostSinceTick = -1;
    IntVec3 station = IntVec3.Invalid;
    IntVec3 comeBackCell = IntVec3.Invalid;
    /// <summary>Whether its station has its picture now (Framework 0.280.0). Derived from the link at each look; never saved.</summary>
    bool picture;
    /// <summary>What that picture leaves of a gun's accuracy (Framework 0.422.0). Derived with it; never saved.</summary>
    float pictureAim = 1f;
    /// <summary>The delay's figures with that picture (Framework 0.687.0, LT3). Derived with it; never saved.</summary>
    float pictureAimMoving = 1f, delayAimPace = 1f;
    double roundTrip;
    /// <summary>What decided its remote guns at the last look (RemoteGuns.Inputs), so a change re-checks them (Framework 0.280.0). Never saved.</summary>
    int? gunInputs;

    /// <summary>It asks for no tick of its own: the vehicle's rare tick reaches every comp.</summary>
    public override bool TickByRequest => true;

    /// <summary>Whether a station drives it and has its picture: an operator can watch it and aim its guns (Framework 0.280.0).</summary>
    public bool HasPicture => picture && Drives;

    /// <summary>What a gun aimed through its picture keeps of its accuracy (Framework 0.422.0): 1 with a clear picture, or with none.</summary>
    public float PictureAim => HasPicture ? pictureAim : 1f;

    /// <summary>What a gun aimed through its picture keeps of its accuracy against a moving target (Framework 0.687.0, LT3): the delay's loss too.</summary>
    public float PictureAimMoving => HasPicture ? pictureAimMoving : 1f;

    /// <summary>The pace of aiming by hand through its picture (Framework 0.687.0, LT3): 1 as now, less over a long link.</summary>
    public float DelayAimPace => HasPicture ? delayAimPace : 1f;

    /// <summary>The picture's round trip to its station, in seconds (Framework 0.687.0, LT3); 0 with no picture.</summary>
    public double RoundTripSeconds => HasPicture ? roundTrip : 0;

    /// <summary>
    /// Whether it asks its station for a picture as well as orders (Framework 0.280.0; the record's kinds table: the picture is held while
    /// the operator drives it under direct orders): asked to be driven, and drafted.
    /// </summary>
    public bool WantsPicture => WantedByStation && Vehicle.Drafted;

    /// <summary>
    /// The source that drives it, or would: the one the player asked for, if its kit is still on (Framework 0.281.0), working or not
    /// (Framework 0.284.0: a failed kit is a lost link, <see cref="KitDown"/>).
    /// </summary>
    public IRemoteControlSource? Current => RemoteControl.CarriedSource(Vehicle, drivenBy);

    /// <summary>Asked to be driven, and the kit that drives it is on the vehicle but not working: its power shed or its part shot away.</summary>
    public bool KitDown => wanted && Current is { } source && !source.Fitted(Vehicle);

    /// <summary>The player asked for it to be driven with nobody aboard, that source's setting allows it, and its own crew is not at the wheel.</summary>
    public bool Wanted => wanted && Current is { Enabled: true } && !RemoteControl.CrewDrives(Vehicle);

    /// <summary>Asked to be driven from a station (the radio), not along a route.</summary>
    public bool WantedByStation => Wanted && Current is { StationToggle: true };

    /// <summary>Asked to be driven by the source of this name.</summary>
    public bool WantedBy(string key) => wanted && drivenBy == key;

    /// <summary>Whether something drives it now: what Vehicle Framework's move check reads. Fields only, after the first look.</summary>
    public bool Drives => RemoteControlRule.Drives(state) && (enabled ??= Current is { Enabled: true });

    public RemoteState State => state;
    public LostLinkChoice Choice => choice;

    /// <summary>The "Drive from a station" button: asks the station source, or lets the vehicle go.</summary>
    public void SetWanted(bool on) => SetWanted(on, on ? RemoteControl.StationSource(Vehicle)?.Key : null);

    /// <summary>
    /// The player's ask (Framework 0.281.0: by a source's name, so the route level asks too): the sources work the link out at once, and the
    /// vehicle can be drafted straight away. Asking one source lets the other go.
    /// </summary>
    public void SetWanted(bool on, string? key)
    {
        var before = Current;
        if (wanted == on && (!on || drivenBy == key)) return;
        wanted = on;
        drivenBy = on ? key : null;
        before?.WantChanged(Vehicle);
        if (Current is { } now && now != before) now.WantChanged(Vehicle);
        Look();
    }

    public void SetChoice(LostLinkChoice to) => choice = to;

    public override void CompTickRare()
    {
        if (!Vehicle.Spawned) return;
        if (wanted || state != RemoteState.Off) Look();
        CheckGuns();
    }

    /// <summary>
    /// Re-checks its remote guns when whether they may fire has changed (Framework 0.280.0): a picture won or lost, the kit fitted or
    /// taken off, the setting changed. Vehicle Framework keeps a turret's manned state until something asks it again.
    /// </summary>
    void CheckGuns()
    {
        if (!RemoteGuns.HasAny(Vehicle)) return;
        // Since 0.285.0 a gun may be governed by its Def rather than the kit, so what is compared is what decides, not one answer.
        var now = RemoteGuns.Inputs(Vehicle);
        if (gunInputs == now) return;
        gunInputs = now;
        RemoteGuns.Recache(Vehicle);
    }

    /// <summary>Why its link went, from its source's last answer (Framework 0.314.0); derived at each look, never saved.</summary>
    string? lostWhy;

    /// <summary>Its link now, and the state that follows from it.</summary>
    void Look()
    {
        var vehicle = Vehicle;
        if (!vehicle.Spawned) return;
        var source = Current;
        enabled = source is { Enabled: true };
        var want = source != null && Wanted;
        // A kit carried but not working (Framework 0.284.0) asks nothing of its source: the vehicle holds and the player is told why.
        var kitDown = want && !source!.Fitted(vehicle);
        var link = want && !kitDown ? source!.LinkOf(vehicle) : default;
        if (!link.Linked && link.Why != null) lostWhy = link.Why;
        var hadPicture = picture;
        picture = link.Linked && link.Picture;
        pictureAim = picture ? link.PictureAim : 1f;
        pictureAimMoving = picture ? link.PictureAimMoving ?? link.PictureAim : 1f;
        delayAimPace = picture ? link.DelayAimPace : 1f;
        roundTrip = picture ? link.RoundTripSeconds : 0;
        if (picture != hadPicture && Seen.Wants("vehicles.remote-picture", vehicle, picture ? "won" : "lost"))
        {
            Seen.Note("vehicles.remote-picture", vehicle, vehicle.LabelShort, picture ? "won" : "lost");
        }
        var now = Find.TickManager.TicksGame;
        if (link.Linked)
        {
            lostSinceTick = -1;
            station = link.Station;
            lostWhy = null;
        }
        else if (!want)
        {
            lostSinceTick = -1;
        }
        else if (lostSinceTick < 0 && state is RemoteState.Linked or RemoteState.Waiting)
        {
            lostSinceTick = now;
        }
        var before = state;
        var after = RemoteControlRule.Next(before, want, link.Linked, lostSinceTick < 0 ? 0 : now - lostSinceTick,
            PhobosRemoteControlRulesDef.Current.lostLinkDelayTicks, choice, VehicleMotion.Moving(vehicle), kitDown);
        if (after == before) return;
        state = after;
        Changed(vehicle, before, after, kitDown);
    }

    void Changed(VehiclePawn vehicle, RemoteState before, RemoteState after, bool kitDown)
    {
        if (before == RemoteState.ComingBack && comeBackCell.IsValid)
        {
            VehicleAutoDrive.Halt(vehicle, comeBackCell);
            comeBackCell = IntVec3.Invalid;
        }
        if (after == RemoteState.ComingBack && !DriveBack(vehicle)) state = after = RemoteState.Holding;
        if (after == RemoteState.Linked && Seen.Wants("vehicles.remote-control", vehicle)) Seen.Note("vehicles.remote-control", vehicle, vehicle.LabelShort);
        // The kit's data radio taking its link, and losing it as the player is told (Framework 0.338.0, S167 and S168, the owner's
        // picks of 27 Nov 2026): at the vehicle, while it stands on a map. Every source drives through the kit's radio, so all share them.
        if (after == RemoteState.Linked && vehicle.Spawned)
        {
            VehicleSystemSoundDefOf.PhobosVehicleSystems_RemoteLinkLock.PlayOneShot(new TargetInfo(vehicle.Position, vehicle.Map));
            Seen.Note("vehicles.remote-link-sound", vehicle, null, "lock");
        }
        if (RemoteControlRule.TellsLost(before, after))
        {
            if (vehicle.Spawned)
            {
                VehicleSystemSoundDefOf.PhobosVehicleSystems_RemoteLinkLost.PlayOneShot(new TargetInfo(vehicle.Position, vehicle.Map));
                Seen.Note("vehicles.remote-link-sound", vehicle, null, "lost");
            }
            // Each source says it in its own words: a station, a route's leader, a mechanitor (Framework 0.282.0).
            var prefix = Current?.TextPrefix ?? "PhobosRemote_";
            // A failed kit says so, whoever's kit it is (Framework 0.284.0).
            var key = kitDown ? "PhobosRemote_LostKitDown" : prefix + after switch
            {
                RemoteState.ComingBack => "LostComeBack",
                RemoteState.CarryingOn => "LostCarryOn",
                _ => "LostHold",
            };
            // Why, in its source's words where it can say (Framework 0.314.0): the operator left the console, the leader left the map.
            var why = kitDown ? "" : lostWhy ?? (prefix + "WhyUnknown").Translate().Resolve();
            Find.LetterStack.ReceiveLetter((prefix + "LostLabel").Translate(vehicle.LabelShort.Named("VEHICLE")),
                (prefix + "LostText").Translate(vehicle.LabelShort.Named("VEHICLE"), why.Named("REASON"), key.Translate().Named("ACTION")).Resolve().Replace("  ", " "),
                LetterDefOf.NegativeEvent, vehicle);

            if (kitDown)
            {
                if (Seen.Wants("vehicles.remote-kit-down", vehicle)) Seen.Note("vehicles.remote-kit-down", vehicle, vehicle.LabelShort);
            }
            else if (Seen.Wants("vehicles.remote-lost", vehicle, after.ToString())) Seen.Note("vehicles.remote-lost", vehicle, vehicle.LabelShort, after.ToString());
            // Seen in play (Framework 0.301.0, row 497): a route's follower lost its leader, then (below) heard it again.
            if (!kitDown && drivenBy == RouteControl.SourceKey) Seen.Note("vehicles.route-leader", vehicle, null, "lost");
        }
        else if (RemoteControlRule.TellsFound(before, after))
        {
            var prefix = Current?.TextPrefix ?? "PhobosRemote_";
            Find.LetterStack.ReceiveLetter((prefix + "FoundLabel").Translate(vehicle.LabelShort.Named("VEHICLE")),
                (prefix + "FoundText").Translate(vehicle.LabelShort.Named("VEHICLE")), LetterDefOf.NeutralEvent, vehicle);
            if (Seen.Wants("vehicles.remote-found", vehicle)) Seen.Note("vehicles.remote-found", vehicle, vehicle.LabelShort);
            if (drivenBy == RouteControl.SourceKey) Seen.Note("vehicles.route-leader", vehicle, null, "back");
        }
    }

    /// <summary>Orders the drive back toward the station it last heard, to a place on a ring round it; false where there is none.</summary>
    bool DriveBack(VehiclePawn vehicle)
    {
        if (!station.IsValid || !station.InBounds(vehicle.Map)) return false;
        if (!VehicleAutoDrive.TryFindStandCell(vehicle, station, PhobosRemoteControlRulesDef.Current.comeBackRing, out var cell)) return false;
        // Asked first (Framework 0.284.0), so a vehicle that cannot go (no fuel, set-up work) holds without Vehicle Framework's refusal message.
        if (VehicleAutoDrive.CannotDrive(vehicle) != null) return false;
        if (!VehicleAutoDrive.StartEngine(vehicle, out _) || !VehicleAutoDrive.DriveTo(vehicle, cell)) return false;
        comeBackCell = cell;
        return true;
    }

    /// <summary>Off the map (a caravan, a hold) no station reaches it: it lets go, and takes up the link again once back if still asked.</summary>
    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        state = RemoteState.Off;
        lostSinceTick = -1;
        comeBackCell = IntVec3.Invalid;
        picture = false;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (var gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        var vehicle = Vehicle;
        // A vehicle whose kit has failed keeps its buttons (Framework 0.284.0), so the player can still let it go; and since 0.396.0 one
        // whose kit was not working before it was ever asked keeps its button too, greyed out with the reason, rather than showing none.
        var idle = RemoteControl.CarriedStationSource(vehicle);
        if (vehicle.Faction != Faction.OfPlayer || RemoteControl.SourceFor(vehicle) == null && Current == null && idle == null) yield break;
        // The station's button (Framework 0.281.0: only for a station source; a route has buttons of its own).
        if ((RemoteControl.StationSource(vehicle) ?? (wanted && Current is { StationToggle: true } held ? held : null)) is { Enabled: true } station)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosRemote_GizmoDrive".Translate(),
                defaultDesc = "PhobosRemote_GizmoDriveDesc".Translate(),
                icon = station.Icon ?? SystemIcons.Switch,
                isActive = () => wanted && Current is { StationToggle: true },
                toggleAction = () => SetWanted(!(wanted && Current is { StationToggle: true })),
            }.In(BarFamilyDefOf.PhobosBar_Errands, "remote.station");
        }
        else if (idle is { Enabled: true })
        {
            var off = new Command_Toggle
            {
                defaultLabel = "PhobosRemote_GizmoDrive".Translate(),
                defaultDesc = "PhobosRemote_GizmoDriveDesc".Translate(),
                icon = idle.Icon ?? SystemIcons.Switch,
                isActive = () => false,
                toggleAction = () => { },
            };
            var reason = RemoteControl.WhyKitDown(idle, vehicle);
            off.Disable("PhobosRemote_GizmoDriveKitDown".Translate(reason.Named("REASON")).Resolve());
            // Seen in play (row 903): the button stayed, greyed out with the kit's reason.
            if (Seen.Wants("vehicles.remote-why", vehicle, "kit")) Seen.Note("vehicles.remote-why", vehicle, reason, "kit");
            yield return off.In(BarFamilyDefOf.PhobosBar_Errands, "remote.station");
        }
        yield return ChoiceButton("PhobosRemote_GizmoLostDesc".Translate()).In(BarFamilyDefOf.PhobosBar_Errands, "remote.lost");
    }

    /// <summary>On the world map (Framework 0.408.0): its standing order for a lost link, which an operated convoy follows there too.</summary>
    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (var gizmo in base.CompCaravanGizmos()) yield return gizmo;
        if (Vehicle.Faction == Faction.OfPlayer && RemoteControl.On && RemoteControl.CarriedStationSource(Vehicle) != null)
            yield return ChoiceButton("PhobosRemote_GizmoLostRoadDesc".Translate(Vehicle.LabelShort.Named("VEHICLE"))).In(BarFamilyDefOf.PhobosBar_Errands, "remote.lost");
    }

    Command_Action ChoiceButton(string desc) =>
        new()
        {
            defaultLabel = ChoiceLabel(choice),
            defaultDesc = desc,
            icon = SystemIcons.For("Phobos/VehicleSystems/Remote/LostLink"),
            action = () => Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new("PhobosRemote_ChoiceHold".Translate(), () => SetChoice(LostLinkChoice.Hold)),
                new("PhobosRemote_ChoiceComeBack".Translate(), () => SetChoice(LostLinkChoice.ComeBack)),
                new("PhobosRemote_ChoiceCarryOn".Translate(), () => SetChoice(LostLinkChoice.CarryOn)),
            })),
        };

    static string ChoiceLabel(LostLinkChoice choice) => choice switch
    {
        LostLinkChoice.ComeBack => "PhobosRemote_GizmoLostComeBack".Translate(),
        LostLinkChoice.CarryOn => "PhobosRemote_GizmoLostCarryOn".Translate(),
        _ => "PhobosRemote_GizmoLostHold".Translate(),
    };

    /// <summary>
    /// Refuses a draft that Vehicle Framework would refuse anyway with its own few words ("not enough to operate"), when the player has asked
    /// a station to drive this vehicle and none does yet (Framework 0.396.0): it says which link is missing instead. Read before Vehicle
    /// Framework's own check, from fields kept at the last look; a vehicle with someone at its wheel is never refused here.
    /// </summary>
    public override AcceptanceReport CanDraft()
    {
        if (!WantedByStation || Vehicle.HasEnoughOperators) return true;
        var why = KitDown && Current is { } source ? RemoteControl.WhyKitDown(source, Vehicle)
            : lostWhy ?? "PhobosRemote_WhyUnknown".Translate().Resolve();
        // Seen in play (row 903): a draft refused with the missing link named.
        if (Seen.Wants("vehicles.remote-why", Vehicle, "draft")) Seen.Note("vehicles.remote-why", Vehicle, why, "draft");
        return new AcceptanceReport("PhobosRemote_DraftNotLinked".Translate(Vehicle.LabelShort.Named("VEHICLE"), why.Named("REASON")).Resolve());
    }

    public override string CompInspectStringExtra()
    {
        if (!wanted)
        {
            // Framework 0.396.0: a kit on the vehicle that does not work says why, though nobody has asked for it yet.
            if (Vehicle.Faction == Faction.OfPlayer && RemoteControl.StationSource(Vehicle) == null
                && RemoteControl.CarriedStationSource(Vehicle) is { Enabled: true } idle)
            {
                return "PhobosRemote_InspectKitIdle".Translate(RemoteControl.WhyKitDown(idle, Vehicle).Named("REASON")).Resolve();
            }
            return string.Empty;
        }
        // A route says its own (CompPhobosRoute, Framework 0.281.0).
        if (Current is not { Enabled: true, StationToggle: true } current) return string.Empty;
        if (KitDown) return "PhobosRemote_InspectKitDown".Translate() + "\n" + RemoteControl.WhyKitDown(current, Vehicle);
        var line = StateLine();
        // Framework 0.396.0: while no station drives it, the missing link in its source's words (no station hears it, nobody at the
        // console, channels full, jammed), the reason the lost-link letter gives.
        if (lostWhy != null && state is RemoteState.Unlinked or RemoteState.Waiting or RemoteState.Holding or RemoteState.ComingBack
            or RemoteState.CarryingOn)
        {
            line += "\n" + lostWhy;
            // Seen in play (row 903): the inspect text named the missing link.
            if (Seen.Wants("vehicles.remote-why", Vehicle, "link")) Seen.Note("vehicles.remote-why", Vehicle, lostWhy, "link");
        }
        return line;
    }

    string StateLine()
    {
        return state switch
        {
            RemoteState.Unlinked => "PhobosRemote_InspectUnlinked".Translate(),
            // Orders and picture, or orders only (Framework 0.280.0): in Plain display the record's words, never a figure.
            RemoteState.Linked => picture ? (pictureAim < 1f ? "PhobosRemote_InspectLinkedCoarse" : "PhobosRemote_InspectLinkedPicture").Translate() : "PhobosRemote_InspectLinked".Translate(),
            RemoteState.Waiting => "PhobosRemote_InspectWaiting".Translate(),
            RemoteState.Holding => "PhobosRemote_InspectHolding".Translate(),
            RemoteState.ComingBack => "PhobosRemote_InspectComingBack".Translate(),
            RemoteState.CarryingOn => "PhobosRemote_InspectCarryingOn".Translate(),
            _ => RemoteControl.CrewDrives(Vehicle) ? "PhobosRemote_InspectCrew".Translate() : string.Empty,
        };
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref wanted, "PhobosRemote_Wanted");
        Scribe_Values.Look(ref drivenBy, "PhobosRemote_DrivenBy");
        Scribe_Values.Look(ref choice, "PhobosRemote_Choice", LostLinkChoice.Hold);
        Scribe_Values.Look(ref state, "PhobosRemote_State", RemoteState.Off);
        Scribe_Values.Look(ref lostSinceTick, "PhobosRemote_LostSince", -1);
        Scribe_Values.Look(ref station, "PhobosRemote_Station", IntVec3.Invalid);
        Scribe_Values.Look(ref comeBackCell, "PhobosRemote_ComeBackCell", IntVec3.Invalid);
    }
}

/// <summary>
/// Vehicle Framework lets a vehicle be drafted and driven only when every seat that drives is filled (VehiclePawn.HasEnoughOperators, read by
/// CanDraft and CanMoveFinal, the latter on every tick a drafted vehicle has a path). Our trucks keep their driver's seat (the owner, 18 Nov
/// 2026), so a vehicle a station drives answers yes here with its seat empty. Postfix: it changes only a "no", only on the map, and reads one
/// field of our comp; nothing is worked out here.
/// </summary>
[HarmonyPatch(typeof(VehiclePawn), nameof(VehiclePawn.HasEnoughOperators), MethodType.Getter)]
public static class RemoteControlOperatorsPatch
{
    public static void Postfix(VehiclePawn __instance, ref bool __result)
    {
        if (__result) return;
        // Framework 0.310.0 and 0.329.0: an aircraft on its round or a truck on its supply run with nobody aboard, between places too.
        if (CrewlessOnTheRoad.Drives(__instance))
        {
            __result = true;
            return;
        }
        if (!__instance.Spawned) return;
        if (__instance.GetComp<CompPhobosRemoteControl>() is { Drives: true }) __result = true;
    }
}

/// <summary>
/// Whether we drive a vehicle with nobody aboard off the map (Framework 0.400.1, one place for it): an aircraft flying its round by its
/// optionally piloted kit (0.310.0), a truck on its supply run by its route kit (0.329.0), or a convoy sent on its way by an order given by
/// radio (0.407.0). Each reads a saved field or two.
/// </summary>
public static class CrewlessOnTheRoad
{
    public static bool Drives(VehiclePawn vehicle) =>
        vehicle.GetComp<CompPhobosRound>() is { FliesCrewless: true } || vehicle.GetComp<CompPhobosSupplyRun>() is { DrivesCrewless: true }
        || RoadOrders.Drives(vehicle);

    /// <summary>Whether every vehicle of this caravan is one we drive with nobody aboard, so nobody aboard need be up and well to move it.</summary>
    public static bool Convoy(Caravan caravan)
    {
        if (caravan is not VehicleCaravan convoy || convoy.VehiclesListForReading.Count == 0) return false;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
            if (!Drives(vehicle)) return false;
        return true;
    }
}

/// <summary>
/// Vehicle Framework counts a caravan as able to move with nobody up and well aboard only when its vehicles have no driver's seat at all
/// (IsAutonomousCaravan). Ours keep their seat and are driven with nobody aboard by a kit, so a crewless supply run or round stopped on the
/// world map as "Everyone is downed" (the owner's report of 1 Dec 2026, a crewless tanker leaving its colony). Postfixes on the game's two
/// caravan checks: they change only a "yes", only for a caravan whose every vehicle we drive with nobody aboard; nothing is worked out but
/// a field or two per vehicle, and only when the answer was "yes".
/// </summary>
[HarmonyPatch(typeof(Caravan), nameof(Caravan.AllOwnersDowned), MethodType.Getter)]
public static class CrewlessConvoyNotDownedPatch
{
    public static void Postfix(Caravan __instance, ref bool __result)
    {
        if (__result && CrewlessOnTheRoad.Convoy(__instance)) __result = false;
    }
}

/// <summary>The mental-break half of <see cref="CrewlessConvoyNotDownedPatch"/>: a crewless convoy has nobody aboard to break.</summary>
[HarmonyPatch(typeof(Caravan), nameof(Caravan.AllOwnersHaveMentalBreak), MethodType.Getter)]
public static class CrewlessConvoyNoBreakPatch
{
    public static void Postfix(Caravan __instance, ref bool __result)
    {
        if (__result && CrewlessOnTheRoad.Convoy(__instance)) __result = false;
    }
}
