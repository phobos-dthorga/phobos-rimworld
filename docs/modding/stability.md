# Stability: what you can rely on

Which names in D'thorga Framework (also spelt dthorga) and the other D'thorga mods your mod can build on without fear of them
changing, which may still change before the first public release, and how you are told when something does. This page states only
what the project's rules and code show, and the owner's answers of 28 Nov 2026 on setting names, renames before release and how
long obsolete names stay.

## Read this first (gotchas)

- **Nothing is released yet.** Every guide says the schema or names **may still change before the first public release**, and that
  the guide will say so when they do. Until then, read the changelogs' **"For modders"** lines before you update.
- **Identities are stable; words are not.** A `defName`, a saved key, a class or namespace name and a `packageId` are kept once saves
  can hold them. Labels, descriptions and every other word a player reads may change at any time. **Never match on a label or on
  translated text.**
- **Old XML keeps loading.** When we replace a field, a condition or a class, the old one is kept (often doing the same as the new),
  so your files still load; the guides mark it and say what to use instead.
- **Obsolete C# members are kept, not removed.** They are marked `[Obsolete]` with the member to use instead, so your build warns
  you rather than breaks.
- **No other author's mod has used these yet**, so a name here may still change before the first public release.

## Names that are stable, and why

**Saves hold them.** A save written today names Defs, classes and keys, and it must load after an update. So the project's rules
keep each of these once a save can hold it. **Renaming is presentation only: labels change, identities don't** (`src/AGENTS.md`,
"Identifiers and branding").

