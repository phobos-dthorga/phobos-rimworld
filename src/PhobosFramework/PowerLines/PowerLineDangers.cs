using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Incidents;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// What else can befall a line (Framework 0.457.0; docs/development/remote-power.md, RP9 and RP10; the owner's card of 4 Dec 2026: each with its own setting, and off at first): a fallen wire that sets dry country
/// alight, and hostile towns that cut a line near them or take power from it. Nobody is told of a tap: it shows as a loss the wire does not explain, until somebody goes over the line.
/// Since 0.462.1 the storyteller has a say in what enemies do (<see cref="StoryMercy"/>; the owner, 5 Dec 2026: "Have them follow the storyteller"), and none in a wire that falls or burns.
/// <para>Cost: nothing with the settings off. Otherwise once a day, each hostile town against each stretch.</para>
/// </summary>
public static class PowerLineDangers
{
    static PhobosPowerLineRulesDef Rules => PhobosPowerLineRulesDef.Current;
    static FrameworkSettings Settings => FrameworkMod.Settings;

    // ---- Fire ----

    /// <summary>The hottest it gets at a place in the day to come.</summary>
    static float Hottest(PlanetTile tile)
    {
        var temperatures = Find.World.GetComponent<TileTemperaturesComp>();
        return Enumerable.Range(0, 8).Max(step => temperatures.OutdoorTemperatureAt(tile, GenTicks.TicksAbs + step * GenDate.TicksPerDay / 8));
    }

    static bool Catches(PlanetTile tile) => Rand.Chance((float)PowerLineLifeRule.FireChance(Hottest(tile), Find.WorldGrid[tile]?.rainfall ?? 0f, Rules.fireNoneBelowC, Rules.fireMostAtC, Rules.fireMostChance));

    /// <summary>
    /// A stretch has come down: whether it sets the country alight, and what that does. Returns what to add to the letter, or null for no fire. A line that carried nothing makes no sparks, so one can be switched off
    /// on the worst days.
    /// </summary>
    internal static string? Burn(WorldComponent_PhobosPowerLines lines, PowerSpan span, bool carried, bool certain)
    {
        if (!certain && (!Settings.powerLinesBurn || !carried || !Catches(span.a))) return null;
        var rules = Rules;
        // Along the line: the poles burn, and the next stretches come down with them.
        var burnt = new List<PowerSpan> { span };
        var ends = new List<PlanetTile> { span.a, span.b };
        for (int i = 0; i < rules.firePoles; i++)
        {
            if (!Rand.Chance(rules.firePoleChance) || ends.SelectMany(lines.TouchingAll).FirstOrDefault(static next => next.Live) is not { } next) break;
            next.down = true;
            burnt.Add(next);
            ends.Add(next.a);
            ends.Add(next.b);
        }
        var said = new List<string> { "PhobosLine_Fire".Translate(burnt.Count.Named("COUNT")).Resolve() };

        // At a home of ours where a burning stretch ends: the fire comes in from that side.
        foreach (Map home in Find.Maps.Where(map => map.IsPlayerHome && !map.IsPocketMap && ends.Contains(map.Tile)))
        {
            PlanetTile from = burnt.First(one => one.Touches(home.Tile)).Other(home.Tile);
            NamedArgument name = home.Parent.LabelCap.Named("HOME");
            if (home.weatherManager.RainRate > 0.1f) said.Add("PhobosLine_FireRained".Translate(name).Resolve());
            else if (Light(home, Rot4.FromAngleFlat(Find.WorldGrid.GetHeadingFromTo(home.Tile, from))) > 0) said.Add("PhobosLine_FireHome".Translate(name).Resolve());
        }

        // Near a town of somebody's: they know whose wire it was.
        foreach (IGrouping<Faction, Settlement> whose in PowerTowns.Near(ends.Distinct().ToList()).Where(static town => !town.Faction.HostileTo(Faction.OfPlayer)).GroupBy(static town => town.Faction).ToList())
        {
            whose.Key.TryAffectGoodwillWith(Faction.OfPlayer, rules.fireGoodwill, canSendMessage: false, canSendHostilityLetter: true, PowerLineDefOf.PhobosFramework_PowerLineFire);
            said.Add("PhobosLine_FireTown".Translate(whose.First().LabelCap.Named("TOWN"), whose.Key.Name.Named("FACTION"), rules.fireGoodwill.ToStringWithSign().Named("GOODWILL")).Resolve());
        }
        if (Seen.Wants("framework.power-line", null, "fire")) Seen.Note("framework.power-line", null, WorldPlaces.Describe(span.a) + ", " + burnt.Count + " stretches", "fire");
        return string.Join("\n\n", said);
    }

    static int Light(Map home, Rot4 side)
    {
        int lit = 0;
        for (int i = 0; i < Rules.fireSpots; i++)
            if (CellFinder.TryFindRandomEdgeCellWith(cell => !cell.Fogged(home) && FireUtility.ChanceToStartFireIn(cell, home) > 0f, home, side, 0f, out IntVec3 spot)
                && FireUtility.TryStartFireIn(spot, home, Rules.fireSize, null)) lit++;
        return lit;
    }

    // ---- Enemies ----

    static bool Hostile(Settlement town) => town.Faction is { IsPlayer: false, defeated: false } faction && faction.HostileTo(Faction.OfPlayer);

