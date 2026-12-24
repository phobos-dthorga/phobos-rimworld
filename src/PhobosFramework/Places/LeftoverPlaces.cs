using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Logging;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Places;

/// <summary>
/// Maps left open after their place has gone from the world map (Framework 0.883.0; docs/development/leftover-places.md). First seen on 24 Dec
/// 2026: a satellite of another mod's was still watching a site when the gravship left it, that mod refused the map's removal, and after the next
/// load the map belonged to nowhere. Looking at it gave a black screen, and the storyteller's look over every map stopped at it.
/// <para>Whoever caused it, the player is told and offered to close it. Nothing is ever closed without their yes, and never with anyone of
/// theirs there. No Harmony patch: an alert, and one look a frame at the map in view.</para>
/// </summary>
public static class LeftoverPlaces
{
    static readonly Phobos.Logging.PhobosLog Logger = Logs.For("D'thorga Framework", "Leftover places");

    public static LeftoverState StateOf(Map map) =>
        LeftoverPlaceRule.Of(map.IsPocketMap, map.Parent != null, map.Parent is { Destroyed: true });

    /// <summary>The first map left over, or null.</summary>
    public static Map? First()
    {
        List<Map> maps = Find.Maps;
        for (int i = 0; i < maps.Count; i++)
            if (StateOf(maps[i]) != LeftoverState.None) return maps[i];
        return null;
    }

    /// <summary>
    /// The map in view cannot be drawn: look at another before the game tries to, and ask about it. The game's interface fails on such a map
    /// before it reaches its windows, so nothing could be asked while it stays in view.
    /// </summary>
    public static void TurnAway(Map lost)
    {
        Map? other = Find.Maps.Where(static m => StateOf(m) == LeftoverState.None && !m.IsPocketMap).OrderByDescending(static m => m.IsPlayerHome).FirstOrDefault();
        if (other != null) Current.Game.CurrentMap = other;
        else Find.World.renderer.wantedMode = WorldRenderMode.Planet;
        bool away = other != null ? Find.CurrentMap is { } now && StateOf(now) != LeftoverState.Lost : Find.World.renderer.wantedMode == WorldRenderMode.Planet;
        string where = other != null ? "map" : "world";
        if (Seen.WantsResult("framework.leftover-turned-away", away, null, where)) Seen.Result("framework.leftover-turned-away", away, null, lost.ToString(), where);
        Ask(lost);
    }

    /// <summary>Asks whether to close it, naming what would be lost; or says who is still there, and leaves it open.</summary>
    public static void Ask(Map map)
    {
        LeftoverState state = StateOf(map);
        if (state == LeftoverState.None || !Find.Maps.Contains(map)) return;
        string title = "PhobosLeftover_Title".Translate();
        string intro = (state == LeftoverState.Lost ? "PhobosLeftover_Lost".Translate() : "PhobosLeftover_Left".Translate(map.Parent.LabelCap.Named("PLACE"))).Resolve();
        List<Pawn> own = PlayersOwn(map);
        if (!LeftoverPlaceRule.MayClose(state, own.Count))
        {
            string names = own.Select(static p => p.LabelShortCap).ToCommaList(useAnd: true);
            Find.WindowStack.Add(new Dialog_MessageBox(intro + "\n\n" + "PhobosLeftover_StillThere".Translate(names.Named("NAMES")), title: title));
            return;
        }
        Find.WindowStack.Add(new Dialog_MessageBox(intro + "\n\n" + LeftBehind(map) + "\n\n" + "PhobosLeftover_Question".Translate(),
            "PhobosLeftover_Close".Translate(), () => Close(map), "GoBack".Translate(), title: title, buttonADestructive: true));
    }

