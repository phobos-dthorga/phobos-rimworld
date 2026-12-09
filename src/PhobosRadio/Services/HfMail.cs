using System;
using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What HF carries between two places at some hour: its speed each way in bits a second, what the weaker end hears in dB, and on which band. No band: shut.</summary>
public readonly record struct HfHour(double ThereBps, double BackBps, double SnrDb, BandDef? Band)
{
    public bool Open => ThereBps >= DataWayRule.LeastBps && BackBps >= DataWayRule.LeastBps;
    public double SlowerBps => Math.Min(ThereBps, BackBps);
    public HfHour Reversed => new(BackBps, ThereBps, SnrDb, Band);
}

/// <summary>A day of HF between two places: a look every two hours (<see cref="MailStepRule.Slots"/>), told from the first of them.</summary>
public sealed class HfDay
{
    internal readonly WorldObject a, b;
    internal readonly HfHour[] looks = new HfHour[MailStepRule.Slots];
    internal HfHour[]? fresh;
    internal int signature, madeTick, usedTick, done;

    internal HfDay(WorldObject a, WorldObject b) => (this.a, this.b) = (a, b);

    /// <summary>Whether it has been worked out once. While it is worked out afresh, the day before's is still told.</summary>
    public bool Ready { get; internal set; }

    /// <summary>The look an hour falls in, as seen from one of its two places. An hour past the day ahead is taken to be like the same hour of that day.</summary>
    public HfHour At(WorldObject from, long hour) => Of(from, MailStepRule.SlotOf(hour));
    public HfHour Of(WorldObject from, int slot) => from == a ? looks[slot] : looks[slot].Reversed;

    /// <summary>Whether any hour of it carries anything.</summary>
    public bool EverOpen => looks.Any(look => look.Open);
}

/// <summary>
/// Mail by HF (Radio 0.188.0; docs/development/radio-mail.md, ML7 and ML8): which places have a set and a modem for it, how fast it would run between two of them now, and at
/// which hours of the day. The sky and the ground wave are the ones every HF contact is weighed by (<see cref="HfReach"/>); the modem's own figures are its Def's.
/// <para>Cost: nothing without the HF modem. With it, a pair of places that mail may cross between is looked at for each two hours of the coming day, once a day and
/// again when its stations change: one look a tick while there are any to do, each one link budget for every antenna and band the two share. At most <see cref="MostPairs"/>
/// pairs are kept, the ones asked about last. A live link is worked out at most once a look of the mail's. Nothing is saved.</para>
/// </summary>
public static class HfMail
{
    const int MostPairs = 64;

    static readonly Dictionary<(int A, int B), HfDay> days = new();
    static readonly List<HfDay> building = new();
    static readonly TickCache<(Map Home, bool Desk), List<RelayNode>> ends = new(GenTicks.TickRareInterval, 32);
    static readonly TickCache<(int A, int B, bool Desk), HfHour> live = new(GenTicks.TickRareInterval, 256);

    /// <summary>Goes up whenever a day has been worked out, for a window that waits for it.</summary>
    public static int Version { get; private set; }

    public static ModeDef Mode => RadioMailDefOf.PhobosRadio_DataHf;

    static readonly List<RelayNode> NoEnds = new();

    /// <summary>The most one message may be to go by HF, in kilobytes.</summary>
    public static float LargestKilobytes => Mode.modem!.largestKilobytes;
    public static bool Fits(double bits) => MailStepRule.Fits(bits, LargestKilobytes);

    public static void Clear()
    {
        days.Clear();
        building.Clear();
        Forget();
    }

    /// <summary>A modem was fitted or taken away: who has one is asked again.</summary>
    public static void Forget()
    {
        ends.Empty();
        live.Empty();
    }

    /// <summary>Whether an end has an HF band and the modem for it.</summary>
    static bool Has(RelayNode node)
    {
        foreach (BandDef band in node.End.Bands)
            if (band.path == BandPath.Hf) return RadioData.ModemsOf(node.End, band).Contains(Mode);
        return false;
    }

