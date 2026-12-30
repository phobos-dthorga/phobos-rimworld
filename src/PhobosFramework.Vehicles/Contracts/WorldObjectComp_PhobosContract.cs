using System.Collections.Generic;
using System.Text;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

public class WorldObjectCompProperties_PhobosContract : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosContract() => compClass = typeof(WorldObjectComp_PhobosContract);
}

/// <summary>
/// A settlement's contract for the player's vehicles (Framework 0.308.0; docs/development/vehicle-contracts.md), shaped as the game's own
/// trade request is: the quest sets it, a visiting caravan fulfils it, the quest pays. It holds what was asked and, for work on site, how
/// much is done and which caravan is doing it. Presentation only: every change goes through <see cref="Contracts"/>.
/// </summary>
[StaticConstructorOnStartup]
public class WorldObjectComp_PhobosContract : WorldObjectComp
{
    /// <summary>The game's own trade request button, which exists in every install.</summary>
    static readonly Texture2D FulfilIcon = ContentFinder<Texture2D>.Get("UI/Commands/FulfillTradeRequest");

    public PhobosContractDef? def;
    /// <summary>For a delivery from a list of things: the one asked for.</summary>
    public ThingDef? thing;
    /// <summary>Litres, things or hours of work.</summary>
    public float amount;
    /// <summary>Hours of work done so far; of a delivery, what has been handed over (Framework 0.415.0).</summary>
    public float done;
    public int expiration = -1;
    /// <summary>The caravan doing the work now, or null.</summary>
    public Caravan? workCaravan;
    /// <summary>Why the work is held up, said once when it changes; not saved, the next step finds it again.</summary>
    public string? heldUp;
    /// <summary>For a contract at a place on the world map: the settlement's stranded vehicle or hurt person (Framework 0.311.0).</summary>
    public Pawn? target;
    /// <summary>The faction the target goes back to; while in the player's care it is the player's.</summary>
    public Faction? home;
    /// <summary>SeaCargo: the coastal town the goods wait at, and how many have been taken aboard there (working boats, WB19).</summary>
    public Settlement? source;
    public float collected;

    /// <summary>Ticks between the checks on a stranded vehicle in the player's care: a game hour.</summary>
    const int MendedCheckInterval = 2500;

    public bool Active => def != null && expiration > Find.TickManager.TicksGame;

    public Settlement? Settlement => parent as Settlement;

    /// <summary>Whether this is the contract a quest opened here: the same kind, thing and amount.</summary>
    public bool IsFor(PhobosContractDef contract, ThingDef? asked, float units) => def == contract && thing == asked && amount == units;

    public void Begin(PhobosContractDef contract, ThingDef? asked, float units, int ticks, Pawn? waiting = null, Settlement? from = null)
    {
        source = from;
        collected = 0f;
        def = contract;
        thing = asked;
        amount = units;
        done = 0f;
        workCaravan = null;
        heldUp = null;
        target = waiting;
        home = waiting != null ? parent.Faction : null;
        expiration = Find.TickManager.TicksGame + ticks;
    }

    public void Disable()
    {
        def = null;
        thing = null;
        expiration = -1;
        workCaravan = null;
        heldUp = null;
        target = null;
        home = null;
        source = null;
        collected = 0f;
    }

    public override void CompTick()
    {
        if (target != null && def?.kind == ContractKind.TowVehicle && (Find.TickManager.TicksGame + parent.ID) % MendedCheckInterval == 0)
        {
            if (Active) Contracts.CheckMended(this);
            return;
        }
        // Every 250 ticks, staggered by settlement, and only while a caravan is at work: nothing runs for a settlement with no contract.
        if (workCaravan == null || (Find.TickManager.TicksGame + parent.ID) % Contracts.WorkInterval != 0) return;
        if (!Active)
        {
            workCaravan = null;
            return;
        }
        Contracts.WorkStep(this);
    }

