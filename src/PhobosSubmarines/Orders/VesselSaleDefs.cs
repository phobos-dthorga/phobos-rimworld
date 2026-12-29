using System.Collections.Generic;
using System.Linq;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// A vessel that is sold whole by the factions that keep one (D'thorga Submarines 0.42.0; docs/development/strategic-submarine-order.md, SO1 to SO5): which
/// kind of the world's vessels, for how much, and what the buyer must know first. Data alone, so another kind may be sold the same way. Every figure is
/// authored [A] but the price and the goodwill, which are the owner's (cards so-price and so-who, 29 Dec 2026).
/// </summary>
public class PhobosVesselSaleDef : Def
{
    /// <summary>The kind of vessel the world's factions keep; whoever keeps one is a seller.</summary>
    public PhobosFactionVesselDef kind = null!;
    /// <summary>What she costs, the one they have or a new one. Her Def's own value is what a colony's wealth counts for her, and is not her price.</summary>
    public int price = 105000;
    /// <summary>Researches that must be finished before anybody sells her to you: whoever cannot keep her is not sold her.</summary>
    public List<ResearchProjectDef> research = new();
    /// <summary>The goodwill that counts as close without an alliance (75: the figure aircraft sales, wars and treaties use).</summary>
    public int closeGoodwill = 75;

    public VehicleDef Vessel => kind.vehicle;

    /// <summary>Whether the colony may buy one: its researches done.</summary>
    public bool Known => kind?.vehicle != null && research.All(static r => r == null || r.IsFinished);

    /// <summary>How many launchers she has, sealed or not: what a treaty that limits launchers would count.</summary>
    public int Launchers => Vessel.GetCompProperties<CompProperties_PhobosLaunchTubes>()?.tubes ?? 0;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (kind == null) yield return "names no kind of vessel";
        if (price <= 0) yield return "price must be above 0";
    }
}

/// <summary>
/// A vessel bought and not yet taken over (SO14): she lies at her seller's town for as long as that takes. Saved by the seller, the town's ID and what
/// was agreed; a seller or a kind that is gone by the next load ends it. Keys are stable: never rename them.
/// </summary>
public sealed class VesselOrder : IExposable
{
    public int id;
    public PhobosVesselSaleDef def = null!;
    public Faction seller = null!;
    /// <summary>The world-object ID of the town she lies at.</summary>
    public int town = -1;
    /// <summary>That town's name, kept so a letter can still name it once it has fallen.</summary>
    public string townName = "";
    public int price, paid;
    /// <summary>The tick the sale was agreed.</summary>
    public int signed;
    /// <summary>Her maker's grade, as told before the silver was paid.</summary>
    public float quietDecibels;
    /// <summary>The tick her hull was built, for a boat they had: her wear follows her age. -1 for a new one.</summary>
    public int built = -1;
    /// <summary>Whether her tubes are sealed at the yard (SO22).</summary>
    public bool sealTubes;
    /// <summary>Whether the buyer was told that she is held while they and her seller are enemies, so it is said once.</summary>
    public bool toldHeld;

    public int Owed => System.Math.Max(0, price - paid);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosVesselOrder_Id");
        Scribe_Defs.Look(ref def, "PhobosVesselOrder_Def");
        Scribe_References.Look(ref seller, "PhobosVesselOrder_Seller");
        Scribe_Values.Look(ref town, "PhobosVesselOrder_Town", -1);
        Scribe_Values.Look(ref townName, "PhobosVesselOrder_TownName", "");
        Scribe_Values.Look(ref price, "PhobosVesselOrder_Price");
        Scribe_Values.Look(ref paid, "PhobosVesselOrder_Paid");
        Scribe_Values.Look(ref signed, "PhobosVesselOrder_Signed");
        Scribe_Values.Look(ref quietDecibels, "PhobosVesselOrder_Quiet");
        Scribe_Values.Look(ref built, "PhobosVesselOrder_Built", -1);
        Scribe_Values.Look(ref sealTubes, "PhobosVesselOrder_SealTubes");
        Scribe_Values.Look(ref toldHeld, "PhobosVesselOrder_ToldHeld");
        townName ??= "";
    }
}
