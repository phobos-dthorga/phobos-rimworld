using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What is wrong with a dock's or a ship's Def, in words for the modder who wrote it.</summary>
/// <param name="Text">What is wrong and what to write instead.</param>
/// <param name="Stops">Whether the ship is left out of every dock's buttons for it: laid down as it is, it would go wrong.</param>
public readonly record struct DockFault(string Text, bool Stops = false);

/// <summary>A dock's gate, as its Def gives it.</summary>
/// <param name="HasComp">It carries the comp that floods and drains the basin.</param>
/// <param name="TicksRarely">Its tickerType is Rare, the only one the pumps run on.</param>
/// <param name="Water">Its waterTerrain's name, or null.</param>
/// <param name="GetsPumps">Pumps are built in, or an upgrade it can take grants them.</param>
/// <param name="SaidLength">Its largestLength and <paramref name="SaidBeam"/> as written; 0 for whatever fits the basin.</param>
/// <param name="Extensions">How many PhobosDryDockExtensions it has: two where it added its own to its parent's, and only the parent's is read.</param>
public sealed record DockDef(string Name, bool HasComp, bool TicksRarely, bool HasFloor, string? Water, bool WaterTemporary, bool WaterSailed, bool WaterTakesFloor,
    bool GetsPumps, float FloodRate, float DrainRate, bool HasPlaceWorker, int BasinWidth, int BasinLength, int GateDepth, int SaidLength, int SaidBeam,
    int Extensions = 1)
{
    /// <summary>The rows behind the gate: what a hull has to lie in.</summary>
    public int Room => BasinLength - GateDepth;
    public int LongestHull => DryDockRule.LargestHull(SaidLength, Room);
    public int BroadestHull => DryDockRule.LargestHull(SaidBeam, BasinWidth);
    public bool Takes(int beam, int length) => DryDockRule.Takes(beam, length, BroadestHull, LongestHull);
}

/// <summary>A ship built in a dock, as its Def and its frame's give it.</summary>
/// <param name="Boat">Its vehicleType is Sea.</param>
/// <param name="Wide">Its size's first number, and <paramref name="Long"/> its second.</param>
/// <param name="OnMenu">Its own blueprint is on the build menu, so it can be built whole beside the dock.</param>
/// <param name="Frame">The frame it names, or null.</param>
/// <param name="FrameStages">How many stages the frame has; -1 where it is not a frame built in stages.</param>
/// <param name="FrameBecomes">What the frame becomes: this ship where it was left out.</param>
/// <param name="FrameOnMenu">The frame is on the build menu, so it can be set down outside a dock.</param>
/// <param name="SaidAfter">The frame's stagesAfter, and <paramref name="SaidBefore"/> the ship's stagesBefore, as written; 0 where left out.</param>
/// <param name="YardStages">How many stages are worked round the ship once it is a vehicle.</param>
/// <param name="NoDocks">What its list of docks names that is no dock.</param>
/// <param name="Extensions">How many PhobosDockBuiltExtensions it has: two where it added its own to its parent's, and only the parent's is read.</param>
public sealed record DockShipDef(string Name, bool Boat, int Wide, int Long, bool OnMenu, string? Frame, int FrameStages, int FrameWide, int FrameLong, string? FrameBecomes,
    bool FrameOnMenu, int SaidAfter, int SaidBefore, int YardStages, IReadOnlyList<string> NoDocks, int Extensions = 1);

/// <summary>
/// The contract that lets another author's ship be built in stages in a dock (YD32 to YD34 of docs/development/strategic-submarine-yard.md; Framework
/// 0.945.0; docs/modding/ships-in-a-dock.md): what each Def must say, checked together at start-up, since no one of them can see the others. Game-free:
/// the game side reads the Defs, and logs what this answers as the game logs a config error.
/// </summary>
public static class DockContractRule
{
    /// <summary>What is wrong with a dock's gate.</summary>
    public static List<DockFault> Of(DockDef dock)
    {
        var faults = new List<DockFault>();
        void Fault(string text) => faults.Add(new DockFault(text));
        if (dock.Extensions > 1)
        {
            // Everything read of it is its parent's, so nothing more said of it would be true.
            faults.Add(Twice("PhobosDryDockExtension"));
            return faults;
        }
        if (!dock.HasComp) Fault("a dock needs the comp Phobos.VehicleSystems.CompProperties_PhobosDryDock, which floods and drains it");
        if (!dock.TicksRarely) Fault("a dock needs <tickerType>Rare</tickerType>, or its pumps never run");
        if (!dock.HasFloor) Fault("a dock needs a floorTerrain: the floor every cell of its basin must have");
        if (dock.Water == null) Fault("a dock needs a waterTerrain: the water laid over its floor while it is flooded");
        else
        {
            if (!dock.WaterTemporary) Fault("its waterTerrain " + dock.Water + " needs <temporary>true</temporary>, so it can be laid over the floor and taken off again");
            if (!dock.WaterSailed) Fault("its waterTerrain " + dock.Water + " needs the tag Water, or no boat can sail on it");
            if (dock.WaterTakesFloor) Fault("its waterTerrain " + dock.Water + " takes the dock's floor away each time it floods: set destroysFloors to false in its tempTerrain");
        }
        if (!dock.GetsPumps)
            Fault("nothing gives it pumps, so it can never flood: write <pumpsBuiltIn>true</pumpsBuiltIn>, or give it CompProperties_PhobosBuildingUpgrades and add it to the buildings of an upgrade that grants PhobosDryDockPumps");
        if (dock.FloodRate <= 0f || dock.DrainRate <= 0f) Fault("floodCellsPerHour and drainCellsPerHour need to be above 0");
        if (!dock.HasPlaceWorker) Fault("a dock needs the place worker Phobos.VehicleSystems.PlaceWorker_PhobosDryDock, which shows its basin and refuses a gate with no water beyond it");
        if (dock.Room <= 0) Fault("its basinLength of " + dock.BasinLength + " leaves no room behind a gate " + dock.GateDepth + " deep: the gate's own rows count");
        else
        {
            if (dock.SaidLength > dock.Room) Fault("its largestLength of " + dock.SaidLength + " is more than the " + dock.Room + " cells behind its gate");
            if (dock.SaidBeam > dock.BasinWidth) Fault("its largestBeam of " + dock.SaidBeam + " is more than the basin's " + dock.BasinWidth + " cells, which is its gate's width");
        }
        return faults;
    }