    public override string? CompInspectStringExtra()
    {
        if (!Active || def == null) return null;
        var text = new StringBuilder();
        text.Append("PhobosContract_Inspect".Translate(Contracts.Request(def, thing, amount).Named("REQUEST"),
            Contracts.TimeLeft(this).Named("TIME")).Resolve());
        if (Contracts.IsDelivery(def) && done > 0f)
            text.Append('\n').Append("PhobosContract_InspectPart".Translate(Contracts.Request(def, thing, done).Named("REQUEST"),
                Contracts.Request(def, thing, Contracts.Left(this)).Named("LEFT")).Resolve());
        if (def.kind == ContractKind.SeaCargo && source != null)
            text.Append('\n').Append("PhobosCargo_Inspect".Translate(source.LabelCap.Named("SOURCE"),
                Contracts.Request(def, thing, Contracts.ToCollect(this)).Named("REQUEST")).Resolve());
        if (def.kind == ContractKind.WorkOnSite)
        {
            text.Append('\n').Append("PhobosContract_InspectWork".Translate(done.ToString("0.#").Named("DONE"), amount.ToString("0").Named("HOURS")).Resolve());
            if (workCaravan != null)
            {
                string line = heldUp != null
                    ? "PhobosContract_InspectHeldUp".Translate(heldUp.Named("REASON")).Resolve()
                    : !def.worksAtNight && workCaravan.NightResting
                        ? "PhobosContract_InspectResting".Translate(workCaravan.LabelCap.Named("CARAVAN")).Resolve()
                        : "PhobosContract_InspectWorking".Translate(workCaravan.LabelCap.Named("CARAVAN"), def.working.Named("WORKING")).Resolve();
                text.Append('\n').Append(line);
            }
        }
        return text.ToString();
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        // WB19: goods bought by another town wait here for a boat. Shown only where some wait (a contract that belongs elsewhere stays hidden).
        if (parent is Settlement seller && Contracts.AtSettlement(caravan, parent))
        {
            foreach (WorldObjectComp_PhobosContract cargo in Contracts.CargoWaitingAt(seller))
            {
                var collect = new Command_Action
                {
                    defaultLabel = "PhobosCargo_Collect".Translate(cargo.parent.LabelCap.Named("SETTLEMENT")),
                    defaultDesc = "PhobosCargo_CollectDesc".Translate(Contracts.Request(cargo.def!, cargo.thing, Contracts.ToCollect(cargo)).Named("REQUEST"),
                        cargo.parent.LabelCap.Named("SETTLEMENT"), Contracts.TimeLeft(cargo).Named("TIME")),
                    icon = FulfilIcon,
                    action = () => Contracts.Collect(cargo, caravan),
                };
                if (Contracts.CollectRefusal(cargo, caravan) is { } why) collect.Disable(why);
                yield return collect.In(BarFamilyDefOf.PhobosBar_Business, "contract.collect");
            }
        }
        if (!Active || def == null || !Contracts.AtSettlement(caravan, parent)) yield break;
        if (def.OnSite)
        {
            var handOver = new Command_Action
            {
                defaultLabel = "PhobosContract_HandOver".Translate((target?.LabelShort ?? "").Named("TARGET")),
                defaultDesc = "PhobosContract_HandOverDesc".Translate((target?.LabelShort ?? "").Named("TARGET"), parent.LabelCap.Named("SETTLEMENT")),
                icon = FulfilIcon,
                action = () => Contracts.HandOver(this, caravan),
            };
            if (Contracts.HandOverRefusal(this, caravan) is { } why) handOver.Disable(why);
            yield return handOver.In(BarFamilyDefOf.PhobosBar_Business, "contract.handOver");
            yield break;
        }
        if (def.kind != ContractKind.WorkOnSite)
        {
            float left = Contracts.Left(this), now = Contracts.HandOverNow(this, caravan);
            bool part = now > 0f && now < left;
            var fulfil = new Command_Action
            {
                defaultLabel = (part ? "PhobosContract_FulfilPart" : "PhobosContract_Fulfil").Translate(),
                defaultDesc = part
                    ? "PhobosContract_FulfilPartDesc".Translate(parent.LabelCap.Named("SETTLEMENT"), Contracts.Request(def, thing, now).Named("REQUEST"),
                        Contracts.Request(def, thing, left).Named("LEFT"))
                    : "PhobosContract_FulfilDesc".Translate(parent.LabelCap.Named("SETTLEMENT"), Contracts.Request(def, thing, left).Named("REQUEST")),
                icon = FulfilIcon,
                action = () => Contracts.AskToFulfil(this, caravan),
            };
            if (Contracts.FulfilRefusal(this, caravan) is { } why) fulfil.Disable(why);
            yield return fulfil.In(BarFamilyDefOf.PhobosBar_Business, "contract.fulfil");
            yield break;
        }
        bool here = workCaravan == caravan;
        var work = new Command_Action
        {
            defaultLabel = here ? "PhobosContract_StopWork".Translate() : "PhobosContract_StartWork".Translate(),
            defaultDesc = here
                ? "PhobosContract_StopWorkDesc".Translate(parent.LabelCap.Named("SETTLEMENT"))
                : "PhobosContract_StartWorkDesc".Translate(parent.LabelCap.Named("SETTLEMENT"), Contracts.Request(def, thing, amount).Named("REQUEST")),
            icon = FulfilIcon,
            action = here ? () => Contracts.StopWork(this) : () => Contracts.StartWork(this, caravan),
        };
        if (!here && Contracts.WorkRefusal(this, caravan, out _, out _) is { } refused) work.Disable(refused);
        yield return here ? work : work.In(BarFamilyDefOf.PhobosBar_Business, "contract.work");
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Defs.Look(ref def, "PhobosContractDef");
        Scribe_Defs.Look(ref thing, "PhobosContractThing");
        Scribe_Values.Look(ref amount, "PhobosContractAmount", 0f);
        Scribe_Values.Look(ref done, "PhobosContractDone", 0f);
        Scribe_Values.Look(ref expiration, "PhobosContractExpiration", -1);
        Scribe_References.Look(ref workCaravan, "PhobosContractWorkCaravan");
        Scribe_References.Look(ref target, "PhobosContractTarget");
        Scribe_References.Look(ref home, "PhobosContractHome");
        Scribe_References.Look(ref source, "PhobosContractSource");
        Scribe_Values.Look(ref collected, "PhobosContractCollected", 0f);
    }
}
