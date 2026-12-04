using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.UI;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Who one satellite of the player's serves now (Radio 0.139.0; docs/development/radio-everywhere.md, RV5; the owner's card of 2 Dec 2026, "Show who
/// it serves"): each home, far ground station, convoy and aircraft in touch with it, with what its best radio has to spare, the best first; and its buttons' path to the
/// home it hears best. Presentation reads it; it changes nothing and books nothing.
/// <para>Cost: nothing unless a satellite is selected. Then once in 250 ticks, one link budget for each antenna, convoy's radio and aircraft's radio
/// beneath it.</para>
/// </summary>
public static class SatelliteUsers
{
    /// <summary>One place in touch with a satellite: its best end there, the link, and whether it is a home.</summary>
    public sealed record User(RelayNode End, LinkEvaluation Link, bool Home);

    /// <summary>How long a satellite's list is kept, in ticks: its own look at where it stands.</summary>
    const int KeepTicks = WorldObject_PhobosSatellite.LookTicks;
    /// <summary>The most places its panel names (authored): the rest are counted.</summary>
    const int MostNamed = 6;

    static readonly Phobos.Framework.Persistence.TickCache<WorldObject_PhobosSatellite, IReadOnlyList<User>> kept = new(KeepTicks, 32);
    static readonly List<Func<IEnumerable<IReadOnlyList<RelayNode>>>> sources = new();

    /// <summary>Adds places with radios away from home, each as its ends (the vehicles tie-in: convoys and aircraft in flight).</summary>
    public static void Register(Func<IEnumerable<IReadOnlyList<RelayNode>>> places)
    {
        if (!sources.Contains(places)) sources.Add(places);
    }

    /// <summary>Everybody of the player's in touch with this satellite now, the most to spare first.</summary>
    public static IReadOnlyList<User> Of(WorldObject_PhobosSatellite satellite) => kept.Get(satellite, static sat =>
    {
        var users = new List<User>();
        if (sat.Node() is not { } node) return users;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && Best(FactionDoctors.StationEnds(map), node, home: true) is { } home) users.Add(home);
        // Radio 0.181.0: and the far ground stations that microwave links join to one.
        foreach (RelayNode ground in GroundStations.Relays())
            if (GroundStations.HomeOf((IGroundSite)ground.Owner).Home != null && Best(new[] { ground }, node, home: false) is { } far) users.Add(far);
        foreach (Func<IEnumerable<IReadOnlyList<RelayNode>>> source in sources)
            foreach (IReadOnlyList<RelayNode> place in source())
                if (Best(place, node, home: false) is { } away) users.Add(away);
        return users.OrderByDescending(user => user.Link.MarginDb).ToList();
    });

    static User? Best(IReadOnlyList<RelayNode> ends, RelayNode satellite, bool home)
    {
        User? best = null;
        foreach (RelayNode end in ends)
            if (LinkBudgetService.EvaluateWorld(end, satellite, RadioRulesDef.Current) is { InTouch: true } link && (best == null || link.MarginDb > best.Link.MarginDb))
                best = new User(end, link, home);
        return best;
    }

    /// <summary>The panel's lines while it works: whom it hears, and the calls through it.</summary>
    public static string Text(WorldObject_PhobosSatellite satellite)
    {
        IReadOnlyList<User> users = Of(satellite);
        string line = "PhobosRadioSat_HearsNobody".Translate().Resolve();
        if (users.Count > 0)
        {
            List<string> named = users.Take(MostNamed).Select(user => "PhobosRadioSat_HearsOne".Translate(user.End.Label.Named("PLACE"), user.Link.Band.label.Named("BAND"),
                user.Link.MarginDb.ToString("0").Named("MARGIN")).Resolve()).ToList();
            if (users.Count > MostNamed) named.Add("PhobosRadioSat_HearsMore".Translate((users.Count - MostNamed).Named("COUNT")).Resolve());
            line = "PhobosRadioSat_Hears".Translate(string.Join("; ", named).Named("PLACES")).Resolve();
            if (Seen.Wants("radio.satellite-users")) Seen.Note("radio.satellite-users", null, satellite.Label + ": " + string.Join("; ", named));
        }
        string calls = RelayNodes.UseLine(satellite, satellite.RelayChannels) ?? "PhobosRadioSat_NoCalls".Translate().Resolve();
        return line + "\n" + calls;
    }

    /// <summary>The radio's button: its bars by the home it hears best, opening that hop seen from the side.</summary>
    public static Gizmo Button(WorldObject_PhobosSatellite satellite)
    {
        User? home = Of(satellite).FirstOrDefault(user => user.Home);
        string line = home == null ? "PhobosRadioSat_NoHomeHeard".Translate().Resolve()
            : "PhobosRadioSat_HomeHeard".Translate(home.End.Label.Named("HOME"), home.Link.Band.label.Named("BAND"), home.Link.MarginDb.ToString("0").Named("MARGIN")).Resolve();
        return WorldLinkGizmo.Make(satellite.Label, home?.Link.Outcome, line, () => Paths(satellite));
    }

    static readonly List<WorldLinkPath> built = new();
    static object? builtFrom;

    /// <summary>The hop between the home it hears best and the satellite, for the link sheet; laid out again only when its list is worked out afresh.</summary>
    static IReadOnlyList<WorldLinkPath> Paths(WorldObject_PhobosSatellite satellite)
    {
        IReadOnlyList<User>? users = satellite.Destroyed ? null : Of(satellite);
        if (ReferenceEquals(users, builtFrom) && users != null) return built;
        built.Clear();
        builtFrom = users;
        if (users?.FirstOrDefault(user => user.Home) is { } home && satellite.Node() is { } node) built.Add(WorldLinkPath.For(home.End, node, RadioRulesDef.Current));
        return built;
    }
}
