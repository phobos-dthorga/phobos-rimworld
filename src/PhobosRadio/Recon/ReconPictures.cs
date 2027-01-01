using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Computing;
using Phobos.Framework.Skies;
using Phobos.Framework.TopUp;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// The colony's recon pictures (Radio 0.398.0; docs/development/recon-satellites.md, RS5 to RS9, RS11 and RS12): what the world holds at a place when
/// a picture is taken, the pictures coming down from each recon satellite over a pass at the link's real speed (their quick looks first), those at
/// home waiting to be read by eye at a research bench, and the dated marks the readings leave on the world map. A town seen in a picture counts as
/// heard of for the living economy, from the picture's date. Since Radio 0.402.0 the payloads fitted before launch (RS2 to RS4) add heat and radar pictures
/// and signals logs, each read the same way, and each place keeps a mark for each sense.
/// <para>What is saved: the pictures at home, the marks and the next picture's number; those aboard are saved with their satellite's camera. Never a
/// roll: what a picture shows is what the world held, and what a reader finds follows from its sharpness alone (<see cref="ReconRule"/>).</para>
/// <para>Cost: with no recon satellite up, a flag read every 250 ticks. With one, every 250 ticks a walk over the world's objects for the cameras, and,
/// only with pictures aboard and over a home, what any data from a satellite costs (<see cref="SatelliteSky.SendDown"/>). Marks are drawn only while the
/// world map is shown.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class ReconPictures
{
    /// <summary>How long a mark shows at full strength, and when it is forgotten, in days [authored].</summary>
    public const float FreshDays = 2f, ForgetDays = 60f;
    /// <summary>A town's hardship from which a picture shows hard times [authored]: the economy's 1 is ordinary.</summary>
    public const float HardTimes = 1.15f;

    public static readonly Texture2D AskIcon = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/Satellites/SatelliteRecon");
    static readonly Texture2D HeatIcon = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/Satellites/SatelliteReconHeat");
    static readonly Texture2D RadarIcon = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/Satellites/SatelliteReconRadar");
    static readonly Texture2D SignalsIcon = ContentFinder<Texture2D>.Get("Phobos/Radio/Things/Satellites/SatelliteReconSignals");

    /// <summary>A sense's button picture (Radio 0.403.0): the satellite as it looks with that payload fitted, the camera's for the camera.</summary>
    public static Texture2D IconOf(ReconSense sense) => sense switch
    {
        ReconSense.Heat => HeatIcon,
        ReconSense.Radar => RadarIcon,
        ReconSense.Signals => SignalsIcon,
        _ => AskIcon,
    };

    static List<ReconPicture> waiting = new();
    static List<ReconMark> marks = new();
    static int nextId = 1;
    static bool flying;
    /// <summary>The marks by place, newest first, made again only when the marks change (Radio 0.402.0): the map draws one patch a place.</summary>
    static Dictionary<PlanetTile, List<ReconMark>>? byTile;

    public static IReadOnlyList<ReconPicture> Waiting => waiting;
    public static IReadOnlyList<ReconMark> Marks => marks;

    /// <summary>Every place with a mark, and its marks, newest first (one a sense).</summary>
    public static IReadOnlyDictionary<PlanetTile, List<ReconMark>> MarksByTile
    {
        get
        {
            if (byTile != null) return byTile;
            byTile = new Dictionary<PlanetTile, List<ReconMark>>();
            foreach (ReconMark mark in marks)
            {
                if (!byTile.TryGetValue(mark.tile, out List<ReconMark>? at)) byTile[mark.tile] = at = new List<ReconMark>();
                at.Add(mark);
            }
            foreach (List<ReconMark> at in byTile.Values) at.Sort((x, y) => y.taken.CompareTo(x.taken));
            return byTile;
        }
    }

    /// <summary>Every recon satellite's camera, working or not.</summary>
    public static IEnumerable<WorldObjectComp_ReconCamera> Cameras()
    {
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
            if (satellite.GetComponent<WorldObjectComp_ReconCamera>() is { } camera) yield return camera;
    }

    internal static int NextId() => nextId++;

    public static void Clear()
    {
        (waiting, marks, nextId, flying, byTile) = (new List<ReconPicture>(), new List<ReconMark>(), 1, false, null);
        ReconTracks.Clear();
        ReconNews.Clear();
        AircraftPictures.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref waiting, "PhobosReconWaiting", LookMode.Deep);
        Scribe_Collections.Look(ref marks, "PhobosReconMarks", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosReconNextId", 1);
        ReconTracks.ExposeData();
        AircraftPictures.ExposeData();
        if (Scribe.mode is not (LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit)) return;
        waiting ??= new List<ReconPicture>();
        marks ??= new List<ReconMark>();
        waiting.RemoveAll(one => one == null);
        marks.RemoveAll(one => one == null);
        byTile = null;
        // A save may hold a camera up: the first look finds it.
        flying = true;
    }

    // ---- What a picture shows ----

    /// <summary>What a world object would be in a picture, or null for nothing a camera reports (the player's own homes, things in orbit, marks).</summary>
    public static ReconSeenKind? KindOf(WorldObject thing) => thing switch
    {
        Settlement { Faction.IsPlayer: true } => null,
        Settlement => ReconSeenKind.Town,
        DestroyedSettlement => ReconSeenKind.Ruin,
        WorldObject_PhobosCrashSite => ReconSeenKind.Wreck,
        WorldObject_PhobosRoadFight or WorldObject_PhobosRoadAmbush or WorldObject_PhobosColumnFight => ReconSeenKind.Fight,
        Site => ReconSeenKind.Camp,
        Caravan or WorldObject_PhobosRoadTraveller or WorldObject_PhobosPassage => ReconSeenKind.Convoy,
        _ => null,
    };

    /// <summary>What the world holds in a world object now, as a picture keeps it: never a roll, never people.</summary>
    internal static ReconSeen? Record(WorldObject thing)
    {
        if (KindOf(thing) is not { } kind) return null;
        var seen = new ReconSeen { kind = kind, label = thing.LabelCap, faction = thing.Faction?.Name ?? "", metal = Metal(thing) };
        if (kind == ReconSeenKind.Convoy) (seen.thing, seen.at) = (thing.ID, thing.Tile);
        if (thing is Settlement town)
        {
            seen.town = town;
            seen.besieged = LivingEconomy.Besieged(town);
            seen.hardship = LivingEconomy.Hardship(town) >= HardTimes;
        }
        return seen;
    }

    /// <summary>Whether a thing on the move is made of metal to a radar (RS3): a ship, a boat voyage, a road party with a vehicle riding along, or a caravan
    /// with a vehicle in it. Read from what it is, never a roll.</summary>
    static bool Metal(WorldObject thing) => thing switch
    {
        WorldObject_PhobosShip or WorldObject_PhobosPassage => true,
        WorldObject_PhobosRoadTraveller traveller => traveller.vehicle != null,
        Caravan caravan => caravan.PawnsListForReading.Any(pawn => TopUps.IsVehicle(pawn)),
        _ => false,
    };

    /// <summary>
    /// What a signals receiver hears of a world object from orbit (Radio 0.402.0, RS4), as a log keeps it: the bands its radio sends on that reach the
    /// satellite above the weakest it logs, and how strongly the best of them came. A town's radio is its own set (<see cref="SettlementRadios.EndOf"/>);
    /// a camp's or a party's on the move is the set its faction's raiders carry. Its power and frequency go through free space to the satellite, its antenna
    /// giving <paramref name="skyGainDbi"/> toward it [authored]. HF is not heard [simplification: from orbit most of it turns back off the sky]. Null when nothing is heard, never a
    /// roll; never the player's own.
    /// <para>Since Radio 0.609.0 (docs/development/signals-intelligence-files.md, SI3) a camp, a party, a ship and raiders on the road are heard only where they sent something while the satellite had
    /// them in view, by the ledger of traffic, on the bands they sent it on. A town is still heard on any pass, as its station keeps a carrier on its call channel for whoever is on the road
    /// [simplification]. What anybody did send in the pass is taken down too (<paramref name="calls"/>), and becomes the home's own as the log comes down.</para>
    /// </summary>
    internal static ReconSeen? Listen(WorldObject thing, WorldObject_PhobosSatellite satellite, double angle, float skyGainDbi, List<Traffic.HeardCall> calls)
    {
        if (KindOf(thing) == null || thing.Faction is not { IsPlayer: false } faction) return null;
        RadioEndpoint? end = thing is Settlement town ? SettlementRadios.EndOf(town)?.End
            : SettlementRadios.KitOf(faction.def) is { radio: { } set } ? SettlementRadios.EndFor(set) : null;
        if (end == null) return null;
        double radius = RadioRulesDef.Current.orbitPlanetRadiusMetres, height = satellite.HeightMetres;
        if (!ReconRule.InView(radius, height, angle)) return null;
        double metres = ReconRule.SlantMetres(radius, height, angle), best = double.NegativeInfinity;
        var on = new List<string>();
        var sentOn = new HashSet<BandDef>();
        int before = calls.Count;
        foreach (Traffic.TrafficMessage message in Traffic.Ears.InPass())
        {
            if (message.Sender.Number != thing.ID || message.Band.path == BandPath.Hf
                || message.Sender.Sort is not (TrafficEnd.Town or TrafficEnd.Camp or TrafficEnd.Party or TrafficEnd.Ship or TrafficEnd.Column)) continue;
            double heard = ReconRule.HeardDbm(message.From.End.TransmitPowerWatts, skyGainDbi, message.Band.centreMHz, metres);
            if (ReconRule.Heard(heard) == null) continue;
            sentOn.Add(message.Band);
            Traffic.HeardCall call = Traffic.Intercepts.Take(message, heard - ReconRule.ListenDbm, satellite.Label, PlanetTile.Invalid, listened: false);
            // Radio 0.611.0 (SI9): it takes no bearing, but one pass says roughly where from.
            (call.near, call.within) = (Roughly(thing.Tile, message), Traffic.PhobosTrafficRulesDef.Current.satellitePlacesTiles);
            calls.Add(call);
        }
        if (calls.Count > before && Seen.Wants("radio.recon-calls", null))
            Seen.Note("radio.recon-calls", null, satellite.Label + " heard " + thing.LabelCap, null, new[] { new KeyValuePair<string, double>("calls", calls.Count - before) });
        foreach (BandDef band in thing is Settlement ? (IEnumerable<BandDef>)end.Bands : sentOn)
        {
            if (band.path == BandPath.Hf) continue;
            double dbm = ReconRule.HeardDbm(end.TransmitPowerWatts, skyGainDbi, band.centreMHz, metres);
            if (ReconRule.Heard(dbm) == null) continue;
            on.Add(band.ShortLabel);
            best = System.Math.Max(best, dbm);
        }
        if (on.Count == 0 || Record(thing) is not { } seen) return null;
        seen.heardOn = on.ToCommaList(useAnd: true);
        seen.heard = ReconRule.Heard(best) ?? ReconHeard.Faint;
        if (Seen.Wants("radio.recon-heard", null, seen.heard.ToString()))
            Seen.Note("radio.recon-heard", null, satellite.Label + " heard " + seen.label + " on " + seen.heardOn, seen.heard.ToString(),
                new[] { new KeyValuePair<string, double>("dbm", best), new KeyValuePair<string, double>("km", metres / 1000.0) });
        return seen;
    }

    /// <summary>A tile as near the sender as one pass places it, the same however often it is asked: never the true one kept as if it were read off.</summary>
    static PlanetTile Roughly(PlanetTile from, Traffic.TrafficMessage message)
    {
        float within = Traffic.PhobosTrafficRulesDef.Current.satellitePlacesTiles;
        double way = 360.0 * TrafficRule.Share((uint)message.Tick, (uint)message.Sender.Number),
            far = within * TrafficRule.Share((uint)message.Sender.Number, (uint)message.Tick) / System.Math.Max(1f, WorldPlaces.TilesOfAngle(1f));
        var finder = new Phobos.Framework.Kit.KitNearestTile(from.Layer);
        return finder.Reach(PlacingRule.Along(Phobos.Framework.Kit.KitNearestTile.AtOf(from), way, far)) ? new PlanetTile(finder.Tile, from.Layer) : from;
    }

    /// <summary>A place in words: the town or ruin there, else the ground.</summary>
    internal static string PlaceText(PlanetTile tile, List<ReconSeen>? seen)
    {
        if (seen?.FirstOrDefault(one => one.kind is ReconSeenKind.Town or ReconSeenKind.Ruin) is { } named) return named.label;
        return "PhobosRadioRecon_Ground".Translate(Find.WorldGrid[tile].PrimaryBiome.label.Named("GROUND")).Resolve();
    }

    /// <summary>Whether a place has a picture by this sense taken since then: aboard any recon satellite, at home, or behind its mark.</summary>
    internal static bool PicturedSince(PlanetTile tile, int since, ReconSense sense)
    {
        foreach (ReconMark mark in marks)
            if (mark.tile == tile && mark.sense == sense && mark.taken >= since) return true;
        foreach (ReconPicture picture in waiting)
            if (!picture.Strip && picture.tile == tile && picture.sense == sense && picture.taken >= since) return true;
        foreach (WorldObjectComp_ReconCamera camera in Cameras())
            foreach (ReconPicture picture in camera.Aboard)
                if (!picture.Strip && picture.tile == tile && picture.sense == sense && picture.taken >= since) return true;
        return AircraftPictures.PicturedSince(tile, since, sense);
    }

    /// <summary>A camera has something aboard: the looks go on until all of it is down.</summary>
    internal static void Flying() => flying = true;

    /// <summary>A camera took a picture: noted for the tests.</summary>
    internal static void Taken(WorldObjectComp_ReconCamera camera, ReconPicture picture)
    {
        flying = true;
        if (Seen.Wants("radio.recon-picture", null, Variant(picture.sense, picture.look.ToString())))
            Seen.Note("radio.recon-picture", null, camera.Satellite.Label + ", " + picture.place, Variant(picture.sense, picture.look.ToString()),
                new[] { new KeyValuePair<string, double>("sharpness", picture.sharpness), new KeyValuePair<string, double>("things", picture.seen.Count) });
    }

    /// <summary>A note's case for a picture: the camera's as before (Wide, Close, quick), another sense's with its name first (Heat Wide).</summary>
    static string Variant(ReconSense sense, string look) => sense == ReconSense.Light ? look : sense + " " + look;

    /// <summary>A close look asked for could not be taken: the memory is full of pictures asked for, or on their way. A message says so.</summary>
    internal static void NoRoom(WorldObjectComp_ReconCamera camera, ReconPicture picture) =>
        Messages.Message("PhobosRadioRecon_NoRoom".Translate(camera.Satellite.Label.Named("CALL"), picture.place.Named("PLACE")).Resolve(),
            new GlobalTargetInfo(camera.Satellite), MessageTypeDefOf.NegativeEvent, historical: false);

    // ---- Coming down (RS7) ----

    /// <summary>Every recon satellite sends what it has down where it can. Called each 250 ticks, after the mail's and the telescopes' looks.</summary>
    public static void Look()
    {
        if (!flying)
        {
            // Radio 0.569.0: an aircraft's pictures leave marks too, with no satellite up.
            Forget();
            return;
        }
        bool any = false;
        foreach (WorldObjectComp_ReconCamera camera in Cameras())
        {
            any = true;
            if (camera.Satellite.Silent || camera.Aboard.Count == 0) continue;
            DataChannels.BeginLook();
            SendDown(camera);
        }
        if (!any) flying = false;
        Forget();
        ReconTracks.Forget();
        ReconAlert.Settle();
    }

    static void SendDown(WorldObjectComp_ReconCamera camera) =>
        SatelliteSky.SendDown(camera.Satellite, () => Wanted(camera), () => "PhobosRadioRecon_Crossing".Translate(camera.Satellite.Label.Named("CALL")).Resolve(),
            (map, bits) =>
            {
                Receive(camera, map, bits);
                return camera.Aboard.Count > 0;
            });

    static double Wanted(WorldObjectComp_ReconCamera camera)
    {
        double wanted = 0;
        foreach (ReconPicture picture in camera.Aboard) wanted += camera.Bits(picture) - picture.down;
        return wanted;
    }

    /// <summary>
    /// What came down at a home: every quick look first, oldest first, each a copy at home as soon as it is whole; then the pictures themselves, those
    /// asked for first, then the oldest. A whole picture leaves the memory and takes its quick look's place at home. A signals log has no quick look.
    /// </summary>
    static void Receive(WorldObjectComp_ReconCamera camera, Map map, double bits)
    {
        foreach (ReconPicture picture in camera.Aboard)
        {
            if (bits <= 0) return;
            double quickBits = camera.QuickBits(picture);
            if (quickBits <= 0 || picture.quickDown >= quickBits - 1) continue;
            double takes = System.Math.Min(bits, quickBits - picture.quickDown);
            picture.quickDown += (float)takes;
            picture.down += (float)takes;
            bits -= takes;
            if (picture.quickDown >= quickBits - 1) Home(picture.QuickCopy(map.Parent));
        }
        foreach (ReconPicture picture in camera.Aboard.OrderByDescending(one => one.tasked).ThenBy(one => one.taken).ToList())
        {
            if (bits <= 0) return;
            double whole = camera.Bits(picture), takes = System.Math.Min(bits, whole - picture.down);
            picture.down += (float)takes;
            bits -= takes;
            if (picture.down < whole - 1) continue;
            camera.Sent(picture);
            picture.home = map.Parent;
            picture.quick = false;
            waiting.RemoveAll(one => one.id == picture.id && one.quick);
            Home(picture);
        }
    }

    /// <summary>A picture has come to the home it names, from a satellite or (Radio 0.569.0) in an aircraft; whether it is there to be read.</summary>
    internal static bool Home(ReconPicture picture)
    {
        // A quick look of a picture whose mark is already as new is not worth a reader's time.
        if (picture.quick && marks.Any(mark => mark.tile == picture.tile && mark.taken >= picture.taken)) return false;
        // Radio 0.427.0 (computers kit, CK14): a file of its home's, which a full store may lose, as its setting says.
        if (!Phobos.Framework.Computing.DataFiles.Arrive(picture.home?.Map, picture)) return false;
        waiting.Add(picture);
        // Radio 0.609.0: the calls a signals log caught are the home's now, each in the log of its own net and day.
        if (picture.calls.Count > 0 && !picture.quick && picture.home is { } kept)
        {
            Traffic.Intercepts.Unload(picture.calls, kept);
            picture.calls.Clear();
        }
        // An aircraft says what it brought in one message, and notes it apart.
        if (picture.fromAircraft) return true;
        if (Seen.Wants("radio.recon-home", null, picture.quick ? "quick" : picture.look.ToString()))
            Seen.Note("radio.recon-home", null, picture.by + " to " + picture.home?.Label + ", " + picture.place, picture.quick ? "quick" : picture.look.ToString());
        // A strip of a region is one of many: no letter each.
        if (!picture.quick && picture.tasked && !picture.Strip)
            Find.LetterStack.ReceiveLetter("PhobosRadioRecon_TaskedHomeLabel".Translate(picture.place.Named("PLACE")),
                "PhobosRadioRecon_TaskedHome".Translate(picture.place.Named("PLACE"), picture.by.Named("CALL"), (picture.home?.Label ?? "").Named("HOME"),
                    (Find.TickManager.TicksGame - picture.taken).ToStringTicksToPeriod().Named("AGO")).Resolve(),
                LetterDefOf.PositiveEvent, new GlobalTargetInfo(picture.tile));
        return true;
    }

    /// <summary>Loses a picture at home unread, to make room on a full store (Radio 0.427.0); whether it was there.</summary>
    internal static bool Lose(ReconPicture picture) => waiting.Remove(picture);

    // ---- Read by eye (RS9) ----

    /// <summary>A picture at this home that nobody is reading, or null: whole pictures first, then quick looks, oldest first in each.</summary>
    public static ReconPicture? Next(Map home) => Next(home, onStoreOnly: false);

    /// <summary>The same, of those on the home's store only (Radio 0.427.0): for a computer on the store's network.</summary>
    public static ReconPicture? Next(Map home, bool onStoreOnly)
    {
        ReconPicture? best = null;
        // By index, not foreach: asking the store whether a file is on it can find a failed disk and lose files from this list mid-look.
        for (int i = 0; i < waiting.Count; i++)
        {
            ReconPicture picture = waiting[i];
            if (picture.home?.Map != home || onStoreOnly && !Phobos.Framework.Computing.DataFiles.OnStore(home, picture) || BeingRead(picture, home)) continue;
            if (best == null || best.quick && !picture.quick || best.quick == picture.quick && picture.taken < best.taken) best = picture;
        }
        return best;
    }

    /// <summary>The number a job carries for a picture at home: its own, and whether it is the quick look.</summary>
    public static int JobKey(ReconPicture picture) => picture.id * 2 + (picture.quick ? 1 : 0);

    public static ReconPicture? ByKey(int key)
    {
        foreach (ReconPicture picture in waiting)
            if (JobKey(picture) == key) return picture;
        return null;
    }

    static bool BeingRead(ReconPicture picture, Map home)
    {
        int key = JobKey(picture);
        foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
            if (pawn.CurJobDef == ReconDefOf.PhobosRadio_ReadReconPicture && pawn.CurJob.count == key) return true;
        return false;
    }

    /// <summary>Whether anybody at this home is reading a picture by eye now (Radio 0.591.0): what they find goes in the same report.</summary>
    internal static bool BeingRead(Map home)
    {
        foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
            if (pawn.CurJobDef == ReconDefOf.PhobosRadio_ReadReconPicture) return true;
        return false;
    }

    /// <summary>
    /// Somebody has read a picture by eye: what the eye finds at its sharpness becomes the place's mark for that sense, dated by the picture, unless a newer
    /// picture's mark by the same sense is there; a town found (or heard on the air, from a signals log) counts as heard of from the picture's date (RS12);
    /// a line goes in the radio log. What is new there is told with the home's next recon report (Radio 0.591.0; <see cref="ReconNews"/>).
    /// </summary>
    public static void Read(ReconPicture picture, Pawn reader) => ReadAs(picture, reader.LabelShort, reader, ReconRule.ByEye, machine: false);

    /// <summary>
    /// A computer has worked a picture up (Radio 0.436.0; RS10, the owner's card of 13 Dec 2026, "Reads it, finds more"): read as by eye, but finding what a
    /// reader needing three quarters of the eye's finds (<see cref="ReconRule.ByMachine"/>). Whether it was still there to be read. What it found is not told here:
    /// what is new waits for the home's next recon report (Radio 0.591.0; <see cref="ReconNews"/>).
    /// <para>The far-future research (Radio 0.437.0; the owner's card of 13 Dec 2026, "All four"): after <b>Neural picture analysis</b> it needs half
    /// the eye's (<see cref="ReconRule.ByNeural"/>) and lists its finds by threat; after <b>Picture fusion</b> it joins the other pictures of the place
    /// on the store by other senses, taken within six hours, into one reading, each of them read with it.</para>
    /// <para>On a computer with a mind fitted (Radio 0.441.0: the persona core analyst), it needs a quarter of the eye's (<see cref="ReconRule.ByMind"/>) and
    /// lists its finds by threat, whatever is researched; the kit runs it ten times as fast, as a job a mind helps.</para>
    /// </summary>
    public static bool WorkUp(ReconPicture picture, Thing computer)
    {
        bool mind = computer.TryGetComp<Phobos.Framework.Computing.CompPhobosComputerJobs>() is { Sums.HasMind: true };
        bool neural = mind || ReconDefOf.PhobosRadio_NeuralPictureAnalysis.IsFinished;
        double needs = mind ? ReconRule.ByMind : neural ? ReconRule.ByNeural : ReconRule.ByMachine;
        List<ReconPicture> with = ReconDefOf.PhobosRadio_PictureFusion.IsFinished ? JoinedWith(picture) : new List<ReconPicture>();
        if (!ReadAs(picture, computer.LabelShort, computer, needs, machine: true, with, neural)) return false;
        if (neural && !mind && Seen.Wants("radio.recon-workup-neural", computer)) Seen.Note("radio.recon-workup-neural", computer, picture.place);
        if (mind && Seen.Wants("radio.recon-workup-mind", computer)) Seen.Note("radio.recon-workup-mind", computer, picture.place);
        // Radio 0.448.0: after Track prediction, each thing on the move it found with an older sighting is followed.
        if (ReconDefOf.PhobosRadio_TrackPrediction.IsFinished) ReconTracks.Predict(picture, computer);
        if (with.Count == 0) return true;
        foreach (ReconPicture other in with)
            ReadAs(other, computer.LabelShort, computer, needs, machine: true, with.Where(one => one != other).Prepend(picture).ToList(), neural);
        string senses = string.Join(" ", with.Select(one => one.sense.ToString()).Prepend(picture.sense.ToString()).OrderBy(one => one));
        if (Seen.Wants("radio.recon-fused", computer, senses)) Seen.Note("radio.recon-fused", computer, picture.place, senses);
        return true;
    }

    /// <summary>The pictures Picture fusion joins with this one: of the same place, on the same home's store, by each other sense, the nearest in time within
    /// <see cref="ReconRule.FusionWindowHours"/>. Since Radio 0.611.0 (SI12) a signals log is one of them: who was heard sending there helps to find them in a picture.</summary>
    static List<ReconPicture> JoinedWith(ReconPicture picture)
    {
        var with = new List<ReconPicture>();
        if (picture.sense == ReconSense.Signals || picture.Strip || picture.home?.Map is not { } map) return with;
        int window = (int)(ReconRule.FusionWindowHours * GenDate.TicksPerHour);
        foreach (IGrouping<ReconSense, ReconPicture> bySense in waiting
                     .Where(one => one != picture && !one.Strip && one.tile == picture.tile && one.sense != picture.sense && one.home?.Map == map
                                   && Math.Abs(one.taken - picture.taken) <= window && DataFiles.OnStore(map, one))
                     .GroupBy(one => one.sense))
            with.Add(bySense.OrderBy(one => Math.Abs(one.taken - picture.taken)).First());
        return with;
    }

    /// <summary>How plainly a thing shows: in its own picture, plus, joined by Picture fusion, in each picture with it that shows a thing of the same
    /// kind and name, and in a signals log that heard it.</summary>
    static double Shown(ReconSeen seen, ReconPicture picture, IReadOnlyList<ReconPicture>? with)
    {
        var looks = new List<(double, double)> { (ReconRule.Plainness(seen.kind, picture.sense, seen.metal), picture.ReadSharpness) };
        if (with != null)
            foreach (ReconPicture other in with)
                if (other.seen.FirstOrDefault(one => one.kind == seen.kind && one.label == seen.label) is { } same)
                    looks.Add(other.sense == ReconSense.Signals ? (Traffic.PhobosTrafficRulesDef.Current.heardPlainness, 1.0)
                        : (ReconRule.Plainness(same.kind, other.sense, same.metal), other.ReadSharpness));
        return ReconRule.Fused(looks);
    }

    internal static bool Hostile(ReconSeen seen) => Hostile(seen.faction);

    /// <summary>Whether a faction, by the name a picture gives it, is hostile to the colony now.</summary>
    internal static bool Hostile(string name) =>
        name.Length > 0 && Find.FactionManager.AllFactionsListForReading.FirstOrDefault(one => one.Name == name) is { } faction && faction.HostileTo(Faction.OfPlayer);

    static bool ReadAs(ReconPicture picture, string reader, Thing by, double needs, bool machine, IReadOnlyList<ReconPicture>? with = null, bool byThreat = false)
    {
        if (!waiting.Remove(picture)) return false;
        if (picture.Strip)
        {
            ReadGround(picture, reader, by, machine);
            return true;
        }
        double sharp = picture.ReadSharpness;
        var lines = new List<string>();
        var things = new List<ReconThing>();
        ReconSeenKind? first = null;
        foreach (ReconSeen seen in picture.seen.OrderBy(one => byThreat ? ReconRule.Threat(one.kind, Hostile(one)) : 0).ThenBy(one => one.kind))
        {
            // A signals log lists what it heard: every line of it is found.
            if (picture.sense != ReconSense.Signals && Shown(seen, picture, with) < needs) continue;
            first ??= seen.kind;
            lines.Add(Line(seen, sharp, picture.sense, needs));
            things.Add(Found(seen, sharp, picture.sense, needs));
            if (seen.kind == ReconSeenKind.Town && seen.town is { Destroyed: false } town)
            {
                LivingEconomy.SeenAt(town, picture.taken);
                // Radio 0.492.0 (FA32): a town gathering for an attack when the picture was taken shows it.
                if (PlanSigns.Pictured(town, picture.taken) is { } gathering) lines[lines.Count - 1] += gathering;
            }
            // Radio 0.448.0: a thing on the move found is a sighting, by eye or by a computer, for track prediction.
            ReconTracks.Saw(seen, picture.taken);
        }
        ReconMark? mark = marks.FirstOrDefault(one => one.tile == picture.tile && one.sense == picture.sense);
        string changed = "", compared = "";
        if (mark == null || mark.taken < picture.taken || mark.taken == picture.taken && mark.quick && !picture.quick)
        {
            List<ReconMark> here = marks.FindAll(one => one.tile == picture.tile);
            bool newPlace = here.Count == 0;
            if (mark == null)
            {
                marks.Add(mark = new ReconMark { tile = picture.tile, sense = picture.sense });
                here.Add(mark);
            }
            // Radio 0.591.0 (SI56 and SI57): what changed at the place, against what every sense knew of it. A reading that changed nothing says nothing.
            if (ReconNews.Learn(mark, here, newPlace, picture, things, with, needs) is { } change)
                (changed, compared) = (" " + ReconNews.Since(change), change.Any ? "changed" : "same");
            (mark.place, mark.taken, mark.read, mark.reader, mark.first, mark.quick, mark.lines) =
                (picture.place, picture.taken, Find.TickManager.TicksGame, reader, first is { } kind ? (int)kind : -1, picture.quick, lines);
            byTile = null;
        }
        // Every mark at the place is told of by the home that read it last, and every reading counts in its report.
        mark.reads++;
        if (by.MapHeld?.Parent is { } reads)
            foreach (ReconMark one in marks)
                if (one.tile == picture.tile) one.home = reads;
        // Radio 0.562.0 (world industry IN28): a whole close look by light or by radar shows the ground itself, so it surveys the tile it was asked for.
        if (!picture.quick && picture.look == ReconLook.Close && picture.sense is ReconSense.Light or ReconSense.Radar) GroundSurveys.Survey(picture.tile, picture.fromAircraft ? GroundSurveyWay.FromTheAir : GroundSurveyWay.FromOrbit, picture.by);
        string found = lines.Count == 0 ? "PhobosRadioRecon_FoundNothing".Translate().Resolve() : string.Join("; ", lines);
        string ago = (Find.TickManager.TicksGame - picture.taken).ToStringTicksToPeriod();
        string text = machine
            ? "PhobosRadioRecon_WorkedUp".Translate(reader.Named("MACHINE"), picture.FileLabel.Named("FILE"), ago.Named("AGO"), found.Named("FOUND")).Resolve() + changed
            : picture.Words("Read").Translate(reader.Named("PAWN"), picture.place.Named("PLACE"), ago.Named("AGO"), found.Named("FOUND")).Resolve() + changed;
        if (with is { Count: > 0 }) text += " " + "PhobosRadioRecon_FusedWith".Translate(string.Join(", ", with.Select(one => one.FileLabel)).Named("FILES")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        string variant = Variant(picture.sense, picture.quick ? "quick" : picture.look.ToString());
        if (machine)
        {
            if (Seen.Wants("radio.recon-workup", by, variant))
                Seen.Note("radio.recon-workup", by, picture.place + ": " + found + changed, variant, new[] { new KeyValuePair<string, double>("found", lines.Count) });
            if (compared.Length > 0 && Seen.Wants("radio.recon-workup-compared", by, compared))
                Seen.Note("radio.recon-workup-compared", by, picture.place + ":" + changed, compared);
            return true;
        }
        if (picture.fromAircraft)
        {
            if (Seen.Wants("radio.aircraft-picture-read", by, picture.sense.ToString()))
                Seen.Note("radio.aircraft-picture-read", by, picture.place + ": " + found, picture.sense.ToString(), new[] { new KeyValuePair<string, double>("found", lines.Count) });
            return true;
        }
        if (Seen.Wants("radio.recon-read", by, variant))
            Seen.Note("radio.recon-read", by, picture.place + ": " + found, variant, new[] { new KeyValuePair<string, double>("found", lines.Count) });
        return true;
    }

    /// <summary>A strip of a region has been read (Radio 0.633.0; PR11): its ground is known as anything seen from above is, and whoever keeps the surveys says what was found.</summary>
    static void ReadGround(ReconPicture picture, string reader, Thing by, bool machine)
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        int fresh = GroundSurveys.Looked(picture.ground.Select(id => new PlanetTile(id, surface)), GroundSurveyWay.FromOrbit, picture.by, tell: true);
        string ago = (Find.TickManager.TicksGame - picture.taken).ToStringTicksToPeriod(), found = "PhobosRadioRecon_StripFound".Translate(fresh.Named("NEW")).Resolve();
        RadioLog.Add(RadioLogKind.World, machine
            ? "PhobosRadioRecon_WorkedUp".Translate(reader.Named("MACHINE"), picture.FileLabel.Named("FILE"), ago.Named("AGO"), found.Named("FOUND")).Resolve()
            : picture.Words("Read").Translate(reader.Named("PAWN"), picture.place.Named("PLACE"), ago.Named("AGO"), found.Named("FOUND")).Resolve());
        string variant = machine ? "read by a computer" : "read by eye";
        if (Seen.Wants("radio.recon-region", by, variant))
            Seen.Note("radio.recon-region", by, picture.place, variant, new[] { new KeyValuePair<string, double>("tiles", picture.ground.Count), new KeyValuePair<string, double>("new", fresh) });
    }

    /// <summary>A thing found, as its place's marks keep it (Radio 0.591.0): with a town's siege and hard times where the picture was sharp enough to say.</summary>
    static ReconThing Found(ReconSeen seen, double sharp, ReconSense sense, double needs)
    {
        ReconThing thing = seen.AsThing();
        if (seen.kind != ReconSeenKind.Town || sense == ReconSense.Signals) return thing;
        static ReconState State(bool shows, bool so) => !shows ? ReconState.Unknown : so ? ReconState.Yes : ReconState.No;
        return thing with { Siege = State(ReconRule.ShowsSiege(sharp, needs), seen.besieged), HardTimes = State(ReconRule.ShowsHardship(sense, sharp, needs), seen.hardship) };
    }

    /// <summary>One thing found, in words: what it is, whose, and a town's state where the picture is sharp enough to show it to its sense; from a signals
    /// log, the bands it was heard on and how strongly.</summary>
    static string Line(ReconSeen seen, double sharp, ReconSense sense, double needs = ReconRule.ByEye)
    {
        string line = ReconNews.Named(seen.kind, seen.label, seen.faction);
        if (sense == ReconSense.Signals)
            return line + ", " + ("PhobosRadioRecon_Heard" + seen.heard).Translate(seen.heardOn.Named("BANDS")).Resolve();
        if (sense == ReconSense.Radar && seen.metal && seen.kind == ReconSeenKind.Convoy) line += ", " + "PhobosRadioRecon_Metal".Translate().Resolve();
        if (seen.kind != ReconSeenKind.Town) return line;
        if (seen.besieged && ReconRule.ShowsSiege(sharp, needs)) line += " " + "PhobosRadioRecon_Besieged".Translate().Resolve();
        if (ReconRule.ShowsHardship(sense, sharp, needs)) line += " " + (seen.hardship ? "PhobosRadioRecon_HardTimes" : "PhobosRadioRecon_Ordinary").Translate().Resolve();
        return line;
    }

    /// <summary>Marks too old to matter are forgotten (RS11).</summary>
    static void Forget()
    {
        int before = Find.TickManager.TicksGame - Mathf.RoundToInt(ForgetDays * GenDate.TicksPerDay);
        AircraftPictures.Forget(before);
        if (marks.Count == 0) return;
        if (marks.RemoveAll(mark => mark.taken < before) > 0) byTile = null;
    }

    /// <summary>How plainly a mark shows: 1 while fresh, then fading to a quarter as it goes stale, until it is forgotten.</summary>
    public static float Strength(ReconMark mark)
    {
        float days = (Find.TickManager.TicksGame - mark.taken) / (float)GenDate.TicksPerDay;
        return days <= FreshDays ? 1f : Mathf.Lerp(1f, 0.25f, (days - FreshDays) / (ForgetDays - FreshDays));
    }

    // ---- For testing ----

    /// <summary>For testing: every picture aboard every recon satellite is at the first home at once. How many came.</summary>
    internal static int BringHome()
    {
        Map? home = Find.Maps.FirstOrDefault(map => map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile));
        if (home == null) return 0;
        int before = waiting.Count;
        foreach (WorldObjectComp_ReconCamera camera in Cameras().ToList()) Receive(camera, home, double.MaxValue / 4);
        return waiting.Count - before;
    }

    /// <summary>For testing: one colonist reads everything at home at once. How many pictures.</summary>
    internal static int ReadAll(Pawn reader)
    {
        int count = 0;
        while (waiting.Count > 0)
        {
            Read(waiting[0], reader);
            count++;
        }
        return count;
    }
}

