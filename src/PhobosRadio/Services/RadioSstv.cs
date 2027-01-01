using System.Collections;
using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What an SSTV picture shows (Radio 0.133.0; docs/development/radio-eme-sstv-propaganda.md, SS1 to SS3).</summary>
public enum SstvKind
{
    /// <summary>A procedural scene of the sender's place, grown from the QSL card painter; seeded, never saved as pixels.</summary>
    Place,
    /// <summary>The game's portrait of the sender (a radio friend, or our colonist).</summary>
    Portrait,
    /// <summary>A small picture of our colony from the screen when we sent it; its pixels are saved, small, capped.</summary>
    MapShot,
    /// <summary>Something a radio telescope found, painted again from its numbers (Radio 0.193.0). Ours, so never spoiled.</summary>
    Find,
}

/// <summary>One picture in the album, sent or received. Saved.</summary>
public sealed class SstvPicture : IExposable
{
    public int Id;
    public SstvKind Kind;
    /// <summary>True for one we sent, false for one we received.</summary>
    public bool Sent;
    public string From = "";
    public string Call = "";
    public int Tick;
    /// <summary>The place a scene shows: a settlement, else a tile.</summary>
    public Settlement? Settlement;
    public int TileId = -1;
    /// <summary>Whose portrait it is.</summary>
    public Pawn? Subject;
    /// <summary>The link's margin when it came, for its noise (a sent picture is clean to us).</summary>
    public float MarginDb = 30f;
    /// <summary>A map shot's pixels, PNG, base64.</summary>
    public string Png = "";
    /// <summary>Marked by the player to be printed and framed.</summary>
    public bool ToPrint;
    /// <summary>What a telescope's find shows: which kind, which one, its molecule or stuff, and its words.</summary>
    public TelescopeFindKind FindKind;
    public int FindNumber = -1;
    public string FindWhat = "";
    public string FindLabel = "";

    public SstvPicture Copy() => (SstvPicture)MemberwiseClone();

    public void ExposeData()
    {
        Scribe_Values.Look(ref Id, "id");
        Scribe_Values.Look(ref Kind, "kind");
        Scribe_Values.Look(ref Sent, "sent");
        Scribe_Values.Look(ref From, "from", "");
        Scribe_Values.Look(ref Call, "call", "");
        Scribe_Values.Look(ref Tick, "tick");
        Scribe_References.Look(ref Settlement, "settlement");
        Scribe_Values.Look(ref TileId, "tileId", -1);
        Scribe_References.Look(ref Subject, "subject", saveDestroyedThings: true);
        Scribe_Values.Look(ref MarginDb, "marginDb", 30f);
        Scribe_Values.Look(ref Png, "png", "");
        Scribe_Values.Look(ref ToPrint, "toPrint");
        Scribe_Values.Look(ref FindKind, "findKind");
        Scribe_Values.Look(ref FindNumber, "findNumber", -1);
        Scribe_Values.Look(ref FindWhat, "findWhat", "");
        Scribe_Values.Look(ref FindLabel, "findLabel", "");
        From ??= "";
        Call ??= "";
        Png ??= "";
        FindWhat ??= "";
        FindLabel ??= "";
    }
}

/// <summary>How a swap goes over a link: how long it takes, in ticks, and whether as data or by slow-scan (Radio 0.173.0), through how many relays.</summary>
public readonly record struct SstvWay(int Ticks, bool Data, double SendBps = 0, double HearBps = 0, int Relays = 0);

/// <summary>
/// SSTV picture swaps (Radio 0.133.0; docs/development/radio-eme-sstv-propaganda.md, SS1 to SS6; the owner's cards of 1 Dec 2026: "places,
/// portraits, map shots" and "album, and print to frame"). A colonist at a station with the digital interface sends a picture to a radio
/// friend or a settlement in reach and gets one back; radio friends send one now and then while someone listens. Every received picture is
/// spoiled by its link's margin, as real SSTV is. The album keeps them; a favourite can be printed and framed.
/// <para>Cost (the record's, stated before building): a swap, once, at its end; a friend's picture, one chance roll a game hour; a map shot,
/// one read of the screen at the end of a frame when it is taken; pictures are painted only when shown (<see cref="UI.SstvArt"/>).</para>
/// </summary>
public static class RadioSstv
{
    private static List<SstvPicture> album = new();
    private static int nextId = 1;
    /// <summary>When each faction last gave goodwill for a swap.</summary>
    private static readonly Dictionary<Faction, int> lastGoodwill = new();

