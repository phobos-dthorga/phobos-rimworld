using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.Services;

/// <summary>A radar as it is heard on one band at one place: how far it raises the noise, from which sender, and why.</summary>
public readonly record struct RadarHeard(double Db, WorldObject_PhobosRadarSite? Sender, RadarSpill Spill)
{
    public static readonly RadarHeard Nothing = new(0.0, null, RadarSpill.None);
}

/// <summary>
/// What the colony's over-the-horizon radar does to HF (Radio 0.202.0; docs/development/radio-over-the-horizon.md, OH10 and OH11; the owner's choices of 28 Nov and 4 Dec 2026). A sender
/// works by the bands that bring the most back this hour, along the middle of each view it serves. On any frequency it is heard on them wherever the sky brings them down; keeping to
/// clear channels, only close by. A worn one spreads over its neighbours either way. The steps are game-free, in <see cref="RadarNoiseRule"/>.
/// <para>Whoever hears it may write, and somebody may send dots back at its own rate, as amateurs did to the real ones: it moves off, or it does not.</para>
/// <para>Cost: with no site, a count read each time HF's noise is weighed. With one, for each band and place asked about, a look at each sender and one sky path once every 250 ticks; a
/// sender's bands ten patches an hour, which its radar asks for anyway. Once a game hour two draws a sender.</para>
/// </summary>
public static class RadarNoise
{
    static readonly TickCache<(ushort Band, int Tile), RadarHeard> heard = new(GenTicks.TickRareInterval, 12000);
    static readonly TickCache<(int Sender, long Hour), HashSet<int>> inUse = new(GenTicks.TickRareInterval, 512);
    static readonly TickCache<Pawn, bool> played = new(GenDate.TicksPerHour, 64);
    static List<BandDef>? bands;
    static int[]? bandsKHz;

    /// <summary>Whether it is heard at all. Off, the radar is always at its best and spoils nothing.</summary>
    public static bool On => RadioMod.Settings.radarNoiseOnHf;

    public static void Forget()
    {
        heard.Empty();
        inUse.Empty();
    }

    /// <summary>The HF bands from the lowest up.</summary>
    static List<BandDef> Bands => bands ??= DefDatabase<BandDef>.AllDefsListForReading.Where(static band => band.path == BandPath.Hf).OrderBy(static band => band.centreMHz).ToList();
    static int[] BandsKHz => bandsKHz ??= Bands.Select(HfService.KHz).ToArray();

    static OverHorizonRulesDef Rules => OverHorizonRulesDef.Current;

    static IEnumerable<WorldObject_PhobosRadarSite> Senders => OverHorizon.Sites.Where(static site => site.Role == RadarSiteRole.Sender);

    static double ConditionOf(WorldObject_PhobosRadarSite sender) => RelayMastLosses.On ? sender.Condition : 1.0;

    /// <summary>The bands a sender works by now or some ticks from now, in kHz: none while it is silent, or nobody listens to it.</summary>
    static HashSet<int> InUse(WorldObject_PhobosRadarSite sender, int ticksAhead) => inUse.Get((sender.ID, (Find.TickManager.TicksAbs + (long)ticksAhead) / GenDate.TicksPerHour), _ =>
    {
        var used = new HashSet<int>();
        if (sender.Silent != null) return used;
        foreach (WorldObject_PhobosRadarSite receiver in OverHorizon.ReceiversOf(sender))
            if (OverHorizon.LossOf(receiver) != null) OverHorizon.BandsInUse(receiver, ticksAhead, used);
        return used;
    });

    // ---- What is heard ----

    /// <summary>How far radar raises a band's noise at a tile, in dB, now or some ticks from now.</summary>
    internal static double DbOn(BandDef band, PlanetTile tile, int ticksAhead = 0) => OverHorizon.Sites.Count == 0 || !On ? 0.0 : Heard(band, tile, ticksAhead).Db;

    /// <summary>The radar that is heard the most on a band at a tile.</summary>
    public static RadarHeard Heard(BandDef band, PlanetTile tile, int ticksAhead = 0)
    {
        if (OverHorizon.Sites.Count == 0 || !On || band.path != BandPath.Hf || !tile.Valid || !WorldPlaces.OnSurface(tile)) return RadarHeard.Nothing;
        var key = (band.shortHash, tile.tileId);
        if (ticksAhead == 0 && heard.TryGet(key, out RadarHeard held)) return held;
        RadarHeard most = RadarHeard.Nothing;
        foreach (WorldObject_PhobosRadarSite sender in Senders)
        {
            if (!WorldPlaces.SameLayer(sender.Tile, tile)) continue;
            RadarSpill spill = RadarNoiseRule.On(HfService.KHz(band), BandsKHz, InUse(sender, ticksAhead), sender.Loud, ConditionOf(sender));
            if (spill == RadarSpill.None) continue;
            float tiles = WorldPlaces.TilesApart(sender.Tile, tile);
            bool sky = spill != RadarSpill.Beside && tiles > Rules.noiseNearTiles
                && HfService.OpenLossDb(band, sender.Tile, tile, tiles * RadioRulesDef.Current.hfMetresPerWorldTile / 1000.0) != null;
            double db = RadarNoiseRule.RaisedDb(spill, Rules.Noise, tiles, sky && Looked(sender, tile), sky);
            if (db > most.Db) most = new RadarHeard(db, sender, spill);
        }
        if (ticksAhead == 0) heard.Set(key, most);
        return most;
    }