    /// <summary>Whether it comes to it today. Asked of the storyteller each time, so that what one town has just done keeps the next from doing it the same day.</summary>
    static bool Comes(float everyDays) => Rand.Chance(StoryMercy.Share() / everyDays);

    /// <summary>One day of every hostile town near a line or a power place.</summary>
    internal static void Day(WorldComponent_PhobosPowerLines lines)
    {
        if (!Settings.powerLinesCut && !Settings.powerLinesTapped) return;
        foreach (Settlement town in Find.WorldObjects.Settlements.Where(Hostile).ToList())
        {
            List<PowerSpan> near = lines.Spans.Where(span => span.Live && WorldPlaces.TilesApart(span.a, town.Tile) <= Rules.enemyTiles).ToList();
            if (Settings.powerLinesCut && Comes(Rules.cutEveryDays) && Cut(lines, town, near)) StoryMercy.Note();
            if (Settings.powerLinesTapped && Comes(Rules.tapEveryDays) && Tap(lines, town, near)) StoryMercy.Note();
        }
    }

    /// <summary>Whether the colony's people are at a place, so that nobody dares to touch what stands there.</summary>
    static bool Watched(PlanetTile tile) => Find.WorldObjects.ObjectsAt(tile).Any(static here => here.Faction == Faction.OfPlayer && here is Caravan or MapParent { HasMap: true });

    /// <summary>They cut a stretch, or pull down a power place nobody guards. False where they find neither.</summary>
    static bool Cut(WorldComponent_PhobosPowerLines lines, Settlement town, List<PowerSpan> near)
    {
        List<PowerSpan> open = near.Where(static span => span.Live && !Watched(span.a) && !Watched(span.b)).ToList();
        List<WorldObject_PhobosPowerStation> stations = lines.Stations.Where(station => station.WorthWrecking && WorldPlaces.TilesApart(station.Tile, town.Tile) <= Rules.enemyTiles).ToList();
        if (stations.Count > 0 && (open.Count == 0 || Rand.Chance(Rules.wreckRatherThanCut))) stations.RandomElement().Wreck(town.Faction);
        else if (open.Count > 0) lines.Fall(open.RandomElement(), town);
        else return false;
        return true;
    }

    /// <summary>They hang a wire of their own on it. No people have more than one tap, and only a line that carries something is worth it.</summary>
    static bool Tap(WorldComponent_PhobosPowerLines lines, Settlement town, List<PowerSpan> near)
    {
        if (lines.Spans.Any(span => span.tappedBy == town.Faction)
            || !near.Where(static span => span.Live && span.tappedBy == null && span.flow is { Flow: > 0 }).TryRandomElement(out PowerSpan chosen)) return false;
        (chosen.tappedBy, chosen.tapWatts) = (town.Faction, Rules.tapWatts.RandomInRange / 100 * 100);
        lines.Changed();
        if (Seen.Wants("framework.power-line", null, "tapped")) Seen.Note("framework.power-line", null, WorldPlaces.Describe(chosen.a) + ", " + chosen.tapWatts + " W, " + town.Faction.Name, "tapped");
        return true;
    }

    /// <summary>Somebody works at a stretch: what hangs on it is found and taken off.</summary>
    internal static void Look(WorldComponent_PhobosPowerLines lines, PowerSpan span)
    {
        if (span.tappedBy is not { } who) return;
        int watts = span.tapWatts;
        (span.tappedBy, span.tapWatts) = (null, 0);
        lines.Changed();
        Find.LetterStack.ReceiveLetter("PhobosLine_TapFoundLabel".Translate(), "PhobosLine_TapFound".Translate(WorldPlaces.Describe(span.a).Named("PLACE"), who.Name.Named("FACTION"),
            LineText.Watts(watts).Named("WATTS")), LetterDefOf.NeutralEvent, new GlobalTargetInfo(span.a));
        if (Seen.Wants("framework.power-line", null, "tap found")) Seen.Note("framework.power-line", null, WorldPlaces.Describe(span.a), "tap found");
    }

    // ---- For trying them ----

    static string Dev(WorldComponent_PhobosPowerLines lines, System.Func<WorldComponent_PhobosPowerLines, Settlement, List<PowerSpan>, bool> what, string done, string none) =>
        Find.WorldObjects.Settlements.Where(Hostile).TryRandomElement(out Settlement town) && what(lines, town, lines.Spans.Where(static span => span.Live).ToList()) ? done : none;

    internal static string DevCut(WorldComponent_PhobosPowerLines lines) => Dev(lines, Cut, "Cut.", "No enemy town, or no line away from your people.");

    internal static string DevTap(WorldComponent_PhobosPowerLines lines) => Settings.powerLinesTapped ? Dev(lines, Tap, "Tapped, somewhere.", "No enemy town without a tap, or no line that carries power.")
        : "Switch on the setting \"Enemies tap power lines\" first: a tap takes nothing without it.";

    internal static string DevBurn(WorldComponent_PhobosPowerLines lines)
    {
        if (!lines.Spans.Where(static span => span.Live).TryRandomElement(out PowerSpan span)) return "No line stands.";
        lines.Fall(span, burns: true);
        return "Burning.";
    }
}
