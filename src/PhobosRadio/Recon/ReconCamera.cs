using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Kit;
using Phobos.Framework.Space;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

using Phobos.Framework.Computing;
namespace Phobos.Radio.Recon;

/// <summary>
/// One way a recon satellite senses (Radio 0.402.0; docs/development/recon-satellites.md, RS1 to RS4): its camera, or a payload fitted to the satellite
/// before launch (the owner's card of 11 Dec 2026: the other payloads as upgrades of the recon satellite). Every figure is authored, for the owner to revise.
/// </summary>
public class ReconPayloadProps
{
    public ReconSense sense = ReconSense.Heat;
    /// <summary>The upgrade that fits it; none for the camera, which every recon satellite carries.</summary>
    public PhobosBuildingUpgradeDef? upgrade;
    /// <summary>Its detail as a share of the camera's, under the track (RS2: thermal bands are coarser than seen light).</summary>
    public float share = 1f;
    /// <summary>How many tiles either side of its track it takes in.</summary>
    public float wideHalfTiles = 2f;
    /// <summary>A picture's size, in megabytes (RS5): a wide look, a close look, and the quick look sent first of either; for a signals log, the log
    /// of one place heard (<see cref="wideMegabytes"/>), with no quick look.</summary>
    public float wideMegabytes = 20f, closeMegabytes = 200f, quickMegabytes = 0.5f;
    /// <summary>How long a place is let be before it is pictured (or listened to) again, in hours.</summary>
    public float wideAgainHours = 12f;
    /// <summary>For listening: what a station's antenna on the ground gives toward a satellite overhead, in dBi (its masts look along the ground).</summary>
    public float skyGainDbi;

    public bool Pictures => ReconRule.Pictures(sense);

    /// <summary>Its name in the player's words: its upgrade's, or the camera's.</summary>
    public string Label => upgrade?.label ?? "PhobosRadioRecon_TheCamera".Translate().Resolve();
}

/// <summary>
/// A recon satellite's camera, as a part of its kind (Radio 0.398.0; docs/development/recon-satellites.md, RS1, RS5 and RS6), and since Radio 0.402.0 the
/// payloads that may be fitted beside it (RS2 to RS4): every figure is in its world object's Def, each authored, for the owner to revise.
/// </summary>
public class WorldObjectCompProperties_ReconCamera : WorldObjectCompProperties
{
    /// <summary>How many tiles either side of its track a wide look takes in.</summary>
    public float wideHalfTiles = 2f;
    /// <summary>The least sun it takes a picture in, as the game's sun glow (0 night, 1 full day).</summary>
    public float leastSunGlow = 0.3f;
    /// <summary>A picture's size, in megabytes (RS5): a wide look, a close look, and the quick look sent first of either.</summary>
    public float wideMegabytes = 20f, closeMegabytes = 200f, quickMegabytes = 0.5f;
    /// <summary>How long a place pictured is let be before a wide look is taken of it again, in hours, so one town does not fill the memory lap after lap.</summary>
    public float wideAgainHours = 12f;
    /// <summary>Radio 0.415.0 (RS24): how far off its track, in tiles either side, it can turn for a close look asked for, and how many such turns its
    /// manoeuvring fuel allows in its life. None: it never turns.</summary>
    public float turnHalfTiles;
    public int fuelTurns;
    /// <summary>The payloads that may be fitted beside the camera before launch (Radio 0.402.0, RS2 to RS4), each by its upgrade.</summary>
    public List<ReconPayloadProps> payloads = new();

    ReconPayloadProps? camera;

    /// <summary>The camera's own figures, as a payload's.</summary>
    public ReconPayloadProps Camera => camera ??= new ReconPayloadProps
    {
        sense = ReconSense.Light, share = 1f, wideHalfTiles = wideHalfTiles, wideMegabytes = wideMegabytes, closeMegabytes = closeMegabytes,
        quickMegabytes = quickMegabytes, wideAgainHours = wideAgainHours,
    };

    /// <summary>The figures of a sense: its payload's, or the camera's for the camera or one no longer in the Def.</summary>
    public ReconPayloadProps Of(ReconSense sense)
    {
        foreach (ReconPayloadProps payload in payloads)
            if (payload.sense == sense) return payload;
        return Camera;
    }

    public WorldObjectCompProperties_ReconCamera() => compClass = typeof(WorldObjectComp_ReconCamera);

