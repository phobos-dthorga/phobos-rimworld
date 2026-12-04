using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio;

/// <summary>The figures of the over-the-horizon radar (Radio 0.200.0; docs/development/radio-over-the-horizon.md), authored unless said.</summary>
public class OverHorizonRulesDef : Def
{
    /// <summary>Its average power in dBW (52: 158 kW), and its gain sending and receiving, in dB: Jindalee's second stage [Engineers Australia].</summary>
    public float powerDbw = 52f;
    public float sendDbi = 21f;
    public float receiveDbi = 32f;
    /// <summary>How long it looks at one patch, in seconds; its other losses, and how far over the noise an echo must stand, in dB.</summary>
    public float dwellSeconds = 20f;
    public float lossDb = 10f;
    public float wantedDb = 13f;
    /// <summary>What keeping to clear channels costs it, in dB.</summary>
    public float politeDb = 3f;
    /// <summary>What HF as its only way home costs it, in dB: its ears are shut while it sends.</summary>
    public float homeByHfDb = 3f;

    /// <summary>How near and how far it sees, in kilometres, and how much of the compass, in degrees.</summary>
    public float nearestKm = 500f;
    public float farthestKm = 3000f;
    public float quarterDegrees = 90f;
    /// <summary>The patches it is worked out by: so many degrees wide and so many kilometres deep.</summary>
    public float patchDegrees = 10f;
    public float patchKm = 250f;

    /// <summary>How far apart its sender and its receiver stand, in tiles.</summary>
    public float leastTilesApart = 3f;
    public float mostTilesApart = 6f;

    /// <summary>The longest it warns of a raid, in hours (the owner's card of 4 Dec 2026: up to a day).</summary>
    public int mostWarningHours = 24;
    /// <summary>How many times sooner it tells a contact apart with people at the receiver.</summary>
    public float keepersFaster = 2f;
    /// <summary>For how many hours what it last saw is still shown after its way home is lost.</summary>
    public float staleHours = 12f;
    /// <summary>What a shuttle between places shows a radar, in square metres.</summary>
    public float shuttleSquareMetres = 20f;

    /// <summary>How far it raises the noise of a band it sends on, in dB: in the quarter it looks at, and wherever else the sky brings it down (Radio 0.202.0, OH10).</summary>
    public float noiseInViewDb = 12f;
    public float noiseElsewhereDb = 4f;
    /// <summary>What a set close by hears of one that keeps to clear channels, in dB, and how many tiles close by is.</summary>
    public float noiseNearDb = 6f;
    public float noiseNearTiles = 3f;
    /// <summary>How often somebody writes about the noise, and how often somebody sends dots back at one on any frequency, in days; nought for never.</summary>
    public float complaintDays = 6f;
    public float dotsDays = 8f;
    /// <summary>The chance that it moves off when they do, and for how many hours it then keeps to clear channels.</summary>
    public float movesOffChance = 0.5f;
    public int movedOffHours = 8;

    /// <summary>How long a change of job takes, in hours: it watches nothing meanwhile (Radio 0.205.0, OH4).</summary>
    public float jobChangeHours = 1f;
    /// <summary>On the HF bands (OH9): what a clear channel is worth to a call through the sky it listens to, in dB; how many hours ahead it knows that sky; and the most places it tells of.</summary>
    public float clearChannelDb = 3f;
    public int bandsHoursAhead = 12;
    public int bandsMostPlaces = 24;

    static OverHorizonRulesDef? current;
    public static OverHorizonRulesDef Current => current ??= DefDatabase<OverHorizonRulesDef>.AllDefsListForReading is { Count: > 0 } all ? all[0] : new OverHorizonRulesDef();

    public OverHorizonFigures Figures => new(powerDbw, sendDbi, receiveDbi, dwellSeconds, lossDb, wantedDb);
    public RadarNoiseFigures Noise => new(noiseInViewDb, noiseElsewhereDb, noiseNearDb, noiseNearTiles);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (nearestKm <= 0f || farthestKm <= nearestKm) yield return "needs farthestKm above nearestKm above 0";
        if (quarterDegrees is <= 0f or > 360f || patchDegrees <= 0f || patchKm <= 0f) yield return "needs quarterDegrees (to 360), patchDegrees and patchKm above 0";
        if (leastTilesApart < 1f || mostTilesApart < leastTilesApart) yield return "needs mostTilesApart of at least leastTilesApart, which is 1 or more";
        if (noiseInViewDb < 0f || noiseElsewhereDb < 0f || noiseNearDb < 0f || noiseNearTiles < 0f) yield return "needs its noise figures to be 0 or more";
        if (movesOffChance is < 0f or > 1f || movedOffHours < 0) yield return "movesOffChance is a share from 0 to 1, and movedOffHours 0 or more";
        if (jobChangeHours < 0f || clearChannelDb < 0f || bandsHoursAhead < 1 || bandsMostPlaces < 1) yield return "needs jobChangeHours and clearChannelDb of 0 or more, and bandsHoursAhead and bandsMostPlaces of 1 or more";
        if (dwellSeconds <= 0f || keepersFaster < 1f || mostWarningHours < 1) yield return "needs dwellSeconds above 0, and keepersFaster and mostWarningHours of 1 or more";
    }
}

/// <summary>Which half of an over-the-horizon radar a site is.</summary>
public enum RadarSiteRole
{
    Sender,
    Receiver,
}

/// <summary>One of the things a radar site is built by: what it takes, how long, and how it looks once it stands.</summary>
public class RadarSiteStage
{
    [MustTranslate] public string label = "";
    public List<ThingDefCountClass> cost = new();
    /// <summary>Its work, in days of one person of middling skill at building.</summary>
    public float personDays = 6f;
    /// <summary>The Construction somebody there must have.</summary>
    public int skill;
    /// <summary>The site's picture on the world map once this stands.</summary>
    [NoTranslate] public string picture = "";
}

/// <summary>What a kind of place on the world map is as a radar site (Radio 0.200.0). All authored.</summary>
public class PhobosRadarSiteExtension : DefModExtension
{
    public RadarSiteRole role;
    public ResearchProjectDef? research;
    public List<RadarSiteStage> stages = new();
    /// <summary>How many stages raiders cannot carry off: its foundations.</summary>
    public int stagesThatStay = 1;
    public int serviceComponents = 2;
    /// <summary>The electricity it works from and is at its best with, in watts.</summary>
    public float leastWatts = 500f;
    public float fullWatts = 500f;
    /// <summary>The most generators it has room for.</summary>
    public int mostGenerators = 6;
    /// <summary>Other mods' generators that need nothing, by defName, beside every one with D'thorga Framework's radioisotope comp. Each must be one that can be packed up.</summary>
    [NoTranslate] public List<string> otherGenerators = new();
    /// <summary>The HF set it can send its picture home by: a ThingDef with a radio comp, never on a map. None: it has no HF.</summary>
    public ThingDef? hfRadio;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (stages.Count == 0) yield return "a radar site needs stages";
        if (stages.Exists(stage => stage.personDays <= 0f || stage.cost.Count == 0)) yield return "each stage of a radar site needs personDays above 0 and a cost";
        if (leastWatts <= 0f || fullWatts < leastWatts) yield return "a radar site needs fullWatts of at least leastWatts, which is above 0";
    }
}
