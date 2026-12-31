using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Phobos.Framework.Trade;

namespace Phobos.Radio.Services;

/// <summary>
/// Far factions call the colony (Radio 0.138.0; docs/development/radio-hf-planet.md, HP3, the owner's card of 2 Dec 2026, "Far factions call
/// you"): while a band is open, a town past the neighbours' range calls by HF, and whoever is listening takes it. They have news, offer to send a
/// trader for nothing, or ask for the colony's best doctor or mechanic for an hour. Nobody listening, and the call is missed. Since Radio 0.614.0
/// the storyteller picks when (<see cref="IncidentWorker_PhobosFarCall"/>), and the setting is a share of its chance.
/// <para>Cost: when a storyteller asks, the reach list of one home map (kept) and a distance to each. Saves nothing.</para>
/// </summary>
public static class RadioFarCalls
{
    /// <summary>The setting's presets, as they are saved: days between calls until Radio 0.614.0, and since then a share of the storyteller's chance
    /// (<see cref="Share"/>); 0 for never.</summary>
    public static readonly int[] DaysPresets = { 0, 20, 10, 5 };

    /// <summary>The preset at which a call is as likely as its Def says; half the days, twice as likely.</summary>
    const float WholeShareDays = 10f;

    /// <summary>What the player's setting makes of the storyteller's chance: 2 for often, 1, a half for seldom, 0 for never.</summary>
    internal static float Share => RadioMod.Settings.farCallDays is > 0 and var days ? WholeShareDays / days : 0f;

    /// <summary>What each kind of call weighs (agent defaults): news, a trader offered, help asked for.</summary>
    const float NewsWeight = 4f, TraderWeight = 3f, HelpWeight = 3f;

    /// <summary>The far towns this place's stations reach by HF now.</summary>
    static IEnumerable<FactionDoctorLink> Far(Map map) => !WorldPlaces.PlayersPlace(map) || RadioNet.For(map).Stations.Count == 0 ? Enumerable.Empty<FactionDoctorLink>()
        : RadioDiplomacy.InReach(map).Where(link => link.Band is { path: BandPath.Hf }
            && WorldPlaces.TilesApart(map.Tile, link.Settlement.Tile) > RadioRulesDef.Current.factionSearchTiles);

    /// <summary>Whether a far faction could call this home now (Radio 0.614.0): what a storyteller's pick needs.</summary>
    internal static bool CouldCall(Map map) => Far(map).Any();

    /// <summary>The dev action's: a far faction calls now, if one can: why none did, in the player's words, or null when one called (heard or missed).</summary>
    public static string? TryCall() => Find.Maps.InRandomOrder().Any(Call) ? null : "PhobosRadioFar_None".Translate().Resolve();

    /// <summary>A far faction calls this place now. False when none could; true when one called, heard or missed.</summary>
    internal static bool Call(Map map)
    {
        if (!Far(map).TryRandomElement(out FactionDoctorLink link)) return false;
        TraderKindDef? trader = CaravanKinds.Pick(link.Faction, static kind => kind.requestable && kind.TitleRequiredToTrade == null);
        float pick = Rand.Range(0f, NewsWeight + (trader == null ? 0f : TraderWeight) + (RadioNeighbours.On ? HelpWeight : 0f));
        // Help asks its own colonist, and its own listener: with none who could answer, they have news instead.
        if (pick >= NewsWeight + (trader == null ? 0f : TraderWeight) && RadioNeighbours.Ask(map, link, forced: false) is { } heard)
        {
            if (heard) Note(map, link, "help");
            return true;
        }
        bool offers = trader != null && pick >= NewsWeight;
        string what = (offers ? "PhobosRadioFar_WhatTrader" : "PhobosRadioFar_WhatNews").Translate().Resolve();
        if (RadioWatch.Hear(map, link.Faction.Name, what, "far") is not { } listener) return true;
        if (offers) Offer(map, link, trader!, listener);
        else News(map, link, listener);
        return true;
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