    /// <summary>Whether a place lies on a side that a sender lights for one of its receivers, at any distance.</summary>
    static bool Looked(WorldObject_PhobosRadarSite sender, PlanetTile tile)
    {
        float bearing = Find.WorldGrid.GetHeadingFromTo(sender.Tile, tile);
        foreach (WorldObject_PhobosRadarSite receiver in OverHorizon.ReceiversOf(sender))
            if (System.Math.Abs(OverHorizonRule.Off(bearing, receiver.Facing)) <= Rules.quarterDegrees / 2.0) return true;
        return false;
    }

    /// <summary>The band of its own on which a town hears a radar the most, and how; null where it hears none, or has no HF.</summary>
    internal static (BandDef Band, RadarHeard Radar)? HeardAt(Settlement town, WorldObject_PhobosRadarSite? only = null)
    {
        if (!On || OverHorizon.Sites.Count == 0 || SettlementRadios.EndOf(town) is not { } end) return null;
        (BandDef Band, RadarHeard Radar)? most = null;
        foreach (BandDef band in end.End.Bands)
        {
            RadarHeard radar = Heard(band, town.Tile);
            if (radar.Sender != null && (only == null || radar.Sender == only) && radar.Db > (most?.Radar.Db ?? 0.0)) most = (band, radar);
        }
        return most;
    }

    // ---- In words ----

    static string Names(IEnumerable<BandDef> some) => some.Select(static band => band.ShortLabel).ToCommaList(useAnd: true);

    static IEnumerable<BandDef> Spoilt(WorldObject_PhobosRadarSite sender, System.Func<RadarSpill, bool> by) =>
        Bands.Where(band => by(RadarNoiseRule.On(HfService.KHz(band), BandsKHz, InUse(sender, 0), sender.Loud, ConditionOf(sender))));

    /// <summary>What a working sender does to HF now, in words, or null while it works by no band.</summary>
    public static string? Line(WorldObject_PhobosRadarSite sender)
    {
        if (!On || InUse(sender, 0).Count == 0) return null;
        string line = sender.Loud ? "PhobosRadarNoise_Any".Translate(Names(Spoilt(sender, static spill => spill == RadarSpill.OnIt)).Named("BANDS")).Resolve()
            : sender.MovedOffTicks > 0 ? "PhobosRadarNoise_MovedOff".Translate(sender.MovedOffTicks.ToStringTicksToPeriod().Named("TIME")).Resolve()
            : "PhobosRadarNoise_Clear".Translate(Rules.noiseNearTiles.ToString("0.#").Named("TILES")).Resolve();
        List<BandDef> leaks = Spoilt(sender, static spill => spill is RadarSpill.Leaks or RadarSpill.Doubled).ToList();
        return leaks.Count == 0 ? line : line + "\n" + "PhobosRadarNoise_Worn".Translate(Names(leaks).Named("BANDS")).Resolve();
    }

    /// <summary>Who spoils a band and why, in words.</summary>
    public static string Culprit(RadarHeard radar) => ("PhobosRadarNoise_By" + radar.Spill).Translate(radar.Sender!.LabelCap.Named("SENDER")).Resolve();

    // ---- A call that it spoils ----

    /// <summary>Somebody begins a call by HF on a band a radar is heard on: it is heard from their set, and shown over them.</summary>
    internal static void Calling(Pawn who, BandDef band)
    {
        if (OverHorizon.Sites.Count == 0 || who is not { Spawned: true } || played.TryGet(who, out _)) return;
        RadarHeard radar = Heard(band, who.Map.Tile);
        if (radar.Sender == null) return;
        played.Set(who, true);
        RadioSoundDefOf.PhobosRadio_RadarSweepsCall.PlayOneShot(new TargetInfo(who.Position, who.Map));
        MoteMaker.ThrowText(who.DrawPos, who.Map, "PhobosRadarNoise_Mote".Translate(band.ShortLabel.Named("BAND")), ColorLibrary.Orange, 5f);
        if (Seen.Wants("radio.radar-noise-call", null, radar.Spill.ToString()))
            Seen.Note("radio.radar-noise-call", null, who.LabelShort + ", " + band.label + ", " + radar.Sender.LabelCap, radar.Spill.ToString(), new[] { new KeyValuePair<string, double>("db", radar.Db) });
    }

    // ---- What others make of it ----