    public static IReadOnlyList<SstvPicture> Album => album;

    public static void Clear()
    {
        album = new List<SstvPicture>();
        nextId = 1;
        lastGoodwill.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref album, "PhobosRadioSstvAlbum", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosRadioSstvNextId", 1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            album ??= new List<SstvPicture>();
            album.RemoveAll(p => p == null);
        }
    }

    /// <summary>Whether a station can send and take SSTV: the digital interface (a computer on the radio).</summary>
    public static bool CanSend(Thing station) => RadioDigital.Can(station);

    /// <summary>
    /// How a swap over this link would go (Radio 0.173.0; docs/development/radio-data-links.md, DL44): as data where both ends have a data modem and hear each
    /// other with nothing between, while speeds follow the signal, and only if that is quicker. Otherwise by slow-scan, whose time is fixed and whose picture
    /// is as noisy as the line. Since Radio 0.174.0 relays that carry data pass it on too, from <paramref name="map"/>'s stations.
    /// </summary>
    public static SstvWay WayOf(FactionDoctorLink? link, Map? map)
    {
        var rules = RadioRulesDef.Current;
        var slow = new SstvWay(rules.sstvSendTicks, false);
        if (RadioMod.Settings.dataSpeed != DataSpeedChoice.Shannon || link == null) return slow;
        double send = 0, hear = 0;
        if (link.Direct is { } direct && RadioData.HasFastModem(direct.A) && RadioData.HasFastModem(direct.B)) (send, hear) = RadioData.InOneChannel(direct);
        int relays = 0;
        if ((send <= 0 || hear <= 0) && WorldPlaces.PlayersPlace(map) && DataWays.Between(map, link.Settlement, called: true) is { } way)
            ((send, hear), relays) = (way.Speed, way.Relays);
        return PictureRule.SwapTicks(rules.sstvTalkTicks, rules.sstvKilobytes * 8000.0, send, hear) is { } ticks && ticks < slow.Ticks
            ? new SstvWay(ticks, true, send, hear, relays) : slow;
    }

    /// <summary>Seen in play (Radio 0.173.0, row 1170; through relays 0.174.0, row 1175): a swap under way as data.</summary>
    public static void NoteWay(Pawn sender, SstvWay way)
    {
        string how = way.Relays > 0 ? "relays" : "straight";
        if (way.Data && Seen.Wants("radio.sstv-data", sender, how))
            Seen.Note("radio.sstv-data", sender, null, how, new[] { new KeyValuePair<string, double>("ticks", way.Ticks), new KeyValuePair<string, double>("sendBps", way.SendBps) });
    }

    /// <summary>How a swap with this settlement would go now, from this map's stations.</summary>
    public static SstvWay WayTo(Map map, Settlement settlement)
    {
        if (settlement.Faction is not { } faction) return WayOf(null, map);
        FactionDoctorLink? link = FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction);
        return WayOf(link?.Settlement == settlement ? link : null, map);
    }

    private static SstvPicture Add(SstvPicture picture)
    {
        var rules = RadioRulesDef.Current;
        picture.Id = nextId++;
        picture.Tick = Find.TickManager.TicksAbs;
        album.Add(picture);
        // Keep the album to the rules' size: the oldest go first, map shots (which hold pixels) to their own cap; one marked to print stays.
        while (album.Count(p => !p.ToPrint) > rules.sstvAlbumMax && album.FirstOrDefault(p => !p.ToPrint) is { } oldest) album.Remove(oldest);
        while (album.Count(p => p.Kind == SstvKind.MapShot && !p.ToPrint) > rules.sstvMapShotsMax
               && album.FirstOrDefault(p => p.Kind == SstvKind.MapShot && !p.ToPrint) is { } oldShot) album.Remove(oldShot);
        return picture;
    }

    /// <summary>
    /// A picture's sending has finished (Radio 0.135.0: one ending for the desk and the hand-held): the swap, when the stations still reach that
    /// settlement; else the sender is told it was lost.
    /// </summary>
    public static void SendDone(Pawn sender, Thing station, Settlement settlement, Pawn? friend, bool asData)
    {
        if (settlement.Faction is not { } faction || station.Map is not { } map) return;
        FactionDoctorLink? link = FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction);
        if (link == null || link.Settlement != settlement)
        {
            Messages.Message("PhobosRadioSstv_Lost".Translate(sender.LabelShort.Named("NAME")).Resolve(), new LookTargets(sender), MessageTypeDefOf.NeutralEvent,
                historical: false);
            return;
        }
        Swapped(sender, station, settlement, friend, (float)link.MarginDb, asData);
    }

    /// <summary>
    /// A swap done at a desk: ours sent (a map shot when the colony's map is on screen, else the sender's portrait), and theirs received
    /// (their place, or now and then their portrait), spoiled by the link's margin, or clean where it came as data (Radio 0.173.0).
    /// </summary>
    public static void Swapped(Pawn sender, Thing station, Settlement settlement, Pawn? friend, float marginDb, bool asData)
    {
        var rules = RadioRulesDef.Current;
        string ourCall = RadioOperators.CallsignOf(sender) ?? QslCalls.Home(station.Map.Tile);
        bool shot = Find.CurrentMap == station.Map;
        var ours = Add(new SstvPicture { Kind = shot ? SstvKind.MapShot : SstvKind.Portrait, Sent = true, From = sender.LabelShort, Call = ourCall, Subject = sender,
            TileId = station.Map.Tile.tileId });
        if (shot) TakeMapShot(ours);
        bool portrait = friend != null && Rand.Chance(rules.sstvPortraitChance);
        Add(new SstvPicture
        {
            Kind = portrait ? SstvKind.Portrait : SstvKind.Place,
            From = friend?.LabelShort ?? settlement.LabelCap,
            Call = QslCalls.Of(settlement),
            Settlement = settlement,
            TileId = settlement.Tile.tileId,
            Subject = portrait ? friend : null,
            MarginDb = asData ? CleanMarginDb : marginDb,
        });
        string text = (asData ? "PhobosRadioSstv_SwappedData" : "PhobosRadioSstv_Swapped").Translate(sender.LabelShort.Named("NAME"), (friend?.LabelShort ?? settlement.LabelCap.ToString()).Named("OTHER")).Resolve();
        RadioLog.Add(RadioLogKind.Friend, text);
        Messages.Message(text, new LookTargets(sender), MessageTypeDefOf.PositiveEvent, historical: false);
        if (!asData) RadioSounds.SlowScan(station);
        SwapGoodwill(settlement);
        if (Seen.Wants("radio.sstv-swap", sender, shot ? "map shot" : "portrait"))
            Seen.Note("radio.sstv-swap", sender, settlement.LabelCap, shot ? "map shot" : "portrait", new[] { new KeyValuePair<string, double>("marginDb", marginDb) });
    }

    /// <summary>A swap's goodwill, at most once a day a faction, however the pictures went (Radio 0.144.0: by satellite too).</summary>
    /// <param name="worth">How many times the usual goodwill it earns (Radio 0.635.0): a picture sent small earns none, and a full one more.</param>
    private static void SwapGoodwill(Settlement settlement, float worth = 1f)
    {
        int goodwill = UnityEngine.Mathf.RoundToInt(RadioRulesDef.Current.sstvGoodwill * worth);
        if (goodwill <= 0) return;
        if (settlement.Faction is not { } faction || !FactionDoctors.Talks(faction)
            || lastGoodwill.TryGetValue(faction, out int last) && Find.TickManager.TicksGame - last <= GenDate.TicksPerDay) return;
        lastGoodwill[faction] = Find.TickManager.TicksGame;
        faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: false, canSendHostilityLetter: false,
            reason: RadioFriendDefOf.PhobosRadio_RadioFriendship);
    }

    /// <summary>Our picture goes out by satellite (Radio 0.144.0): a view of the colony's place. Not the screen, as the mail window is over it then.</summary>
    public static void MailedOut(Map home) =>
        Add(new SstvPicture { Kind = SstvKind.Place, Sent = true, From = home.Parent.Label, Call = QslCalls.Home(home.Tile), TileId = home.Tile.tileId });

    /// <summary>Another home's picture came as data (Radio 0.153.0), as clean as it was taken.</summary>
    public static SstvPicture MailedFrom(Map there, MailQuality quality = MailQuality.Normal) =>
        Add(new SstvPicture { Kind = SstvKind.Place, From = there.Parent.Label, Call = QslCalls.Home(there.Tile), TileId = there.Tile.tileId, MarginDb = MarginOf(quality) });

    /// <summary>A town's picture came by satellite (Radio 0.144.0): sent as data, it is as clean as it was taken.</summary>
    public static SstvPicture MailedBack(Settlement town, MailQuality quality = MailQuality.Normal, float worth = 1f)
    {
        SstvPicture picture = Add(new SstvPicture { Kind = SstvKind.Place, From = town.Label, Call = QslCalls.Of(town), Settlement = town, TileId = town.Tile.tileId, MarginDb = MarginOf(quality) });
        SwapGoodwill(town, worth);
        return picture;
    }

    /// <summary>A telescope's find goes in the album, marked to be printed and framed (Radio 0.193.0). One that waits to be printed already is not asked for twice.</summary>
    public static bool PrintFind(TelescopeFind find, string call)
    {
        if (album.Any(p => p.ToPrint && p.Kind == SstvKind.Find && p.FindKind == find.kind && p.FindNumber == find.number && p.FindWhat == find.what)) return false;
        Add(new SstvPicture { Kind = SstvKind.Find, Sent = true, From = find.finder, Call = call, FindKind = find.kind, FindNumber = find.number, FindWhat = find.what, FindLabel = find.Label, ToPrint = true });
        return true;
    }

    /// <summary>A margin at which a picture shows no noise at all.</summary>
    private const float CleanMarginDb = 60f;
    /// <summary>The margin whose grain a picture sent small is shown with [A] (Radio 0.635.0): plain to see, and still plainly the place.</summary>
    private const float SmallMarginDb = 7f;

    private static float MarginOf(MailQuality quality) => quality == MailQuality.Small ? SmallMarginDb : CleanMarginDb;

    /// <summary>Once a game hour: by chance, a radio friend sends a picture while someone listens and the friend's people are in reach.</summary>
    public static void Hourly()
    {
        var rules = RadioRulesDef.Current;
        if (rules.sstvFriendMtbDays <= 0f || !Rand.MTBEventOccurs(rules.sstvFriendMtbDays, GenDate.TicksPerDay, GenDate.TicksPerHour)) return;
        foreach (Map map in Find.Maps.Where(m => WorldPlaces.PlayersPlace(m) && RadioNet.For(m).Stations.Any(s => CanSend(s.parent))).InRandomOrder())
        {
            if (RadioWatch.Of(map, fresh: true).FirstListener is not { } listener) continue;
            foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned.InRandomOrder())
            {
                if (RadioFriends.Of(colonist)?.Friend is not { Dead: false, Faction: { } faction } friend) continue;
                if (FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction) is not { } link) continue;
                bool portrait = Rand.Chance(rules.sstvPortraitChance);
                SstvPicture sent = Add(new SstvPicture { Kind = portrait ? SstvKind.Portrait : SstvKind.Place, From = friend.LabelShort, Call = QslCalls.Of(link.Settlement),
                    Settlement = link.Settlement, TileId = link.Settlement.Tile.tileId, Subject = portrait ? friend : null, MarginDb = (float)link.MarginDb });
                string text = "PhobosRadioSstv_FriendSent".Translate(friend.LabelShort.Named("FRIEND"), colonist.LabelShort.Named("COLONIST"),
                    listener.LabelShort.Named("LISTENER")).Resolve();
                RadioLog.Add(RadioLogKind.Friend, text);
                Messages.Message(text, new LookTargets(listener), MessageTypeDefOf.PositiveEvent, historical: false);
                // Test row 943: the album read back.
                bool kept = album.Exists(p => p.Id == sent.Id && p.From == friend.LabelShort);
                if (Seen.WantsResult("radio.sstv-friend-kept", kept, colonist)) Seen.Result("radio.sstv-friend-kept", kept, colonist, friend.LabelShort);
                if (Seen.Wants("radio.sstv-friend", colonist)) Seen.Note("radio.sstv-friend", colonist, friend.LabelShort);
                return;
            }
        }
    }

    // ---- Map shots ----

    /// <summary>The middle of the screen at the end of this frame, scaled down and kept as the picture's pixels.</summary>
    private static void TakeMapShot(SstvPicture picture) => Find.Root.StartCoroutine(CaptureAtEndOfFrame(picture));

    private static IEnumerator CaptureAtEndOfFrame(SstvPicture picture)
    {
        yield return new WaitForEndOfFrame();
        Texture2D? screen = null, small = null;
        try
        {
            int w = Screen.width / 2, h = Screen.height / 2;
            screen = new Texture2D(w, h, TextureFormat.RGB24, false);
            screen.ReadPixels(new Rect(Screen.width / 4f, Screen.height / 4f, w, h), 0, 0);
            screen.Apply();
            const int W = 160, H = 128;
            small = new Texture2D(W, H, TextureFormat.RGB24, false);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    small.SetPixel(x, y, screen.GetPixel(x * w / W, y * h / H));
            small.Apply();
            picture.Png = System.Convert.ToBase64String(small.EncodeToPNG());
        }
        catch (System.Exception e)
        {
            // A map shot that cannot be read keeps the sender's portrait instead; nothing else depends on it.
            picture.Kind = SstvKind.Portrait;
            RadioMod.Logger.Debug("SSTV map shot failed: " + e.Message);
        }
        finally
        {
            if (screen != null) Object.Destroy(screen);
            if (small != null) Object.Destroy(small);
        }
    }

    // ---- Printing ----

    public static void MarkToPrint(SstvPicture picture, bool on) => picture.ToPrint = on;

    public static SstvPicture? NextToPrint => album.FirstOrDefault(p => p.ToPrint);

    /// <summary>A colonist printed the marked picture at a desk: a framed print, packed, beside it.</summary>
    public static void Printed(Pawn printer, Thing desk)
    {
        if (NextToPrint is not { } picture) return;
        picture.ToPrint = false;
        Thing print = ThingMaker.MakeThing(RadioSstvDefOf.PhobosRadio_SstvPrint);
        print.SetFaction(Faction.OfPlayer);
        if (print.TryGetComp<CompSstvPrint>() is { } comp) comp.Picture = picture.Copy();
        Thing packed = MinifyUtility.MakeMinified(print);
        GenPlace.TryPlaceThing(packed, desk.Position, desk.Map, ThingPlaceMode.Near);
        string text = picture.Kind == SstvKind.Find ? "PhobosRadioTelescope_Printed".Translate(printer.LabelShort.Named("NAME"), picture.FindLabel.Named("FIND")).Resolve()
            : "PhobosRadioSstv_Printed".Translate(printer.LabelShort.Named("NAME"), picture.From.Named("FROM")).Resolve();
        Messages.Message(text, new LookTargets(packed), MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
        if (picture.Kind == SstvKind.Find)
        {
            if (Seen.Wants("radio.telescope-print", printer)) Seen.Note("radio.telescope-print", printer, picture.FindLabel);
        }
        else if (Seen.Wants("radio.sstv-print", printer)) Seen.Note("radio.sstv-print", printer, picture.From);
    }
}

