using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using IRBM;
using LudeonTK;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Irbm;

/// <summary>
/// For trying our interceptors against InterRim Ballistic Missile's warheads without waiting for an enemy to choose to fire (Signals and Society
/// 0.515.0; docs/development/strategic-submarine-tubes.md, TB25). It launches one of IRBM's own tactical missiles through IRBM's own
/// <c>AIFactionMissileUtility.LaunchMissile</c>, from the nearest hostile town at this map, as IRBM's tactical strike incident would; it changes
/// the running game, as its name says.
/// </summary>
public static class IrbmDebugActions
{
    const string Category = "Phobos Radio";

    static readonly MethodInfo? Launch = AccessTools.Method("IRBM.AIFactionMissileUtility:LaunchMissile");

    [DebugAction(Category, "Missiles: an InterRim Ballistic Missile warhead at this colony", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void IrbmMissileHere()
    {
        Map map = Find.CurrentMap;
        Settlement? from = Find.WorldObjects.Settlements
            .Where(town => town.Faction is { } faction && faction.HostileTo(Faction.OfPlayer) && WorldPlaces.SameLayer(town.Tile, map.Tile))
            .OrderBy(town => WorldPlaces.TilesApart(town.Tile, map.Tile)).FirstOrDefault();
        if (from == null)
        {
            Log.Message("[D'thorga Signals and Society] No town of a hostile faction is on this map's layer of the world.");
            return;
        }
        // Any faction's tactical warhead and a body that carries it: a test, so IRBM's per-faction lists are not asked.
        MissileWarheadDef? warhead = AIFactionMissileUtility.SelectWarheadByTechLevel(null, TechLevel.Archotech, "Tactical");
        MissileBodyDef? body = AIFactionMissileUtility.SelectBodyByTechLevel(null, TechLevel.Archotech, warhead);
        if (warhead == null || body == null)
        {
            Log.Message("[D'thorga Signals and Society] InterRim Ballistic Missile has no tactical warhead and body an AI may use.");
            return;
        }
        IntVec3 cell = AIFactionMissileUtility.SelectImpactCell(map, warhead.drill);
        // Called by name: its aim-point parameter is a Unity type of an assembly this project does not reference, so it is left to its
        // default (aim at the tile's centre), as IRBM's own incidents leave it.
        if (Launch == null)
        {
            Log.Message("[D'thorga Signals and Society] InterRim Ballistic Missile's AIFactionMissileUtility.LaunchMissile was not found.");
            return;
        }
        object[] arguments = Launch.GetParameters().Select(static p => p.HasDefaultValue ? p.DefaultValue! : Type.Missing).ToArray();
        arguments[0] = from.Faction;
        arguments[1] = body;
        arguments[2] = warhead;
        arguments[3] = from.Tile;
        arguments[4] = map.Tile;
        arguments[5] = cell;
        arguments[arguments.Length - 1] = map.Parent;
        Launch.Invoke(null, arguments);
        Log.Message($"[D'thorga Signals and Society] {body.label} ({warhead.label}) launched from {from.LabelCap} ({from.Faction.Name}) at this map, "
            + $"{WorldPlaces.TilesApart(from.Tile, map.Tile)} tiles off.");
    }
}
