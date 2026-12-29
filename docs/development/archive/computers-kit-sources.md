# The computers kit's figures against the real world (12 Dec 2026)

**Status (12 Dec 2026):** research note. It checks the [authored] figures of [the computers kit](../mail-and-data/computers-kit.md) (CK1 to CK39, MH1 to MH8)
against named primary sources, and the record's [unverified] marks. It replaces nothing: every figure stays the record's until the owner
changes it, and **the owner's answers of 12 Dec 2026 on what this note found are in the record** ("The owner's cards of 12 Dec 2026").
Written by a research agent of the session computers-kit-rules, on the owner's card of 12 Dec 2026 ("I research it here"), in place of
the ChatGPT hand-off of 11 Dec 2026, whose note never arrived.

**How to read it:** **Found** is what the source says; **Ours** is our inference. Each row says whether the source page was opened, or
only quoted in a search result ("search excerpt"): **a search excerpt is not yet a checked source**, so open it before its figure is
printed for players. Anything not found is marked unverified. The sources' findings are theirs; how we use them is ours.

## What it changed

- **The record's worked example broke its own rule** (CK7): its desktop's 394 W of parts sat on the 300 W supply. The mock-up used the
  600 W supply at 85%, so the wall gives 464 W, not 493 W. The record is corrected.
- **Answered by the owner, 12 Dec 2026**: tape in two grades (an old one like LTO-1, a modern one like LTO-5/6); disks follow the room and
  their 60 °C rating, not the chips' temperature; wireless shows 54 Mbit/s as its link rate and moves about 30 Mbit/s of data, shared.
- **Kept, with the reason written into the record**: the stock fan's 0.12 °C a watt. A real boxed cooler is about 0.29 °C a watt for one
  chip (Intel 324644-004); ours multiplies the whole machine's draw, and at 0.29 the example desktop would never start. Slowing from 85 °C
  and stopping at 100 °C stay as a game margin a little below real chips; the restart margin is marked [authored].
- **The power net's HF noise** (CK26): the record's sentence now names the Wireless Institute of Australia's 2016 submission to the ACMA
  and the RSGB's 2011 position statement.


## 1. Power supply efficiency (CK7)

The 80 PLUS programme is run by CLEAResult. Its required efficiencies for 115 V internal non-redundant supplies:

| Tier | 10% load | 20% | 50% | 100% |
| --- | --- | --- | --- | --- |
| 80 PLUS (Standard) | – | 80% | 80% | 80% |
| Bronze | – | 82% | 85% | 82% |
| Silver | – | 85% | 88% | 85% |
| Gold | – | 87% | 90% | 87% |
| Platinum | – | 90% | 92% | 89% |
| Titanium | 90% | 92% | 94% | 90% |
| Ruby | 91% | 93% | 95% | 91% |

