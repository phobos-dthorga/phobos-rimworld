using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// An ELF transmitter hut (Radio 0.508.0; docs/development/submarine-signals.md, VL14 to VL16). Its aerial is the colony's power line running out from its home
/// (<see cref="ElfLines"/>), and it rings the bell while it works: a heartbeat every boat in reach hears, and the code groups and slow letters put on the line
/// (<see cref="GameComponent_PhobosElfBell"/>). Its power comes from the home's grid, or from fuel it burns while it sends [O, by card: both, the player's choice].
/// <para>Cost: at its rare tick, one power figure set, or a fuel subtraction for the hut that burns fuel. Its aerial is kept by <see cref="ElfLines"/> until the lines change.</para>
/// </summary>
public class CompElfTransmitter : ThingComp, ISendingHeat
{
    public CompProperties_ElfTransmitter Props => (CompProperties_ElfTransmitter)props;

    /// <summary>Its power or fuel comp, found again at spawn: not saved.</summary>
    CompPowerTrader? power;
    CompRefuelable? fuel;
    CompSendingHeat? heat;

    /// <summary>Its aerial: the line out from its home, as it stands now.</summary>
    public ElfAntenna Antenna => parent.Map is { } map && WorldPlaces.OnSurface(map.Tile) ? ElfLines.AntennaFrom(map.Tile) : ElfAntenna.None;

    /// <summary>The share of its full power it sends at now: less while it is too hot (Radio 0.559.0; <see cref="CompSendingHeat"/>).</summary>
    public float PowerShare => CompSendingHeat.PowerShareOf(heat);

    /// <summary>How deep it rings the bell now, metres: its aerial's reach at the power it sends with; nought for a line too short to send.</summary>
    public double ReachMetres => Antenna is { LongEnough: true } antenna
        ? ElfRule.ReachMetres(ElfRule.BudgetAtPower(antenna.BudgetDb, PowerShare), ElfLines.LossDbPerMetre) : 0.0;

    float ISendingHeat.SentShare => OnAir ? PowerShare : 0f;

    void ISendingHeat.SendingPowerChanged() => SetDraw();

    bool Powered => power != null ? power.PowerOn : fuel is { HasFuel: true };

    /// <summary>Whether it sends now: the colony's, switched on, not broken down, with power or fuel, and a line long enough out from its home.</summary>
    public bool OnAir => parent.Spawned && parent.Faction is { IsPlayer: true } && Powered && parent.TryGetComp<CompBreakdownable>() is not { BrokenDown: true }
        && parent.TryGetComp<CompFlickable>() is not { SwitchIsOn: false } && Antenna.LongEnough;

    /// <summary>Why it cannot send now, in words, naming the one thing it waits for; null when it can.</summary>
    public string? OffAirReason()
    {
        if (OnAir) return null;
        if (parent.TryGetComp<CompBreakdownable>() is { BrokenDown: true }) return "PhobosVlf_OffBroken".Translate();
        if (parent.TryGetComp<CompFlickable>() is { SwitchIsOn: false }) return "PhobosVlf_OffSwitched".Translate();
        if (!Powered) return fuel != null ? "PhobosElf_OffFuel".Translate() : "PhobosVlf_OffPower".Translate();
        return "PhobosElf_OffLine".Translate(RadioRulesDef.Current.elf.leastTiles.Named("COUNT"));
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        fuel = parent.GetComp<CompRefuelable>();
        heat = parent.GetComp<CompSendingHeat>();
        ElfLines.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        ElfLines.Remove(this);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        // The hut that burns fuel burns it while it sends; one whose line is down or too short burns none.
        if (fuel != null && OnAir) fuel.ConsumeFuel(Props.fuelPerDay * PowerShare * GenTicks.TickRareInterval / GenDate.TicksPerDay);
        SetDraw();
    }

    /// <summary>Its draw from the grid: less while it is too hot to send at full power. The game sets it again whenever its net changes, so it is put on top here.</summary>
    void SetDraw()
    {
        if (power is not { PowerOn: true }) return;
        float draw = power.Props.PowerConsumption * PowerShare;
        if (power.PowerOutput != -draw) power.PowerOutput = -draw;
    }

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        ElfAntenna antenna = Antenna;
        if (antenna.LongEnough)
        {
            text.Append("PhobosElf_Line".Translate(antenna.Tiles.Count.Named("COUNT"), ((float)antenna.Share).ToStringPercent().Named("SHARE"),
                ReachMetres.ToString("0").Named("METRES")));
            text.AppendLine();
            text.Append("PhobosElf_Rock".Translate(ElfLines.RocksText(antenna.Tiles[antenna.Tiles.Count - 1]).Named("ROCKS")));
        }
        if (fuel != null && Props.fuelPerDay > 0f)
        {
            text.AppendLine();
            text.Append("PhobosElf_FuelDays".Translate((fuel.Fuel / Props.fuelPerDay).ToString("0.#").Named("DAYS")));
        }
        text.AppendLine();
        IReadOnlyList<ElfItem> items = GameComponent_PhobosElfBell.Items;
        text.Append(items.Count == 0 ? "PhobosElf_NothingWaiting".Translate()
            : "PhobosElf_Waiting".Translate(items[0].Label.Named("NEXT"), items.Count.Named("COUNT"),
                GameComponent_PhobosElfBell.ToClock(GameComponent_PhobosElfBell.MinutesUntilAllSent).Named("TIME")));
        if (OffAirReason() is { } why)
        {
            text.AppendLine();
            text.Append("PhobosVlf_OffAir".Translate(why.Named("WHY")));
        }
        return text.ToString().TrimStart('\n', '\r');
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction is not { IsPlayer: true }) yield break;
        var bell = new Command_Action
        {
            defaultLabel = "PhobosElf_BellLabel".Translate(),
            defaultDesc = "PhobosElf_BellDesc".Translate(RadioRulesDef.Current.elf.codeGroupMinutes.Named("MINUTES")),
            icon = ElfIcons.Bell,
            action = () => Find.WindowStack.Add(new FloatMenu(DefDatabase<PhobosElfCodeDef>.AllDefsListForReading.OrderBy(static code => code.order)
                .Select(code => new FloatMenuOption(code.LabelCap, () => Refused(GameComponent_PhobosElfBell.PostCode(this, code)))).ToList())),
        };
        if (GameComponent_PhobosElfBell.CodeRefusal(this) is { } refused) bell.Disable(refused);
        yield return bell;
        var letter = new Command_Action
        {
            defaultLabel = "PhobosElf_LetterButton".Translate(),
            defaultDesc = "PhobosElf_LetterDesc".Translate(RadioRulesDef.Current.elf.mostLetters.Named("MOST"), RadioRulesDef.Current.elf.lettersPerHour.Named("RATE")),
            icon = ElfIcons.Letter,
            action = () => Find.WindowStack.Add(new UI.Dialog_ElfLetter(this)),
        };
        if (GameComponent_PhobosElfBell.CodeRefusal(this) is { } letterRefused) letter.Disable(letterRefused);
        yield return letter;
    }

    static void Refused(string? why)
    {
        if (why != null) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
    }
}

/// <summary>The ELF buttons' pictures, with the kit's visible fallback (never the game's red X).</summary>
public static class ElfIcons
{
    public static Texture2D Bell => Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/UI/ElfBell");
    public static Texture2D Letter => Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/UI/ElfLetter");
}