    /// <summary>A place's ends that send mail by HF now. <paramref name="desk"/>: somebody sits there, and turns a beam to whoever it is.</summary>
    static List<RelayNode> Ends(WorldObject place, bool desk)
    {
        // Radio 0.249.0 (docs/development/radio-from-orbit.md): HF mail crosses by the sky, which a home in orbit is above.
        if (SpacePath.InSpace(place.Tile)) return NoEnds;
        if (place is MapParent { HasMap: true } home && SatelliteMail.OwnHome(home))
            return ends.Get((home.Map, desk), static key => FactionDoctors.MailEnds(key.Home, key.Desk).Where(Has).ToList());
        var found = new List<RelayNode>();
        if (place is Settlement { Destroyed: false } town && SettlementRadios.EndOf(town) is { } set && Has(set)) found.Add(set);
        return found;
    }

    /// <summary>Whether a place can send and take mail by HF.</summary>
    public static bool Has(WorldObject place) => Ends(place, desk: false).Count > 0;

    /// <summary>The stations of a home that could: where somebody sits to work the mail. Never a laptop desk's carried radio (Radio 0.364.0), which nobody sits at.</summary>
    public static IEnumerable<Thing> Desks(Map home) => Ends(home.Parent, desk: false).Select(end => end.End.Thing).Where(static thing => thing.Spawned).Distinct();

    /// <summary>Whether any home could.</summary>
    public static bool AnyHomeSends => Find.Maps.Any(map => WorldPlaces.PlayersPlace(map) && Has(map.Parent));

    /// <summary>How it would run between two places now, with the sky, the noise and the beams as they are.</summary>
    public static HfHour Now(WorldObject from, WorldObject to, bool desk) =>
        from.ID < to.ID ? live.Get((from.ID, to.ID, desk), _ => Weigh(from, to, desk)) : live.Get((to.ID, from.ID, desk), _ => Weigh(to, from, desk)).Reversed;

    /// <summary>How fast a set that stands somewhere in the wilds (a radar site's; Radio 0.200.0) sends to a home by HF now, in bits a second; nothing where the home has no set with the modem.</summary>
    public static double FromSet(RelayNode set, Map home) => Weigh(Ends(home.Parent, desk: false), new List<RelayNode> { set }, desk: false) is { Open: true } way ? way.BackBps : 0;

    static HfHour Weigh(WorldObject from, WorldObject to, bool desk) => Weigh(Ends(from, desk), Ends(to, desk), desk);

    /// <summary>
    /// How far jamming raises the noise now on the best HF link between two places, in dB, at whichever end it is worse (Radio 0.311.0; docs/development/radio-mail-answers.md, MA26):
    /// the floor each end hears with the jamming, less the floor without it. Nought where nothing jams or there is no link. Asked once as a hop arrives.
    /// </summary>
    internal static double JammedDb(WorldObject from, WorldObject to)
    {
        if (!RadioJamming.Any || !RadioMod.Settings.jammingReachesRadios) return 0;
        List<RelayNode> ours = Ends(from, false);
        LinkEvaluation? best = null;
        if (ours.Count > 0)
            foreach (RelayNode end in Ends(to, false))
                if (HfReach.LinkTo(ours, end, RadioRulesDef.Current, Mode) is { } link && (best == null || link.MarginDb > best.MarginDb)) best = link;
        if (best == null) return 0;
        double atA = best.Budget.Reverse.Inputs.NoiseFloorDbm - Physics.NoiseFloor.TotalDbm(best.Mode.bandwidthHz, best.NoiseFigureADb, best.LocalNoiseAtADbm);
        double atB = best.Budget.Forward.Inputs.NoiseFloorDbm - Physics.NoiseFloor.TotalDbm(best.Mode.bandwidthHz, best.NoiseFigureBDb, best.LocalNoiseAtBDbm);
        return Math.Max(0, Math.Max(atA, atB));
    }