| Name | Why it stays | The rule |
| --- | --- | --- |
| **`packageId`** (`PhobosDthorga.Framework` and the others) | Load orders, your `modDependencies` and Harmony hold it; the Harmony ID is the `packageId` | "Never change either once a mod is published" (`mods/AGENTS.md`, "Identifiers and branding") |
| **`defName`s** | Saves and your XML name them | Prefixed `Phobos` and kept stable once saves can hold them (`src/AGENTS.md`) |
| **Saved (Scribe) keys** | They are how a save is read back | Stable, with older saves loaded through conversions that are safe to run twice (`src/AGENTS.md`, "Saves") |
| **C# namespaces and class names** | Saves name a saved object's class; your XML names comps and Defs by full class name (`Class="Phobos.VehicleSystems.Effect_Message"`) | Prefixed and kept stable (`src/AGENTS.md`). When mods are merged, "a merge keeps every namespace, class name, defName, language key and saved key" |
| **Translation keys** | Your translations and our language files name them | Prefixed `Phobos` and kept stable (`src/AGENTS.md`); "never translate defNames, saved keys or settings keys" |
| **A list's name and its row type** (`PhobosRadio.Mail.Inbox`, `MailTownRow` and the others; from Framework 0.464.0) | Saves hold the player's order and ticks under the name; other mods add orders and filters by the name and the type | Kept once released; a row may gain members, never lose them ([mail and data](mail-and-data.md#the-lists)) |
| **A tape's key, its kind and the saved names of what holds books** (from Framework 0.466.0) | Saves hold them; a recording's wear is kept under its key | Kept as any saved name is. Public members of `PhobosTape`, `PhobosTapeWorker`, `PhobosTapes`, `TapeArchive`, `PhobosScreens` and `PhobosBookHolder<T>` may gain, never lose ([mail and data](mail-and-data.md#tapes-framework-04660)) |
| **A correspondence Def's `defName` and what a pair keeps** (from Framework 0.467.0) | Saves hold each pair under its kind, with its trust and the worker's own `data` and `told`, and each person's choice. The player's settings hold its switch | Kept as any saved name is. Public members of `PhobosCorrespondenceDef`, `PhobosCorrespondenceWorker`, `PhobosCorrespondence` and `Correspondences` may gain, never lose ([mail and data](mail-and-data.md#two-people-who-write-to-each-other-framework-04670)) |
| **The facts and questions a friend's letter is told, and the fields of `PenPalExtension`** (from Radio Framework 0.225.0) | Other mods' words and kinds use them by name | Kept. A new question or fact is added beside them |
| **The facts and questions a frenemy's note is told, its sorts by name, and the fields of `FrenemyExtension`** (from Radio Framework 0.226.0) | Other mods' words and kinds use them by name | Kept. A new sort is added last |
| **`PhobosMailButtonDef` and `PhobosMailButton`, and `OthersCode.Ask`, `Run` and `Rests`** (from Framework 0.471.0) | Other mods' Defs and workers are made from them | Kept. `PhobosMailButton` may gain members that need not be overridden ([mail and data](mail-and-data.md#a-button-under-somebody-elses-letters-framework-04710)) |
| **`PhobosIdentityCardDef` and `PhobosIdentityCardWorker`, `IdentityCard` and `IdentityCards`, `CardArtRule`, `CardLandscape`, `CardPictures` and `PaperStock`** (from Framework 0.472.0) | Other mods' Defs and workers are made from them; saves hold whose things were looked through, by ID number | Kept. A worker may gain members that need not be overridden; `IdentityCard` may gain fields ([identity cards](identity-cards.md)) |
| **`Correspondences.Past` and `PhobosPastCorrespondence`** (from Framework 0.472.0) | Saves hold the last ended pairs | Kept as any saved name is; it may gain fields ([identity cards](identity-cards.md#what-else-is-open)) |
| **The tools for letters the world writes** (from Radio Framework 0.227.0): the public members of `WorldPost`, `WorldAffair`, `WorldLetterWorker` and `WorldLetterDef` | Other mods' workers call them, and saves hold an affair's `say` and its `outcome` | Kept: a method may gain parameters you can leave out. What `WorldPost` does each hour is ours and may change ([mail and data](mail-and-data.md#a-letter-the-world-writes-of-its-own-accord-radio-01960-its-tools-are-open-from-02270)) |
| **`TownPrices.Learn`, `TownLeads.Make`, `ComesHere`, and `RadioMail.Letter`, `Picture`, `Book`, `Parcel`, `HomeLetter`, `Brought` and `Asking`** (from Radio Framework 0.227.0) | Other mods call them | Kept, in the same way. Other public members of those classes may still change |
| **Manners with code**: `LetterMannerDef.WeightFor` and `Tell`, `JointMannerDef.CommonalityFor` and `Tell`, `LetterTold` (from Radio Framework 0.227.0) | Other mods inherit them | Kept |
| **Our shipped workers for kinds of mail, as something to inherit** (from Radio Framework 0.227.0) | Yours may begin from one | Their names and what they override are kept. What they do inside may change, so override a whole step |
| **The tape shelf's class and the names in its extension** (from Framework 0.468.0) | Defs name them | Kept as any XML name is. Other public members of `Building_PhobosTapeShelf` may still change |
| **The UI kit, `Phobos.Framework.Kit`** (from Framework 0.475.0; the owner's card of 6 Dec 2026, "kit names promised from this version") | Your windows, tabs and pages derive from its bases and call its helpers | Kept: its public names and what they mean. A base may gain members that need not be overridden; what a piece draws may be refined, and the gallery shows it as it is now ([the UI kit](ui-kit.md)). `UiGuard`, `PhobosRows` and `TabState` are obsolete from 0.475.0 and go at the next first-number version. **The world map kit** (`KitGlobe` with `KitGlobe.Flash` from 0.479.0, `KitGlobeMark`, `KitLabelShow`, `KitMarkShape`, `IKitGlobeSelection`, `WorldObject_PhobosKitMark` and its Def `PhobosKitSelectedMark`) is promised the same way from the version that ships it (GAT1, GAT2) |
| **The flat map and the budget** (from Framework 0.844.0, promised from Framework 0.847.0 with launch control, Radio 0.538.0; the owner's cards of 20 Dec 2026): `KitMap`, `KitMapPicture`, `KitMapPainted`, `KitNearestTile`, `KitGlobeLine`, `KitLineKind`, `KitGlobe.Draw`, `KitBudget`, `KitSlowBox`, `FlatMapLayout`, and in the satellite kit `SpaceWindowSearch` and `SpaceTrial.TrackAt` | Your windows call them | Kept, as the rest of the kit is: a method may gain parameters you can leave out, and what a piece draws may be refined ([a flat map on a budget](ui-kit.md#a-flat-map-on-a-budget)) |
| **The UI kit's pieces for a board of machines** (from Framework 0.843.0, promised from Framework 0.847.0 with launch control, Radio 0.538.0): `KitLamps`, `KitPadTile`, `KitBoard`, `KitTimeLanes`, `KitCountdown`, `KitEdgePanel`, `KitWorldButtons` and the small records each takes | Your windows call them | Kept, as the rest of the kit is ([a board of machines](ui-kit.md#a-board-of-machines)) |
| **The UI kit's pieces for one machine's screen** (from Framework 0.910.0): `KitDials`, `KitSlots`, `KitStage`, `KitBanner`, `KitTrace`, `KitEase`, `KitColours.Planned`, `KitText.Cut`, `KitLamps.Names`, a tile's `Next`, and the small records each takes | Your windows call them | Kept, as the rest of the kit is ([the UI kit](ui-kit.md)) |
| **The satellite kit, `Phobos.Framework.Space`** (from Framework 0.608.0; the owner's word of 11 Dec 2026, SK13) | Your things in orbit derive from its base, your kinds, payloads and launchers are written in XML with its Defs and comps, and your code calls its launch, registers and rules | Kept: its public names and what they mean, and the XML names of `PhobosSpaceKindDef`, `PhobosSpaceWear`, `PhobosSpacePayload` and `CompProperties_PhobosLauncher`. A base may gain members that need not be overridden, and a key record a key with a default. The names it saves under (`SpaceSaveKeys.Kit`, a launcher's default `saveKey`) are kept as any saved name is. The three `mark` fields of `PhobosSpaceKindDef` are kept the same way from Framework 0.873.0; `MissionPlanning` is not promised yet. What the Radio's launch control draws may be refined ([the satellite kit](satellite-kit.md)). **Obsolete** from Framework 0.846.0, kept until the next version that raises the first number: `SpacePlannedLaunch` and `WorldComponent_PhobosSpacePlans`. What replaces them is promised from Framework 0.847.0, the version launch control's screen first uses them in: `IPhobosLaunchPoint`, `IPhobosLaunchHull`, `IPhobosLaunchNeeds`, `LaunchCheck`, `LaunchPoints`, `PhobosMission`, `PhobosOrbitMission`, `PhobosMissionKindDef`, `MissionWorker`, `MissionWorker_Orbit`, `MissionStanding`, `MissionPads` and `WorldComponent_PhobosMissions`, with the names missions save under. **On trial** from Framework 0.850.0, until a boat's tubes use them too: `PhobosStrikeMission`, `IPhobosStrikePoint` and `MissionWorker_Strike` (the names they save under are kept) ([a planned launch](satellite-kit.md#a-planned-launch)) |
| **The world lines kit, `Phobos.Framework.WorldLines`** (from Framework 0.853.0; the owner's go of 22 Dec 2026) | Your line and what it is laid with are written in XML with `PhobosWorldLineDef` and `PhobosWorldLineMaterialDef`, your code derives from `WorldLineWorker` or `WorldLineNet<TStretch>`, and saves hold your Defs' names and your lines | Kept: the XML names of those two Defs and their fields, the public names in [the guide's table of pieces](world-lines.md#the-pieces) and what they mean, the short names of the texts, and the names a stretch and a job save under. A field or a member that need not be overridden may be added, and a text may be given more. The Framework's own words, pictures and figures for the machines may be refined |
| **The machine model for buildings** (promised from Framework 0.902.0): the XML names of `CompProperties_PhobosMachine`, `PhobosBuildingSystemDef` and `MachineServiceSpec`, every input, condition and effect in [the guide's tables](machines.md#what-a-buildings-machine-can-read-and-do), and `CompPhobosMachine.Worked` | Your buildings' systems are written with them, and saves hold your systems' and readings' names | Kept: those names and what they mean. A field, an input or an effect may be added, and a new check at load may name a mistake that passed before |
| **The news window, `Phobos.Framework.News`** (from Framework 0.611.0; the owner's card of 11 Dec 2026, N4) | Your mod's news is written in XML with `PhobosNewsDef`, `PhobosNewsSection` and `PhobosNewsLink`, and players' settings remember what they read by your Defs' names | Kept: the XML names of those three and their fields, and what they mean. A field may be added. Who sees what, and how the window looks, may be refined ([news for your players](news.md)) |
| **The welcome kit, `Phobos.Framework.Setup`, and the news's For modders tab** (from Framework 0.685.0; the owner's card of 14 Dec 2026, "Promise them now") | Your mod's setup card, its features, its setup questions, its tie-ins and its first steps are written in XML with `PhobosSetupPageDef`, `PhobosSetupFeaturesDef`, `PhobosSetupQuestionDef`, `PhobosTieInDef` and `PhobosFirstStepsDef`, your news with `PhobosNewsDef`'s `modderSections`, and your settings join the wizard through `SetupSettings.Tick` and `Choice`; players' answers are kept by your Defs' and settings' names | Kept: those names, their fields, and the two calls' parameters, and what they mean. A field or an optional parameter may be added. How the wizard, the new-colony page and the letter look, and when they show, may be refined ([the welcome kit](welcome-kit.md)) |
| **The main menu queue, `Phobos.Framework.MainMenu`** (from Framework 0.692.0; the owner's card of 15 Dec 2026, "Promise them now") | A window of your mod's that opens by itself on the main menu at start-up is a `PhobosMainMenuWindowDef` in XML, with its `order` and its `workerClass`, a subclass of `MainMenuWindowWorker` whose `MakeIfDue` says whether the window is due and makes it | Kept: those names, the two fields, and `MakeIfDue` with what it means. A field may be added. How long the queue waits for the main menu to settle may be refined ([the guide](../framework-modding.md#a-window-on-the-main-menu-at-start-up-framework-06920)) |
| **Display names** | Not stable | When an older Phobos-named mod takes its D'thorga name, "package IDs, internal identifiers, repository names and anything a save can hold stay as they are" (`external/phobos-modkit/rules/brand.md`) |

**A class can even move without breaking saves.** Since Framework 0.309.0 a mod can register namespaces as one class family, so a
saved object loads as the copy of its class its own mod holds, even in a save written with the wrong one (the Framework's changelog,
0.309.0).

**Settings keys.** The rules say settings keys are never translated, and when mods merge, the player's settings are carried over once
(`SettingsImport`). XML that names a setting, such as `When_Setting`'s `setting`, is checked at load: an unknown name is a config
error naming your Def ([the list of names](../vehicle-systems-modding.md#conditions)). The owner is told whenever a setting is added,
removed or given a new default (root `AGENTS.md`). **A setting's name, as XML reads it, is stable like a saved key** (the owner,
28 Nov 2026): never renamed, and a setting we retire keeps giving one fixed answer ("off", or "on" where
what it switched is now always on) rather than becoming a config error in your mod.

## What may still change before the first public release

Each guide says so in its own words:

| Guide | Its warning |
| --- | --- |
| [D'thorga Framework for modders](../framework-modding.md) | "Names may still change before the first public release; this page will say so when they do." |
| [Vehicle systems for modders](../vehicle-systems-modding.md) | "The schema may change before the first public release, and this page will say so when it does." |
| [Vehicle features for modders](../vehicle-features-modding.md) | "Names may still change before the first public release." |

**Not promised yet, whatever its page shows**: [ships in a dock](ships-in-a-dock.md) (from Framework 0.945.0): `PhobosStagedBuildExtension`, `PhobosMapStage`, `PhobosStagedFrameBase`,
`PhobosStageBillDef`, `PhobosDryDockExtension` and `PhobosDockBuiltExtension`, and heavy parts (from Framework 0.1043.0): `PhobosHeavyPartBase`, `CompProperties_PhobosHeavyPart` and `IPhobosHeavyCrane`, and a stage's second way and forged parts (from 0.1045.0): `otherCost`, `PhobosOtherStageBillDef` and `CompProperties_PhobosForged`, and the crane (from 0.1054.0): `heavyForNew` and `CompProperties_PhobosGantryCrane`, and the hoist and the stacker (from 0.1068.0): `CompProperties_PhobosTravellingHoist`, `CompProperties_PhobosStacker` and a hatch's `sized`. They will be once D'thorga Submarines is public.
**Nor are the members of** `JointPaperKindWorker`, `JointWayWorker`, `JointPaybackWorker` and `MailRouteWorker` (from Radio 0.583.0), nor of `JointFigureWorker` (from Radio 0.586.0), `WorldFactWorker` (from Radio 0.588.0) and `BoardNoticeWorker` (from Radio 0.590.0): later work on research and mail may add to them or
change them. The `defName`s of such Defs are kept, as saves hold them.

In practice that means:

- **A field's default or meaning may change.** Changes of meaning are written in the changelog; give a field explicitly when your mod
  depends on its value.
- **New checks may refuse what loaded before.** Framework 0.371.0, for one, turned several silent XML mistakes into config errors that
  name the Def. Your XML was already wrong; now you are told.
- **Appended vehicle parts may come and go between versions.** The vehicle systems drop saved parts no loadout appends any more, so
  "a design may lose or gain appended parts between versions" ([Read this first](../vehicle-systems-modding.md#read-this-first-gotchas)).
  Your own parts stay safe if you append them last and never reorder them.
- **Before the first public release, a `defName`, class or saved key may still be renamed, but only with a conversion that keeps
  older saves loading and a "For modders" changelog line** (the owner, 28 Nov 2026). From release on, they are frozen.

## How you are told

- **The changelogs' "For modders" lines.** Each mod's `CHANGELOG.md` (for example
  [D'thorga Framework's](../../mods/PhobosFramework/CHANGELOG.md)) marks a change that matters to other mods' authors with "For
  modders". An entry that affects saves says so under **Save compatibility**.
- **The reference site's Changes for modders page**, a list of those lines gathered from every changelog, on
  <https://phobos-dthorga.github.io/phobos-rimworld/>.
- **The guides themselves.** Each says when a name changes, and marks what is kept only for older XML.
- **Config errors at load.** A field or class we no longer accept, or a value out of range, is named in the log with your Def.

## The compatibility promises the code keeps

Each is a promise the code and its changelog entry show, not a general policy:

| What | Kept how | Since |
| --- | --- | --- |
| **The kits' load-name constants** (the route kit, the uncrewed-flight kit, the mech link, and the Radio Framework's aviation, marine, dual-band, remote control and repeater radios) | Kept "so other authors' C# still compiles" (the code's own comment), marked `[Obsolete]`, each naming its replacement: `Feeds.Works(vehicle, "<ability>")` | Framework 0.371.0 ("the kits' load-name constants are kept but marked obsolete") |
| **`When_Granted`** | Kept, the same test as `When_FittingGrants`; use `When_FittingGrants` in new XML | Framework 0.371.0 ("kept so older XML loads") |
| **`late` on an appended part** | Still read; superseded by `last` for anything new | Framework 0.366.0 |
| **`PhobosEnforceUpgradeResearch`** | Does nothing since Framework 0.137.2, as Vehicle Framework enforces upgrade research itself; kept so older trees that name it still load | Framework 0.137.2 |
| **The tipper's `engineDemand`** | No longer read; kept so old patches load | [Tipper](../vehicle-features-modding.md#tipper) |
| **The radio rules' `groundTrafficRouteMissChance`** | No longer read, marked `[Obsolete]`: a weekly run misses a week only for a real cause now; kept so a patch that sets it still loads | Signals and Society 0.531.0 |
| **Saved objects of a moved class** | Load as their own mod's copy once a class family is registered | Framework 0.309.0 |

**How long an obsolete name stays** (the owner, 28 Nov 2026): **until the next version that raises the first number** (an
incompatible release). That version removes them all at once, and its changelog lists every one, so you can update in one go.

## Where next

- [Your first hour](first-hour.md): the example mod, step by step.
- The guides: [D'thorga Framework](../framework-modding.md), [vehicle systems](../vehicle-systems-modding.md) and [vehicle
  features](../vehicle-features-modding.md); and [each other mod's page](README.md).
- The reference site, with every field of every class: <https://phobos-dthorga.github.io/phobos-rimworld/>.