/// <summary>A framed SSTV print (Radio 0.133.0, SS6): it holds the picture and draws it in the frame.</summary>
public class CompSstvPrint : ThingComp
{
    public SstvPicture? Picture;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref Picture, "PhobosRadioSstvPicture");
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (Picture == null || !parent.Spawned) return;
        Material? mat = UI.SstvArt.Material(Picture);
        if (mat == null) return;
        Vector3 at = parent.DrawPos + new Vector3(0f, 0.03f, 0.05f);
        Matrix4x4 matrix = Matrix4x4.TRS(at, Quaternion.identity, new Vector3(0.7f, 1f, 0.56f));
        Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
    }

    public override string CompInspectStringExtra() =>
        Picture == null ? "" : Picture.Kind == SstvKind.Find ? "PhobosRadioTelescope_PrintInspect".Translate(Picture.FindLabel.Named("FIND"), Picture.From.Named("PAWN")).Resolve()
        : "PhobosRadioSstv_PrintInspect".Translate(Picture.From.Named("FROM"), Picture.Call.Named("CALL")).Resolve();
}

[DefOf]
public static class RadioSstvDefOf
{
    public static ThingDef PhobosRadio_SstvPrint = null!;
    public static JobDef PhobosRadio_SendSstv = null!;
    public static JobDef PhobosRadio_PrintSstv = null!;

    static RadioSstvDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioSstvDefOf));
}