    public override IEnumerable<string> ConfigErrors(WorldObjectDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (wideHalfTiles <= 0f || wideMegabytes <= 0f || closeMegabytes <= 0f || quickMegabytes <= 0f)
            yield return "a recon camera needs wideHalfTiles, wideMegabytes, closeMegabytes and quickMegabytes above 0";
        if (quickMegabytes >= wideMegabytes) yield return "a recon camera's quick look must be smaller than its wide look";
        if (!typeof(WorldObject_PhobosSatellite).IsAssignableFrom(parentDef.worldObjectClass)) yield return "a recon camera rides only on a satellite of the radio's";
        foreach (ReconPayloadProps payload in payloads)
        {
            if (payload.sense == ReconSense.Light) yield return "a recon payload cannot be another camera";
            if (payload.upgrade == null) yield return $"the {payload.sense} payload names no upgrade";
            if (payloads.Count(other => other.sense == payload.sense) > 1) yield return $"the {payload.sense} payload is listed twice";
            if (payload.share <= 0f || payload.wideHalfTiles <= 0f || payload.wideMegabytes <= 0f) yield return $"the {payload.sense} payload needs share, wideHalfTiles and wideMegabytes above 0";
            if (payload.Pictures && (payload.closeMegabytes <= 0f || payload.quickMegabytes <= 0f || payload.quickMegabytes >= payload.wideMegabytes))
                yield return $"the {payload.sense} payload needs closeMegabytes and quickMegabytes above 0, its quick look smaller than its wide look";
        }
    }
}

/// <summary>
/// A recon satellite's camera (Radio 0.398.0; RS1, RS5, RS6), and since Radio 0.402.0 the payloads fitted to it before launch (RS2 to RS4). Each look of the
/// satellite kit's base, for the stretch of track it flew since the last: each sense it carries takes a wide look of each place in its strip where the world
/// holds something worth seeing (the camera only with the sun up; heat and radar day or night), a signals receiver logs each place it hears a station at,
/// and a close look of any place the player asked for is taken by the first sense that can (the camera by day, else heat, else radar). Since Radio 0.403.0
/// the player switches each sense on or off (the owner's card of 12 Dec 2026, "The player picks which are on"); one switched off takes nothing. A picture is a file
/// held in the satellite's memory until it comes down (<see cref="ReconPictures"/>); when the memory is full, the oldest pictures nobody asked for go first.
/// <para>Cost: nothing a tick. Each look, while it works: one walk over the world's objects with a few multiplications each, shared by every sense, and a
/// picture or a log made for each place a sense crosses; a listen sums one link for each band of a station in its strip. Nothing while it is silent.</para>
/// </summary>
public partial class WorldObjectComp_ReconCamera : WorldObjectComp_PhobosSpacePart
{
    /// <summary>A picture's taking: taken, too dark for the sense, nothing worth a log, or no room aboard.</summary>
    enum Took { Taken, Dark, Nothing, NoRoom }

    List<ReconPicture> aboard = new();
    List<ReconTask> tasks = new();
    /// <summary>How it sweeps for wide looks, chosen by the player for this satellite.</summary>
    ReconSweep sweep = ReconSweep.Standard;
    /// <summary>Where it was at the last look; never saved, so its first look after a load only notes where it is.</summary>
    Vector3? last;
    /// <summary>The senses it carries: the camera, and the payloads fitted before launch. Worked out at first use; what was fitted never changes in orbit.</summary>
    List<ReconPayloadProps>? working;
    /// <summary>How many times it has turned off its track for a close look (Radio 0.415.0, RS24). Saved.</summary>
    int turns;
    /// <summary>The senses the player has switched off (Radio 0.403.0). Saved.</summary>
    List<ReconSense> off = new();
    /// <summary>The senses carried and switched on, worked out again when a switch moves. Never saved.</summary>
    List<ReconPayloadProps>? on;
    /// <summary>Whether it is sent by itself to the towns a side's orders come from, once they are heard to be busy, and once to each net new to the colony (Radio 0.611.0, 0.613.0, SI12; <see cref="ReconFollowUps"/>). Off as built. Saved.</summary>
    bool followsHeard;

    /// <summary>Whether it follows up what is heard, and can: it is not silent, and has a sense switched on that takes pictures.</summary>
    internal bool FollowsHeard => followsHeard && Looks;

    /// <summary>Whether it can be asked for a picture at all now.</summary>
    internal bool Looks => !Satellite.Silent && On.Any(static one => one.Pictures);

