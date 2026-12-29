# Radio reference checks

**Status (30 Dec 2026):** A register, kept current: every real figure the radio uses, and the source it was checked against. A
figure needs a named source here before a Def or a description quotes it. **Waits on:** opening the first-hand sources for the
dish formulas and for amplifier efficiency.

18 Oct 2026 · agent record, for the owner's review

**Result:** 9 of the 13 figures in the design's Reference table check out: 6 by calculation and 3 against
a primary source or the game's own data. The Australian licence limits check out with an important twist:
the higher limits apply only to SSB (and FM for Advanced), and every other mode is capped lower. The two
dish formulas are standard approximations whose sources were not opened. The last two (voice SNR and
amplifier efficiency) were unverified on 18 Oct; on 19 Oct a convention and a secondary source were
found for them (rows below), enough for Phase 1 Defs that say "approximate".

The design is [radio-framework-design.md](radio-framework-design.md); its Reference table is unchanged.
This record sits beside it so the snapshot stays as written.

## Status of each figure

**Calculated** means checked here from SI-defined constants (c = 299,792,458 m/s; k = 1.380649 × 10⁻²³ J/K),
with no outside source needed. **Sourced** means checked against the primary source linked in the row.

| Quantity | Design figure | Status | Finding |
| --- | --- | --- | --- |
| Free-space path loss | 20 log₁₀ d(km) + 20 log₁₀ f(MHz) + 32.44 dB | Calculated | The constant is 20 log₁₀(4π × 10⁹ / c) = 32.45 dB. Either 32.44 or 32.45 is fine. |
| Distance rule | 2× distance = +6 dB = 4× power | Calculated | 20 log₁₀ 2 = 6.02 dB, a power ratio of 4.0. |
| Thermal noise | −174 dBm/Hz at 290 K | Calculated | 10 log₁₀(kT × 1000) = −173.98 dBm/Hz. |
| Noise in 2.5 kHz | About −140 dBm, before noise figure | Calculated | −173.98 + 10 log₁₀ 2500 = −140.0 dBm. |
| Radio horizon | ≈ 4.12 × (√h₁ + √h₂) km | Calculated | √(2 × 4/3 × 6,371 km) gives 4.12 km per √m. It assumes the standard 4/3-Earth refraction; with no refraction it is 3.57. |
| Bounce path | Loss rises with d⁴; moonbounce ≈ 252 dB at 144 MHz | Calculated | Radar equation, Moon radius 1,737.4 km, lunar reflectivity 0.065: 250.8 dB at perigee (356,400 km), **252.1 dB at mean distance**, 253.1 dB at apogee (406,700 km). The 0.065 is the figure commonly used for the Moon; its primary source was not opened. |
| Weak-signal digital | Decodes near −21 dB SNR in 2.5 kHz | Sourced | FT8 decodes half the time at **−20.8 dB** (no prior information, steady channel) and −22.7 dB with the most prior information. On a disturbed mid-latitude path it is −18.6 dB; on a high-latitude (auroral) path, **−8.6 dB**. [Franke, Somerville and Taylor, "The FT4 and FT8 Communication Protocols", QEX July/August 2020, Table 6](https://wsjt.sourceforge.io/FT4_FT8_QEX.pdf). |
| Vanilla comms console draw | 200 W | Sourced | `basePowerConsumption` is 200 in RimWorld 1.6.4871's `Data/Core/Defs/ThingDefs_Buildings/Buildings_Misc.xml` (read 18 Oct 2026). Also there: 3 × 2 cells, 120 steel and 4 industrial components, research Microelectronics Basics, short-circuits in rain. |
| Man-made noise by frequency | Machine noise falls with frequency (row MN5 of the machine noise record) | Sourced | The median man-made noise figure **Fam = c − d log f** (f in MHz), **d = 27.7** for city (c = 76.8), residential (72.5) and rural (67.2), 28.6 for quiet rural (53.6), galactic 23.0 (52.0); **valid 0.3 to 250 MHz** for all but curves D and E. It is given for wideband noise close to white Gaussian; P.372 also names impulsive noise and "single carrier noise" (one or a few nearby sources) without a slope for them. [Recommendation ITU-R P.372-18 (09/2026), "Radio noise", §6.1.1, eq. (17), Table 1, and Part 6's opening](https://www.itu.int/dms_pubrec/itu-r/rec/p/R-REC-P.372-18-202609-I!!PDF-E.pdf), downloaded and read in full text on 1 Dec 2026. |
| Australian licence limits | Foundation 10 W, Standard 100 W, Advanced 400 W | Sourced, with conditions | See below. |
| Dish gain | η × (πD/λ)², η ≈ 0.55–0.7 | Standard formula, source not opened | Example: a 3 m dish at 10 GHz gives 47.4 to 48.4 dBi. |
| Dish beamwidth | ≈ 70 × λ/D degrees | Standard approximation, source not opened | Example: 0.7° for that same dish. |
| Voice | Comfortable copy near +10 dB SNR | Sourced convention (19 Oct 2026) | Narrowband FM sensitivity is quoted at **12 dB SINAD** by convention ([Repeater Builder](https://repeater-builder.com/tech-info/receiver-sensitivity.html)); ITU-R SM.1840 specifies 20 dB SINAD for VHF/UHF FM tests. SINAD is not SNR (it includes distortion), so the ModeDef takes 12 dB and labels that a simplification. |
| Amplifier efficiency | Linear SSB ≈ 50%; FM ≈ 60–70% | Secondary source (19 Oct 2026) | A licence study guide gives class AB (linear, SSB) 50–70 % and class C (FM, CW) 75–85 % as theoretical maxima ([open-exam-prep](https://open-exam-prep.com/study-guides/au-amateur-radio-standard-theory/transmitters-and-receivers/amplifier-classes)). Real amplifiers run lower. The ARRL Handbook was not opened. The design's 50 % and 60–70 % are reasonable practical figures; the Defs label them approximate. |
| Knife-edge loss between tiles (added 27 Nov 2026, Radio 0.41.0) | J(v) = 6.9 + 20 log10(sqrt((v - 0.1)^2 + 1) + v - 0.1) dB, with v = h sqrt(2/λ (1/d1 + 1/d2)) | Sourced | [Recommendation ITU-R P.526-16 (11/2025)](https://www.itu.int/dms_pubrec/itu-r/rec/p/R-REC-P.526-16-202511-I!!PDF-E.pdf), section 4.1, "Single knife-edge obstacle": equation 26 for v and equation 31 for the loss, stated for v greater than -0.78; h is the edge's height over the straight line joining the two ends. Read from the recommendation's text on 27 Nov 2026. At v = 0 the expression gives 6.0 dB and at -0.78 it gives 0 (our arithmetic). Using one edge only, and the ground heights, are our own simplifications ([radio cover on the world map](../archive/radio-world-coverage.md)). |

## Australian licence limits

The limits come from the [Radiocommunications (Amateur Stations) Class Licence 2023 (F2023L01648)](https://www.legislation.gov.au/F2023L01648/asmade/text),
Schedule 2, Tables A to C, in force since 19 February 2024. Checked against the text as made (12 Dec 2023);
later amendments were not checked. pX is peak envelope power; pY is mean power.

| Qualification | SSB (J3E, R3E) | FM (C3F) | Every other mode | Bands (HF and up, summarised) |
| --- | --- | --- | --- | --- |
| Foundation | 10 W pX | 10 W pX | 10 W pX | 80 m, 40 m, 15 m, 10 m, 2 m, 70 cm |
| Standard | 100 W pX | 30 W pY (100 W pX on 50–52 MHz only) | 30 W pY | Adds 20 m, 6 m, and 23 cm to 5.8 GHz |
| Advanced | 400 W pX | 400 W pX | 120 W pY | Adds 160 m, the WARC bands, LF and MF (1 W and 5 W pX EIRP), and microwave to 250 GHz |

**What this means for the design.** "Licence tiers as research" mirrors the classes correctly at the
headline figures. If tiers ship, a mode-aware cap would be both more faithful and more interesting: SSB
voice gets the full power, while CW and digital modes (which need far less signal) are held to roughly a
third. That is a design choice for the owner, not a finding.

## Marine figures (13 Dec 2026, for the coast station)

Checked for slice I2 of [the living region](../world/living-region.md#slice-i2-the-colonys-coast-station-lr51-to-lr56) (LR51 to LR54), by an agent
that read each source's own text, downloaded from itu.int, imo.org and govinfo.gov. **Four of the figures the hand-off carried were
wrong or loose**, marked "Corrected" below. navcen.uscg.gov, amsa.gov.au, acma.gov.au and bom.gov.au refused automated reads, so their
rows are from search summaries only and stay unverified.

| Figure | Status | What the source says | Source |
| --- | --- | --- | --- |
| NAVTEX frequencies | Checked | 518 kHz international, in English; 490 and 4209.5 kHz national. "518 kHz is used exclusively by the international NAVTEX system" | IMO [NAVTEX Manual](https://wwwcdn.imo.org/localresources/en/OurWork/Safety/Documents/Documents%20relevant%20to%20GMDSS/MSC.1-Circ.1403-Rev.2.pdf) (MSC.1/Circ.1403/Rev.2, 2022) §3.1.1; ITU [Radio Regulations](https://www.itu.int/pub/R-REG-RR-2024) 2024, Appendix 15 |
| NAVTEX slots | Checked | Each station letter, A to X, has at most 10 minutes every four hours, six times a day; stations share the one frequency by time | NAVTEX Manual §5.2.5 and Table 2 |
| NAVTEX range and power | Checked; the two IMO texts differ on power | A designed range of about 400 nautical miles; 250 to 400 from "no more than 1 kW during daylight" with at least 60% less at night (the Manual), or "between 100 and 1,000 W" (MSC.509(105)) | NAVTEX Manual §5.2.3, §4.3.6; IMO [MSC.509(105)](https://wwwcdn.imo.org/localresources/en/KnowledgeCentre/IndexofIMOResolutions/MSCResolutions/MSC.509(105).pdf) Annex 4 |
| NAVTEX signal | Checked | FSK at 100 baud, 170 Hz shift (F1B or J2B), the collective B-mode with forward error correction ("SITOR" is a trade name, in neither text) | Rec. ITU-R [M.625-4](https://www.itu.int/dms_pubrec/itu-r/rec/m/R-REC-M.625-4-201203-I!!PDF-E.pdf) §1.2 and §1.3; [M.540-2](https://itu.int/dms_pubrec/itu-r/rec/m/R-REC-M.540-2-199006-I!!PDF-E.pdf) |
| AIS channels | **Corrected** | Named "AIS 1" (161.975 MHz) and "AIS 2" (162.025 MHz) in the 2024 Radio Regulations, not 87B and 88B | Rec. ITU-R [M.1371-6](https://www.itu.int/dms_pubrec/itu-r/rec/m/R-REC-M.1371-6-202602-I!!PDF-E.pdf) (2026, in force) §A1-5; Radio Regulations Appendix 18 |
| AIS power and rate | Checked | Class A 12.5 W (or 1 W); Class B "CS" 2 W; 9,600 bit/s GMSK in 25 kHz; Class A reports every 2 to 10 s under way, 3 minutes at anchor | M.1371-6 §A2-2.12.2, §A2-2.3, Table 1 |
| AIS range | **Corrected** | "A typical value to be expected at sea is 20 to 30 nautical miles depending on antenna height", not about 20 | IMO [A.1106(29)](https://wwwcdn.imo.org/localresources/en/OurWork/Safety/Documents/AIS/Resolution%20A.1106(29).pdf) Annex ¶10 |
| DSC frequencies | Checked | 2187.5, 4207.5, 6312, 8414.5, 12577 and 16804.5 kHz, and 156.525 MHz (channel 70); distress voice pairs on 2182, 4125, 6215, 8291, 12290 and 16420 kHz | Rec. ITU-R [M.541-11](https://www.itu.int/dms_pubrec/itu-r/rec/m/R-REC-M.541-11-202311-I!!PDF-E.pdf) (2023) Annex 7; [M.493-16](https://www.itu.int/dms_pubrec/itu-r/rec/m/R-REC-M.493-16-202312-I!!PDF-E.pdf) (2023) |
| 2182 kHz | Checked | Still "an international distress frequency for radiotelephony", J3E | Radio Regulations No. 52.189, Appendix 15 |
| The end of the 2182 kHz watch | **Corrected** | Many countries ended their shore watch in 1999 with the GMDSS; the US Coast Guard kept its until 1 August 2013 | [Federal Register 78 FR 42093](https://www.govinfo.gov/content/pkg/FR-2013-07-15/html/2013-16801.htm), 15 Jul 2013 |
| MF coast station power | Checked, a legal cap only | Peak envelope power at most 5 kW north of 32 degrees N and 10 kW south of it, 1606.5 to 4000 kHz; no typical power found | Radio Regulations Nos. 52.184 to 52.186 |
| Sea area A2 | **Corrected** | No standard radius: each coast station's is calculated, at 2182 kHz voice to a ship of 60 W with a 25% efficient aerial, then checked by measurement. M.1467-1's one worked example reaches just over 200 nautical miles | MSC.509(105) Annex 3; Rec. ITU-R [M.1467-1](https://itu.int/dms_pubrec/itu-r/rec/m/R-REC-M.1467-1-200603-I!!PDF-E.pdf) §2.4, §3.6 |
| MF sky wave | Checked, as built in LR51 | The field strength method for 150 to 1700 kHz, with its coupling, absorption, sea gain, sunspot and hourly losses | Rec. ITU-R [P.1147-4](https://www.itu.int/rec/R-REC-P.1147/en) (2007, in force) |
| Weather radar range | Checked for NEXRAD and the Bureau (14 Dec 2026) | WSR-88D reflectivity to 460 km (124 nautical miles in its short-range product), Doppler velocity to 230 km, on S-band 2.7 to 3.0 GHz. The Bureau of Meteorology: "the radar beam's optimal range is 5–200 km"; beyond it the beam may show rain high in the air that never reaches the ground. LR66 sees 12 tiles (about 370 km), the owner's card D: half NAVTEX's 400 nautical miles, not a radar's own figure | NWS [glossary](https://forecast.weather.gov/glossary.php?word=reflectivity); NCEI [NEXRAD Level 3](https://www.ncei.noaa.gov/metadata/geoportal/rest/metadata/item/gov.noaa.ncdc:C00708/html); NOAA ROC [NEXRAD Technical Information](https://roc.noaa.gov/wsr88d/Engineering/NEXRADTechInfo.aspx); BoM [Weather radars](https://www.bom.gov.au/resources/learn-and-explore/radar-and-equipment-knowledge-centre/weather-radars) |
| Weather radar scan interval | Checked (14 Dec 2026) | A WSR-88D volume scan takes about 4 to 6 minutes in its precipitation modes (VCP 12 just over 4, VCP 215 about 6) and 7 to 11 in clear air; the Bureau's images come every 5 to 10 minutes. LR66 judges its warnings hourly, the most the radio's performance rules allow | NOAA ROC [NEXRAD Technical Information](https://roc.noaa.gov/wsr88d/Engineering/NEXRADTechInfo.aspx); NWS [RAC training](https://training.weather.gov/wdtd/courses/rac/documentation/rac22-introduction.pdf); BoM [Weather radars](https://www.bom.gov.au/resources/learn-and-explore/radar-and-equipment-knowledge-centre/weather-radars) |
| Radar nowcast reach | Checked, summary of the literature (14 Dec 2026) | Forecasts 0 to 2 hours ahead are called nowcasts; extrapolating radar holds skill from about 20 minutes (small areas) to a couple of hours (large, lasting rain), longer for stratiform rain than for storms. LR66's warning reads 12 hours (the owner's card E): the radar shows the weather now, the station's own forecast the hours after | KNMI, [Spatial and temporal evaluation of radar rainfall nowcasting techniques on 1,533 events](https://www.knmi.nl/research/publications/spatial-and-temporal-evaluation-of-radar-rainfall-nowcasting-techniques-on-1-533-events); NCAR/NSSL [Ebert et al.](https://www.nssl.noaa.gov/users/brooks/public_html/papers/ebertetalS2K.pdf) |

MSC.509(105) supersedes A.801(19) from 1 Jan 2024; the NAVTEX Manual and M.1467-1 still cite the older one.

## Notes for later phases

- **Aurora and FT8.** Table 6's high-latitude row shows why the design's "aurora can add flutter" is
  real. A 10 Hz Doppler spread is wider than FT8's 6.25 Hz tone spacing, so FT8 loses about 12 dB. FT4's
  wider tones lose less (−12.2 dB). That gives a reason to carry more than one weak-signal mode.
- **Moonbounce swing.** The Moon's distance moves the path loss by about 2.3 dB between perigee and
  apogee. That is small enough to ignore in Phase 4, or a nice detail for Engineer mode.

## Method

Calculations were run in Python on 18 Oct 2026. The QEX paper and the class licence were downloaded and
read in full text. The comms console figures were read from the installed game's Def file, which is not
redistributed here.
