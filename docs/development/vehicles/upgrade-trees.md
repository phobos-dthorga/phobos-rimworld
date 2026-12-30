# Upgrade trees

**Status (30 Dec 2026):** kept current: `python scripts/check-upgrade-trees.py --write` draws every diagram from its Def.

One diagram for each vehicle, trailer and boat with upgrades of its own, in the order of their names. An arrow means one upgrade
needs the other. The gate refuses a tree with no diagram here, or a stale one. Never edit a diagram by hand; to add a vehicle,
give it a heading and its marker line, then run the command.

## AC-130U Spooky II

Design: [The AC-130U Spooky II: design (29 Dec 2026)](../aircraft/vehicle-ac130u.md).

<!-- upgrade-tree: Phobos_AC130U_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    Gun25["25 mm Gatling gun"]
    Gun30["30 mm cannon"]
  end
  EngineSeries35["Series 3.5 engine kit"]
  Gun40["40 mm Bofors gun"]
  Gun105["105 mm howitzer"]
  TelevisionSet["Television set"]
  StrikeRadar["Strike radar"]
  FireControl["Fire-control console"]
  WingStores["Wing bomb racks"]
  RampTubes["Ramp launch tubes"]
  EngineGuards["Engine and gearbox guards"]
  HeavyEngineGuards["Heavy engine guards"]
  ArmouredGlazing["Armoured glazing"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  EngineGuards --> HeavyEngineGuards
  Gun40 x--x Gun30
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner tiein
```

## Billy field kitchen

Design: [The field kitchen trailer (13 Nov 2026)](../archive/vehicle-field-kitchen.md).

<!-- upgrade-tree: Phobos_FieldKitchen_UpgradeTree -->
```mermaid
flowchart TB
  PhobosBillySecondRange["Second range"]
  PhobosBillyBigKettle["Big kettle"]
  PhobosBillyInsulatedTent["Insulated tent"]
  PhobosBillyDiningAnnex["Dining annex"]
  PhobosBillyWashUp["Wash-up basin (tie-in: DubsBadHygiene)"]
  PhobosBillyBiggerTank["Bigger water tank (tie-in: DubsBadHygiene)"]
  PhobosBillyPasteKitchen["Paste kitchen (tie-in: VanillaNutrientPasteExpanded)"]
  PhobosBillyBiggerPasteTank["Bigger paste tank (tie-in: VanillaNutrientPasteExpanded)"]
  PhobosBillyPasteKitchen --> PhobosBillyBiggerPasteTank
  classDef tiein stroke-dasharray: 5 5
  class PhobosBillyWashUp,PhobosBillyBiggerTank,PhobosBillyPasteKitchen,PhobosBillyBiggerPasteTank tiein
```

## Busbar generator set

Design: [The mobile generator set: design (9 Nov 2026)](../archive/vehicle-generator-set.md).

<!-- upgrade-tree: Phobos_GeneratorSet_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    PhobosRemoteWeaponStation["Remote weapon station"]
    PhobosRingGun762["Ring gun, 7.62 mm"]
    PhobosMountFwM1919["Ring mount: M1919 (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwPKM["Ring mount: PKM (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwMG3["Ring mount: MG3 (tie-in: FrontlineWorkshopCE)"]
  end
  BiggerAlternator["Uprated alternator"]
  CableReel["Cable reel"]
  BatteryBuffer["Battery buffer"]
  GroundJammer["Jammer mast"]
  HeatRecovery["Exhaust heat exchanger"]
  HeavyFan["Heavy-duty fan"]
  PhobosExhaustTurboGenerator["Exhaust turbo-generator"]
  PhobosServiceLead["Service lead"]
  PhobosEngineGuards["Engine and tank guards"]
  PhobosRunFlatTyres["Run-flat tyres"]
  PhobosEmpHardening["EMP hardening"]
  PhobosArmouredCab["Armoured cab"]
  PhobosRamBar["Ram bar"]
  PhobosHeavyCabPlates["Heavy cab plates"]
  PhobosSuppressionEngine["Engine fire suppression"]
  PhobosSuppressionCrew["Crew fire suppression"]
  PhobosGunRing["Gun ring"]
  PhobosGunShield["Gun shield"]
  PhobosSmokeDischargers["Smoke dischargers"]
  PhobosAmmoLocker["Ammunition locker"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  PhobosArmouredCab --> PhobosHeavyCabPlates
  PhobosArmouredCab --> PhobosSuppressionEngine
  PhobosArmouredCab --> PhobosSuppressionCrew
  PhobosGunRing --> PhobosRemoteWeaponStation
  PhobosGunRing --> PhobosGunShield
  PhobosGunRing --> PhobosRingGun762
  PhobosGunRing --> PhobosAmmoLocker
  PhobosArmouredCab --> PhobosSpallLiner
  PhobosGunRing --> PhobosMountFwM1919
  PhobosGunRing --> PhobosMountFwPKM
  PhobosGunRing --> PhobosMountFwMG3
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner,PhobosMountFwM1919,PhobosMountFwPKM,PhobosMountFwMG3 tiein
```

## C-27J Spartan

Design: [The C-27J Spartan: design (26 Nov 2026)](../archive/vehicle-c27j.md).

<!-- upgrade-tree: Phobos_C27J_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    Stretchers["Stretchers"]
    GunKit["MC-27J gun kit"]
    FireTank["Fire-fighting tank"]
    BombCradle["Bomb cradle and roller floor"]
  end
  subgraph alt2 ["Only one of these"]
    HeavyCrewPlates["Heavy crew plates"]
    TitaniumTubs["Titanium tubs"]
  end
  DefensiveAids["Defensive aids"]
  HeatSuppressors["Heat suppressors"]
  CrewArmour["Crew armour"]
  HoldMatting["Hold matting"]
  EngineGuards["Engine and gearbox guards"]
  HeavyEngineGuards["Heavy engine guards"]
  ArmouredGlazing["Armoured glazing"]
  ManualReversion["Cable controls"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  DefensiveAids --> HeatSuppressors
  CrewArmour --> HeavyCrewPlates
  CrewArmour --> TitaniumTubs
  EngineGuards --> HeavyEngineGuards
  CrewArmour --> ArmouredGlazing
  CrewArmour --> PhobosSpallLiner
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner tiein
```

## Coulter seed drill

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_SeedDrill_UpgradeTree -->
```mermaid
flowchart TB
  PhobosDrillWings["Wing extension"]
  PhobosDrillHopperExtension["Hopper extension"]
```

## Datum survey truck

Design: [The survey truck: design (9 Nov 2026)](../archive/vehicle-survey-truck.md).

<!-- upgrade-tree: Phobos_SurveyTruck_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    GeophoneArray["Geophone array"]
    RadiometricProbe["Radiometric probe"]
  end
  LongRangeArray["Long-range array"]
  PoweredArray["Powered array"]
  SurveyBattery["Large battery"]
  WorkLights["Work lights"]
  PhobosEngineGuards["Engine and tank guards"]
  PhobosRunFlatTyres["Run-flat tyres"]
  PhobosEmpHardening["EMP hardening"]
  PhobosArmouredCab["Armoured cab"]
  PhobosRamBar["Ram bar"]
  PhobosHeavyCabPlates["Heavy cab plates"]
  PhobosSuppressionEngine["Engine fire suppression"]
  PhobosSuppressionCrew["Crew fire suppression"]
  PhobosSmokeDischargers["Smoke dischargers"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  Hydrogeology["Groundwater sensor (tie-in: DubsBadHygiene)"]
  PhobosArmouredCab --> PhobosHeavyCabPlates
  PhobosArmouredCab --> PhobosSuppressionEngine
  PhobosArmouredCab --> PhobosSuppressionCrew
  PhobosArmouredCab --> PhobosSpallLiner
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner,Hydrogeology tiein
```

## Fathom seabed crawler

Design: [The Seabed Crawler: design (10 Nov 2026)](../archive/vehicle-seabed-crawler.md).

<!-- upgrade-tree: Phobos_SeabedCrawler_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    SensorRefit["Sensor refit"]
    LaboratoryRefit["Laboratory refit"]
  end
  BottomingWheels["Bottoming wheels"]
  Scrubber["Air scrubber"]
  WetLab["Wet laboratory"]
  DeepLab["Advanced laboratory"]
  Hydrophones["Listening array"]
  ActiveSonar["Sonar set"]
  WetLab --> DeepLab
  Hydrophones --> ActiveSonar
  ActiveSonar --> SensorRefit
  DeepLab --> LaboratoryRefit
```

## Fossor excavator

Design: [The Fossor excavator, and the machines that work beside it (18 Dec 2026)](vehicle-excavator.md).

<!-- upgrade-tree: Phobos_Fossor_UpgradeTree -->
```mermaid
flowchart TB
  GradeControl["Grade control"]
  AuxiliaryHydraulics["Auxiliary hydraulic lines"]
  HydraulicOilCooler["Hydraulic oil cooler"]
  QuickCoupler["Quick coupler"]
  ToolRack["Tool rack"]
  AuxiliaryHydraulics --> HydraulicOilCooler
  QuickCoupler --> ToolRack
```

## Garner chaser bin

Design: [D'thorga Farming, batch one: the build design (19 Nov 2026)](../archive/farming-batch-one.md).

<!-- upgrade-tree: Phobos_ChaserBin_UpgradeTree -->
```mermaid
flowchart TB
  PhobosChaserBinFastAuger["Fast auger"]
```

## Kelly drill rig

Design: [The mobile drill rig: design (9 Nov 2026)](../archive/vehicle-drill-rig.md).

<!-- upgrade-tree: Phobos_DrillRig_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    DiamondBit["Diamond core bit"]
    RcHammer["RC hammer"]
  end
  subgraph alt2 ["Only one of these"]
    PhobosRingGun762["Ring gun, 7.62 mm"]
    PhobosRingGun50["Ring gun, .50"]
    PhobosRingGun40["Ring launcher, 40 mm"]
    PhobosMountMaxxProM2HB["Ring mount: MaxxPro M2HB (tie-in: GTekMaxxPro)"]
    PhobosMountMaxxProMk19["Ring mount: MaxxPro Mk 19 (tie-in: GTekMaxxPro)"]
    PhobosMountFwM1919["Ring mount: M1919 (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwPKM["Ring mount: PKM (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwMG3["Ring mount: MG3 (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwM2HB["Ring mount: M2HB (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwDShK["Ring mount: DShK (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwMk19["Ring mount: Mk 19 (tie-in: FrontlineWorkshopCE)"]
  end
  TallMast["Tall mast"]
  ElectricPowerPack["Electric power pack"]
  WorkLights["Work lights"]
  PhobosEngineGuards["Engine and tank guards"]
  PhobosRunFlatTyres["Run-flat tyres"]
  PhobosEmpHardening["EMP hardening"]
  PhobosArmouredCab["Armoured cab"]
  PhobosRamBar["Ram bar"]
  PhobosBodyPlates["Body plates"]
  PhobosHeavyCabPlates["Heavy cab plates"]
  PhobosSuppressionEngine["Engine fire suppression"]
  PhobosSuppressionCrew["Crew fire suppression"]
  PhobosGunRing["Gun ring"]
  PhobosGunShield["Gun shield"]
  PhobosSmokeDischargers["Smoke dischargers"]
  PhobosAmmoLocker["Ammunition locker"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  WellDrillingKit["Oil well kit (tie-in: Rimefeller)"]
  DeepchemHead["Deepchem head (tie-in: VanillaChemfuelExpanded)"]
  PhobosArmouredCab --> PhobosHeavyCabPlates
  PhobosArmouredCab --> PhobosSuppressionEngine
  PhobosArmouredCab --> PhobosSuppressionCrew
  PhobosGunRing --> PhobosGunShield
  PhobosGunRing --> PhobosRingGun762
  PhobosGunRing --> PhobosRingGun50
  PhobosGunRing --> PhobosRingGun40
  PhobosGunRing --> PhobosAmmoLocker
  PhobosArmouredCab --> PhobosSpallLiner
  PhobosGunRing --> PhobosMountFwM1919
  PhobosGunRing --> PhobosMountFwPKM
  PhobosGunRing --> PhobosMountFwMG3
  PhobosGunRing --> PhobosMountFwM2HB
  PhobosGunRing --> PhobosMountFwDShK
  PhobosGunRing --> PhobosMountFwMk19
  PhobosGunRing --> PhobosMountMaxxProM2HB
  PhobosGunRing --> PhobosMountMaxxProMk19
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner,PhobosMountFwM1919,PhobosMountFwPKM,PhobosMountFwMG3,PhobosMountFwM2HB,PhobosMountFwDShK,PhobosMountFwMk19,PhobosMountMaxxProM2HB,PhobosMountMaxxProMk19,WellDrillingKit,DeepchemHead tiein
```

## Pintle flatbed trailer

Design: [Working trailers: the shared base and a catalogue (13 Nov 2026)](vehicle-trailers.md).

<!-- upgrade-tree: Phobos_FlatbedTrailer_UpgradeTree -->
```mermaid
flowchart TB
  PhobosTrailerHighSides["Greedy boards"]
```

## Pintle fuel bowser

Design: [Working trailers: the shared base and a catalogue (13 Nov 2026)](vehicle-trailers.md).

<!-- upgrade-tree: Phobos_FuelBowser_UpgradeTree -->
```mermaid
flowchart TB
  PhobosBowserLagging["Lagged tank"]
  PhobosBowserSecondHose["Second hose"]
  PhobosTrailerElectricPump["Electric pump"]
```

## Pintle paste bowser

Design: [Nutrient paste on vehicles (23 Nov 2026)](../archive/vehicle-nutrient-paste.md).

<!-- upgrade-tree: Phobos_PasteBowser_UpgradeTree -->
```mermaid
flowchart TB
  PhobosBowserLagging["Lagged tank"]
  PhobosBowserSecondHose["Second hose"]
  PhobosTrailerElectricPump["Electric pump"]
```

## Pintle shower trailer

Design: [Working trailers: the shared base and a catalogue (13 Nov 2026)](vehicle-trailers.md).

<!-- upgrade-tree: Phobos_ShowerTrailer_UpgradeTree -->
```mermaid
flowchart TB
  PhobosBowserLagging["Lagged tank"]
  PhobosBowserSecondHose["Second hose"]
  PhobosShowerThirdShower["Third shower"]
  PhobosTrailerElectricPump["Electric pump"]
```

## Pintle water bowser

Design: [Working trailers: the shared base and a catalogue (13 Nov 2026)](vehicle-trailers.md).

<!-- upgrade-tree: Phobos_WaterBowser_UpgradeTree -->
```mermaid
flowchart TB
  PhobosBowserLagging["Lagged tank"]
  PhobosBowserSecondHose["Second hose"]
  PhobosTrailerElectricPump["Electric pump"]
  PhobosBowserReverseOsmosis["Reverse-osmosis kit"]
```

## Reaper combine harvester

Design: [D'thorga Farming, batch one: the build design (19 Nov 2026)](../archive/farming-batch-one.md).

<!-- upgrade-tree: Phobos_Combine_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    PhobosCombineFrontStandard["Standard grain front"]
    PhobosCombineFrontWide["Wide grain front"]
    PhobosCombineFrontCorn["Corn header"]
  end
  PhobosCombineTankExtension["Tank extension"]
  PhobosCombineStrawChopper["Straw chopper"]
```

## Sillion turnover plough

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_Plough_UpgradeTree -->
```mermaid
flowchart TB
  PhobosPloughWings["Wing extension"]
```

## Strategic submarine

Design: [Her hull and her rooms: Part B of the strategic submarine (16 Dec 2026)](../archive/strategic-submarine-hull.md).

<!-- upgrade-tree: PhobosSubmarines_StrategicSubmarine_UpgradeTree -->
```mermaid
flowchart TB
  LargerBallastTanks["Larger ballast tanks"]
  LargerSeaWaterExchangers["Larger sea-water exchangers"]
  RaftedMachinery["Rafted machinery"]
```

## Talus tipper truck

Design: [The tipper hauler: design (9 Nov 2026)](../archive/vehicle-tipper-hauler.md).

<!-- upgrade-tree: Phobos_Tipper_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    RockBody["Rock body"]
    BulkBody["Bulk body"]
  end
  subgraph alt2 ["Only one of these"]
    PhobosRemoteWeaponStation["Remote weapon station"]
    PhobosRingGun762["Ring gun, 7.62 mm"]
    PhobosRingGun50["Ring gun, .50"]
    PhobosRingGun40["Ring launcher, 40 mm"]
    PhobosMountMaxxProM2HB["Ring mount: MaxxPro M2HB (tie-in: GTekMaxxPro)"]
    PhobosMountMaxxProMk19["Ring mount: MaxxPro Mk 19 (tie-in: GTekMaxxPro)"]
    PhobosMountFwM1919["Ring mount: M1919 (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwPKM["Ring mount: PKM (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwMG3["Ring mount: MG3 (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwM2HB["Ring mount: M2HB (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwDShK["Ring mount: DShK (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwMk19["Ring mount: Mk 19 (tie-in: FrontlineWorkshopCE)"]
  end
  HighSides["Greedy boards"]
  PhobosLoadingGrab["Loading grab"]
  PhobosEngineGuards["Engine and tank guards"]
  PhobosRunFlatTyres["Run-flat tyres"]
  PhobosEmpHardening["EMP hardening"]
  PhobosArmouredCab["Armoured cab"]
  PhobosRamBar["Ram bar"]
  PhobosBodyPlates["Body plates"]
  PhobosHeavyCabPlates["Heavy cab plates"]
  PhobosSuppressionEngine["Engine fire suppression"]
  PhobosSuppressionCrew["Crew fire suppression"]
  PhobosGunRing["Gun ring"]
  PhobosGunShield["Gun shield"]
  PhobosSmokeDischargers["Smoke dischargers"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  PhobosArmouredCab --> PhobosHeavyCabPlates
  PhobosArmouredCab --> PhobosSuppressionEngine
  PhobosArmouredCab --> PhobosSuppressionCrew
  PhobosGunRing --> PhobosRemoteWeaponStation
  PhobosGunRing --> PhobosGunShield
  PhobosGunRing --> PhobosRingGun762
  PhobosGunRing --> PhobosRingGun50
  PhobosGunRing --> PhobosRingGun40
  PhobosArmouredCab --> PhobosSpallLiner
  PhobosGunRing --> PhobosMountFwM1919
  PhobosGunRing --> PhobosMountFwPKM
  PhobosGunRing --> PhobosMountFwMG3
  PhobosGunRing --> PhobosMountFwM2HB
  PhobosGunRing --> PhobosMountFwDShK
  PhobosGunRing --> PhobosMountFwMk19
  PhobosGunRing --> PhobosMountMaxxProM2HB
  PhobosGunRing --> PhobosMountMaxxProMk19
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner,PhobosMountFwM1919,PhobosMountFwPKM,PhobosMountFwMG3,PhobosMountFwM2HB,PhobosMountFwDShK,PhobosMountFwMk19,PhobosMountMaxxProM2HB,PhobosMountMaxxProMk19 tiein
```

## Thane T130 RC tractor

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_TractorT130RC_UpgradeTree -->
```mermaid
flowchart TB
  PhobosTractorLiquidBallast["Liquid tyre ballast"]
  PhobosTractorFrontWeights["Front weights"]
  PhobosTractorDualWheels["Dual rear wheels"]
```

## Thane T130 tractor

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_TractorT130_UpgradeTree -->
```mermaid
flowchart TB
  PhobosTractorLiquidBallast["Liquid tyre ballast"]
  PhobosTractorDualWheels["Dual rear wheels"]
```

## Thane T400 B tractor

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_TractorT400B_UpgradeTree -->
```mermaid
flowchart TB
  PhobosTractorLiquidBallast["Liquid tyre ballast"]
```

## Thane T400 tractor

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_TractorT400_UpgradeTree -->
```mermaid
flowchart TB
  PhobosTractorLiquidBallast["Liquid tyre ballast"]
  PhobosTractorFrontWeights["Front weights"]
```

## Thane T60 tractor

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_TractorT60_UpgradeTree -->
```mermaid
flowchart TB
  PhobosTractorLiquidBallast["Liquid tyre ballast"]
  PhobosTractorFrontWeights["Front weights"]
  PhobosTractorDualWheels["Dual rear wheels"]
```

## The sister boats of other factions

Design: [Her hull and her rooms: Part B of the strategic submarine (16 Dec 2026)](../archive/strategic-submarine-hull.md).

<!-- upgrade-tree: PhobosSubmarines_SisterBoat_UpgradeTree -->
```mermaid
flowchart TB
  LargerBallastTanks["Larger ballast tanks"]
  LargerSeaWaterExchangers["Larger sea-water exchangers"]
  RaftedMachinery["Rafted machinery"]
```

## Tillman cultivator

Design: [D'thorga Farming, batch two: the build design (20 Nov 2026)](../archive/farming-batch-two.md).

<!-- upgrade-tree: Phobos_Cultivator_UpgradeTree -->
```mermaid
flowchart TB
  PhobosCultivatorWings["Wing extension"]
```

## Ullage bulk tanker

Design: [The bulk tanker: design (8 Nov 2026)](../archive/vehicle-bulk-tanker.md).

<!-- upgrade-tree: Phobos_Tanker_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    LiquidTank["General tank"]
    InsulatedLiquidTank["Insulated tank"]
    HighVolumeLiquidTank["High-volume tank"]
    PressureVessel["Pressure vessel (tie-in: TankerVessels)"]
    LightPressureVessel["Light vessel (tie-in: TankerVessels)"]
    HeavyWallVessel["Heavy-wall vessel (tie-in: TankerVessels)"]
  end
  subgraph alt2 ["Only one of these"]
    PhobosRingGun762["Ring gun, 7.62 mm"]
    PhobosMountFwM1919["Ring mount: M1919 (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwPKM["Ring mount: PKM (tie-in: FrontlineWorkshopCE)"]
    PhobosMountFwMG3["Ring mount: MG3 (tie-in: FrontlineWorkshopCE)"]
  end
  HoseReel["Second hose reel"]
  ElectricPump["Electric pump"]
  TwoCompartments["Two compartments"]
  ThreeCompartments["Three compartments"]
  PhobosEngineGuards["Engine and tank guards"]
  PhobosRunFlatTyres["Run-flat tyres"]
  PhobosEmpHardening["EMP hardening"]
  PhobosArmouredCab["Armoured cab"]
  PhobosRamBar["Ram bar"]
  PhobosBodyPlates["Body plates"]
  PhobosHeavyCabPlates["Heavy cab plates"]
  PhobosSuppressionEngine["Engine fire suppression"]
  PhobosSuppressionCrew["Crew fire suppression"]
  PhobosGunRing["Gun ring"]
  PhobosGunShield["Gun shield"]
  PhobosSmokeDischargers["Smoke dischargers"]
  PhobosAmmoLocker["Ammunition locker"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  ReverseOsmosisKit["Reverse-osmosis kit (tie-in: DubsBadHygiene)"]
  TwoCompartments --> ThreeCompartments
  PhobosArmouredCab --> PhobosHeavyCabPlates
  PhobosArmouredCab --> PhobosSuppressionEngine
  PhobosArmouredCab --> PhobosSuppressionCrew
  PhobosGunRing --> PhobosGunShield
  PhobosGunRing --> PhobosRingGun762
  PhobosGunRing --> PhobosAmmoLocker
  PhobosArmouredCab --> PhobosSpallLiner
  PhobosGunRing --> PhobosMountFwM1919
  PhobosGunRing --> PhobosMountFwPKM
  PhobosGunRing --> PhobosMountFwMG3
  any1(("any one"))
  LiquidTank -.- any1
  InsulatedLiquidTank -.- any1
  HighVolumeLiquidTank -.- any1
  any1 ==>|holds it on| TwoCompartments
  any2(("any one"))
  LiquidTank -.- any2
  InsulatedLiquidTank -.- any2
  HighVolumeLiquidTank -.- any2
  PressureVessel -.- any2
  LightPressureVessel -.- any2
  HeavyWallVessel -.- any2
  any2 --> ElectricPump
  any2 --> HoseReel
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner,ReverseOsmosisKit,PhobosMountFwM1919,PhobosMountFwPKM,PhobosMountFwMG3,PressureVessel,LightPressureVessel,HeavyWallVessel tiein
```

## V-22 Osprey

Design: [The V-22 Osprey: design (18 Nov 2026)](../archive/vehicle-osprey.md).

<!-- upgrade-tree: Phobos_Osprey_UpgradeTree -->
```mermaid
flowchart TB
  subgraph alt1 ["Only one of these"]
    HeavyCrewPlates["Heavy crew plates"]
    TitaniumTubs["Titanium tubs"]
  end
  subgraph alt2 ["Only one of these"]
    RampGun762["Ramp gun, 7.62 mm"]
    RampGun50["Ramp gun, .50"]
  end
  SecondHook["Second cargo hook"]
  ArmourKit["Armour kit"]
  EngineGuards["Engine and gearbox guards"]
  HeavyEngineGuards["Heavy engine guards"]
  InfraredJammer["Infrared jammer"]
  TerrainRadar["Terrain-following radar"]
  InletBarrier["Inlet barrier"]
  BellyGun["Belly minigun"]
  NoseGun["Nose gun, .50"]
  PhobosSpallLiner["Spall liner (tie-in: CombatExtended)"]
  ArmourKit --> HeavyCrewPlates
  ArmourKit --> TitaniumTubs
  EngineGuards --> HeavyEngineGuards
  ArmourKit --> PhobosSpallLiner
  classDef tiein stroke-dasharray: 5 5
  class PhobosSpallLiner tiein
```