    internal static void Hourly()
    {
        if (!On || OverHorizon.Sites.Count == 0) return;
        foreach (WorldObject_PhobosRadarSite sender in Senders.ToList())
        {
            if (InUse(sender, 0).Count == 0) continue;
            if (!sender.Loud && ConditionOf(sender) >= RadarNoiseRule.LeaksBelow) continue;
            if (Rules.complaintDays > 0f && Rand.MTBEventOccurs(Rules.complaintDays, GenDate.TicksPerDay, GenDate.TicksPerHour)) WorldPost.Happened(WorldDefOf.PhobosRadio_TownRadarNoise, null, null, "");
            if (sender.Loud && Rules.dotsDays > 0f && Rand.MTBEventOccurs(Rules.dotsDays, GenDate.TicksPerDay, GenDate.TicksPerHour)) Dots(sender, Rand.Chance(Rules.movesOffChance));
        }
    }

    /// <summary>Somebody at a town that hears it, friend or enemy, sends dots back at its own rate. False where nobody hears it.</summary>
    static bool Dots(WorldObject_PhobosRadarSite sender, bool movesOff)
    {
        const int MostTowns = 30;
        foreach (Settlement town in Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false, Hidden: false } && WorldPlaces.SameLayer(town.Tile, sender.Tile)).InRandomOrder().Take(MostTowns))
        {
            if (HeardAt(town, sender) is not { Radar.Spill: RadarSpill.OnIt } at) continue;
            if (movesOff) sender.MoveOff(Rules.movedOffHours * GenDate.TicksPerHour);
            string text = (movesOff ? "PhobosRadarNoise_DotsMoved" : "PhobosRadarNoise_DotsStayed").Translate(town.LabelCap.Named("TOWN"), at.Band.ShortLabel.Named("BAND"), sender.Label.Named("SENDER"),
                Rules.movedOffHours.Named("HOURS")).Resolve();
            RadioLog.Add(RadioLogKind.World, text);
            Messages.Message(text, sender, MessageTypeDefOf.NeutralEvent, historical: false);
            if (Seen.Wants("radio.radar-dots", null, movesOff ? "moved" : "stayed")) Seen.Note("radio.radar-dots", null, text, movesOff ? "moved" : "stayed");
            return true;
        }
        return false;
    }

    internal static string DevDots(WorldObject_PhobosRadarSite sender) => Dots(sender, Rand.Chance(Rules.movesOffChance)) ? "DEV: done" : "DEV: no town hears it on a band it sends on";

    internal static string DevLetter() => Find.AnyPlayerHomeMap is { } home ? "DEV: " + WorldPost.OneNow(WorldDefOf.PhobosRadio_TownRadarNoise, home) : "DEV: no home";
}

/// <summary>A town writes that the colony's radar spoils its HF, or asks kindly whether somebody knows that it leaks (Radio 0.202.0; OH10 and OH11).</summary>
public class WorldLetterRadarNoise : WorldLetterWorker
{
    const string Loud = "loud", Worn = "worn", Site = "site";
    /// <summary>Goodwill for telling them that it will go on, and for a promise that is not kept by the time it reaches them [authored].</summary>
    const int GoesOn = -3, Broken = -2;

    static WorldObject_PhobosRadarSite? SiteOf(WorldAffair affair) =>
        affair.say.TryGetValue(Site, out string? id) ? OverHorizon.Sites.FirstOrDefault(site => site.ID.ToString() == id) : null;

    public override bool Begin(WorldAffair affair)
    {
        // One that is sound and keeps to clear channels is nobody's fault, however near they live.
        if (RadarNoise.HeardAt(affair.town!) is not { Radar.Spill: not RadarSpill.Beside } at) return false;
        affair.topic = at.Radar.Spill == RadarSpill.OnIt ? Loud : Worn;
        Say(affair, "band", at.Band.ShortLabel);
        Say(affair, "side", RadarWarning.CompassOf(Find.WorldGrid.GetHeadingFromTo(affair.town!.Tile, at.Radar.Sender!.Tile)));
        Say(affair, "who", WorldPost.NameFor(affair.town.Faction));
        Say(affair, Site, at.Radar.Sender.ID.ToString());
        return true;
    }

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.topic == Worn)
        {
            yield return Choice(affair, home, "PhobosRadarNoise_AnswerThanks".Translate().Resolve(), "thanks", "PhobosRadarNoise_AnswerThanksTip".Translate().Resolve() + "\n\n" + GoodwillText(affair, 1));
            yield break;
        }
        yield return new MailAction("PhobosRadarNoise_AnswerQuiet".Translate().Resolve(), () =>
        {
            WorldPost.Answer(affair, "quiet");
            if (affair.answer == "quiet") SiteOf(affair)?.SendOnAny(false);
        }, WorldPost.AnswerRefusal(home, affair.town), "PhobosRadarNoise_AnswerQuietTip".Translate().Resolve() + "\n\n" + GoodwillText(affair, Def.goodwill));
        yield return Choice(affair, home, "PhobosRadarNoise_AnswerGoesOn".Translate().Resolve(), "goeson", "PhobosRadarNoise_AnswerGoesOnTip".Translate().Resolve() + "\n\n" + GoodwillText(affair, GoesOn));
    }

    public override void Answered(WorldAffair affair, string answer) =>
        WorldPost.Goodwill(affair.town?.Faction, answer switch
        {
            "thanks" => 1,
            "quiet" => SiteOf(affair) is { AnyFrequency: true } ? Broken : Def.goodwill,
            _ => GoesOn,
        });
}