[DefOf]
public static class ReconDefOf
{
    /// <summary>The recon report (Radio 0.591.0): its name is from when every work-up sent a notice of its own, and stays, so what the player chose for it does.</summary>
    public static Phobos.Framework.Notices.PhobosNoticeKindDef PhobosRadio_ReconWorkUps = null!;
    public static JobDef PhobosRadio_ReadReconPicture = null!;
    public static ResearchProjectDef PhobosRadio_NeuralPictureAnalysis = null!;
    public static ResearchProjectDef PhobosRadio_PictureFusion = null!;
    public static ResearchProjectDef PhobosRadio_TrackPrediction = null!;
    static ReconDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ReconDefOf));
}

/// <summary>
/// The pictures at a home as files of that home (Radio 0.427.0; the computers kit's CK13 and CK15): on its store, if it has one that works, and read at
/// any computer on the store's network. Deleting one to make room is losing it unread.
/// </summary>
public sealed class ReconFiles : Phobos.Framework.Computing.IDataFileSource
{
    public static readonly ReconFiles Instance = new();

    public void FilesAt(Map home, List<Phobos.Framework.Computing.IDataFile> into)
    {
        foreach (ReconPicture picture in ReconPictures.Waiting)
            if (picture.home?.Map == home) into.Add(picture);
    }

    public bool Drop(Phobos.Framework.Computing.IDataFile file) => file is ReconPicture { FileKeep: false } picture && ReconPictures.Lose(picture);

    /// <summary>Its store's disk failed (Radio 0.451.0; CK37): a picture asked for is lost too.</summary>
    public bool Lose(Phobos.Framework.Computing.IDataFile file) => file is ReconPicture picture && ReconPictures.Lose(picture);
}
