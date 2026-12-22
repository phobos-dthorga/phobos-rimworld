using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A beaten raid heard of on the radio (Radio 0.253.0; docs/development/location-matters-lessons.md, LM5, the idea from Location Matters by Black
/// Phoenix). A town weakened by a beaten raid (D'thorga Framework's <see cref="TownLosses"/>) talks of it on its own radio, from the rules'
/// <see cref="PhobosTownRadioRulesDef.lossNewsHours"/> after its last loss, for <see cref="PhobosTownRadioRulesDef.lossNewsDays"/>. A colony hears
/// it when one of its stations, or a listening post at a repeater mast (Radio 0.545.0), reaches the town through the one link budget and somebody listens (<see cref="RadioWatch.Reaches"/>): on a workable
/// line or better, about how many were lost; on a marginal one, only that fighters did not come back. A town with no radio says nothing, and news
/// nobody heard in time is old news, never told. Once for each loss: a later loss is news again.
/// <para>Mail news from a town (<see cref="TownNews"/>) names a weakened neighbour too.</para>
/// <para>Cost: once a game hour, one pass over the towns still weakened (a few, most often none); for one not yet told inside its window, one
/// budget for each of the colony's stations against its radio, and for each listening post where no home makes it out.</para>
/// </summary>
public static class TownLossNews
{
    const string RecordKey = "PhobosRadio.TownLossNews";
    const string TownIds = "towns", ToldTicks = "ticks";

    static readonly List<TownLoss> weakened = new();

    /// <summary>Once a game hour, from the town radios' hour.</summary>
    internal static void Hourly()
    {
        TownLosses.Weakened(weakened);
        if (GameComponent_PhobosPartStore.Record(RecordKey) is not { } record) return;
        List<int> towns = record.Ints(TownIds), told = record.Ints(ToldTicks);
        int count = Mathf.Min(towns.Count, told.Count);
        if (towns.Count > count) towns.RemoveRange(count, towns.Count - count);
        if (told.Count > count) told.RemoveRange(count, told.Count - count);
        // Towns no longer weakened are forgotten, so the lists hold only those that are.
        for (int i = towns.Count - 1; i >= 0; i--)
        {
            if (weakened.Exists(loss => loss.Town.ID == towns[i])) continue;
            towns.RemoveAt(i);
            told.RemoveAt(i);
        }
        if (weakened.Count == 0) return;
        PhobosTownRadioRulesDef rules = PhobosTownRadioRulesDef.Only;
        int now = Find.TickManager.TicksGame;
        foreach (TownLoss loss in weakened)
        {
            int at = towns.IndexOf(loss.Town.ID);
            if (at >= 0 && told[at] == loss.LastTick) continue;
            float hours = (now - loss.LastTick) / (float)GenDate.TicksPerHour;
            if (hours < rules.lossNewsHours) continue;
            // Heard, or too late to be news, or a town with no radio to say it: never again for this loss.
            if (hours <= rules.lossNewsDays * GenDate.HoursPerDay && !Tell(loss)) continue;
            if (at >= 0) told[at] = loss.LastTick;
            else
            {
                towns.Add(loss.Town.ID);
                told.Add(loss.LastTick);
            }
        }
        weakened.Clear();
    }

    /// <summary>Whether this loss is done with: heard by a colony, or the town has no radio to say it. False while it may still be heard.</summary>
    static bool Tell(TownLoss loss)
    {
        Settlement town = loss.Town;
        if (SettlementRadios.EndOf(town) is not { } end) return true;
        RadioRulesDef rules = RadioRulesDef.Current;
        // Out of reach, or nobody listening: the town's talk goes unheard. A listening post (Radio 0.545.0; docs/development/rtg-carried.md, RC23) is asked
        // where no home makes it out; it makes a net out or hears nothing.
        (Pawn Listener, LinkOutcome How)? home = TownEars.AtHome(end, NetworkRule.Heard);
        bool atHome = home is { } near && NetworkRule.MadeOut(near.How);
        PostHeard? post = atHome ? null : TownEars.AtPost(end, wholeDay: false);
        if ((post?.Listener ?? home?.Listener) is not { } listener) return false;
        bool madeOut = atHome || post != null;
        string text;
        if (madeOut)
        {
            int lost = Mathf.Max(1, Mathf.RoundToInt((float)loss.Felt));
            int low = Mathf.Max(1, Mathf.FloorToInt(lost * (1f - rules.radarCountBlur * PulsarClock.BlurShare)));
            int high = Mathf.Max(low, Mathf.CeilToInt(lost * (1f + rules.radarCountBlur * PulsarClock.BlurShare)));
            string about = low == high ? low.ToString() : "PhobosRadar_CountRange".Translate(low.Named("LOW"), high.Named("HIGH")).Resolve();
            text = (post is { } far
                ? "PhobosRadioTownLosses_ByPost".Translate(listener.LabelShort.Named("LISTENER"), far.Mast.Label.Named("MAST"), town.LabelCap.Named("TOWN"), about.Named("COUNT"))
                : "PhobosRadioTownLosses_Heard".Translate(listener.LabelShort.Named("LISTENER"), town.LabelCap.Named("TOWN"), about.Named("COUNT"))).Resolve();
        }
        else
        {
            text = "PhobosRadioTownLosses_Faint".Translate(listener.LabelShort.Named("LISTENER"), town.LabelCap.Named("TOWN")).Resolve();
        }
        TownRadios.Say(text, town, MessageTypeDefOf.NeutralEvent);
        string variant = post != null ? "by a listening post" : madeOut ? "made out" : "faint";
        if (Seen.Wants("radio.town-loss-news", listener, variant))
            Seen.Note("radio.town-loss-news", listener, town.LabelCap + ", " + (post is { } by ? by.Mast.LabelCap : home?.How.ToString()), variant,
                new[] { new KeyValuePair<string, double>("felt", loss.Felt) });
        return true;
    }

    /// <summary>The mail news line on the nearest weakened town within <paramref name="nearTiles"/> of this one, not itself; null when there is none.</summary>
    /// <param name="hurt">The weakened town named (Radio 0.267.0), or null.</param>
    internal static string? NeighbourLine(Settlement town, float nearTiles, out Settlement? hurt)
    {
        hurt = null;
        TownLosses.Weakened(weakened);
        TownLoss? nearest = null;
        float best = float.MaxValue;
        foreach (TownLoss loss in weakened)
        {
            if (loss.Town == town || loss.Felt < 0.5 || !WorldPlaces.SameLayer(town.Tile, loss.Town.Tile)) continue;
            float tiles = WorldPlaces.TilesApart(town.Tile, loss.Town.Tile);
            if (tiles > nearTiles || tiles >= best) continue;
            best = tiles;
            nearest = loss;
        }
        weakened.Clear();
        if (nearest is not { } found) return null;
        hurt = found.Town;
        string line = "PhobosRadioAsk_NewsLosses".Translate(found.Town.LabelCap.Named("TOWN"), WorldDistance.Text(WorldDistance.Km(town.Tile, found.Town.Tile)).Named("KM"),
            RadarWarning.CompassOf(Find.WorldGrid.GetHeadingFromTo(town.Tile, found.Town.Tile)).Named("BEARING"), found.DaysToFull.Named("DAYS")).Resolve();
        if (Seen.Wants("radio.mail-news-losses", null)) Seen.Note("radio.mail-news-losses", null, town.LabelCap + ": " + line);
        return line;
    }
}
