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

    // ---- A new one, built to order (0.43.0; SO6 to SO13). Every figure is authored [A] but the days, the share goods may pay and the days she is held
    //      (the owner's cards so-how-long, so-pay-goods and so-war-keeps, 29 Dec 2026). ----

    /// <summary>The days her seller's yard takes to build a new one for silver (SO7); 0 and none is built to order.</summary>
    public float buildDays = 60f;
    /// <summary>The stages she is built in, in order (SO8): each takes its share of the days by its work, and may end with a part of her price.</summary>
    public List<VesselStage> stages = new();
    /// <summary>The share of her price paid as she is ordered (SO6).</summary>
    public float firstPayment = 0.3f;
    /// <summary>The family of goods whose hall, in any town of her seller's, makes the build shorter (SO7); none when empty.</summary>
    public string? hallMaking;
    /// <summary>The share of her days such a hall saves, by its size: small, medium, large.</summary>
    public List<float> hallSaves = new();
    /// <summary>The most of her price that goods may pay (SO6).</summary>
    public float goodsShare = 0.5f;
    /// <summary>The goods her seller's yard can use, counted at their market worth.</summary>
    public List<ThingDef> goods = new();
    /// <summary>Trade tags whose goods it can use too: her own parts.</summary>
    public List<string> goodsTags = new();
    /// <summary>The days her seller waits for a part that fell due before it keeps her (SO10), and the days before a part falls due that an alert counts down.</summary>
    public float waitDays = 15f, alertDays = 7f;
    /// <summary>The days her seller holds her while the two are enemies before she is theirs (SO12), with the setting on.</summary>
    public float heldDays = 60f;

    // ---- Brought by her seller's crew (0.45.0; SO15). That they may bring her is the owner's (card so-handover); the figures are the agent's [A]. ----

    /// <summary>The silver her seller asks to have its crew sail her to a mooring of the buyer's; below 0 and it never does.</summary>
    public int bringFee = 2000;
    /// <summary>How many people bring her: at least as many as sail her, the rest hands in her other places.</summary>
    public int bringCrew = 4;
    /// <summary>The days they lie off a harbour that cannot take her before they take her back.</summary>
    public float bringWaitDays = 10f;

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
        if (buildDays > 0 && stages.Count > 0 && firstPayment + stages.Sum(static s => s.payment) is < 0.999f or > 1.001f)
            yield return "the first payment and the stages' payments must add up to 1";
        if (stages.Any(static s => s.work <= 0)) yield return "every stage needs work above 0";
        if (bringFee >= 0 && (bringCrew < 1 || bringWaitDays < 0)) yield return "bringCrew must be at least 1 and bringWaitDays not below 0";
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
    /// <summary>The tick her seller began to hold her, the two being enemies; -1 while it does not. Said once, and counted from (SO12).</summary>
    public int heldSince = -1;
    /// <summary>The work a new one takes, in ticks, as agreed when she was ordered; 0 for a boat bought as she was.</summary>
    public int buildTicks;
    /// <summary>The work done on a new one, in ticks: an hour her seller did not work is not counted.</summary>
    public int worked;
    /// <summary>How much of what is paid was paid in goods (SO6).</summary>
    public int goods;
    /// <summary>How many of her stages were reported done; all of them once the buyer was told that she is ready.</summary>
    public int toldStage;
    /// <summary>Whether the news has told that she was handed over (0.46.0): once, though one left behind at a quay is handed over twice. Saved.</summary>
    public bool toldHanded;
    /// <summary>The tick a part of her price fell due and was not there; -1 while none waits (SO10).</summary>
    public int payWaitSince = -1;
    /// <summary>
    /// The boat herself, where her seller's town's map stood open as she was bought (0.44.0; the owner's card so-sold-on-a-map): the buyer's already, at the
    /// quay she lay at, until she leaves that map. Null for one that is only this line.
    /// </summary>
    public VehiclePawn? atQuay;

    // ---- Brought by her seller's crew (0.45.0; SO15). Which part of the voyage she is on is VesselBringRule.Stage's answer from these. ----

    /// <summary>The tick she is due where she is bound for: the buyer's harbour, or her seller's town on the way back. -1 while nobody brings her.</summary>
    public int arrives = -1;
    /// <summary>How long the voyage she is on takes in all, in ticks.</summary>
    public int voyage;
    /// <summary>Whether her crew is taking her back.</summary>
    public bool goingBack;
    /// <summary>The tick she began to lie off the harbour; -1 while she does not.</summary>
    public int lyingSince = -1;
    /// <summary>What was paid for a voyage. It stands for the next one when enemies turned her back, and is spent once her crew has waited out its days.</summary>
    public int bringPaid;
    /// <summary>The colony she is brought to, and its name, kept so a letter can still say it once that map is gone.</summary>
    public Map? home;
    public string homeName = "";
    /// <summary>The boat herself, her seller's still, while its crew sails her from the map's edge to the mooring, and the tick she came onto the map: -1 while she does not
    /// sail in. The tick decides, for a save made after she was sunk holds no boat.</summary>
    public VehiclePawn? sailingIn;
    public int sailingInSince = -1;

    /// <summary>Held, since a tick an older save did not keep.</summary>
    public const int HeldSinceUnknown = int.MaxValue;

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
        Scribe_Values.Look(ref heldSince, "PhobosVesselOrder_HeldSince", -1);
        Scribe_Values.Look(ref buildTicks, "PhobosVesselOrder_BuildTicks");
        Scribe_Values.Look(ref worked, "PhobosVesselOrder_Worked");
        Scribe_Values.Look(ref goods, "PhobosVesselOrder_Goods");
        Scribe_Values.Look(ref toldStage, "PhobosVesselOrder_ToldStage");
        Scribe_Values.Look(ref toldHanded, "PhobosVesselOrder_ToldHanded");
        Scribe_Values.Look(ref payWaitSince, "PhobosVesselOrder_PayWaitSince", -1);
        Scribe_References.Look(ref atQuay, "PhobosVesselOrder_AtQuay");
        Scribe_Values.Look(ref arrives, "PhobosVesselOrder_Arrives", -1);
        Scribe_Values.Look(ref voyage, "PhobosVesselOrder_Voyage");
        Scribe_Values.Look(ref goingBack, "PhobosVesselOrder_GoingBack");
        Scribe_Values.Look(ref lyingSince, "PhobosVesselOrder_LyingSince", -1);
        Scribe_Values.Look(ref bringPaid, "PhobosVesselOrder_BringPaid");
        // A colony gone since the last look is not written down: nothing would answer to it on the next load.
        if (Scribe.mode == LoadSaveMode.Saving && home != null && !Find.Maps.Contains(home)) home = null;
        Scribe_References.Look(ref home, "PhobosVesselOrder_Home");
        Scribe_Values.Look(ref homeName, "PhobosVesselOrder_HomeName", "");
        Scribe_References.Look(ref sailingIn, "PhobosVesselOrder_SailingIn");
        Scribe_Values.Look(ref sailingInSince, "PhobosVesselOrder_SailingInSince", -1);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            // A save of 0.42.0 kept only that she was held, not since when: the hourly look counts her days from the first hour after the load.
            bool toldHeld = false;
            Scribe_Values.Look(ref toldHeld, "PhobosVesselOrder_ToldHeld");
            if (toldHeld && heldSince < 0) heldSince = HeldSinceUnknown;
        }
        townName ??= "";
        homeName ??= "";
    }
}
