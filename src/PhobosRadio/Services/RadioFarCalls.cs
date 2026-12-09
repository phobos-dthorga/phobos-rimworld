using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Far factions call the colony (Radio 0.138.0; docs/development/radio-hf-planet.md, HP3, the owner's card of 2 Dec 2026, "Far factions call
/// you"): now and then, while a band is open, a town past the neighbours' range calls by HF, and whoever is listening takes it. They have news,
/// offer to send a trader for nothing, or ask for the colony's best doctor or mechanic for an hour. Nobody listening, and the call is missed.
/// <para>Cost: one chance roll a game hour. On a hit, the reach list of one home map (kept) and the listening look. Saves only when the last one
/// came.</para>
/// </summary>
public static class RadioFarCalls
{
    /// <summary>The presets of how many days lie between calls, on average; 0 for none.</summary>
    public static readonly int[] DaysPresets = { 0, 5, 10, 20 };

    /// <summary>What each kind of call weighs (agent defaults): news, a trader offered, help asked for.</summary>
    const float NewsWeight = 4f, TraderWeight = 3f, HelpWeight = 3f;

    static int last = -GenDate.TicksPerDay;

    public static void Clear() => last = -GenDate.TicksPerDay;

    public static void ExposeData() => Scribe_Values.Look(ref last, "PhobosRadio_LastFarCall", -GenDate.TicksPerDay);

    /// <summary>Once a game hour: by chance (the setting's days on average), never two within a day.</summary>
    public static void Hourly()
    {
        int days = RadioMod.Settings.farCallDays;
        if (days <= 0 || Find.TickManager.TicksGame - last < GenDate.TicksPerDay || !Rand.MTBEventOccurs(days, GenDate.TicksPerDay, GenDate.TicksPerHour)) return;
        TryCall();
    }

    /// <summary>A far faction calls now, if one can: why none did, in the player's words, or null when one called (heard or missed).</summary>
    public static string? TryCall()
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps.Where(m => WorldPlaces.PlayersPlace(m) && RadioNet.For(m).Stations.Count > 0).InRandomOrder())
        {
            var far = RadioDiplomacy.InReach(map).Where(link => link.Band is { path: BandPath.Hf }
                && WorldPlaces.TilesApart(map.Tile, link.Settlement.Tile) > rules.factionSearchTiles).ToList();
            if (!far.TryRandomElement(out FactionDoctorLink link)) continue;
            last = Find.TickManager.TicksGame;
            TraderKindDef? trader = link.Faction.def.caravanTraderKinds.Where(kind => kind.requestable && kind.TitleRequiredToTrade == null).RandomElementWithFallback();
            float pick = Rand.Range(0f, NewsWeight + (trader == null ? 0f : TraderWeight) + (RadioNeighbours.On ? HelpWeight : 0f));
            // Help asks its own colonist, and its own listener: with none who could answer, they have news instead.
            if (pick >= NewsWeight + (trader == null ? 0f : TraderWeight) && RadioNeighbours.Ask(map, link, forced: false) is { } heard)
            {
                if (heard) Note(map, link, "help");
                return null;
            }
            bool offers = trader != null && pick >= NewsWeight;
            string what = (offers ? "PhobosRadioFar_WhatTrader" : "PhobosRadioFar_WhatNews").Translate().Resolve();
            if (RadioWatch.Hear(map, link.Faction.Name, what, "far") is not { } listener) return null;
            if (offers) Offer(map, link, trader!, listener);
            else News(map, link, listener);
            return null;
        }
        return "PhobosRadioFar_None".Translate().Resolve();
    }

    /// <summary>They offer to send a trader for nothing: the letter of a caravan overheard, in their own words.</summary>
    static void Offer(Map map, FactionDoctorLink link, TraderKindDef kind, Pawn listener)
    {
        var letter = (ChoiceLetter_PhobosDivertTrader)LetterMaker.MakeLetter(RadioRegionDefOf.PhobosRadio_DivertTrader);
        letter.SetOffered(link.Faction, link.Settlement, kind, map, listener, Find.TickManager.TicksGame + RadioRulesDef.Current.neighbourExpiryTicks);
        Find.LetterStack.ReceiveLetter(letter);
        Taken(map, link, listener);
        Note(map, link, "trader");
    }

    /// <summary>They talk of how it is where they are: the weather there now, and a little goodwill for the chat.</summary>
    static void News(Map map, FactionDoctorLink link, Pawn listener)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        PlanetTile there = link.Settlement.Tile;
        string season = GenLocalDate.Season(there).Label();
        string text = "PhobosRadioFar_News".Translate(listener.LabelShort.Named("LISTENER"), link.Settlement.LabelCap.Named("SETTLEMENT"), link.Faction.Name.Named("FACTION"),
            WorldDistance.Text(WorldDistance.Km(map.Tile, there)).Named("KM"), season.Named("SEASON"),
            GenTemperature.GetTemperatureAtTile(there).ToStringTemperature("F0").Named("TEMPERATURE"), GenLocalDate.HourOfDay(there).Named("HOUR")).Resolve();
        int gain = System.Math.Min(rules.farNewsGoodwill, System.Math.Max(0, rules.radioCheckInGoodwillCap - link.Faction.PlayerGoodwill));
        if (gain > 0)
            Faction.OfPlayer.TryAffectGoodwillWith(link.Faction, gain, canSendMessage: false, canSendHostilityLetter: false, RadioDiplomacyDefOf.PhobosRadio_CheckedInByRadio);
        Messages.Message(text, new LookTargets(listener), MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text, RadioQsl.ContactOf(link));
        Taken(map, link, listener);
        Note(map, link, "news");
    }

    static void Taken(Map map, FactionDoctorLink link, Pawn listener)
    {
        RadioCallSetup.Answer(listener, link, GenDate.TicksPerHour / 2);
        RadioQsl.Worked(link, listener, map.Tile, QslContact.FactionCall);
    }

    static void Note(Map map, FactionDoctorLink link, string kind)
    {
        if (Seen.Wants("radio.far-call", null, kind))
            Seen.Note("radio.far-call", null, link.Faction.Name + ", " + link.Settlement.LabelCap, kind,
                new[] { new KeyValuePair<string, double>("tiles", WorldPlaces.TilesApart(map.Tile, link.Settlement.Tile)) });
    }
}
