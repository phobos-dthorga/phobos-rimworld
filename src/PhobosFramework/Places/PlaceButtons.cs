using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Places;

public class WorldObjectCompProperties_PhobosPlaceRest : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosPlaceRest() => compClass = typeof(WorldObjectComp_PhobosPlaceRest);
}

/// <summary>
/// A place's orders on the world map (Framework 0.726.0; PS14 in docs/development/places-that-sleep.md): <b>Let this place rest</b>, greyed with
/// the first reason it may not, and <b>Wake</b> while it rests; and its line on the pane saying since when it rests. Presentation only:
/// <see cref="PlaceRest"/> decides. It saves nothing and does nothing each tick.
/// <para>Shown on the world map only, where a place can be chosen without looking at it: looking at its map wakes it. Hidden on a place with no
/// map, as there is nothing there to rest (the rule's "it cannot exist in this game").</para>
/// </summary>
public class WorldObjectComp_PhobosPlaceRest : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (parent is not MapParent { HasMap: true, Map: { } map } || Find.WorldSelector.SingleSelectedObject != parent) yield break;
        if (PlaceRest.IsResting(map))
        {
            yield return PlaceButtons.Wake(map);
            yield break;
        }
        yield return PlaceButtons.Rest(map);
    }

    public override string CompInspectStringExtra() =>
        parent is MapParent { HasMap: true, Map: { } map } && PlaceRest.IsResting(map) ? PlaceButtons.RestingLine(map) : "";
}

/// <summary>The orders' buttons and the pane's line. Presentation only.</summary>
public static class PlaceButtons
{
    static readonly Texture2D RestIcon = ContentFinder<Texture2D>.Get("Phobos/Framework/UI/Places/PlaceRest", reportFailure: false) ?? BaseContent.WhiteTex;
    static readonly Texture2D WakeIcon = ContentFinder<Texture2D>.Get("Phobos/Framework/UI/Places/PlaceWake", reportFailure: false) ?? RestIcon;

    public static Command_Action Rest(Map map)
    {
        var command = new Command_Action
        {
            defaultLabel = "PhobosPlaces_Rest".Translate(),
            defaultDesc = RestDesc(map),
            icon = RestIcon,
            action = () =>
            {
                if (!PlaceRest.TryRest(map, RestHow.ByOrder, out string? why) && why != null)
                    Messages.Message(why, map.Parent, MessageTypeDefOf.RejectInput, historical: false);
            },
        };
        string? refusal = PlaceRest.Refusal(map, byOrder: true);
        if (refusal != null) command.Disable(refusal);
        return command;
    }

    public static Command_Action Wake(Map map) => new()
    {
        defaultLabel = "PhobosPlaces_Wake".Translate(),
        defaultDesc = "PhobosPlaces_WakeDesc".Translate(),
        icon = WakeIcon,
        action = () => PlaceRest.Wake(map, WakeCause.Order),
    };

    /// <summary>The order's text, with the days of food its storage holds now (PS14), counted at most once a game hour.</summary>
    static string RestDesc(Map map)
    {
        string text = "PhobosPlaces_RestDesc".Translate().Resolve();
        Rules.RoomCensus census = Settling.Census.Recent(map);
        if (FrameworkMod.Settings.placesPeopleLiveBySums && Settling.SettleWords.Food(census) is { } food) text += "\n\n" + food;
        if (FrameworkMod.Settings.placesPeopleLiveBySums && Settling.SettleWords.Feed(census) is { } feed) text += "\n" + feed;
        return text;
    }

    /// <summary>"Resting since ...": the date and hour at the place's own longitude, as the game writes dates.</summary>
    public static string SinceLine(Map map)
    {
        PhobosPlace? place = GameComponent_PhobosPlaces.Current?.Of(map);
        if (place == null) return "PhobosPlaces_RestingLine".Translate("?".Named("SINCE"));
        Vector2 where = Find.WorldGrid.LongLatOf(map.Tile);
        string since = GenDate.DateFullStringWithHourAt(GenDate.TickGameToAbs(place.since), where);
        return place.how == RestHow.ByItself
            ? "PhobosPlaces_RestingLineByItself".Translate(since.Named("SINCE"))
            : "PhobosPlaces_RestingLine".Translate(since.Named("SINCE"));
    }

    /// <summary>The pane's line: since when, and the days of food its storage held when it went to rest.</summary>
    public static string RestingLine(Map map)
    {
        string line = SinceLine(map);
        if (FrameworkMod.Settings.placesPeopleLiveBySums && GameComponent_PhobosPlaces.Current?.Of(map) is { } place
            && Settling.SettleWords.Food(place.census) is { } food)
            line += " " + food;
        return line;
    }
}

/// <summary>Puts the orders on every kind of place that can hold a map. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class PlaceButtonsStartup
{
    static PlaceButtonsStartup()
    {
        InspectTabBase tab = InspectTabManager.GetSharedInstance(typeof(WITab_PhobosPlace));
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
        {
            if (def.worldObjectClass == null || !typeof(MapParent).IsAssignableFrom(def.worldObjectClass)) continue;
            if (!def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosPlaceRest)) def.comps.Add(new WorldObjectCompProperties_PhobosPlaceRest());
            // The place's tab (PS14): shown only while it rests.
            if (!(def.inspectorTabsResolved ??= new List<InspectTabBase>()).Contains(tab)) def.inspectorTabsResolved.Add(tab);
        }
    }
}
