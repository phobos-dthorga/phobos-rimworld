using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Seen = Phobos.Radio.Seen;

namespace Phobos.Framework.PowerLines;

/// <summary>What a transformer does for its home.</summary>
public enum TransformerMode
{
    Off,
    Send,
    Take,
}

/// <summary>The end of a power line at a home: it sends the home's power out along the line, or takes in what arrives (Framework 0.455.0). Its basePowerConsumption must be below 0.</summary>
public class CompProperties_PhobosTransformer : CompProperties_Power
{
    /// <summary>The reading of its machine that is its oil's temperature (Framework 0.900.0); empty: its oil is not followed.</summary>
    public string? oilQuantity;
    /// <summary>Cut off by hot oil, it comes back once the oil is below this, in °C: well under the level that cuts it off, so it does not flicker.</summary>
    public float backBelow = 85f;

    public CompProperties_PhobosTransformer() => compClass = typeof(CompPhobosTransformer);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        // The game counts a net's sources by this figure's sign, and a home may have no other.
        if (PowerConsumption >= 0f) yield return "a transformer's basePowerConsumption must be below 0, so that it counts as a source";
    }
}

/// <summary>
/// A line's end at home (Framework 0.455.0; docs/development/remote-power.md, RP2): it draws from the home's net what the line takes, up to what it is set to, or gives the net what arrives. Whether the home
/// comes first is said here: it stops sending while the batteries hold less than it is set to leave (the owner's card: "You set it for each line").
/// <para>It works nothing out itself: <see cref="WorldComponent_PhobosPowerLines"/> says what it draws or gives.</para>
/// </summary>
public class CompPhobosTransformer : CompPowerTrader
{
    /// <summary>Batteries must come back this much above the level before it sends again.</summary>
    const float ComesBackAt = 0.1f;

    public TransformerMode mode = TransformerMode.Send;
    public int watts = 3500;
    /// <summary>The share of the home's batteries it leaves alone; 0 for always sending.</summary>
    public float keep;

    float flow;
    bool held;
    /// <summary>Cut off by its own hot oil (Framework 0.900.0; slice ms-s8), until the oil has cooled below <see cref="CompProperties_PhobosTransformer.backBelow"/>.</summary>
    bool cutOff;
    Machines.CompPhobosMachine? machine;   // a cache of its own comp, not saved

