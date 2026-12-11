using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Skies;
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
/// heard of for the living economy, from the picture's date.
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

    static List<ReconPicture> waiting = new();
    static List<ReconMark> marks = new();
    static int nextId = 1;
    static bool flying;

    public static IReadOnlyList<ReconPicture> Waiting => waiting;
    public static IReadOnlyList<ReconMark> Marks => marks;

    /// <summary>Every recon satellite's camera, working or not.</summary>
    public static IEnumerable<WorldObjectComp_ReconCamera> Cameras()
    {
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
            if (satellite.GetComponent<WorldObjectComp_ReconCamera>() is { } camera) yield return camera;
    }

    internal static int NextId() => nextId++;

    public static void Clear()
    {
        (waiting, marks, nextId, flying) = (new List<ReconPicture>(), new List<ReconMark>(), 1, false);
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref waiting, "PhobosReconWaiting", LookMode.Deep);
        Scribe_Collections.Look(ref marks, "PhobosReconMarks", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosReconNextId", 1);
        if (Scribe.mode is not (LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit)) return;
        waiting ??= new List<ReconPicture>();
        marks ??= new List<ReconMark>();
        waiting.RemoveAll(one => one == null);
        marks.RemoveAll(one => one == null);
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
        WorldObject_PhobosRoadFight or WorldObject_PhobosRoadAmbush => ReconSeenKind.Fight,
        Site => ReconSeenKind.Camp,
        Caravan or WorldObject_PhobosRoadTraveller or WorldObject_PhobosPassage => ReconSeenKind.Convoy,
        _ => null,
    };

    /// <summary>What the world holds in a world object now, as a picture keeps it: never a roll, never people.</summary>
    internal static ReconSeen? Record(WorldObject thing)
    {
        if (KindOf(thing) is not { } kind) return null;
        var seen = new ReconSeen { kind = kind, label = thing.LabelCap, faction = thing.Faction?.Name ?? "" };
        if (thing is Settlement town)
        {
            seen.town = town;
            seen.besieged = LivingEconomy.Besieged(town);
            seen.hardship = LivingEconomy.Hardship(town) >= HardTimes;
        }
        return seen;
    }

    /// <summary>A place in words: the town or ruin there, else the ground.</summary>
    internal static string PlaceText(PlanetTile tile, List<ReconSeen>? seen)
    {
        if (seen?.FirstOrDefault(one => one.kind is ReconSeenKind.Town or ReconSeenKind.Ruin) is { } named) return named.label;
        return "PhobosRadioRecon_Ground".Translate(Find.WorldGrid[tile].PrimaryBiome.label.Named("GROUND")).Resolve();
    }

    /// <summary>Whether a place has a picture taken since then: aboard any recon satellite, at home, or behind its mark.</summary>
    internal static bool PicturedSince(PlanetTile tile, int since)
    {
        foreach (ReconMark mark in marks)
            if (mark.tile == tile && mark.taken >= since) return true;
        foreach (ReconPicture picture in waiting)
            if (picture.tile == tile && picture.taken >= since) return true;
        foreach (WorldObjectComp_ReconCamera camera in Cameras())
            foreach (ReconPicture picture in camera.Aboard)
                if (picture.tile == tile && picture.taken >= since) return true;
        return false;
    }

    /// <summary>A camera took a picture: noted for the tests.</summary>
    internal static void Taken(WorldObjectComp_ReconCamera camera, ReconPicture picture)
    {
        flying = true;
        if (Seen.Wants("radio.recon-picture", null, picture.look.ToString()))
            Seen.Note("radio.recon-picture", null, camera.Satellite.Label + ", " + picture.place, picture.look.ToString(),
                new[] { new KeyValuePair<string, double>("sharpness", picture.sharpness), new KeyValuePair<string, double>("things", picture.seen.Count) });
    }

    /// <summary>A close look asked for could not be taken: the memory is full of pictures asked for, or on their way. A message says so.</summary>
    internal static void NoRoom(WorldObjectComp_ReconCamera camera, ReconPicture picture) =>
        Messages.Message("PhobosRadioRecon_NoRoom".Translate(camera.Satellite.Label.Named("CALL"), picture.place.Named("PLACE")).Resolve(),
            new GlobalTargetInfo(camera.Satellite), MessageTypeDefOf.NegativeEvent, historical: false);

    // ---- Coming down (RS7) ----

    /// <summary>Every recon satellite sends what it has down where it can. Called each 250 ticks, after the mail's and the telescopes' looks.</summary>
    public static void Look()
    {
        if (!flying) return;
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
    /// asked for first, then the oldest. A whole picture leaves the memory and takes its quick look's place at home.
    /// </summary>
    static void Receive(WorldObjectComp_ReconCamera camera, Map map, double bits)
    {
        double quickBits = camera.QuickBits;
        foreach (ReconPicture picture in camera.Aboard)
        {
            if (bits <= 0) return;
            if (picture.quickDown >= quickBits - 1) continue;
            double takes = System.Math.Min(bits, quickBits - picture.quickDown);
            picture.quickDown += (float)takes;
            picture.down += (float)takes;
            bits -= takes;
            if (picture.quickDown >= quickBits - 1) Home(camera, picture.QuickCopy(map.Parent));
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
            Home(camera, picture);
        }
    }

    static void Home(WorldObjectComp_ReconCamera camera, ReconPicture picture)
    {
        // A quick look of a picture whose mark is already as new is not worth a reader's time.
        if (picture.quick && marks.Any(mark => mark.tile == picture.tile && mark.taken >= picture.taken)) return;
        waiting.Add(picture);
        if (Seen.Wants("radio.recon-home", null, picture.quick ? "quick" : picture.look.ToString()))
            Seen.Note("radio.recon-home", null, camera.Satellite.Label + " to " + picture.home?.Label + ", " + picture.place, picture.quick ? "quick" : picture.look.ToString());
        if (!picture.quick && picture.tasked)
            Find.LetterStack.ReceiveLetter("PhobosRadioRecon_TaskedHomeLabel".Translate(picture.place.Named("PLACE")),
                "PhobosRadioRecon_TaskedHome".Translate(picture.place.Named("PLACE"), camera.Satellite.Label.Named("CALL"), (picture.home?.Label ?? "").Named("HOME"),
                    (Find.TickManager.TicksGame - picture.taken).ToStringTicksToPeriod().Named("AGO")).Resolve(),
                LetterDefOf.PositiveEvent, new GlobalTargetInfo(picture.tile));
    }

    // ---- Read by eye (RS9) ----

    /// <summary>A picture at this home that nobody is reading, or null: whole pictures first, then quick looks, oldest first in each.</summary>
    public static ReconPicture? Next(Map home)
    {
        ReconPicture? best = null;
        foreach (ReconPicture picture in waiting)
        {
            if (picture.home?.Map != home || BeingRead(picture, home)) continue;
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

    /// <summary>
    /// Somebody has read a picture by eye: what the eye finds at its sharpness becomes the place's mark, dated by the picture, unless a newer picture's
    /// mark is there; a town found counts as heard of from the picture's date (RS12); a line goes in the radio log.
    /// </summary>
    public static void Read(ReconPicture picture, Pawn reader)
    {
        if (!waiting.Remove(picture)) return;
        double sharp = picture.ReadSharpness;
        var lines = new List<string>();
        ReconSeenKind? first = null;
        foreach (ReconSeen seen in picture.seen.OrderBy(one => one.kind))
        {
            if (!ReconRule.Finds(seen.kind, sharp)) continue;
            first ??= seen.kind;
            lines.Add(Line(seen, sharp));
            if (seen.kind == ReconSeenKind.Town && seen.town is { Destroyed: false } town) LivingEconomy.SeenAt(town, picture.taken);
        }
        ReconMark? mark = marks.FirstOrDefault(one => one.tile == picture.tile);
        if (mark == null || mark.taken < picture.taken || mark.taken == picture.taken && mark.quick && !picture.quick)
        {
            if (mark == null) marks.Add(mark = new ReconMark { tile = picture.tile });
            (mark.place, mark.taken, mark.read, mark.reader, mark.first, mark.quick, mark.lines) =
                (picture.place, picture.taken, Find.TickManager.TicksGame, reader.LabelShort, first is { } kind ? (int)kind : -1, picture.quick, lines);
        }
        string found = lines.Count == 0 ? "PhobosRadioRecon_FoundNothing".Translate().Resolve() : string.Join("; ", lines);
        string text = "PhobosRadioRecon_Read".Translate(reader.LabelShort.Named("PAWN"), picture.place.Named("PLACE"),
            (Find.TickManager.TicksGame - picture.taken).ToStringTicksToPeriod().Named("AGO"), found.Named("FOUND")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, new GlobalTargetInfo(picture.tile), MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.recon-read", reader, picture.quick ? "quick" : picture.look.ToString()))
            Seen.Note("radio.recon-read", reader, picture.place + ": " + found, picture.quick ? "quick" : picture.look.ToString(),
                new[] { new KeyValuePair<string, double>("found", lines.Count) });
    }

    /// <summary>One thing found, in words: what it is, whose, and a town's state where the picture is sharp enough to show it.</summary>
    static string Line(ReconSeen seen, double sharp)
    {
        string line = ("PhobosRadioRecon_Seen" + seen.kind).Translate(seen.label.Named("NAME")).Resolve();
        if (seen.faction.Length > 0) line += " " + "PhobosRadioRecon_Whose".Translate(seen.faction.Named("FACTION")).Resolve();
        if (seen.kind != ReconSeenKind.Town) return line;
        if (seen.besieged && ReconRule.ShowsSiege(sharp)) line += " " + "PhobosRadioRecon_Besieged".Translate().Resolve();
        if (ReconRule.ShowsHardship(sharp)) line += " " + (seen.hardship ? "PhobosRadioRecon_HardTimes" : "PhobosRadioRecon_Ordinary").Translate().Resolve();
        return line;
    }

    /// <summary>Marks too old to matter are forgotten (RS11).</summary>
    static void Forget()
    {
        if (marks.Count == 0) return;
        int before = Find.TickManager.TicksGame - Mathf.RoundToInt(ForgetDays * GenDate.TicksPerDay);
        marks.RemoveAll(mark => mark.taken < before);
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
    public static JobDef PhobosRadio_ReadReconPicture = null!;
    static ReconDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ReconDefOf));
}
