using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>What one air or water machine does, by its Def: oxygen made, carbon dioxide taken out, water made, or a store for a bad day.</summary>
public enum AirPlantKind
{
    /// <summary>Splits water for oxygen, with power (the hub's SB28).</summary>
    Electrolyser,
    /// <summary>Takes carbon dioxide out, with power (SB28).</summary>
    Scrubber,
    /// <summary>Burns off what the scrubber leaves (carbon monoxide, the electrolyser's stray hydrogen), with power (SB28). It serves no
    /// people of its own: without it, the scrubber and electrolyser serve a share less [A].</summary>
    Burner,
    /// <summary>Burns chlorate candles for oxygen, with no power (SB29).</summary>
    CandleFurnace,
    /// <summary>Holds lithium hydroxide canisters that take up carbon dioxide, with no power (SB29).</summary>
    CanisterBed,
    /// <summary>Makes fresh water from the sea, with power (SB30).</summary>
    Still,
    /// <summary>Reads the place's air, water, food and power, and says how long they last (SB31).</summary>
    Monitor,
}

/// <summary>
/// An air or water machine of a sealed place (Framework 0.734.0; docs/development/strategic-submarine-plant.md, SP5 to SP12). Its draw is the
/// power comp's, set in XML from <see cref="AirPlantRule"/>'s figures for the people it serves; its stores are a <c>CompRefuelable</c> of
/// candles or canisters, burnt only when the air falls short (<see cref="SealedAir"/>).
/// </summary>
public class CompProperties_PhobosAirPlant : CompProperties
{
    public AirPlantKind kind;
    /// <summary>For an electrolyser or a scrubber: the people it serves at full power.</summary>
    public float people;
    /// <summary>For a still: the litres of fresh water it makes a day at full power.</summary>
    public float litresPerDay;
    /// <summary>For a candle furnace or a canister bed: the kg of candle or lithium hydroxide in each unit of its fuel.</summary>
    public float kgPerUnit = 1f;

    public CompProperties_PhobosAirPlant() => compClass = typeof(CompPhobosAirPlant);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (kind is AirPlantKind.Electrolyser or AirPlantKind.Scrubber && people <= 0f) yield return kind + " needs people above nought";
        if (kind == AirPlantKind.Still && litresPerDay <= 0f) yield return "a still needs litresPerDay above nought";
        if (kind is AirPlantKind.CandleFurnace or AirPlantKind.CanisterBed && !parentDef.HasComp(typeof(CompRefuelable))) yield return kind + " needs a CompRefuelable for its store";
    }
}

/// <summary>The machine's part: whether it runs, what it gives, and its inspect lines. Its state is the game's own (power, fuel); nothing is saved.</summary>
public class CompPhobosAirPlant : ThingComp
{
    CompPowerTrader? power;
    CompRefuelable? store;

    public CompProperties_PhobosAirPlant Props => (CompProperties_PhobosAirPlant)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        store = parent.GetComp<CompRefuelable>();
    }

    /// <summary>Whether it is working now: powered where it takes power, not broken down.</summary>
    public bool Running => !parent.IsBrokenDown() && (power == null || power.PowerOn);

    /// <summary>The kg of candle or lithium hydroxide it holds.</summary>
    public double StoreKg => store == null ? 0.0 : store.Fuel * Props.kgPerUnit;

    /// <summary>Takes some kg from its store, as the air needed: what it took.</summary>
    public double Use(double kg)
    {
        if (store == null || kg <= 0.0 || Props.kgPerUnit <= 0f) return 0.0;
        float units = (float)System.Math.Min(store.Fuel, kg / Props.kgPerUnit);
        if (units <= 0f) return 0.0;
        store.ConsumeFuel(units);
        return units * Props.kgPerUnit;
    }

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        string people = Props.people.ToString("0.#");
        switch (Props.kind)
        {
            case AirPlantKind.Electrolyser:
                text.Append("PhobosAirPlant_Electrolyser".Translate(people.Named("PEOPLE"), AirPlantRule.ElectrolyserLitresPerDay(Props.people).ToString("0.#").Named("LITRES")));
                break;
            case AirPlantKind.Scrubber:
                text.Append("PhobosAirPlant_Scrubber".Translate(people.Named("PEOPLE")));
                break;
            case AirPlantKind.Burner:
                text.Append("PhobosAirPlant_Burner".Translate());
                break;
            case AirPlantKind.CandleFurnace:
                text.Append("PhobosAirPlant_Candles".Translate((StoreKg * AirPlantRule.CandlePersonHoursPerKg).ToString("0").Named("HOURS")));
                break;
            case AirPlantKind.CanisterBed:
                text.Append("PhobosAirPlant_Canisters".Translate((StoreKg * AirPlantRule.CanisterPersonHoursPerKg).ToString("0").Named("HOURS")));
                break;
            case AirPlantKind.Still:
                text.Append("PhobosAirPlant_Still".Translate(Props.litresPerDay.ToString("0").Named("LITRES")));
                break;
            case AirPlantKind.Monitor:
                if (parent.Spawned)
                {
                    SealedAir.Lines(SealedAir.Read(parent.Map), text);
                    // Framework 0.832.0 (SP25): the worst hydrogen in her sealed rooms on this map, once it is worth a line.
                    if (Gases.MapComponent_PhobosSealedHazards.For(parent.Map) is { } hazards && hazards.Worst.Share >= 0.05f)
                        text.Append("\n" + "PhobosAirPlant_MonitorHydrogen".Translate(hazards.Worst.Share.ToStringPercent().Named("SHARE")).Resolve());
                }
                break;
        }
        if (!Running && power != null && Props.kind != AirPlantKind.Monitor)
        {
            if (text.Length > 0) text.AppendLine();
            text.Append("PhobosAirPlant_NotRunning".Translate());
        }
        return text.ToString().TrimEndNewlines();
    }
}