    public PlanetTile Tile => parent.MapHeld?.Tile ?? PlanetTile.Invalid;
    public bool Sends => mode == TransformerMode.Send && !held && !cutOff && parent.Spawned && !parent.IsBrokenDown();
    public bool Takes => mode == TransformerMode.Take && !cutOff && parent.Spawned && !parent.IsBrokenDown();
    public bool Held => held;
    public bool CutOff => cutOff;
    /// <summary>What it gives the home now, or draws from it (below 0), in watts.</summary>
    public float Flow => flow;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        machine = parent.GetComp<Machines.CompPhobosMachine>();
        WorldComponent_PhobosPowerLines.Current?.Join(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        WorldComponent_PhobosPowerLines.Current?.Leave(this);
        flow = 0f;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref mode, "PhobosTransformerMode", TransformerMode.Send);
        Scribe_Values.Look(ref watts, "PhobosTransformerWatts", 3500);
        Scribe_Values.Look(ref keep, "PhobosTransformerKeep");
        Scribe_Values.Look(ref held, "PhobosTransformerHeld");
        Scribe_Values.Look(ref flow, "PhobosTransformerFlow");
        Scribe_Values.Look(ref cutOff, "PhobosTransformerCutOff");
    }

    /// <summary>
    /// Its oil, looked at every 250 ticks (Framework 0.900.0; docs/development/machine-systems.md, slice ms-s8): a stage that stops its machine cuts it
    /// off, and it comes back once the oil is well below that. What flows is worked out again only when either happens.
    /// </summary>
    public override void CompTickRare()
    {
        base.CompTickRare();
        if (machine == null || !parent.Spawned || Transformer.oilQuantity is not { Length: > 0 } oil || !machine.TryGetQuantity(oil, out float degrees)) return;
        bool now = CutOutRule.CutOff(cutOff, machine.Stopped, degrees, Transformer.backBelow);
        if (now == cutOff) return;
        cutOff = now;
        if (Seen.Wants("machines.transformer-oil", parent, cutOff ? "cut off" : "back"))
            Seen.Note("machines.transformer-oil", parent, degrees.ToString("0") + " C", cutOff ? "cut off" : "back");
        WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    CompProperties_PhobosTransformer Transformer => (CompProperties_PhobosTransformer)props;

    /// <summary>The game sets the output back to the Def's here, each time it joins a power net.</summary>
    public override void SetUpPowerVars()
    {
        base.SetUpPowerVars();
        PowerOutput = flow;
    }

    /// <summary>It comes on, goes off or breaks down: what flows is worked out again. The game says nothing when it is repaired: the next hour sees that.</summary>
    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal is PowerTurnedOnSignal or PowerTurnedOffSignal or "Breakdown") WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    public void Draw(float much) => Set(-much);

    public void Give(float much) => Set(much);

    void Set(float much)
    {
        flow = much;
        PowerOutput = much;
    }

    /// <summary>Looks at the batteries. True when that starts or stops its sending.</summary>
    public bool LookAtBatteries()
    {
        bool now = false;
        if (mode == TransformerMode.Send && keep > 0f && PowerNet is { batteryComps.Count: > 0 } net)
        {
            float most = net.batteryComps.Sum(static battery => battery.Props.storedEnergyMax);
            float share = most <= 0f ? 1f : net.CurrentStoredEnergy() / most;
            now = share < (held ? Mathf.Min(1f, keep + ComesBackAt) : keep);
        }
        if (now == held) return false;
        held = now;
        if (held && Seen.Wants("framework.power-line", parent, "home first")) Seen.Note("framework.power-line", parent, "stops sending below " + keep.ToStringPercent(), "home first");
        return true;
    }

    void Choose(Action change)
    {
        change();
        WorldComponent_PhobosPowerLines.Current?.Changed();
    }

    // ---- What the player sees ----

    public static string ModeLabel(TransformerMode mode) => ("PhobosLine_Mode" + mode).Translate().Resolve();

    public static string KeepLabel(float keep) => keep <= 0f ? "PhobosLine_KeepNone".Translate().Resolve() : "PhobosLine_Keep".Translate(keep.ToStringPercent().Named("SHARE")).Resolve();

    public override string CompInspectStringExtra()
    {
        var lines = WorldComponent_PhobosPowerLines.Current;
        string text = State(lines) + (mode == TransformerMode.Send ? "\n" + KeepLabel(keep) : "");
        return PowerNet == null ? text + "\n" + "PowerNotConnected".Translate() : text;
    }

    string State(WorldComponent_PhobosPowerLines? lines)
    {
        if (mode == TransformerMode.Off) return "PhobosLine_StateOff".Translate().Resolve();
        if (lines == null || !lines.TouchingAll(Tile).Any(static span => span.built)) return "PhobosLine_StateNoLine".Translate().Resolve();
        if (cutOff) return "PhobosLine_StateCutOff".Translate(Transformer.backBelow.ToStringTemperature("F0").Named("DEGREES")).Resolve();
        NamedArgument set = LineText.Watts(watts).Named("SET");
        if (mode == TransformerMode.Take) return "PhobosLine_StateTakes".Translate(LineText.Watts(flow).Named("WATTS"), set).Resolve();
        if (held) return "PhobosLine_StateHeld".Translate(keep.ToStringPercent().Named("SHARE")).Resolve();
        if (!PowerOn) return "PhobosLine_StateNoPower".Translate(LineText.Watts(-flow).Named("WATTS")).Resolve();
        return "PhobosLine_StateSends".Translate(LineText.Watts(-flow).Named("WATTS"), set).Resolve();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || WorldComponent_PhobosPowerLines.Current is not { } lines) yield break;
        yield return new Phobos.Framework.Guide.Command_PhobosGuided(parent.def)
        {
            defaultLabel = ModeLabel(mode),
            defaultDesc = "PhobosLine_ModeDesc".Translate(),
            icon = LineTextures.Mode,
            action = () => Find.WindowStack.Add(new FloatMenu(((TransformerMode[])Enum.GetValues(typeof(TransformerMode))).Select(one => new FloatMenuOption(ModeLabel(one), () => Choose(() => mode = one))).ToList())),
        };
        if (mode != TransformerMode.Off)
            yield return new Command_Action
            {
                defaultLabel = "PhobosLine_UpTo".Translate(LineText.Watts(watts).Named("WATTS")),
                defaultDesc = "PhobosLine_UpToDesc".Translate(),
                icon = LineTextures.Amount,
                action = () => Find.WindowStack.Add(new FloatMenu(PhobosPowerLineRulesDef.Current.transformerWatts
                    .Select(one => new FloatMenuOption(LineText.Watts(one), () => Choose(() => watts = one))).ToList())),
            };
        if (mode == TransformerMode.Send)
            yield return new Command_Action
            {
                defaultLabel = KeepLabel(keep),
                defaultDesc = "PhobosLine_KeepDesc".Translate(),
                icon = LineTextures.HomeFirst,
                action = () => Find.WindowStack.Add(new FloatMenu(new[] { 0f, 0.25f, 0.5f, 0.75f }.Select(one => new FloatMenuOption(KeepLabel(one), () => Choose(() =>
                {
                    keep = one;
                    LookAtBatteries();
                }))).ToList())),
            };
        yield return LineButtons.Plan(lines, Tile);
        yield return LineButtons.Open();
    }
}
