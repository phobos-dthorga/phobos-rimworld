# The D'thorga welcome kit: how your mod meets its players

**D'thorga Framework (also spelt dthorga) gives your mod four ways to meet its players**, all of them XML but one setting:

- **News on the main menu**, made from your `CHANGELOG.md` by a script, so you never write it twice.
- **A card in the setup wizard**, with a list of what your mod does.
- **Questions in the setup wizard**, asked again on a page when a new colony starts.
- **A few first steps** in the letter a new colony gets once it has landed.

This guide follows the example mod [`examples/DthorgaWelcomeExample`](../../examples/DthorgaWelcomeExample/README.md); every example
below is taken word for word from its files. The design is [docs/development/archive/welcome-kit.md](../development/archive/welcome-kit.md), and the news
window itself has [its own guide](news.md). [Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Needs D'thorga Framework 0.683.0 or later**, loaded before your mod. News alone works from 0.610.0, and its For modders tab
  from 0.681.0.
- **Never edit generated news by hand.** `dthorga-welcome.py` makes it from your changelog; change the changelog and run it again.
  Put `--check` in your build script, and a stale file fails the build.
- **The news headline is the bold opening of a version's first Added item** (else its first Changed, else its first Fixed). **Start
  each item with a short bold sentence a player understands.**
- **What only modders need goes under a "For modders" heading**, or in an item that opens "For modders:". It moves to the news
  window's For modders tab, out of players' way.
- **A question needs a setting registered from code**: one call in your Mod's constructor. Everything else is XML.
- **Names are remembered**: what each player has read is kept by the news's `defName`, their answers by the question's `defName`, and
  your setting by its name. **Rename one and the news shows again, or the question is asked again.** Rename before you publish, never
  after.
- **A card is shown again only when you raise its `version`.** A change in its features never shows it again: players who know your
  mod learn what is new from the news.
- **Settings that need a restart are greyed on the new-colony page**, with the reason beside them, since the game cannot restart in the
  middle of a new colony. Players change them in the wizard on the main menu.
- **First steps are words in play: never name a mod or a setting** in them. Name the Things and research they speak of by their Defs, and
  their labels are filled in. A step whose Def is missing is left out, and a name the text never uses is an error at load.
- **Players can turn each piece off**: news when a mod updates, the new-colony page and the first-steps letter all have a tick in D'thorga
  Framework's settings. Never rely on a player having seen any of them.
- **Safe to add to and take out of a save at any time.** News and answers are kept in D'thorga Framework's settings, and the letter waits
  in D'thorga Framework's own save data, never yours.
- **No donation or shop links** anywhere: Ludeon's EULA forbids calls to action of any kind in a mod.
- **The class names below are promised from Framework 0.685.0** ([stability](stability.md)): their names, fields and the two
  calls' parameters are kept; a field may be added.

## The pieces

| You want | You write | In the example |
| --- | --- | --- |
| News when your mod updates | Your changelog, then `dthorga-welcome.py news` writes `PhobosNewsDef`s | `CHANGELOG.md`, `Defs/News.xml` |
| A card in the setup wizard | A `Phobos.Framework.Setup.PhobosSetupPageDef` | `Defs/Card.xml` |
| What your mod does, on its card | A `Phobos.Framework.Setup.PhobosSetupFeaturesDef`, by hand or from your Workshop page | `Defs/Card.xml` |
| A question | A `Phobos.Framework.Setup.PhobosSetupQuestionDef`, and a setting registered with `SetupSettings` | `Defs/Question.xml`, `Source/WelcomeExampleMod.cs` |
| One line about another mod you work with | A `Phobos.Framework.Setup.PhobosTieInDef`, in that mod's `IfModActive` folder | not in the example |
| Steps in a new colony's letter | A `Phobos.Framework.Setup.PhobosFirstStepsDef` | `Defs/FirstSteps.xml` |

The example's `About.xml` only needs D'thorga Framework loaded first:

<!-- from examples/DthorgaWelcomeExample/About/About.xml -->
```xml
  <modDependencies>
    <li>
      <packageId>PhobosDthorga.Framework</packageId>
      <displayName>D'thorga Framework</displayName>
      <downloadUrl>https://github.com/phobos-dthorga/phobos-rimworld</downloadUrl>
    </li>
  </modDependencies>
```

## 1. News from your changelog

**Download [`dthorga-welcome.py`](https://phobos-dthorga.github.io/phobos-rimworld/dthorga-welcome.py)** from the reference site: one
file, rebuilt from the kit on every change. It needs **Python 3.10 or newer** ([python.org](https://www.python.org/)) and nothing else.
Your changelog is in [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)'s form: a `## [1.1.0] - 2026-12-14` line for each version,
then `### Added`, `### Changed`, `### Fixed` and the like. The example's newest version opens like this:

```markdown
## [1.1.0] - 2026-12-14

### Added

- **Your colonists are greeted when a new colony lands.** A short message as they first set foot on their new home. Turn it off in
  the mod's settings, or answer its question in the setup wizard.
```

**In your mod's folder, run**:

```text
python dthorga-welcome.py news --changelog CHANGELOG.md --prefix DthorgaWelcomeExample_News --out Defs/News.xml
```

It writes one piece of news a version. The bold opening became the headline, and the version and date the line under your mod's name:

<!-- from examples/DthorgaWelcomeExample/Defs/News.xml -->
```xml
  <Phobos.Framework.News.PhobosNewsDef>
    <defName>DthorgaWelcomeExample_News_1_1_0</defName>
    <label>Your colonists are greeted when a new colony lands</label>
    <version>1.1.0</version>
    <date>2026-12-14</date>
    <major>true</major>
```

The changelog's For modders section went to `modderSections`, which the news window shows on its own tab:

<!-- from examples/DthorgaWelcomeExample/Defs/News.xml -->
```xml
    <modderSections>
      <li>
        <heading>For modders</heading>
```

- **Every version's news opens by itself once**, but a player new to your mod sees only the newest; the rest wait in the archive.
- **One page for each Workshop upload**, rather than each version: give `--uploads uploads.json`, a list such as
  `[{"version": "1.0.0", "date": "2026-11-01", "news": "archive"}, {"version": "1.1.0", "date": "2026-12-01"}]`. Each upload's page holds
  every version since the one before, and `"news": "archive"` keeps one from opening by itself.
- **A button to your page**: `--link` with its web address.
- **`--check`** writes nothing and fails when the file is out of date: put it in your build script.
- Every option, and the same command inside phobos-modkit: [the kit's guide](https://github.com/phobos-dthorga/phobos-modkit/blob/main/docs/welcome-kit.md).

## 2. Your card, and what your mod does

**A card is your mod's introduction in the setup wizard's "What we found" step**: its `label` is the title, its `description` one plain
line, and its picture your mod's own `About/Preview.png`. `order` places it among the others:

<!-- from examples/DthorgaWelcomeExample/Defs/Card.xml -->
```xml
  <Phobos.Framework.Setup.PhobosSetupPageDef>
    <defName>DthorgaWelcomeExample_Card</defName>
    <label>D'thorga welcome example</label>
    <description>An example mod that greets a new colony and says what to do first.</description>
    <order>900</order>
    <version>1</version>
  </Phobos.Framework.Setup.PhobosSetupPageDef>
```

**The features list what your mod does**, one short `label` a line, with its `text` as the tip and a `group` to gather lines under a
heading:

<!-- from examples/DthorgaWelcomeExample/Defs/Card.xml -->
```xml
  <Phobos.Framework.Setup.PhobosSetupFeaturesDef>
    <defName>DthorgaWelcomeExample_Features</defName>
    <card>DthorgaWelcomeExample_Card</card>
    <features>
      <li>
        <group>In a new colony</group>
        <label>A greeting</label>
        <text>A short message as the colonists first set foot on their new home.</text>
      </li>
```

**Or make them from your Workshop page**: with a `[h2]What it does[/h2]` list whose bullets open in bold, `python dthorga-welcome.py
features --page workshop.bbcode --prefix MyMod_Features --out Defs/MyModFeatures.xml` writes the same Def, each bold lead a label and an
`[h3]` above them a group. Without `card`, the features join the first card of the mod they are in.

## 3. A question

**A question asks the player to choose a setting of yours**, in the wizard on the main menu and again on the page a new colony offers.
The short form names one setting, and that setting's own options are the answers; `gentle` and `harsh` say which the two play styles
pick, and the standard style picks its default:

<!-- from examples/DthorgaWelcomeExample/Defs/Question.xml -->
```xml
  <Phobos.Framework.Setup.PhobosSetupQuestionDef>
    <defName>DthorgaWelcomeExample_QuestionGreeting</defName>
    <label>Should your colonists be greeted when a new colony lands?</label>
    <description>A short message as they first set foot on their new home.</description>
    <topic>PhobosSetupTopic_Basics</topic>
    <order>900</order>
    <setting>welcomeExample.greeting</setting>
    <gentle>true</gentle>
    <harsh>false</harsh>
  </Phobos.Framework.Setup.PhobosSetupQuestionDef>
```

**The setting is registered once, from your Mod's constructor**, with the same label and tip as your settings window, so both say the
same thing. Your settings window stays the master; the wizard only sets it:

<!-- from examples/DthorgaWelcomeExample/Source/WelcomeExampleMod.cs -->
```csharp
        SetupSettings.Tick(GreetingId, this,
            () => "DthorgaWelcomeExample_SettingGreeting".Translate(),
            () => "DthorgaWelcomeExample_SettingGreetingDesc".Translate(),
            () => Settings.greeting, value => Settings.greeting = value, byDefault: true);
```

- **A choice among several options** is `SetupSettings.Choice`, with each option's own label. Pass `restart: true` for a setting that
  needs the game restarted: the new-colony page then greys it, with its reason.
- **The long form** lists two to four `answers`, each setting several settings at once, and can wait on an earlier answer
  (`whenAnswers`) or on other mods being loaded (`whenMods`). D'thorga Farming's
  [`SetupQuestions.xml`](../../mods/PhobosFarming/Common/Defs/Phobos/Farming/SetupQuestions.xml) shows both forms.
- **The topics** are D'thorga Framework's: `PhobosSetupTopic_Basics`, `_Vehicles`, `_Aircraft`, `_Raids`, `_Radio`, `_World`, `_Trade`,
  `_Health`, `_Fire` and `_Land`. A topic with nothing to ask is passed over.
- **`<main>true</main>`** asks it on the short way too, where a player picks "The main questions". Without it, the play style answers it there.
  Keep it for a choice that changes a whole colony.
- **Raise a question's `version`** when it or its answers change, so players who answered the old one are asked again.

## 4. The new-colony page

**There is nothing to write.** When a player starts a new colony, a page after the storyteller asks every question again, yours too, so
they can set this colony up as they like. It starts with a choice of play style and of how much to choose, then the topics, then a look over what changed.
**Keep my settings** passes it by, leaving every setting as it was. Settings that need a restart are greyed there, with their reason.

## 5. First steps in a new colony

**Two in-game hours after a new colony starts, it gets one letter of first steps**, gathered from every loaded mod's `PhobosFirstStepsDef` by
`order`. Each step is a line of text; each `{KEY}` in it is filled with the label of the Thing or research its name gives, so a rename
never leaves the letter out of date:

<!-- from examples/DthorgaWelcomeExample/Defs/FirstSteps.xml -->
```xml
      <li>
        <text>Build a {FIRE} before the first night: warmth, light and a place to cook, from a little wood.</text>
        <names>
          <li><key>FIRE</key><thing>Campfire</thing></li>
        </names>
      </li>
```

- **Words in play stay in the world**: name the thing and what to do with it, never a mod or a setting.
- **A name takes `thing` or `research`.** For another mod's Def, write `MayRequire="their.packageid"` on the `thing` or `research`
  element: when that mod is not loaded, the whole step is left out of the letter rather than shown with a hole in it.
- **Keep it to what matters in the first days**: two or three steps a mod. Everything else belongs in your news or your guide.

## 6. Checking without the game

- **`python dthorga-welcome.py news ... --check`** fails when your news is older than your changelog.
- **[`check-vehicle-schemas.py`](https://phobos-dthorga.github.io/phobos-rimworld/check-vehicle-schemas.py)**, from the same site, checks
  every field of your Defs against D'thorga Framework's classes ([your first hour](first-hour.md) says how).
- **In the game, Development mode** shows a red line in the log for a Def the load check refuses: a question with no topic, features with
  no label, a first step whose name its text never uses.

## In the game

The example's [README](../../examples/DthorgaWelcomeExample/README.md#what-to-look-for-in-game) lists what to look for: its news on the main
menu with a For modders tab, its card and question in the wizard, the same question on the new-colony page, its greeting, and its two
steps in the first-steps letter.
