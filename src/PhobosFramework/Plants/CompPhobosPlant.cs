using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>Puts a plant (<see cref="PhobosPlantDef"/>) to work on a building. The building's own power comp, switch and upgrades are used where it has them.</summary>
public class CompProperties_PhobosPlant : CompProperties
{
    public PhobosPlantDef? plant;
    /// <summary>
    /// The game's heat units given to the room for each watt-second the plant gives off. As the game's own electric smelter, which draws 700 W and gives 9 a
    /// second: a works is a machine in a shed, not the little heater beside it, which the game makes nearly ten times as strong for its power.
    /// </summary>
    public float roomHeatPerWattSecond = 9f / 700f;

    public CompProperties_PhobosPlant() => compClass = typeof(CompPhobosPlant);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (plant == null) yield return parentDef.defName + ": CompProperties_PhobosPlant names no plant";
    }
}

/// <summary>
/// A building's works, run once every 250 ticks (Framework 0.423.0; docs/development/building-systems.md, BS2 and BS13). The sums are <see cref="PlantRun"/>'s;
/// this gives them the weather or the room's heat, the power, the fitted upgrades and their place in the save, and gives back to the room the heat they lose. A plant
/// without power still keeps its heat and runs what needs none. It asks for no more power than it last used, so a works at rest takes only its idle draw.
/// </summary>
public class CompPhobosPlant : ThingComp, ISteadyLook
{
    /// <summary>How long a plant left unlooked at is worked out for at most, hours; longer away, it has gone cold (a building packed up and set down again).</summary>
    const double MostHours = 1;
    /// <summary>The surroundings' heat the sums are given, whatever burns around the building, °C.</summary>
    const float LeastCelsius = -100f, MostCelsius = 150f;
    const int LookTicks = 250;
    /// <summary>How long each reading is remembered, hours.</summary>
    public const int HistoryHours = 48;
    const int NoStage = -1, NotRead = -2;
    /// <summary>How long trouble lasts before anybody is called: a game hour.</summary>
    const int TroubleTicks = GenDate.TicksPerHour;
    /// <summary>The health below which a part that waits for the plant to cool is worth calling about: half way down its fall, by then it has done less for days.</summary>
    const double BadlyWorn = 0.35;

    PlantRun? run;
    bool tried;
    List<string>? saved;
    int lookedTick = -1;
    HistoryRing?[] histories = Array.Empty<HistoryRing?>();
    /// <summary>The stage each reading is in, and what it last read. Derived, never saved.</summary>
    int[] stages = Array.Empty<int>(), stageSince = Array.Empty<int>();
    double[] readings = Array.Empty<double>();
    double demandKilowatts;

    /// <summary>What the player has changed at the hatches from how they were made: a hatch by its vessel, one of its goods by the vessel and the thing.</summary>
    List<string> switched = new();
    /// <summary>The player's levels for each store with a hatch both ways, by its vessel; one never changed is not kept.</summary>
    Dictionary<string, HatchLevels> levels = new();

    CompPowerTrader? power;
    PlantMapLooks? looks;
    PlantSounds? sounds;
    CompPhobosPlantGlower? glower;
    CompPhobosBuildingUpgrades? upgrades;

    public CompProperties_PhobosPlant Props => (CompProperties_PhobosPlant)props;
    /// <summary>The mending of its parts.</summary>
    public readonly PlantMending Mending;
    /// <summary>The seeing to its adjustment.</summary>
    public readonly PlantTending Tending;

    public CompPhobosPlant()
    {
        Mending = new PlantMending(this);
        Tending = new PlantTending(this);
    }

    /// <summary>How fast parts wear, as the player has it (Framework 0.438.0).</summary>
    static double WearFactor => Machines.MachineWear.Factor;

    /// <summary>The plant at work, or null where its Def is wrong (the log says how at startup).</summary>
    public PlantRun? Run
    {
        get
        {
            if (!tried) Build();
            return run;
        }
    }

