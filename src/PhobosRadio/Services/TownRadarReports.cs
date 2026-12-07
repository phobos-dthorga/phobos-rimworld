using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A town's radar report, as a home's radar picture holds it: what flew near the town when it wrote, placed to about a tile, which grows old and is let go once stale.</summary>
public sealed class TownRadarPicture : SentPicture
{
    readonly string town;

    public TownRadarPicture(string town, int taken)
    {
        this.town = town;
        TakenTick = taken;
    }

    /// <summary>A report does not come again by itself: it shows what it held, and the picture lets it go once stale.</summary>
    public override bool Coming => false;
    public override bool Rough => true;
    public override string? ReportedBy => town;
    public override bool Sees(RadarTarget target, RadioRulesDef rules) => false;
}

/// <summary>
/// Reports back (Radio 0.309.0; docs/development/radio-mail-answers.md, MA24): a trusted town (MA14) with a radar (an industrial or more advanced town with a radio [A]) sends the
/// colony's nearest home with a station what flies near it, beyond that home's own reach: marks on the world map and the scope, each placed to about a tile, with its age, until
/// they go stale (the over-the-horizon rules' <see cref="OverHorizonRulesDef.staleHours"/>). A home with no radar of its own has them too.
/// The reports are held for the session only, not saved: a stale one is let go within hours in any case.
/// <para>Cost: once a game day, a look along the ties for trusted towns, and for each the list of what is in flight (collected once a tick anyway), by distance. The radar picture
/// asks for the reports every 250 ticks: a list for the home.</para>
/// </summary>
public static class TownRadarReports
{
    /// <summary>How far a town's radar sees, and how far from the home a thing must be to be worth reporting, in world tiles [A].</summary>
    public const int TownRadarTiles = 8, BeyondTiles = 4;

    static readonly Dictionary<int, Dictionary<int, TownRadarPicture>> byHome = new();
    static Game? game;

    static Dictionary<int, Dictionary<int, TownRadarPicture>> Held
    {
        get
        {
            if (game != Current.Game)
            {
                byHome.Clear();
                game = Current.Game;
            }
            return byHome;
        }
    }

    /// <summary>Whether a town has a radar to report from.</summary>
    public static bool HasRadar(Settlement town) => town.Faction is { } faction && faction.def.techLevel >= TechLevel.Industrial && SettlementRadios.EndOf(town) != null;

    /// <summary>Once a game day: each trusted town with a radar sends what it sees beyond the reach of the nearest home with a station.</summary>
    internal static void Daily()
    {
        List<Map> homes = Find.Maps.Where(static map => map.IsPlayerHome && map.Parent != null && SatelliteMail.HasStation(map)).ToList();
        if (homes.Count == 0) return;
        List<RadarTarget> flying = RadarTargets.InFlight();
        int now = Find.TickManager.TicksGame;
        foreach (MailTie tie in MailTies.All)
        {
            if (tie.b != null || tie.a is not Settlement { Destroyed: false, Faction: { IsPlayer: false } faction } town || faction.HostileTo(Faction.OfPlayer)
                || !FactionDoctors.Talks(faction) || !TownPost.Holds(town) || !HasRadar(town)) continue;
            Map home = homes.MinBy(map => Find.WorldGrid.ApproxDistanceInTiles(map.Tile, town.Tile))!;
            var picture = new TownRadarPicture(town.LabelCap, now);
            foreach (RadarTarget target in flying)
                if (target.Tile.Valid && WorldPlaces.SameLayer(town.Tile, target.Tile) && Find.WorldGrid.ApproxDistanceInTiles(town.Tile, target.Tile) <= TownRadarTiles
                    && Find.WorldGrid.ApproxDistanceInTiles(home.Tile, target.Tile) > BeyondTiles)
                    picture.Held.Add(target);
            if (!Held.TryGetValue(home.uniqueID, out Dictionary<int, TownRadarPicture>? reports)) Held[home.uniqueID] = reports = new Dictionary<int, TownRadarPicture>();
            if (picture.Held.Count == 0)
            {
                reports.Remove(town.ID);
                continue;
            }
            reports[town.ID] = picture;
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTownRadar_Log".Translate(town.LabelCap.Named("TOWN"), picture.Held.Count.Named("COUNT"), home.Parent.LabelCap.Named("HOME")).Resolve());
            if (Seen.Wants("radio.town-radar", null, null))
                Seen.Note("radio.town-radar", null, town.LabelCap + " to " + home.Parent.LabelCap, null, new[] { new KeyValuePair<string, double>("marks", picture.Held.Count) });
        }
    }

    /// <summary>The reports a home holds, for its radar picture.</summary>
    internal static void Collect(Map home, List<SentPicture> into)
    {
        if (Held.TryGetValue(home.uniqueID, out Dictionary<int, TownRadarPicture>? reports)) into.AddRange(reports.Values);
    }
}

/// <summary>Gives the towns' reports to each home's radar picture (Radio 0.309.0, MA24).</summary>
public sealed class TownRadarSource : ISentPictureSource
{
    public void Collect(Map home, List<SentPicture> into) => TownRadarReports.Collect(home, into);
}

[StaticConstructorOnStartup]
static class TownRadarStartup
{
    static TownRadarStartup() => RadarTargets.Register(new TownRadarSource());
}