    public WorldObjectCompProperties_ReconCamera Props => (WorldObjectCompProperties_ReconCamera)props;
    public WorldObject_PhobosSatellite Satellite => (WorldObject_PhobosSatellite)parent;
    public IReadOnlyList<ReconPicture> Aboard => aboard;
    public IReadOnlyList<ReconTask> Tasks => tasks;
    public ReconSweep Sweep => sweep;

    /// <summary>The senses it carries, the camera first.</summary>
    public IReadOnlyList<ReconPayloadProps> Working => working ??= new[] { Props.Camera }
        .Concat(Props.payloads.Where(payload => payload.upgrade != null && Satellite.Has(payload.upgrade))).ToList();

    /// <summary>The senses it carries that are switched on, the camera first: the ones that take pictures and keep logs (Radio 0.403.0).</summary>
    public IReadOnlyList<ReconPayloadProps> On => on ??= Working.Where(one => !off.Contains(one.sense)).ToList();

    /// <summary>Whether a sense is switched on (any it does not carry reads as on, and takes nothing as it is not carried).</summary>
    public bool IsOn(ReconSense sense) => !off.Contains(sense);

    /// <summary>Switches a sense it carries on or off (Radio 0.403.0, the owner's card of 12 Dec 2026). A sense switched on again starts at the next place it passes.</summary>
    public void Switch(ReconSense sense, bool switchOn)
    {
        if (switchOn == IsOn(sense)) return;
        if (switchOn) off.Remove(sense);
        else off.Add(sense);
        on = null;
        string variant = switchOn ? "on" : "off";
        if (Seen.Wants("radio.recon-switch", null, variant)) Seen.Note("radio.recon-switch", null, Satellite.Label + ", " + sense, variant);
    }

    /// <summary>Whether it has a sense switched on that pictures in the dark.</summary>
    public bool SeesInDark => On.Any(one => one.Pictures && ReconRule.SeesInDark(one.sense));

    public double QuickBits(ReconPicture picture) => picture.sense == ReconSense.Signals || picture.Strip ? 0 : ReconRule.Bits(Props.Of(picture.sense).quickMegabytes);
    public double Bits(ReconPicture picture)
    {
        ReconPayloadProps figures = Props.Of(picture.sense);
        if (picture.Strip) return ReconRule.Bits(StripMegabytes(figures, picture.ground.Count));
        return ReconRule.Bits(picture.look == ReconLook.Close ? figures.closeMegabytes : figures.wideMegabytes);
    }
    public double MemoryBits => Satellite.Payload.MemoryBits;
    public double UsedBits => aboard.Sum(picture => Bits(picture) - picture.down);

    /// <summary>The pictures aboard as the memory's files, oldest first (Radio 0.427.0): one asked for, or partly down, is kept.</summary>
    List<StoredFile> MemoryFiles() => aboard.Select(one => new StoredFile(Bits(one) - one.down, one.tasked || one.quickDown > 0f || one.down > 0f)).ToList();

    /// <summary>How many more times its fuel lets it turn off its track (RS24).</summary>
    public int TurnsLeft => System.Math.Max(0, Props.fuelTurns - turns);

    /// <summary>How far off its track it can turn, as an angle at the planet's centre; the sweep does not change it.</summary>
    double TurnAngle => Props.turnHalfTiles * Find.WorldGrid.AverageTileSize / Find.WorldGrid.Surface.Radius;

    /// <summary>The half width of a sense's strip, as an angle at the planet's centre.</summary>
    double HalfAngle(ReconPayloadProps figures) =>
        figures.wideHalfTiles * ReconRule.SweepWidth(sweep) * Find.WorldGrid.AverageTileSize / Find.WorldGrid.Surface.Radius;

    public override void Look()
    {
        Vector3 now = Satellite.Direction;
        Vector3? from = last;
        last = now;
        if (from == null || Satellite.Silent || Satellite.Geostationary) return;
        Cross(from.Value, now);
    }

