# The design records sorted by subject (30 Dec 2026)

**Status (30 Dec 2026):** built. **Done:** fifteen subject folders, 101 finished records archived, 23 small ones merged
into another, short statuses, one page for every upgrade tree, and checks that keep it so. Nothing waits.

**The owner's words**, 30 Dec 2026: "Our design files are quite... myriad in their nature and now, messiness. They need to be cleaned-up,
organized, and perhaps merged where likewise meets likewise as well."

Everything else on this page is the agent's choice, for the owner to revise: the folders, what was archived or merged, and the rules.

## What it was

214 live records lay in one folder, listed on one long page. Many had been built weeks before; many opened with a page of history
in place of a status; and work left open by one was named only inside it.

## What was done

| What | How |
| --- | --- |
| **Sorted** | Each live record is in its subject's folder, and each folder has an index: being built, then only designed, then research, then rules kept current |
| **Archived** | 101 records with no slice left to build. What each left open is in [outstanding work](../outstanding-work.md), under "Left by archived records (30 Dec 2026)" |
| **Merged** | 23 small records, each whole, as a section of the record it belongs to; 2 new pages gather parts with no home of their own |
| **Status** | Every status is 90 words at most: built, not built, waits on. The old opening is kept whole at each record's foot |
| **Upgrade trees** | All on [one page](../vehicles/upgrade-trees.md), so that a built vehicle's record can be archived |
| **Mended** | Sentences known to be wrong are named under a record's status, as "Out of date below"; the worst were corrected |
| **Found** | The submarine's masts, her repeater in the air and her fix were counted as built, and are not: they are slice `sub-s15` now |

## How it stays so

The rules are in [`docs/AGENTS.md`](../../AGENTS.md), and `scripts/check-doc-index.py` and `scripts/check-doc-status.py` hold them in the gate.

**A file name is a record's name for good.** About 5,000 comments in the code name records by the path they had then. They were left as
they are: changing them would have touched every mod, and the test list keeps fingerprints of code. To find one:

```
python scripts/check-doc-index.py find NAME
```

## Records that are part of another now

