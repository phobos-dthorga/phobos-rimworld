using HarmonyLib;
using Phobos.Framework.Buildings;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Shared;
using Verse;

namespace Phobos.Framework;

/// <summary>
/// D'thorga Framework's world part (Framework 0.957.0; docs/development/framework-homes.md, slice fh-s6): the world code the vehicle part and
/// D'thorga Signals and Society share, which no small mod uses. LoadFolders.xml loads this assembly only while Vehicle Framework, Signals and
/// Society or D'thorga Industry is active, so a player of one small mod gets none of its components, patches or changes to the world.
/// <para>It has no settings of its own: the Framework's settings window keeps them, since their saved keys are the core's, and shows them only
/// while this part is loaded (<see cref="FrameworkMod.World"/>). The core never names a class of this part: where it must ask something of it,
/// it asks through an interface or a hook this constructor fills.</para>
/// </summary>
public class WorldPartMod : Mod
{
    /// <summary>The Harmony ID is the Framework's packageId with the part's name; never change it once published.</summary>
    public const string HarmonyId = FrameworkMod.PackageId + ".World";

    public WorldPartMod(ModContentPack content) : base(content)
    {
        FrameworkMod.World = new Facts();
        // A build in stages in the core tells nobody by itself: the works others notice are kept here, with the knowledge kit.
        NoticedWorks.Register();
        // Nor does a works' smoke: who sees it from far is worked out here.
        SeenPlumes.Register();
        // A missile that leaves a town standing still costs it people: the town's losses are kept here.
        MissileStrikes.TownLost = static (town, people) => TownLosses.Struck(town, people);
        // A mission from a boat waits for her to reach her patrol box: boats and their boxes are kept here, the missions in the core.
        MissionWorker.WaitsForPlace = PatrolBoxes.Refusal;
        // A boat with missiles heard at sea, or placed by two bearings, is known to exist from then on: the hearing itself ends in hours.
        Sea.SeaFinding.AddHearer(Knowledge.KnownArms.HeardAtSea);
        // Each coastal town listens and looks out over its own water, for what is sent to sea to hide or to fight.
        Sea.ShoreWatch.Register();
        // Every large nuclear burst over the world is kept, other mods' too, for the fallout it lays on the farms downwind.
        WorldFallout.Register();
        // A boat with missiles is seen where she lies at another side's port, by the hour.
        PortCalls.Register();
        HarmonyPatchApplier.ApplyEach(new Harmony(HarmonyId), typeof(WorldPartMod).Assembly, FrameworkMod.LogPrefix);
    }

    /// <summary>What the core's settings window and load line ask of this part.</summary>
    sealed class Facts : IPhobosWorldPart
    {
        public void TerritoryStale() => WorldMap.Territory.MarkStale();
        public TerritoryFigures Territory => WorldMap.Territory.F;
        public bool TerritoryStandsDown => WorldMap.Territory.StandsDown;
        public float WayLossMost => PhobosWayFindingRulesDef.Current.maxLoss;
        public bool SkiesInUse => Skies.WorldComponent_PhobosSkies.InUse;

        public (double lumps, double share)? OreAt(RimWorld.Planet.PlanetTile tile, string ore)
        {
            // The share is of all the ore that ever lay here, so mining one metal out never makes another look like a main one (Framework 0.1062.0).
            return GroundSheets.OresOf(tile) is { } ground ? (ground.Lumps * ground.Richness, ground.ShareOf(ore) * ground.Held) : null;
        }
    }
}