    public IReadOnlyList<ReadingSpec> Readings => Props.plant?.plant.readings ?? (IReadOnlyList<ReadingSpec>)Array.Empty<ReadingSpec>();
    public IReadOnlyList<PlantPort> Ports => Props.plant?.ports ?? (IReadOnlyList<PlantPort>)Array.Empty<PlantPort>();
    public IReadOnlyList<PlantHatch> Hatches => Props.plant?.hatches ?? (IReadOnlyList<PlantHatch>)Array.Empty<PlantHatch>();
    /// <summary>How often the plant has been looked at since the game was loaded: what is shown need be made again only when this changes.</summary>
    public int Looks { get; private set; }
    /// <summary>Whether it has its electricity; a building that takes none always has.</summary>
    public bool HasPower => power == null || power.PowerOn;
    /// <summary>What a reading read at the last look.</summary>
    public double Reading(int reading) => reading < readings.Length ? readings[reading] : 0;
    public ReadingStage? Stage(int reading) => reading < stages.Length && stages[reading] >= 0 ? Readings[reading].stages[stages[reading]] : null;
    /// <summary>Two days of a reading, a sample a look.</summary>
    public HistoryRing? History(int reading) => reading < histories.Length ? histories[reading] : null;
    /// <summary>What has happened to it, newest first.</summary>
    public readonly PlantLog Log = new();
    /// <summary>What stopped each link at the last look; nothing is kept in the save, as the next look finds it again.</summary>
    [Unsaved]
    string?[] linkTrouble = Array.Empty<string?>();

    // ---- A holder of any gas ----

    PhobosGasDef? held;

    /// <summary>It has ports for whatever gas comes: a holder.</summary>
    public bool HoldsAnyGas => Ports.Any(port => port.gas == null);

    /// <summary>The gas a port is for now: its own, or what its store holds.</summary>
    public PhobosGasDef? GasAt(PlantPort port) => port.gas ?? (Run is { } plant ? PhobosGasDef.Of(plant.VesselOf(port.vessel)) : null);

    /// <summary>Whether what a holder is for has changed since this was last asked.</summary>
    public bool HeldGasChanged()
    {
        if (Ports.Count == 0 || Ports[0].gas != null) return false;
        PhobosGasDef? now = GasAt(Ports[0]);
        if (now == held) return false;
        held = now;
        if (now != null && Seen.Wants("framework.gas-holder", parent, "takes a gas")) Seen.Note("framework.gas-holder", parent, now.label, "takes a gas");
        return true;
    }

    /// <summary>Lets all a holder has go to the open air.</summary>
    public void LetGasOut()
    {
        if (Run is not { } plant) return;
        foreach (PlantPort port in Ports)
        {
            if (port.gas == null) Array.Clear(plant.VesselOf(port.vessel).Moles);
        }
        plant.Touch();
        sounds?.Moment(PlantSoundKind.LetOut);
        Seen.Note("framework.gas-holder", parent, null, "let out");
        if (parent.Spawned && HeldGasChanged()) parent.Map.GetComponent<MapComponent_PhobosGasPipes>().GasChanged();
    }

    void Build()
    {
        tried = true;
        if (Props.plant is not { } def) return;
        run = PlantRun.Make(def.plant, PhobosSubstanceDef.FiguresOf, PhobosReactionDef.FiguresOf, SurroundingsKelvin(), out _);
        if (run == null) return;
        Refit();
        if (saved != null) PlantRecord.Read(run, saved);
        saved = null;
        KeepAllowed();
        int count = def.plant.readings.Count;
        if (histories.Length != count) histories = new HistoryRing?[count];
        readings = new double[count];
        stages = new int[count];
        stageSince = new int[count];
        for (int i = 0; i < count; i++)
        {
            stages[i] = NotRead;
            histories[i] ??= new HistoryRing(HistoryRing.SamplesFor(HistoryHours, LookTicks));
        }
    }

    /// <summary>Gives the plant what the fitted upgrades change, all together.</summary>
    void Refit()
    {
        if (run == null) return;
        var changes = new List<PlantChange>();
        foreach (PhobosBuildingUpgradeDef def in upgrades?.Fitted ?? (IReadOnlyList<PhobosBuildingUpgradeDef>)Array.Empty<PhobosBuildingUpgradeDef>())
        {
            if (def?.GetModExtension<PhobosPlantChangesExtension>() is { } extension && extension.plants.Contains(Props.plant!)) changes.AddRange(extension.changes);
        }
        run.Fit(changes);
        KeepAllowed();
    }