| Name | | Where |
| --- | --- | --- |
| `air-zones-handoff` | merged into | [signals-and-defence/air-zones-and-identification.md](../signals-and-defence/air-zones-and-identification.md#hand-off-after-air-defence-zones-and-enemies-bluffs-15-dec-2026) |
| `art-automation-and-medical-equipment` | taken out; see | [art-and-sound/art-pipeline.md](../art-and-sound/art-pipeline.md) |
| `background-cleanup` | merged into | [art-and-sound/cut-outs-and-paint-masks.md](../art-and-sound/cut-outs-and-paint-masks.md#background-clean-up-white-left-where-background-should-be-12-nov-2026) |
| `first-load-setup-wizard` | merged into | [archive/welcome-kit.md](welcome-kit.md#a-setup-wizard-on-first-load-9-nov-2026-designed-28-nov-2026) |
| `fractional-distillation` | merged into | [machines-and-chemistry/chemistry.md](../machines-and-chemistry/chemistry.md#fractional-distillation-crude-oil-split-into-its-cuts-in-dthorga-chemistry-13-dec-2026) |
| `ground-fallout` | merged into | [world/nuclear-strike-effects.md](../world/nuclear-strike-effects.md#fallout-in-the-ground-29-nov-2026) |
| `ground-listening` | merged into | [world/weather-station.md](../world/weather-station.md#listening-to-the-ground-seismographs-and-geophones-5-dec-2026) |
| `mod-news` | merged into | [archive/welcome-kit.md](welcome-kit.md#the-news-window-big-news-for-our-players-open-to-every-modder-11-dec-2026) |
| `npc-radio-uses-and-evidence` | merged into | [signals-and-defence/npc-radios.md](../signals-and-defence/npc-radios.md#npc-radio-uses-and-visible-consequences) |
| `numbers-stations` | merged into | [signals-and-defence/signals-intelligence.md](../signals-and-defence/signals-intelligence.md#numbers-stations-15-dec-2026) |
| `radio-pocket-computers` | merged into | [mail-and-data/remote-mail-and-data.md](../mail-and-data/remote-mail-and-data.md#a-laptop-a-pocket-terminal-and-a-mobile-phone-4-dec-2026) |
| `readable-colours` | merged into | [archive/ui-kit-2026-12-06.md](ui-kit-2026-12-06.md#readable-colours-paper-standards-and-the-contrast-rule-7-dec-2026) |
| `relay-mast-sharing` | merged into | [radio/radio-advice-and-relays.md](../radio/radio-advice-and-relays.md#sharing-a-relay-mast-more-radios-and-what-a-full-mast-costs-6-dec-2026) |
| `seen-in-play-checks` | merged into | [archive/test-automation.md](test-automation.md#seen-in-play-checks-figures-order-parts-and-staleness-18-nov-2026) |
| `signals-intelligence-desk` | merged into | [signals-and-defence/signals-intelligence-slices.md](../signals-and-defence/signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026) |
| `signals-intelligence-files` | merged into | [signals-and-defence/signals-intelligence-slices.md](../signals-and-defence/signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026) |
| `signals-intelligence-ledger` | merged into | [signals-and-defence/signals-intelligence-slices.md](../signals-and-defence/signals-intelligence-slices.md#the-traffic-ledger-slice-si-s1-29-dec-2026) |
| `signals-intelligence-places` | merged into | [signals-and-defence/signals-intelligence-slices.md](../signals-and-defence/signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026) |
| `vaccines-and-prevention` | merged into | [medical/medical-care-round-two.md](../medical/medical-care-round-two.md#vaccines-and-prevention-for-healthy-pawns-design-7-nov-2026) |
| `vehicle-f35b-air-to-air` | merged into | [aircraft/vehicle-f35b.md](../aircraft/vehicle-f35b.md#the-f-35b-in-the-air-against-aircraft-23-dec-2026) |
| `vehicle-f35b-keeping` | merged into | [aircraft/vehicle-f35b.md](../aircraft/vehicle-f35b.md#keeping-the-f-35b-her-ground-her-upkeep-her-pilot-and-her-wreck-23-dec-2026) |
| `vehicle-paint-masks` | merged into | [art-and-sound/cut-outs-and-paint-masks.md](../art-and-sound/cut-outs-and-paint-masks.md#vehicle-paint-masks-by-region-repaired-by-parts-16-nov-2026) |
| `vehicle-prisoner-transport` | merged into | [vehicles/vehicle-trailers.md](../vehicles/vehicle-trailers.md#the-prisoner-transport-trailer-13-nov-2026) |
| `vehicle-road-paver` | merged into | [vehicles/vehicle-excavator.md](../vehicles/vehicle-excavator.md#the-road-paver-and-roller-vehicles-that-lay-asphalt-roads-on-the-world-map-17-dec-2026) |

## Records that kept their file, by folder

- **aircraft/**: `aircraft-protection`, `autonomous-aircraft`, `ramp-bombs`, `vehicle-ac130u`, `vehicle-f35b`,
  `vehicle-f35b-signature-sensors`, `vehicle-f35b-stores`.
- **art-and-sound/**: `alternate-looks`, `art-pipeline`, `paid-image-generation-rules`, `sound-catalogue`, `sound-generation`,
  `sound-lora-pilot`.
- **boats-and-submarines/**: `strategic-submarine`, `strategic-submarine-loss`, `strategic-submarine-order`,
  `strategic-submarine-other-boats`, `strategic-submarine-people`, `submarine-signals`, `working-boats`.
- **farming/**: `farming-machines`, `farming-production`, `farming-remote-farms`, `farming-soil`.
- **machines-and-chemistry/**: `chemistry`, `chemistry-fine-chemicals`, `huge-machines-and-process-machinery`, `machine-systems`,
  `ventilation-and-hydrogen`.
- **mail-and-data/**: `colony-gazette`, `computers-kit`, `mail-and-data-connections`, `remote-mail-and-data`,
  `research-letters-and-payback`.
- **medical/**: `genomes`, `medical-care-round-two`.
- **other-mods/**: `altered-carbon-plans`, `altered-carbon-tie-ins`, `potemkinvillager-updates-2026-12-29`.
- **radio/**: `radio-advice-and-relays`, `radio-broadcast-station`, `radio-framework-design`, `radio-reference-checks`,
  `radio-ties-with-other-mods`, `signal-delay`.
- **screens-and-first-steps/**: `fittings-catalogue`, `gizmo-crowding`, `in-game-guide`, `notices`.
- **signals-and-defence/**: `air-defence-tie-ins`, `air-zones-and-identification`, `analyser-bench`, `electronic-warfare`,
  `npc-radios`, `radar-and-air-defence`, `signals-intelligence`.
- **space/**: `launch-control`, `recon-satellites`, `secured-aboard`.
- **tools-and-code/**: `accepting-tests`, `companion-speed`, `framework-cost-when-unused`, `framework-homes`, `game-runs`,
  `performance-savings`, `third-party-libraries-2026-12-06`.
- **vehicles/**: `utility-vehicles-design`, `vehicle-author-overrides`, `vehicle-crew-machines`, `vehicle-excavator`,
  `vehicle-framework-mechanics`, `vehicle-low-loader`, `vehicle-standard`, `vehicle-trailers`, `vehicle-weight-and-movement`.
- **world/**: `client-states-wars-diplomacy`, `faction-attacks`, `living-economy`, `living-region`, `nuclear-pulse-and-radio`,
  `nuclear-strike-effects`, `places-that-sleep`, `settling-people-with-clients`, `storyteller-timers`, `trade-stock`,
  `weather-station`, `world-industry`, `world-lines`, `world-travel-speeds`.

## Archived

`aeroplane-flight`, `aircraft-attack-runs`, `airdrop`, `airmanship`, `art-backlog`, `autonomous-vehicles`, `building-systems`,
`buildings-turn-2026-12-17`, `companion-seven-things`, `cross-map-strikes`, `damage-marks`, `design-progress`, `drawn-patterns`,
`farming-batch-one`, `farming-batch-two`, `fire-smoke-and-bad-air`, `frameworks-to-gather-2026-12-06`, `gate-improvements`,
`hard-burn-review-2026-12-29`, `living-economy-next`, `military-vehicles-research`, `mod-installs`, `mod-review-tool`,
`modern-military-vehicles`, `new-mods-review-2026-12-07`, `patch-xml-kept-alive-2026-11-21`, `radio-care-mail`,
`radio-data-links`, `radio-everyday-and-radar`, `radio-fleet-ideas`, `radio-from-orbit`, `radio-hf`, `radio-hydrogen-line`,
`radio-life-on-the-air`, `radio-machine-noise`, `radio-mail`, `radio-mail-answers`, `radio-meteor-scatter`, `radio-on-the-go`,
`radio-over-the-horizon`, `radio-stations`, `radio-upgrades-review`, `radio-visuals`, `radio-world-coverage`, `rooms-that-close`,
`rtg-carried`, `satellite-kit`, `satellites-and-computers-2026-12-10`, `soft-dependency-crosslinks`, `strategic-submarine-hull`,
`strategic-submarine-plant`, `strategic-submarine-tubes`, `strategic-submarine-world`, `strategic-submarine-yard`,
`submarine-finding-and-depth`, `submarine-framework`, `tank-farm`, `territories`, `test-automation`, `things-in-orbit`,
`timing-and-phobos-scope`, `trade-price-mods`, `ui-kit-2026-12-06`, `universal-hoppers`, `vehicle-altitude-and-turbines`,
`vehicle-animation-research`, `vehicle-bulk-tanker`, `vehicle-c27j`, `vehicle-crosslinks`, `vehicle-drill-rig`,
`vehicle-emergent-play`, `vehicle-field-kitchen`, `vehicle-generator-set`, `vehicle-militarised-service-vehicles`,
`vehicle-nutrient-paste`, `vehicle-osprey`, `vehicle-presentation-design`, `vehicle-railcars`, `vehicle-real-figures-design`,
`vehicle-references`, `vehicle-schematic`, `vehicle-seabed-crawler`, `vehicle-survey-truck`, `vehicle-systems-design`,
`vehicle-tipper-hauler`, `vehicle-upgrades-round-two`, `vehicle-working-machines`, `vehicle-world-map-design`,
`vehicleraid-tie-in`, `vehicles-at-work-tie-ins`, `vte-banking-study`, `walk-in-machines`, `water-tap`, `way-finding`,
`welcome-kit`, `working-boats-2a-rest-handoff`, `workshop-dense-pages`, `world-elevation-and-descents`, `world-industry-slice-2`,
`world-industry-slice-3`, `world-industry-slice-4`.