    /// <summary>The stretch of track from <paramref name="a"/> to <paramref name="b"/>: a picture or a log of each place on it worth one, by each sense.</summary>
    void Cross(Vector3 a, Vector3 b)
    {
        Vector3 normal = Vector3.Cross(a, b);
        if (normal.sqrMagnitude < 1e-12f) return;
        normal.Normalize();
        // Radio 0.403.0: only the senses switched on; with none, nothing is taken.
        IReadOnlyList<ReconPayloadProps> senses = On;
        if (senses.Count == 0) return;
        double widest = 0;
        foreach (ReconPayloadProps one in senses) widest = System.Math.Max(widest, HalfAngle(one));
        int now = Find.TickManager.TicksGame;
        // One walk over the world's objects, kept to the widest strip, for every sense.
        var places = new Dictionary<PlanetTile, (double Off, List<WorldObject> Things)>();
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (ReconPictures.KindOf(thing) == null || !thing.Tile.Valid || !WorldPlaces.OnSurface(thing.Tile)) continue;
            if (Off(Find.WorldGrid.GetTileCenter(thing.Tile).normalized, a, b, normal) is not { } off || off > widest) continue;
            if (!places.TryGetValue(thing.Tile, out var at)) places[thing.Tile] = at = (off, new List<WorldObject>());
            at.Things.Add(thing);
        }
        // RS1 to RS3: a close look of each place asked for on this stretch, things there or not, by the first sense that can take it.
        HashSet<PlanetTile>? asked = null;
        for (int i = tasks.Count - 1; i >= 0; i--)
        {
            PlanetTile tile = tasks[i].tile;
            if (Off(Find.WorldGrid.GetTileCenter(tile).normalized, a, b, normal) is not { } off) continue;
            List<WorldObject>? things = places.TryGetValue(tile, out var there) ? there.Things : null;
            bool tried = false;
            foreach (ReconPayloadProps one in senses)
            {
                double half = HalfAngle(one);
                if (!one.Pictures || off > half) continue;
                tried = true;
                Took took = Take(tile, ReconLook.Close, off / half, off, things, tasked: true, one);
                if (took == Took.Dark) continue;
                if (took == Took.Taken) tasks.RemoveAt(i);
                (asked ??= new HashSet<PlanetTile>()).Add(tile);
                break;
            }
            // Radio 0.415.0 (RS24): beyond every strip but within its reach, it turns towards the place, spending one turn's fuel, and pictures it
            // as at a strip's edge [simplification]. Only once a picture is taken is the fuel spent.
            if (tried || TurnsLeft <= 0 || off > TurnAngle) continue;
            things ??= Find.WorldObjects.ObjectsAt(tile).Where(static thing => ReconPictures.KindOf(thing) != null).ToList();
            foreach (ReconPayloadProps one in senses)
            {
                if (!one.Pictures) continue;
                Took took = Take(tile, ReconLook.Close, 1.0, off, things, tasked: true, one);
                if (took == Took.Dark) continue;
                if (took == Took.Taken)
                {
                    tasks.RemoveAt(i);
                    turns++;
                    if (TurnsLeft == 0) Messages.Message("PhobosRadioRecon_FuelOut".Translate(Satellite.Label.Named("SATELLITE")), new GlobalTargetInfo(Satellite), MessageTypeDefOf.NeutralEvent, historical: false);
                    string variant = TurnsLeft == 0 ? "last" : "turned";
                    if (Seen.Wants("radio.recon-turn", null, variant)) Seen.Note("radio.recon-turn", null, Satellite.Label + ", " + TurnsLeft + " left", variant);
                }
                (asked ??= new HashSet<PlanetTile>()).Add(tile);
                break;
            }
        }
        // Radio 0.633.0 (PR11): the ground of a region asked for, before anything nobody asked for takes the room.
        MapRegion(a, b, normal, senses);
        // A wide look (or a log) of each place in each sense's strip that sense has not had for a while.
        foreach (ReconPayloadProps one in senses)
        {
            double half = HalfAngle(one);
            int since = now - Mathf.RoundToInt((float)(one.wideAgainHours * ReconRule.SweepWait(sweep)) * GenDate.TicksPerHour);
            foreach ((PlanetTile tile, (double off, List<WorldObject> things)) in places)
            {
                if (off > half || one.Pictures && asked?.Contains(tile) == true || ReconPictures.PicturedSince(tile, since, one.sense)) continue;
                // No room is not the end: a small signals log may fit where a radar picture does not.
                Take(tile, ReconLook.Wide, off / half, off, things, tasked: false, one);
            }
        }
    }

    /// <summary>How far a point lies off the stretch of track, as an angle; null when it is not beside this stretch (the next or last covers it).</summary>
    static double? Off(Vector3 p, Vector3 a, Vector3 b, Vector3 normal)
    {
        float up = Vector3.Dot(p, normal);
        Vector3 onPlane = p - up * normal;
        if (Vector3.Dot(Vector3.Cross(a, onPlane), normal) < 0f || Vector3.Dot(Vector3.Cross(onPlane, b), normal) <= 0f) return null;
        return System.Math.Asin(Mathf.Clamp(Mathf.Abs(up), 0f, 1f));
    }

    /// <summary>Takes a picture (or a log) of a place by a sense, if it can and there is room.</summary>
    Took Take(PlanetTile tile, ReconLook look, double offTrack, double angle, List<WorldObject>? things, bool tasked, ReconPayloadProps figures)
    {
        double light = 1;
        if (figures.sense == ReconSense.Light)
        {
            float glow = GenCelestial.CelestialSunGlow(tile, Find.TickManager.TicksAbs);
            if (!ReconRule.Lit(glow, Props.leastSunGlow)) return Took.Dark;
            light = ReconRule.Light(glow, Props.leastSunGlow);
        }
        var picture = new ReconPicture
        {
            id = ReconPictures.NextId(), tile = tile, taken = Find.TickManager.TicksGame, look = look, sense = figures.sense, tasked = tasked, by = Satellite.Label,
            sharpness = figures.Pictures ? (float)ReconRule.Sharpness(figures.sense, look, offTrack, light, figures.share) : 1f,
        };
        if (things != null)
            foreach (WorldObject thing in things)
                if ((figures.Pictures ? ReconPictures.Record(thing) : ReconPictures.Listen(thing, Satellite, angle, figures.skyGainDbi, picture.calls)) is { } seen) picture.seen.Add(seen);
        // RS4: a log only where a station was heard.
        if (!figures.Pictures && picture.seen.Count == 0) return Took.Nothing;
        picture.place = ReconPictures.PlaceText(tile, picture.seen);
        // RS6: room for it, the oldest pictures nobody asked for going first; none, and it is not taken. Since Radio 0.427.0 the memory is a store
        // of the computers kit's kind (the Framework's StoreRule, CK14), and the setting may keep every picture aboard instead (Waits).
        StoreAdmit admit = StoreRule.Admit(RadioMod.Settings.reconMemoryFull, MemoryFiles(), Bits(picture), MemoryBits);
        if (!admit.In)
        {
            if (tasked) ReconPictures.NoRoom(this, picture);
            // With the setting that keeps every picture, where the other would have made room: so the test list sees the setting at work.
            if (RadioMod.Settings.reconMemoryFull == StoreFull.Waits && StoreRule.MakeRoom(MemoryFiles(), Bits(picture), MemoryBits) != null
                && Seen.Wants("radio.recon-memory-waits", null)) Seen.Note("radio.recon-memory-waits", null, Satellite.Label + ", " + picture.place);
            return Took.NoRoom;
        }
        IReadOnlyList<int> drop = admit.Drop;
        for (int i = drop.Count - 1; i >= 0; i--) aboard.RemoveAt(drop[i]);
        if (drop.Count > 0 && Seen.Wants("radio.recon-lost", null)) Seen.Note("radio.recon-lost", null, Satellite.Label, null, new[] { new KeyValuePair<string, double>("lost", drop.Count) });
        aboard.Add(picture);
        ReconPictures.Taken(this, picture);
        return Took.Taken;
    }

    /// <summary>Asks for a close look of a place on the next pass over it that can take one (RS1): by daylight, or by night with heat or radar fitted.</summary>
    public void Ask(PlanetTile tile)
    {
        if (tasks.Any(task => task.tile == tile)) return;
        tasks.Add(new ReconTask { tile = tile, asked = Find.TickManager.TicksGame });
        if (Seen.Wants("radio.recon-task", null)) Seen.Note("radio.recon-task", null, Satellite.Label + ", " + ReconPictures.PlaceText(tile, null));
    }

    public void ForgetTasks() => tasks.Clear();

    // ---- What the player asks of it, from its own buttons or the survey desk (Radio 0.632.0) ----

    /// <summary>Why it can be asked for no close look now, in the player's words; null when it can.</summary>
    public string? AskRefusal => Satellite.Dead ? "PhobosRadioRecon_AskDead".Translate().Resolve()
        : On.Any(static one => one.Pictures) ? null : "PhobosRadioRecon_AskNoSense".Translate().Resolve();

    /// <summary>Lets the player point at places for close looks: one, or several with Shift held.</summary>
    public void AskByHand() => Find.WorldTargeter.BeginTargeting(target =>
    {
        if (!target.Tile.Valid || !WorldPlaces.OnSurface(target.Tile)) return false;
        Ask(target.Tile);
        return !KeyBindingDefOf.QueueOrder.IsDownEvent;
    }, canTargetTiles: true, ReconPictures.AskIcon, closeWorldTabWhenFinished: false);

    /// <summary>How it sweeps from now on.</summary>
    public void SweepBy(ReconSweep by) => sweep = by;

    /// <summary>Switches a sense and says so.</summary>
    public void SwitchByHand(ReconSense sense, bool switchOn)
    {
        Switch(sense, switchOn);
        Messages.Message((switchOn ? "PhobosRadioRecon_SwitchedOn" : "PhobosRadioRecon_SwitchedOff")
            .Translate(Satellite.Label.Named("SATELLITE"), Props.Of(sense).Label.Named("PAYLOAD")), MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>A picture is down whole: it leaves the memory.</summary>
    internal void Sent(ReconPicture picture) => aboard.Remove(picture);

    /// <summary>Whether the memory is so full that the next picture nobody asked for pushes an older one out unseen (RS6's warning).</summary>
    /// <remarks>Radio 0.427.0: with the setting that keeps every picture aboard (Waits), it is whether the next wide look would not fit, for then no
    /// new picture is taken until room is made.</remarks>
    public bool NearlyFull => RadioMod.Settings.reconMemoryFull == StoreFull.Waits
        ? MemoryBits - UsedBits < ReconRule.Bits(Props.wideMegabytes)
        : StoreRule.NearlyFull(UsedBits, MemoryBits, ReconRule.Bits(Props.wideMegabytes), aboard.Any(one => !one.tasked && one.down <= 0f && one.quickDown <= 0f));

    /// <summary>The words for a nearly full memory, as the setting says what comes of it (Radio 0.427.0).</summary>
    public static string FullKey(string key) => RadioMod.Settings.reconMemoryFull == StoreFull.Waits ? key + "Waits" : key;

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        if (Working.Count > 1) text.Append("PhobosRadioRecon_Carries".Translate(Working.Select(one => one.Label).ToCommaList(useAnd: true).Named("PAYLOADS")).Resolve() + "\n");
        if (Working.Any(one => !IsOn(one.sense)))
            text.Append("PhobosRadioRecon_OffList".Translate(Working.Where(one => !IsOn(one.sense)).Select(one => one.Label).ToCommaList(useAnd: true).Named("PAYLOADS")).Resolve() + "\n");
        double share = MemoryBits > 0 ? UsedBits / MemoryBits : 0;
        text.Append("PhobosRadioRecon_Memory".Translate(((float)share).ToStringPercent().Named("FULL"), Phobos.Framework.Kit.DataWords.PartOf(UsedBits, MemoryBits).Named("SIZE"), aboard.Count.Named("COUNT"),
            aboard.Count(one => one.look == ReconLook.Close).Named("CLOSE")).Resolve());
        if (NearlyFull) text.Append(" " + FullKey("PhobosRadioRecon_MemoryWarn").Translate().Resolve());
        text.Append("\n" + "PhobosRadioRecon_Sweep".Translate(SweepLabel(sweep).Named("SWEEP")).Resolve());
        if (tasks.Count > 0) text.Append("\n" + "PhobosRadioRecon_Asked".Translate(tasks.Count.Named("COUNT")).Resolve());
        if (region != null) text.Append("\n" + RegionSays(null));
        // Radio 0.415.0 (RS24): its fuel for turning off its track.
        if (Props.fuelTurns > 0) text.Append("\n" + (TurnsLeft > 0 ? "PhobosRadioRecon_Fuel".Translate(TurnsLeft.Named("TURNS"), Props.turnHalfTiles.Named("TILES"))
            : "PhobosRadioRecon_FuelNone".Translate()).Resolve());
        if (aboard.Count > 0 && !Satellite.Silent && SatelliteSky.DownText(Satellite) is { Length: > 0 } down) text.Append("\n" + down);
        // Radio 0.410.0 (RS7): and what its fast downlink brings, or what a home needs to hear it.
        if (!Satellite.Silent && SatelliteSky.DownlinkText(Satellite) is { Length: > 0 } fast) text.Append("\n" + fast);
        return text.ToString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        string askDesc = "PhobosRadioRecon_AskDesc".Translate(Props.closeMegabytes.ToString("0").Named("SIZE")).Resolve();
        if (SeesInDark) askDesc += "\n\n" + "PhobosRadioRecon_AskDark".Translate().Resolve();
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioRecon_Ask".Translate(),
            defaultDesc = askDesc,
            icon = ReconPictures.AskIcon,
            action = AskByHand,
        };
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioRecon_Sweep".Translate(SweepLabel(sweep).Named("SWEEP")),
            defaultDesc = "PhobosRadioRecon_SweepDesc".Translate(),
            icon = ReconPictures.AskIcon,
            action = () => Find.WindowStack.Add(new FloatMenu(new[] { ReconSweep.Narrow, ReconSweep.Standard, ReconSweep.Broad }
                .Select(one => new FloatMenuOption(SweepText(one), () => SweepBy(one))).ToList())),
        };
        // Radio 0.403.0: a switch for each sense, when it carries more than its camera.
        if (Working.Count > 1)
        {
            foreach (ReconPayloadProps payload in Working)
            {
                ReconPayloadProps one = payload;
                yield return new Command_Toggle
                {
                    defaultLabel = "PhobosRadioRecon_Use".Translate(one.Label.Named("PAYLOAD")),
                    defaultDesc = "PhobosRadioRecon_UseDesc".Translate(one.Label.Named("PAYLOAD")),
                    icon = ReconPictures.IconOf(one.sense),
                    isActive = () => IsOn(one.sense),
                    toggleAction = () =>
                    {
                        SwitchByHand(one.sense, !IsOn(one.sense));
                    },
                };
            }
        }
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosRadioRecon_Follows".Translate(),
            defaultDesc = "PhobosRadioRecon_FollowsDesc".Translate(Traffic.PhobosTrafficRulesDef.Current.followUpsAtOnce.Named("MOST")),
            icon = UI.RadioTextures.FollowsHeard,
            isActive = () => followsHeard,
            toggleAction = () => followsHeard = !followsHeard,
        };
        if (tasks.Count > 0)
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioRecon_Forget".Translate(),
                defaultDesc = "PhobosRadioRecon_ForgetDesc".Translate(),
                icon = TexCommand.ClearPrioritizedWork,
                action = ForgetTasks,
            };
        if (region != null)
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioRecon_RegionForget".Translate(),
                defaultDesc = "PhobosRadioRecon_RegionForgetDesc".Translate(),
                icon = TexCommand.ClearPrioritizedWork,
                action = ForgetRegion,
            };
    }

    static string SweepLabel(ReconSweep one) => ("PhobosRadioRecon_Sweep" + one).Translate();

    /// <summary>A sweep as the menu offers it: its name, its strip in tiles and how long a place waits.</summary>
    string SweepText(ReconSweep one) => "PhobosRadioRecon_SweepOption".Translate(SweepLabel(one).Named("SWEEP"),
        (Props.wideHalfTiles * ReconRule.SweepWidth(one)).ToString("0.#").Named("TILES"),
        (Props.wideAgainHours * ReconRule.SweepWait(one)).ToString("0").Named("HOURS")).Resolve();

    /// <summary>The places asked for, ringed while it is selected.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        foreach (ReconTask task in tasks) KitGlobe.TileRing(task.tile, 1);
        if (region != null) KitGlobe.TileRing(region.centre, region.radius);
    }

    public override void PostExposeData()
    {
        Scribe_Collections.Look(ref aboard, "PhobosReconAboard", LookMode.Deep);
        Scribe_Collections.Look(ref tasks, "PhobosReconTasks", LookMode.Deep);
        Scribe_Values.Look(ref sweep, "PhobosReconSweep", ReconSweep.Standard);
        Scribe_Collections.Look(ref off, "PhobosReconOff", LookMode.Value);
        Scribe_Values.Look(ref turns, "PhobosReconTurns");
        Scribe_Values.Look(ref followsHeard, "PhobosReconFollowsHeard");
        if (Scribe.mode != LoadSaveMode.Saving || region != null) Scribe_Deep.Look(ref region, "PhobosReconRegion");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        aboard ??= new List<ReconPicture>();
        tasks ??= new List<ReconTask>();
        off ??= new List<ReconSense>();
        on = null;
        aboard.RemoveAll(one => one == null);
        tasks.RemoveAll(one => one == null);
    }
}