    /// <summary>
    /// A control standing at an option whose upgrade has come off goes back to the nearest option before it that needs nothing missing, else to where it starts.
    /// Before it is set down its upgrades are not known yet, so nothing is moved then.
    /// </summary>
    void KeepAllowed()
    {
        if (run == null || (upgrades == null && !parent.Spawned)) return;
        for (int c = 0; c < run.Chosen.Length; c++)
        {
            ControlSpec control = run.Spec.controls[c];
            if (Allows(control.options[run.Chosen[c]])) continue;
            int back = run.Chosen[c] - 1;
            while (back >= 0 && !Allows(control.options[back])) back--;
            run.Choose(c, back >= 0 ? back : control.Start);
        }
    }

    /// <summary>Whether an option may be chosen: one that needs an upgrade has it fitted.</summary>
    public bool Allows(ControlOption option) => option.needs == "" || Fitted(option.needs);

    /// <summary>Whether it glows enough to light the ground round it.</summary>
    public bool Shines => Run is { } plant && Props.plant!.map.Shines(plant);

    /// <summary>Whether an upgrade is fitted, by its defName.</summary>
    public bool Fitted(string upgrade) => upgrades?.Fitted.Any(def => def.defName == upgrade) == true;

    double SurroundingsKelvin() => PlantSpec.Kelvin(parent.Spawned ? Math.Clamp(parent.AmbientTemperature, LeastCelsius, MostCelsius) : 15f);

    // ---- The player's choices ----

    /// <summary>Chooses a control's option, unless it needs an upgrade not fitted.</summary>
    public void Choose(int control, int option)
    {
        if (Run is { } plant && Allows(plant.Spec.controls[control].options[option])) plant.Choose(control, option);
    }

    static string KeyOf(PlantHatch hatch, PlantGood good) => hatch.vessel + " " + good.thing!.defName;

    /// <summary>Whether haulers see to this hatch by themselves.</summary>
    public bool Keeps(PlantHatch hatch) => !switched.Contains(hatch.vessel);
    /// <summary>Whether these goods are brought to it.</summary>
    public bool Uses(PlantHatch hatch, PlantGood good) => good.startOff == switched.Contains(KeyOf(hatch, good));
    public void SwitchKeeping(PlantHatch hatch) => Switch(hatch.vessel);
    public void SwitchUse(PlantHatch hatch, PlantGood good) => Switch(KeyOf(hatch, good));

    void Switch(string key)
    {
        if (!switched.Remove(key)) switched.Add(key);
    }

    /// <summary>The levels haulers keep a hatch both ways by: the player's, or as it was made.</summary>
    public HatchLevels LevelsOf(PlantHatch hatch) => levels.TryGetValue(hatch.vessel, out HatchLevels? kept) ? kept : new HatchLevels { keepOut = hatch.keepOut };

    public void SetFillTo(PlantHatch hatch, float share) => Kept(hatch).fillTo = share;
    public void SetKeepAtLeast(PlantHatch hatch, float share) => Kept(hatch).keepAtLeast = share;
    public void SetKeepOut(PlantHatch hatch, int count) => Kept(hatch).keepOut = count;

    HatchLevels Kept(PlantHatch hatch)
    {
        if (!levels.TryGetValue(hatch.vessel, out HatchLevels? kept)) levels[hatch.vessel] = kept = LevelsOf(hatch);
        return kept;
    }

    /// <summary>Which of a hatch's goods its store holds (<see cref="OneGoodRule"/>): an index, Any while it is empty, or None.</summary>
    public int HeldFor(PlantHatch hatch)
    {
        if (Run is not { } plant) return OneGoodRule.None;
        var made = new List<IReadOnlyList<int>>();
        foreach (PlantGood good in hatch.goods) made.Add(hatch.MadeOf(plant, good));
        return OneGoodRule.For(plant.VesselOf(hatch.vessel).Moles, made, PipeNetRule.Dregs);
    }

    /// <summary>The hatch both ways, if the plant has one.</summary>
    public PlantHatch? TwoWay => Hatches.FirstOrDefault(hatch => hatch.both);