The 230 V EU internal table runs 2 to 3 points higher (Standard 82/85/82; Gold 90/92/89). Source: CLEAResult, [80 PLUS PSU ratings explained](https://www.clearesult.com/80plus/80plus-psu-ratings-explained) (page opened).

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| 300 W at 80% | 80 PLUS Standard at 115 V, at every load point | CLEAResult, above | Yes. It is the floor of the programme |
| 600 W at 85% | Bronze at 50% load (115 V), or Standard at 50% (230 V) | CLEAResult | Yes |
| 1,200 W at 90% | Gold at 50% load (115 V); Platinum at 20% | CLEAResult | Yes |
| One efficiency at every load | Real efficiency peaks near 50% load and falls at light load (the table, and the 10% point added only for Titanium) | CLEAResult | **Ours**: a fair simplification; a light-load penalty could come later |
| Worked example: 394 W of parts on the 80% supply | CK7 caps that supply at 300 W | Our own record, CK7 | **Off**: fix the example or the supply's limit |

## 2. Processor and graphics card power (CK2, CK3, CK9)

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| Plain processor 65 W | 65 W is Intel's mainstream desktop class; Intel's boxed Laminar RM1 cooler is rated "up to 65W" | Intel, [Laminar RM1 specifications](https://www.intel.com/content/www/us/en/support/articles/000089190.html) (search excerpt) | Yes |
| Fast processor 125 W | Core i9-14900K: base power 125 W, maximum turbo power 253 W. Ryzen 9 7950X: default TDP 170 W | Intel, [i9-14900K specifications](https://www.intel.com/content/www/us/en/products/sku/236773/specifications.html); AMD, [Ryzen 9 7950X](https://www.amd.com/en/products/processors/desktops/ryzen/7000-series/amd-ryzen-9-7950x.html) (search excerpts) | Yes for a desktop. Real chips can briefly draw twice their base figure |
| Server rack uses the same 125 W part | Server processors: Xeon Platinum 8490H 350 W TDP; EPYC 9654 default 360 W (320 to 400 W configurable) | Intel, [Xeon Platinum 8490H](https://www.intel.com/content/www/us/en/products/sku/231747/intel-xeon-platinum-8490h-processor-112-5m-cache-1-90-ghz/specifications.html); AMD, [EPYC 9654P](https://www.amd.com/en/products/processors/server/epyc/4th-generation-9004-and-8004-series/amd-epyc-9654p.html) (search excerpts) | **Ours**: fine for a game; a server-grade part near 300 W could be a later grade |
| Spacer processor 90 W | No real counterpart | – | Fiction; fine |
| Graphics card 250 W | GeForce RTX 4090: total graphics power 450 W, average gaming power 315 W, idle 19 W. Many cards sit at 200 to 350 W | NVIDIA, [RTX 4090 page](https://www.nvidia.com/en-us/geforce/graphics-cards/40-series/rtx-4090/) (search excerpt) | Yes, a mid-to-upper card |
| Spacer array 400 W | Data-centre GPUs: H100 PCIe 350 to 400 W; H100 SXM up to 700 W | NVIDIA, [H100](https://www.nvidia.com/en-us/data-center/h100/) (search excerpt) | Yes, modest for a top part |
| Idle draws a third | Graphics card idle about 4% of maximum (RTX 4090: 19 W of 450 W). Servers in 2007: about half of peak at almost no work | NVIDIA, above; Barroso and Hölzle, ["The Case for Energy-Proportional Computing"](https://research.google/pubs/the-case-for-energy-proportional-computing/), IEEE Computer 40(12), 2007 | **Ours**: a fair middle. Real idle runs from under a tenth (desktop parts) to half (older servers). Modern server idle figures: unverified |

## 3. Memory and storage (CK4, CK5)

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| Memory 8 GB at 3 W | Crucial: "allocate around 3 watts of power for every 8GB of DDR3 or DDR4", and estimate up to 5 W per module. One measurement: about 1.5 W per DDR4 module | Crucial, [How much power does memory use?](https://eu.crucial.com/support/articles-faq-memory/how-much-power-does-memory-use); Tom's Hardware, [Haswell-E review, power page](https://www.tomshardware.com/reviews/intel-core-i7-5960x-haswell-e-cpu,3918-13.html) (search excerpts). Micron's method: TN-40-07 | Yes. 3 W matches the sizing rule; real draw is often lower |
| 32 GB at 5 W | By Crucial's rule, 32 GB would be about 12 W; as one module, Crucial's 5 W upper estimate | Crucial, above | Yes if read as one module |
| Hard disk 500 GB, 8 W, 100 MB/s | WD Blue 500 GB (WD5000AAKX): 126 MB/s sustained, about 6 W peak. Seagate BarraCuda 3.5" datasheets: 3.7 to 8.9 W in use, 2.5 to 6.7 W idle, 185 to 220 MB/s, by model | Puget Systems [WD5000AAKX listing](https://www.pugetsystems.com/parts/Hard-Drive/Western-Digital-Blue-500GB-SATA-6Gb-s-7472) (third party); Seagate, [BarraCuda 3.5 datasheet](https://www.seagate.com/content/dam/seagate/en/content-fragments/products/datasheets/barracuda-3-5-hdd/barracuda-3-5-hdd-DS17-2-2603US-en_US.pdf) (search excerpts; PDF not opened) | Yes. A 7,200 rpm disk of about 2010. Idle versus seeking: real idle is about 70 to 80% of seeking |
| Solid-state 250 GB, 3 W, 400 MB/s | Samsung 870 EVO 250 GB (SATA): 560 MB/s read, 530 MB/s write (300 MB/s once its fast-write cache fills), 2.0 to 2.2 W average active, 30 mW idle | Samsung, [870 EVO data sheet Rev 1.1](https://download.semiconductor.samsung.com/resources/data-sheet/Samsung_SSD_870_EVO_Data_Sheet_Rev1.1_230509_10129500053000.pdf) (opened) | Yes, a little slow. An NVMe grade would be 7,450 MB/s at about 5.4 W (next row) |
| No NVMe grade yet | Samsung 990 PRO (NVMe, PCIe 4.0): 7,450 MB/s read; 5.4 W average read, 50 mW idle (1 TB, heatsink version's sheet) | Samsung, [990 PRO datasheet](https://download.semiconductor.samsung.com/resources/data-sheet/Samsung_NVMe_SSD_990_PRO_Datasheet_Rev.1.0_10129514072296.pdf) (search excerpt) | A possible later grade |
| Tape 2 TB, 20 MB/s | LTO-1: 100 GB at 20 MB/s. LTO-5: 1.5 TB at 140 MB/s. LTO-6: 2.5 TB at 160 MB/s. LTO-9: 18 TB at 400 MB/s. LTO-10: 30 TB native at 400 MB/s | Symply, [LTO native performance table](https://gosymply.freshdesk.com/support/solutions/articles/80000849568-what-is-the-native-performance-and-capacity-of-lto-tape-drives); Fujifilm, [LTO specifications](https://fujifilm.com/mx/en/business/data-management/datastorage/ltotape/specifications); Quantum, [LTO-9](https://www.quantum.com/lto-9); IBM, [LTO tape drive](https://www.ibm.com/products/lto-tape-drive) (search excerpts) | **Off**. At 20 MB/s, 2 TB takes about 28 hours to write. An LTO-5/6-like 150 MB/s takes about 4 hours. If slowness is wanted for play, say so as authored |

## 4. Cooler thermal resistance (MH2)

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| Stock fan 0.12 °C/W | Intel's target for a 95 W processor's cooler (2nd-generation Core, LGA1155): case-to-ambient Ψca 0.29 °C/W at a 45.1 °C inlet; the equation allows up to about 0.67 at a 25 °C inlet. 65 W parts: 0.755 at Tcontrol. These are case-to-air figures; the die adds more | Intel, *2nd Generation Intel Core Processor Family Desktop … LGA1155 Socket, Thermal Mechanical Specifications and Design Guidelines*, doc 324644-004, May 2011, Tables 6-6 and 8-1 (opened; [university mirror](https://zeus.phys.uconn.edu/wiki/images/Intel_core.pdf)) | **Off**: about 2.5 times better than a real stock cooler |
| Tower cooler 0.08 | Noctua NH-D15 G2: 0.0849 °C/W at full fan speed, 0.115 at quiet speed (Noctua's own figure). Independent: NH-D15 15.8 °C over ambient at 200 W, so about 0.079 | Noctua, [NH-D15 G2 performance data](https://noctua.at/en/nh-d15-g2-performance-data.html); Frostytech, [NH-D15 review](https://www.frostytech.com/articles/2766/6.html) (search excerpts) | Yes, for a top dual-tower cooler at full speed |
| Liquid loop 0.05 | Not found. No manufacturer or review figure in °C/W for a closed or custom loop | unverified | **Ours**: plausible for a large custom loop, likely optimistic for a 240 mm closed loop |
| One figure times the whole machine's draw | Real machines give each hot chip its own cooler. A 125 W processor on a 0.29 cooler rises about 36 °C over its inlet | Intel 324644-004, above; our arithmetic | **Ours**: our 0.12 on the summed draw (394 W → 47 °C) lands near one real chip's rise. So the figures work for one desktop. The rack (850 W → 102 °C on the stock fan) is where the summing overstates |

## 5. Throttle and shutdown temperatures (MH3, MH4)

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| Slows from 85 °C | Intel Core i9-14900 and 14900KF: TJUNCTION 100 °C. AMD Ryzen 9 7950X: Tjmax 95 °C. Below these, chips run at full speed and throttle at the limit | Intel, [i9-14900KF specifications](https://www.intel.com/content/www/us/en/products/sku/236787/specifications.html); AMD, [Ryzen 9 7950X](https://www.amd.com/en/products/processors/desktops/ryzen/7000-series/amd-ryzen-9-7950x.html) (search excerpts) | **Early** for chips, by 10 to 15 °C. Fine as a game margin |
| Graphics slows | NVIDIA defines "Slowdown Temp" as where the hardware cuts clocks (by half or more), and "Shutdown Temp" as where the GPU shuts down. Owner examples: slowdown 92 to 100 °C, shutdown 95 to 103 °C. RTX 4090 maximum GPU temperature 90 °C. AMD: up to 110 °C junction is "expected and within spec" (RX 7900 XTX) | NVIDIA, [nvidia-smi documentation](https://docs.nvidia.com/deploy/nvidia-smi/index.html) (opened); NVIDIA developer forum, [T.Limit thread](https://forums.developer.nvidia.com/t/nvidia-smi-gpu-t-limit-gpu-shutdown-t-limit-temp/292006); Tom's Hardware, [AMD responds on 7900 XTX](https://www.tomshardware.com/news/amd-responds-to-rx-7900-xtx-hotspot-fiasco) (search excerpts) | Our 85 to 100 °C band sits a little below real cards |
| Stops at 100 °C | Intel's catastrophic trip (THERMTRIP) sits "well above the normal operating temperature"; older Intel datasheets put it near 125 °C. Intel does not publish the exact figure for current parts | Intel, [Core Processor (Series 3) datasheet, temperature trip point](https://edc.intel.com/content/www/us/en/design/platforms/core-processor-series-3-datasheet-volume-1-of-2/temperature-trip-point/) (search excerpt). The 125 °C datasheet: which one is unverified | **Early** against chips, but safe. GPUs shut down 3 to 5 °C above their slowdown point |
| Disks share the part temperature | Hard disk makers specify 0 (or 5) to 60 °C in use | Backblaze, [Hard drive temperature: does it matter?](https://www.backblaze.com/blog/hard-drive-temperature-does-it-matter/) (opened) | **Off for disks**: a disk at 85 °C is far past its rating. A lower limit per part kind may be worth it |
| Restart "needs it cooler" | Intel: THERMTRIP stays latched until reset; if the chip is still at the trip level after reset, it trips again. Newer parts go straight to off (S5). Below TjMax, Intel's thermal control releases as the chip cools. No published hysteresis figure found | Intel datasheet excerpts (search; Core Series 3 [error and thermal protection signals](https://edc.intel.com/content/www/us/en/design/platforms/core-processor-series-3-datasheet-volume-1-of-2/error-and-thermal-protection-signals/)) | **Ours**: real hardware needs a restart and a cooler chip. A margin of 10 to 15 °C below the stop is a game choice, label it authored |

## 6. Wear and heat (CK8)

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| Parts wear twice as fast above the slowing point | Google, over 100,000 disks: "failures do not increase when the average temperature increases"; lower temperatures went with *higher* failure rates; only at very high temperatures a slight reversal; for 3- and 4-year-old drives, the rise with heat was "more constant and also more pronounced" | Pinheiro, Weber and Barroso, ["Failure Trends in a Large Disk Drive Population"](https://www.usenix.org/legacy/events/fast07/tech/full_papers/pinheiro/pinheiro_html/), FAST 2007 (opened) | For disks, heat matters far less than our rule says, at moderate temperatures |
| (same) | Backblaze, over 34,000 drives mostly at 15 to 30 °C: "there is not a correlation between operating temperature and failure rates", one model excepted. Since Q3 2023 it tracks drives that exceeded the maker's limit as "Hot Drives" | Backblaze, [2014 post](https://www.backblaze.com/blog/hard-drive-temperature-does-it-matter/) (opened); [Drive Stats Q3 2023](https://www.backblaze.com/blog/backblaze-drive-stats-for-q3-2023/) (search excerpt). Their hot-drive failure rate: unverified | Same |
| (same) | Google data from 19 data centres, 200,000 disks: only some models fail more with heat, and less than reliability models predict; latent sector errors rise with heat "much smaller than" Arrhenius predicts | El-Sayed et al., "Temperature Management in Data Centers: Why Some (Might) Like It Hot", SIGMETRICS 2012, [paper](https://www.cs.utoronto.ca/~bianca/papers/temperature_cam.pdf), DOI 10.1145/2254756.2254778 (search excerpts) | Same |
| (same) | The "10 °C halves life" rule comes from the Arrhenius equation. It gives a factor of about 2 only for an activation energy near 0.8 eV over about 75 to 125 °C; real mechanisms run about 0.6 to 1 eV; temperature cycling and other mechanisms do not follow Arrhenius | Ross Wilcoxon, ["Does a 10°C increase in temperature really reduce the life of electronics by half?"](https://www.electronics-cooling.com/2017/08/10c-increase-temperature-really-reduce-life-electronics-half/), Electronics Cooling, Aug 2017 (opened) | **Ours**: for chips above 85 °C, a step of ×2 is a fair game stand-in for the Arrhenius rise in the 75 to 125 °C range. For disks it overstates heat and ignores age. Label it as a simplification |

## 7. Heat into a room (MH1)

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| All the wall draw becomes heat in the room | "The power consumed from the AC power mains is essentially all converted to heat" | Schneider Electric (APC), White Paper 25, *Calculating Total Cooling Requirements for Data Centers* ([old APC page](https://www.apc.com/us/en/support/resources-tools/white-papers/calculating-total-cooling-requirements-for-data-centers.jsp), now redirects) (search excerpt) | Yes |
| (same) | "The power consumed by an IT device is nearly all converted into heat, while the power sent through data lines is negligible" | TechTarget, [How to calculate data center cooling requirements](https://www.techtarget.com/searchdatacenter/tip/How-to-calculate-data-center-cooling-requirements) (search excerpt) | Yes. **Ours**: physics (first law); light, sound and fan motion also end as heat in the room |

An ASHRAE statement of this was not found in the text I saw: unverified.

## 8. Networks (CK19 to CK27)

| Our figure | Real world | Source | Sensible? |
| --- | --- | --- | --- |
| Cable 1 Gbit/s, 100 cells a run | IEEE 802.3ab-1999, 1000BASE-T: 1,000 Mb/s over four pairs of Category 5 copper, up to 100 m | IEEE, [802.3ab-1999](https://standards.ieee.org/ieee/802.3ab/1086/) (search excerpt) | Yes. Verified, the [unverified] mark can go |
| Wireless up to 54 Mbit/s near | IEEE 802.11g: 54 Mbit/s link rate at 2.4 GHz, 20 MHz channels. Maximum net throughput about 31.4 Mbit/s for 1,500-byte packets, shared by every station and the access point | Wikipedia, [IEEE 802.11g-2003](https://en.wikipedia.org/wiki/IEEE_802.11g-2003) (secondary; search excerpt). A lab study, Pacheco de Carvalho et al., 2009 (SciTePress), gives figures only as charts | **Off by about 40%** if the figure means data moved. Use about 25 to 30 Mbit/s near, or name 54 as the link rate |
| Power net up to 100 Mbit/s | HomePlug AV: "operates in the frequency range of 2 - 28 MHz", 200 Mbps PHY rate, 150 Mbps information rate; about 80 Mbit/s at the MAC layer | HomePlug AV white paper as quoted by AnandTech, [Powerline networking, part 2](https://www.anandtech.com/show/4695/handson-powerline-networking-how-well-or-not-are-latestgeneration-devices-working/2); Wikipedia, [HomePlug](https://en.wikipedia.org/wiki/HomePlug) (search excerpts) | Yes. The band is 2 to 28 MHz, not 1.8 to 30. Later versions reach higher frequencies: unverified |

## 9. Power-line networking and HF interference (CK26)

**Found: amateur radio bodies did object, in writing.** Australian sources first.

| Body | What it said, and where | Source |
| --- | --- | --- |
| **WIA** (Wireless Institute of Australia), 2005 | Response to the Australian Communications Authority's BPL Discussion Paper, by Michael Owen VK3KI (24 June 2005): the likely effects of BPL interference on the amateur service, trial guidelines, operators' duties | [WIA news, 24 Jun 2005](https://wia.org.au/newsevents/news/2005/20050624-3/index.php) (opened; the linked PDF gave 404) |
| **WIA**, 2006 to 2007, Mt Beauty trial (Victoria) | WIA measurements found "very high levels of interference" on 40, 30, 20 and 15 m, enough to "effectively prevent HF radio communications" in the trial area. WIA news says the ACMA measured there on 20 and 21 Feb 2007 and that the operator had notched most amateur bands except 10 m, with about 35 dB at the deepest notch | WIA, [Mt Beauty BPL trial report, Nov 2006](https://wia.org.au/newsevents/news/2006/20061115-1/documents/Mt_Beauty_BPL_Trial_Nov_2006.PDF) (search excerpt). The ACMA's own report: not found, unverified |
| **WIA**, 2016 | "Submission on in-home powerline device review" to the ACMA, by Phil Wait VK2ASD (12 Apr 2016): act against in-home PLT devices that fail CISPR 22; keep CISPR 22 rather than EN 50561; make notching permanent; warning notices on every device; random import checks | [WIA news, 12 Apr 2016](https://wia.org.au/newsevents/news/2016/20160412-3/index.php) (opened; links the full PDF) |
| **WIA**, 2017 | Submission to the ACMA Interference Management Review, by Jim Linton VK3PC (22 Sep 2017): objects to the ACMA using "public benefit" to loosen limits for BPL/PLT modems | [WIA news, 22 Sep 2017](https://www.wia.org.au/newsevents/news/2017/20170922-1/index.php) (opened) |
| **ARRL** (US) | "ARRL's calculations estimate that the ambient noise level near PLC systems could increase as much as 70 dB"; filings in FCC ET Docket 03-104 and 04-37 | ARRL, [Interference from BPL systems](https://www.arrl.org/interference-from-bpl-systems) (opened) |
| **ARRL v. FCC** | The D.C. Circuit granted the ARRL's petition in part and sent the FCC's BPL rules back, 25 Apr 2008 (No. 06-1343), because the FCC had not fully disclosed its studies. The rules stayed in force | [Court opinion (PDF)](https://media.cadc.uscourts.gov/opinions/docs/2008/04/06-1343-1112979.pdf) (search excerpt) |
| **RSGB** (UK) | Position Statement on PLT, 8 Feb 2011: "The mains wiring was never designed to carry such signals"; adapter emissions "some 1,000 times the maximum set out in the relevant technical standard"; formal complaint to Ofcom about Comtrend adapters, July 2009 | RSGB, [Position Statement on PLT](https://rsgb.org/main/?p=2582) (opened) |
| **Ofcom** (UK), a finding | A test report Ofcom held, released in 2011: "the Ethernet Power Line Adapters do not meet the Essential Requirements of the EMC Directive". A 2010 PA Consulting study for Ofcom saw a high chance of HF and VHF interference by 2020 if uptake grew as forecast | RSGB, [response to Ofcom](https://rsgb.org/main/?p=2275); The Register, [28 Jun 2010](https://www.theregister.com/2010/06/28/ofcom_pln/) (search excerpts; Ofcom's own documents not opened) |
| **IARU** | Administrative Council Resolution 18-1 (2018, replacing 14-1) asks nations to prevent interference from electrical apparatus, naming wireline telecommunication systems such as PLT/BPL. The Region 1 EMC working group opposed draft EN 50561-1 in 2011 | ARRL news, [IARU AC resolution](https://www.arrl.org/news/iaru-administrative-council-resolution-seeks-to-rein-in-electromagnetic-interference) (search excerpt); the resolution text itself: unverified |
| **ITU-R** | Report ITU-R SM.2158: power lines are not designed for high data rate signals, so PLT "ha[s] the potential of causing interference" | As quoted by the ARRL (search excerpt); report not opened |

**Ours**: the record's sentence can now name the WIA's 2016 ACMA submission and the RSGB's 2011 position statement. Notching of the amateur bands was the remedy every body pushed, so a "notched adapter" grade with less HF noise on the amateur bands would match the real history.