    /// <summary>What is wrong with a ship that names its frame, given every dock it may be built in (all there are, where it lists none).</summary>
    public static List<DockFault> Of(DockShipDef ship, IReadOnlyList<DockDef> docks)
    {
        var faults = new List<DockFault>();
        void Fault(string text, bool stops = false) => faults.Add(new DockFault(text, stops));
        if (ship.Extensions > 1)
        {
            faults.Add(Twice("PhobosDockBuiltExtension"));
            return faults;
        }
        if (ship.Frame == null)
        {
            Fault("PhobosDockBuiltExtension names no frame: write <frame>, the ThingDef it is built as in stages", stops: true);
            return faults;
        }
        if (ship.FrameStages <= 0)
            Fault("its frame " + ship.Frame + " is not built in stages: it needs the thingClass Phobos.Framework.Buildings.Building_PhobosStagedBuild, and PhobosStagedBuildExtension with at least one stage", stops: true);
        if (ship.FrameBecomes != null && ship.FrameBecomes != ship.Name)
            Fault("its frame " + ship.Frame + " becomes " + ship.FrameBecomes + ": a frame builds one ship. Give this one a frame of its own; or, if it only inherited the extension, empty its modExtensions with Inherit=\"False\"", stops: true);
        if (!ship.Boat) Fault("a ship built in a dock floats out of it: it needs <vehicleType>Sea</vehicleType>", stops: true);
        if (ship.Wide > ship.Long) Fault("it is wider than it is long: a hull's length is its size's second number, as " + Size(ship.Long, ship.Wide), stops: true);
        if (ship.FrameWide != ship.Wide || ship.FrameLong != ship.Long)
            Fault("it is " + Size(ship.Wide, ship.Long) + " and its frame " + ship.Frame + " is " + Size(ship.FrameWide, ship.FrameLong) + ": they must be the same size", stops: true);
        foreach (string name in ship.NoDocks) Fault("its docks name " + name + ", which is no dock: it has no PhobosDryDockExtension");
        // Where every dock it names is none, that was said above.
        if (Fits(ship, docks) == 0 && (docks.Count > 0 || ship.NoDocks.Count == 0))
            Fault(docks.Count == 0 ? "there is no dock to build it in: need D'thorga Vehicles in your About.xml, or bring a dock of your own"
                : "none of the docks it may be built in takes a hull of " + Size(ship.Wide, ship.Long));
        if (ship.FrameOnMenu) Fault("its frame " + ship.Frame + " is on the build menu, so it could be set down outside a dock: leave out its designationCategory");
        if (ship.OnMenu) Fault("its own blueprint is on the build menu, so it can be built whole without its stages: write <designationCategory Inherit=\"False\" /> in its VehicleBuildDef");
        if (ship.SaidAfter != 0 && ship.SaidAfter != ship.YardStages)
            Fault("its frame says that " + ship.SaidAfter + " stages come after it, and it has " + ship.YardStages + ": leave stagesAfter out, and it is counted");
        if (ship.SaidBefore != 0 && ship.SaidBefore != ship.FrameStages)
            Fault("it says that " + ship.SaidBefore + " stages stood before its own, and its frame has " + System.Math.Max(ship.FrameStages, 0) + ": leave stagesBefore out, and it is counted");
        return faults;
    }

    /// <summary>A Def that added its own extension to the one it inherits: the game keeps both, its parent's first, and only the first is read.</summary>
    public static DockFault Twice(string extension) =>
        new("it has " + extension + " twice, its parent's and its own, and only its parent's is read: write its own list as <modExtensions Inherit=\"False\">", Stops: true);

    /// <summary>A frame that becomes a vehicle, is on no build menu, and is named by no ship: nothing can ever lay it down.</summary>
    public static DockFault Unclaimed(string becomes) =>
        new("nothing lays it down: it is on no build menu, and " + becomes + " does not name it. Give " + becomes + " a PhobosDockBuiltExtension with this <frame>");

    /// <summary>How many of these docks take her.</summary>
    static int Fits(DockShipDef ship, IReadOnlyList<DockDef> docks)
    {
        int fits = 0;
        foreach (DockDef dock in docks)
            if (dock.Takes(ship.Wide, ship.Long)) fits++;
        return fits;
    }

    static string Size(int wide, int length) => wide + " by " + length;
}