    /// <summary>Closes it as the game closes any place, looking again first, and says how it went.</summary>
    static void Close(Map map)
    {
        if (!Find.Maps.Contains(map)) return;
        LeftoverState state = StateOf(map);
        if (!LeftoverPlaceRule.MayClose(state, PlayersOwn(map).Count))
        {
            Ask(map);
            return;
        }
        string name = map.ToString();
        Current.Game.DeinitAndRemoveMap(map, notifyPlayer: true);
        bool closed = !Find.Maps.Contains(map);
        if (Seen.WantsResult("framework.leftover-closed", closed)) Seen.Result("framework.leftover-closed", closed, null, name, state.ToString());
        if (closed)
        {
            Logger.Info("closed " + name + ", left open after its place had gone (" + state + ")");
            Messages.Message("PhobosLeftover_Closed".Translate(), MessageTypeDefOf.TaskCompletion, historical: false);
        }
        else
        {
            Logger.Warn(name + " belongs to no place, and another mod refused its removal");
            Messages.Message("PhobosLeftover_HeldOpen".Translate(), MessageTypeDefOf.RejectInput, historical: false);
        }
    }

    /// <summary>Everyone of the player's there, prisoners and vehicles too, and in the pocket maps that would close with it.</summary>
    static List<Pawn> PlayersOwn(Map map)
    {
        var found = new List<Pawn>();
        foreach (Map each in Find.Maps)
        {
            if (each != map && (each.Parent as PocketMapParent)?.sourceMap != map) continue;
            foreach (Pawn pawn in each.mapPawns.AllPawns)
                if (!pawn.Dead && (pawn.Faction == Faction.OfPlayer || pawn.HostFaction == Faction.OfPlayer)) found.Add(pawn);
        }
        return found;
    }

    static string LeftBehind(Map map)
    {
        var kinds = new Dictionary<string, (int Count, double Worth)>();
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver))
        {
            if (thing is Corpse) continue;
            Thing goods = thing.GetInnerIfMinified();
            kinds.TryGetValue(goods.def.LabelCap, out (int Count, double Worth) sum);
            kinds[goods.def.LabelCap] = (sum.Count + thing.stackCount, sum.Worth + thing.stackCount * (double)goods.def.BaseMarketValue);
        }
        (List<(string Name, int Count)> named, int more) = LeftoverPlaceRule.Goods(kinds);
        if (named.Count == 0) return "PhobosLeftover_Nothing".Translate();
        string text = "PhobosLeftover_Goods".Translate().Resolve();
        foreach ((string name, int count) in named) text += "\n  - " + "PhobosLeftover_GoodsLine".Translate(name.Named("THING"), count.Named("COUNT")).Resolve();
        return more > 0 ? text + "\n  - " + "PhobosLeftover_GoodsMore".Translate(more.Named("COUNT")).Resolve() : text;
    }
}

/// <summary>
/// Turns the view away from a map that cannot be drawn. It runs from the world's own frame update, which the game reaches before it updates its
/// maps; a game component's would not be reached, as the broken map stops the frame first. Saves nothing. <b>Cost:</b> a few comparisons a frame.
/// </summary>
public sealed class WorldComponent_PhobosLeftoverPlaces : WorldComponent
{
    public WorldComponent_PhobosLeftoverPlaces(World world) : base(world) { }

    public override void WorldComponentUpdate()
    {
        if (Current.ProgramState != ProgramState.Playing || WorldRendererUtility.WorldRendered) return;
        if (Find.CurrentMap is { } map && LeftoverPlaces.StateOf(map) == LeftoverState.Lost) LeftoverPlaces.TurnAway(map);
    }
}

/// <summary>A place left open after it has gone: a click asks whether to close it. Presentation only.</summary>
public class Alert_PhobosLeftoverPlace : Alert
{
    public Alert_PhobosLeftoverPlace()
    {
        defaultLabel = "PhobosLeftover_Alert".Translate();
        defaultPriority = AlertPriority.High;
    }

    public override AlertReport GetReport() => LeftoverPlaces.First() != null ? AlertReport.Active : AlertReport.Inactive;

    public override string GetJumpToTargetsText => "PhobosLeftover_AlertClick".Translate();

    public override TaggedString GetExplanation() => "PhobosLeftover_AlertDesc".Translate();

    protected override void OnClick()
    {
        if (LeftoverPlaces.First() is { } map) LeftoverPlaces.Ask(map);
    }
}