    static HfHour Weigh(List<RelayNode> ours, List<RelayNode> theirs, bool desk)
    {
        LinkEvaluation? best = null;
        if (ours.Count > 0)
            foreach (RelayNode end in theirs)
                if (HfReach.LinkTo(ours, end, RadioRulesDef.Current, Mode) is { } link && (best == null || link.MarginDb > best.MarginDb)) best = link;
        if (best == null) return default;
        (double there, double back, double thereDb, double backDb) = RadioData.By(best, Mode, desk ? RadioRulesDef.Current.mailDeskDb : 0);
        return new HfHour(there, back, Math.Min(thereDb, backDb), best.Band);
    }

    /// <summary>
    /// The day between two places, or null where one of them has no set for it. One that is not <see cref="HfDay.Ready"/> yet is worked out from now on, a look a tick.
    /// </summary>
    public static HfDay? Day(WorldObject from, WorldObject to)
    {
        List<RelayNode> ours = Ends(from, false), theirs = Ends(to, false);
        if (ours.Count == 0 || theirs.Count == 0) return null;
        var key = (Math.Min(from.ID, to.ID), Math.Max(from.ID, to.ID));
        int now = Find.TickManager.TicksGame, signature = Signature(ours) ^ Signature(theirs);
        if (!days.TryGetValue(key, out HfDay? day))
        {
            if (days.Count >= MostPairs)
            {
                KeyValuePair<(int, int), HfDay> oldest = days.MinBy(pair => pair.Value.usedTick);
                days.Remove(oldest.Key);
                building.Remove(oldest.Value);
            }
            days[key] = day = new HfDay(from.ID < to.ID ? from : to, from.ID < to.ID ? to : from) { madeTick = -GenDate.TicksPerDay };
        }
        day.usedTick = now;
        if (day.signature != signature || now - day.madeTick >= GenDate.TicksPerDay || now < day.madeTick)
        {
            day.signature = signature;
            day.madeTick = now;
            day.done = 0;
            day.fresh = new HfHour[MailStepRule.Slots];
            if (!building.Contains(day)) building.Add(day);
        }
        return day;
    }

    /// <summary>Which ends there are and how the speed is worked out: a station built, switched off or given another antenna is looked at afresh.</summary>
    static int Signature(List<RelayNode> from)
    {
        int hash = Gen.HashCombineInt(from.Count, (int)RadioMod.Settings.dataSpeed);
        foreach (RelayNode node in from) hash = Gen.HashCombineInt(hash, node.End.Thing.thingIDNumber, node.End.Cell.GetHashCode(), (int)(node.End.AntennaHeightMetres * 10f));
        return hash;
    }

    /// <summary>Whether a day is still being worked out, for a window that would rather say so.</summary>
    public static bool Working => building.Count > 0;

    /// <summary>One look ahead. Called each tick while there are any to do, and by a window while the game is paused.</summary>
    public static void Work()
    {
        if (building.Count == 0) return;
        HfDay day = building[0];
        if (day.fresh is not { } fresh || day.a.Destroyed || day.b.Destroyed)
        {
            building.RemoveAt(0);
            return;
        }
        int slot = day.done++;
        long now = Find.TickManager.TicksAbs, hour = now / GenDate.TicksPerHour;
        // The middle of the next such two hours: the one under way counts while there is more of it to come than is gone.
        long begins = hour - hour % 24 + slot * 2;
        long ahead = (begins + 1) * GenDate.TicksPerHour - now;
        if (ahead < 0) ahead += GenDate.TicksPerDay;
        fresh[slot] = HfService.Ahead((int)ahead, () => Weigh(day.a, day.b, desk: false));
        if (day.done < fresh.Length) return;
        Array.Copy(fresh, day.looks, fresh.Length);
        day.fresh = null;
        day.Ready = true;
        Version++;
        building.RemoveAt(0);
        if (Seen.Wants("radio.mail-hf-hours", null, day.EverOpen ? "open" : "shut"))
            Seen.Note("radio.mail-hf-hours", null, day.a.LabelCap + " and " + day.b.LabelCap, day.EverOpen ? "open" : "shut", new[]
            {
                new KeyValuePair<string, double>("slotsOpen", day.looks.Count(look => look.Open)), new KeyValuePair<string, double>("bestBps", day.looks.Max(look => look.SlowerBps)),
            });
    }
}