    // ---- Its time ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        glower = parent.GetComp<CompPhobosPlantGlower>();
        looks = Props.plant is { map.looks.Count: > 0 } def ? new PlantMapLooks(this, def.map) : null;
        if (tried) Refit();
        sounds = Props.plant is { sounds.Count: > 0 } heard && Run is { } plant ? new PlantSounds(parent, heard.sounds, plant) : null;
        // Packed up and set down again long after: whatever was hot is not, and no fire was kept in.
        if (lookedTick >= 0 && ElapsedRule.Hours(Find.TickManager.TicksGame, lookedTick, double.MaxValue) > MostHours) Run?.GoCold(SurroundingsKelvin());
        if (lookedTick < 0 || !respawningAfterLoad) lookedTick = Find.TickManager.TicksGame;
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        MapRegistry<CompPhobosPlant>.Add(parent.Map, this);
        MapRegistry<IBuildingWork>.Add(parent.Map, Mending);
        if (Ports.Count > 0) parent.Map.GetComponent<MapComponent_PhobosGasPipes>().Add(this);
        if (looks is { Puffs: true }) MapComponent_PhobosFx.For(parent.Map)?.AddSource(parent, looks);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        MapRegistry<CompPhobosPlant>.Remove(map, this);
        MapRegistry<IBuildingWork>.Remove(map, Mending);
        Mending.StopWork(map);
        sounds?.End();
        if (Ports.Count > 0) map.GetComponent<MapComponent_PhobosGasPipes>().Remove(this);
        MapComponent_PhobosFx.For(map)?.RemoveSource(parent);
        base.PostDeSpawn(map, mode);
    }

    public override void ReceiveCompSignal(string signal)
    {
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) Refit();
        else if (signal == CompPowerTrader.PowerTurnedOffSignal && parent.Spawned) sounds?.PowerLost();
    }

    public void SteadyLook()
    {
        int now = Find.TickManager.TicksGame;
        double hours = ElapsedRule.Hours(now, lookedTick, MostHours);
        lookedTick = now;
        if (hours <= 0 || !parent.Spawned || Run is not { } plant) return;
        bool hasPower = HasPower;
        foreach (PlantWell well in Props.plant!.wells)
        {
            if (hasPower || well.unpowered) plant.Put(plant.Spec.Vessel(well.vessel), plant.SubstanceOf(well.substance), well.kilogramsPerDay * hours / 24);
        }
        List<PlantLink> links = Props.plant.links;
        if (linkTrouble.Length != links.Count) linkTrouble = new string?[links.Count];
        // A link's pumps are the plant's own, and stop with its power.
        for (int i = 0; i < links.Count; i++) linkTrouble[i] = hasPower ? links[i].Move(plant, parent, hours) : null;
        // A cold sphere's boil-off needs no power and goes on whatever else the plant does.
        if (plant.Lose(hours) > 0 && Seen.Wants("framework.store-loss", parent)) Seen.Note("framework.store-loss", parent, null, parent.def.defName);
        plant.WearFactor = WearFactor;
        plant.Advance(hours, SurroundingsKelvin(), hasPower);
        // With the power off it goes on asking for what it last used, so the grid does not see a works that wants nothing, start it, and fail again.
        if (hasPower) demandKilowatts = plant.Resting ? 0 : plant.Plant.Kilowatts();
        if (power != null) power.PowerOutput = -(power.Props.PowerConsumption + (float)(demandKilowatts * 1000 / PowerUnits.RealWattsPerGameWatt));
        if (plant.GivenOff != 0) GenTemperature.PushHeat(parent, (float)plant.GivenOff * Props.roomHeatPerWattSecond);
        for (int i = 0; i < readings.Length; i++) Look(plant, i);
        sounds?.Look(hours);
        Mending.Look();
        Looks++;
        if (glower is { } light && light.Glows != Shines) light.UpdateLit(parent.Map);
    }

    /// <summary>A blow to the building lands on one of its parts; a catalyst is safe in its vessel. Where parts do not wear, blows spare them too.</summary>
    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (totalDamageDealt <= 0f || dinfo.Def == DamageDefOf.Deterioration || !FrameworkMod.Settings.plantPartsWear || Run is not { } plant) return;
        List<PartSpec> parts = plant.Spec.parts;
        int hit = Rand.Range(0, parts.Count);
        if (parts.Count > 0 && parts[hit].catalyst == "") plant.SetHealth(hit, PlantMendRule.AfterHit(plant.HealthOf(hit), totalDamageDealt, parent.MaxHitPoints));
    }

    void Look(PlantRun plant, int reading)
    {
        ReadingSpec spec = plant.Spec.readings[reading];
        double value = readings[reading] = PlantReading.Read(plant, spec);
        histories[reading]!.Push((float)value);
        int was = stages[reading], now = NoStage;
        for (int s = 0; s < spec.stages.Count && now < 0; s++)
        {
            if (spec.stages[s].Holds(value)) now = s;
        }
        stages[reading] = now;
        if (now != was) stageSince[reading] = lookedTick;
        // The first look after a load finds the stage it was in; it does not enter it.
        if (was == NotRead || now == was || now < 0) return;
        if (spec.stages[now].entered != "") Log.Add(lookedTick, spec.key, now);
        if (spec.stages[now].level == ReadingLevel.Trouble && HasPower) sounds?.Moment(PlantSoundKind.Trips);
    }

    // ---- What it says ----

    /// <summary>What is wrong that will not come right by itself, or null.</summary>
    public string? Trouble()
    {
        if (Run is not { ShutOff: false } plant) return null;
        for (int i = 0; i < stages.Length; i++)
        {
            if (Stage(i) is { level: ReadingLevel.Trouble } stage && Find.TickManager.TicksGame - stageSince[i] >= TroubleTicks)
                return "PhobosPlant_ReadingLine".Translate(Readings[i].label.CapitalizeFirst().Named("READING"), stage.label.Named("STAGE")).Resolve();
        }
        for (int p = 0; p < plant.Spec.parts.Count; p++)
        {
            PartSpec part = plant.Spec.parts[p];
            if (plant.HealthOf(p) < BadlyWorn && Mending.IsWanted(part.key, plant.HealthOf(p)) && !Mending.CanBeTouched(part.key))
                return "PhobosPlant_TroubleHot".Translate(part.label.CapitalizeFirst().Named("PART")).Resolve();
        }
        return null;
    }

    /// <summary>A line of the log in words, or null for one about something the plant no longer has.</summary>
    public string? Words(PlantLog.Line line)
    {
        PlantSpec spec = Props.plant!.plant;
        if (line.Stage >= 0)
        {
            int reading = spec.Reading(line.Key);
            return reading >= 0 && line.Stage < spec.readings[reading].stages.Count ? spec.readings[reading].stages[line.Stage].entered : null;
        }
        int part = spec.Part(line.Key);
        return part < 0 ? null : (Tending.Is(line.Key) ? "PhobosPlant_LogTended" : "PhobosPlant_LogMended").Translate(spec.parts[part].label.Named("PART")).Resolve();
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        foreach (PlantPort port in Ports)
        {
            if (port.HasLeg && parent.Map.GetComponent<MapComponent_PhobosGasPipes>().PipeAt(port, parent.Position, parent.Rotation) is { } pipe) PipeMarks.PrintLeg(layer, port, parent, pipe);
        }
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (looks != null && Run is { } plant) looks.Draw(plant);
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        foreach (PlantPort port in Ports) PipeMarks.Draw(port, parent.Position, parent.Rotation, GasAt(port));
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Run == null) yield break;
        if (HoldsAnyGas)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosPipe_LetOut".Translate(),
                defaultDesc = "PhobosPipe_LetOutDesc".Translate(),
                icon = PlantPictures.LetOut,
                Disabled = GasAt(Ports[0]) == null,
                disabledReason = "PhobosPipe_HolderEmpty".Translate(),
                action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosPipe_LetOutConfirm".Translate(HeldText().Named("HELD")), LetGasOut, destructive: true)),
            };
        }
        // A holder has nothing at work to look into; a tank has its readings and its hatch's levels.
        if (Props.plant!.plant.devices.Count > 0 || Props.plant.plant.readings.Count > 0 || TwoWay != null) yield return new Command_Action
        {
            defaultLabel = "PhobosPlant_Button".Translate(),
            defaultDesc = "PhobosPlant_ButtonDesc".Translate(),
            icon = PlantPictures.Button,
            action = () => Window_PhobosPlant.Toggle(this),
        };
    }

    /// <summary>What a holder has, as "12 kg of nitrogen, 40% full".</summary>
    string HeldText()
    {
        if (Run is not { } plant || GasAt(Ports[0]) is not { } gas) return "PhobosPipe_HolderEmpty".Translate().Resolve();
        ProcessVessel store = plant.VesselOf(Ports[0].vessel);
        double kilograms = 0;
        for (int i = 0; i < store.Moles.Length; i++) kilograms += store.Substances[i].Kilograms(store.Moles[i]);
        return "PhobosPipe_HolderHolds".Translate(kilograms.ToString(kilograms < 10 ? "0.0" : "0").Named("KG"), gas.label.Named("GAS"), ((float)PlantReading.Full(store)).ToStringPercent().Named("FULL")).Resolve();
    }

    /// <summary>What a tank with a hatch both ways holds, or what it would take while it is empty.</summary>
    string TankText(PlantHatch hatch)
    {
        int heldFor = HeldFor(hatch);
        if (heldFor == OneGoodRule.None) return "PhobosPlant_TankOther".Translate().Resolve();
        if (heldFor == OneGoodRule.Any)
        {
            List<string> takes = hatch.goods.Where(good => Uses(hatch, good)).Select(good => good.thing!.label).ToList();
            return takes.Count == 0 ? "PhobosPlant_TankEmptyNothing".Translate().Resolve() : "PhobosPlant_TankEmpty".Translate(takes.ToCommaListOr().Named("GOODS")).Resolve();
        }
        PlantGood held = hatch.goods[heldFor];
        (double kilograms, double room) = PlantHands.Stock(this, hatch);
        return "PhobosPlant_TankHolds".Translate(kilograms.ToString("N0").Named("KG"), held.thing!.label.Named("GOOD"), ((float)(kilograms / Math.Max(1e-6, kilograms + room))).ToStringPercent().Named("FULL")).Resolve();
    }

    /// <summary>Each reading that is not as it should be, and whether somebody must light it.</summary>
    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        if (Run is not { } plant) return "";
        for (int i = 0; i < stages.Length; i++)
        {
            if (Stage(i) is { level: not ReadingLevel.Fine } stage)
            {
                text.AppendLine("PhobosPlant_ReadingLine".Translate(Readings[i].label.CapitalizeFirst().Named("READING"), stage.label.Named("STAGE")).Resolve());
            }
        }
        if (plant.WantsLighting()) text.AppendLine("PhobosPlant_WantsLighting".Translate().Resolve());
        if (TwoWay is { } tank) text.AppendLine(TankText(tank));
        if (Mending.InspectLine() is { } mending) text.AppendLine(mending);
        if (Tending.InspectLine() is { } tending) text.AppendLine(tending);
        foreach (string? trouble in linkTrouble)
        {
            if (trouble != null) text.AppendLine(trouble);
        }
        if (parent.Spawned && Ports.Count > 0)
        {
            MapComponent_PhobosGasPipes pipes = parent.Map.GetComponent<MapComponent_PhobosGasPipes>();
            if (HoldsAnyGas)
            {
                text.AppendLine(HeldText().CapitalizeFirst());
                if (!Ports.Any(port => pipes.IsJoined(this, port))) text.AppendLine("PhobosPipe_HolderUnjoined".Translate().Resolve());
            }
            else foreach (PlantPort port in Ports)
            {
                if (!pipes.IsJoined(this, port)) text.AppendLine("PhobosPipe_Unjoined".Translate(plant.Spec.vessels[plant.Spec.Vessel(port.vessel)].label.CapitalizeFirst().Named("PORT")).Resolve());
            }
        }
        return text.ToString().TrimEndNewlines();
    }

    // ---- The save ----

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lookedTick, "PhobosPlant_looked", -1);
        Scribe_Values.Look(ref demandKilowatts, "PhobosPlant_demand");
        Scribe_Collections.Look(ref switched, "PhobosPlant_switched", LookMode.Value);
        Scribe_Collections.Look(ref levels, "PhobosPlant_levels", LookMode.Value, LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            switched ??= new List<string>();
            levels ??= new Dictionary<string, HatchLevels>();
        }
        Mending.ExposeData();
        Tending.ExposeData();
        List<string>? log = Scribe.mode == LoadSaveMode.Saving ? Log.Write() : null;
        Scribe_Collections.Look(ref log, "PhobosPlant_log", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars && log != null) Log.Read(log);
        List<string>? lines = Scribe.mode == LoadSaveMode.Saving && run != null ? PlantRecord.Write(run) : saved;
        Scribe_Collections.Look(ref lines, "PhobosPlant_state", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.Saving) saved = lines;
        IReadOnlyList<ReadingSpec> specs = Readings;
        if (histories.Length != specs.Count) histories = new HistoryRing?[specs.Count];
        for (int i = 0; i < specs.Count; i++)
        {
            ScribeHistory.Look(ref histories[i], "PhobosPlant_history_" + specs[i].key, HistoryRing.SamplesFor(HistoryHours, LookTicks), (float)specs[i].least, (float)specs[i].most);
        }
    }
}
