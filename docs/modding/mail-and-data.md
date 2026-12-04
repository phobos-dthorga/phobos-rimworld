# Mail and data for modders

How another mod adds to the radio station's mail and its lists. It covers D'thorga Radio Framework and the parts of D'thorga Framework it stands on (also spelt
dthorga). Players start at [the player guide](../player-guide/radio-mail.md#the-inbox); the designs and their reasons are in
[radio mail](../development/radio-mail.md) and [care, friends and frenemies by mail](../development/radio-care-mail.md). **Not yet tested in game.**

## Read this first (gotchas)

- **This guide grows with the mail.** Today it covers the lists, the folders, kinds of mail, tapes, screens and kinds of correspondence. Buttons on letters come as they are
  built, with an example a test loads.
- **Add an order or a filter once, at start-up**, before any window is opened. A bar reads the orders added to its list when it is first made.
- **The type you give must be the list's row type**, from the table below. With another type your order or filter is kept and never shown, with no error.
- **A list's name and its row type are stable once released** ([stability](stability.md)); what a row's members hold may gain members, never lose them.
- **Your code runs while a window draws.** An order's comparison runs many times in one sort, and a filter's test once for each row, but only when the list
  changes. Read fields; never search the map or work out a link in them.
- **Keys are yours to keep unique.** Start an order's key and a filter's group with your mod's name. The player's choice is saved under them.

## The lists

Each is a constant on its window, in `Phobos.Radio.UI`.

| List | Its name | Row type |
| --- | --- | --- |
| The inbox | `Window_RadioMail.InboxList`, `PhobosRadio.Mail.Inbox` | `PhobosMessage` (D'thorga Framework) |
| A folder of the mail (from 0.220.0) | `Window_RadioMail.InboxListOf(folder)`: the inbox's name, a dot and the folder's defName, as in `PhobosRadio.Mail.Inbox.PhobosRadio_Care` | `PhobosMessage` |
| Towns to write to and to ask | `Window_RadioMail.TownsList`, `PhobosRadio.Mail.Towns` | `MailTownRow` |
| What can be sent | `Window_RadioMail.SendList`, `PhobosRadio.Mail.Send` | `Window_RadioMail.KindRow` |
| What can be asked | `Window_RadioMail.AskList`, `PhobosRadio.Mail.Ask` | `Window_RadioMail.AskRow` |
| What is asked every few days | `Window_RadioMail.OrdersList`, `PhobosRadio.Mail.Orders` | `MailOrder` |
| Under way | `Window_RadioMail.UnderWayList`, `PhobosRadio.Mail.UnderWay` | `Window_RadioMail.PieceRow` |
| Who writes | `Window_RadioMail.SendersList`, `PhobosRadio.Mail.Senders` | `Window_RadioMail.SenderRow` |
| Places that hold mail | `Window_RadioMail.PlacesList`, `PhobosRadio.Mail.Places` | `Window_RadioMail.PlaceRow` |
| Compare prices | `Window_PriceList.ThingsList`, `PhobosRadio.Prices.Things` | `PriceRow` |
| Joint research, towns | `Window_JointResearch.TownsList`, `PhobosRadio.Joint.Towns` | `JointTownRow` |
| The station's Log | `ITab_RadioLog.LogList`, `PhobosRadio.Station.Log` | `RadioLogEntry` |
| QSL album | `Dialog_QslAlbum.CardsList`, `PhobosRadio.Station.QslCards` | `QslCard` |
| Picture album | `Dialog_SstvAlbum.PicturesList`, `PhobosRadio.Station.Pictures` | `SstvPicture` |
| Papers not in a folder | `Window_PapersAndFolders.PapersList`, `PhobosRadio.Papers.Loose` | `PaperRow` |
| Tapes (D'thorga Framework 0.466.0) | `Window_PhobosTapes.TapesList`, `PhobosFramework.Tapes` | `TapeRow` (`Phobos.Framework.Interface`) |

## Add an order or a filter

```csharp
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

[StaticConstructorOnStartup]
public static class MyMailLists
{
    static MyMailLists()
    {
        // An order: the label is what the order button shows. "reversedFirst" starts it with the largest first.
        PhobosLists.AddOrder(Window_RadioMail.TownsList, new ListOrder<MailTownRow>(
            "MyMod.farthest", "MyMod_Farthest".Translate(), static (a, b) => a.Tiles.CompareTo(b.Tiles), reversedFirst: true));

        // Something to tick: the group and its heading, then the tick and its label. Ticks in one group widen what is shown; groups narrow each other.
        PhobosLists.AddFilter(Window_RadioMail.TownsList, new ListFilter<MailTownRow>(
            "MyMod.tech", "MyMod_TechHeading".Translate(), "industrial", "MyMod_Industrial".Translate(),
            static row => row.Town.Faction?.def.techLevel >= TechLevel.Industrial));
    }
}
```

- **Two ticks that are opposites** (industrial or later, earlier than that) are made in one call with `ListViewRule.AddPair`, into a list you then add one by one.
- **Adding again with the same key replaces** what was added before.
- **An order is a comparison of two rows.** Rows it calls equal keep the list's own second order, so nothing jumps about.

## A folder of your own (Radio 0.220.0, Framework 0.465.0)

A folder is a Def, and a kind of mail names its folder. Both are D'thorga Framework's, so no code is needed:

```xml
<Phobos.Framework.Mail.PhobosMailFolderDef>
  <defName>MyMod_Trade</defName>
  <label>trade</label>
  <description>Offers and receipts from the merchants' guild.</description>
  <quiet>true</quiet>   <!-- no lamp, no alert, no letter at the side; its own count only -->
  <order>50</order>     <!-- after the inbox, lowest first; Care is 10 -->
</Phobos.Framework.Mail.PhobosMailFolderDef>

<Phobos.Framework.Mail.PhobosMailKindDef>
  <defName>MyMod_Offer</defName>
  <label>offer</label>
  <folder>MyMod_Trade</folder>
</Phobos.Framework.Mail.PhobosMailKindDef>
```

- **A kind with no folder is in the inbox.** To put one of our kinds in a folder of yours, patch its `folder`.
- **A message's folder is read from its kind each time**, so messages already kept move with it, and nothing is saved.
- **A quiet folder's message that cannot wait** is delivered with `PhobosMail.Deliver(message, loud: true)`. It then tells the player as its grade says.
- **A sender the player set to "not kept" stays not kept**, in any folder and however loud.
- **When the mailbox is full, read mail of a quiet folder goes first.**
- **`PhobosMail.UnreadIn(folder)`** is a folder's unread count, and `UnreadIn(null)` the inbox's. Quiet mail counts there and nowhere else.

## A kind of mail that takes goodwill of its own (Radio 0.220.0)

What a kind's Def costs (`goodwillCost`) comes back by itself when a piece is called back before it has left. A worker that takes more, or by its own rule,
overrides `SatelliteMailWorker.Sent(SatelliteMailItem item, Map home, Settlement town)` and writes what it took in `item.goodwillSpent`; that comes back in the same way.

## A kind of mail whose answer is not always the same (Radio 0.222.0)

A counsellor sends a letter, a voice or a video, whichever the link brings in time. Any kind of mail can do the same:

```csharp
public sealed class MyMail : SatelliteMailWorker
{
    // The far end has just finished writing, and the answer has not set out. Its size may still change.
    public override void Written(SatelliteMailItem item)
    {
        int? ticks = SatelliteMail.EstimateBack(item, 22000f);             // how long 22 MB would take home from here; null where nothing brings it
        SatelliteMail.SizeAnswer(item, ticks is { } t && t < 60000 ? 22000f : 2f);
    }

    // It has been sent to another home of the colony's. Sent(item, home, town) is the same for a town.
    public override void SentHome(SatelliteMailItem item, Map home, Map there) => item.data = "what was true when it was sent";
}
```

- **`item.data` is yours**, a saved line. Keep in it what was true when the letter was sent, if the answer speaks of it.
- **`<uncounted>true</uncounted>`** on the Def keeps a kind out of the eight letters a home may have under way. **Give it a limit of its own**, or a player can send hundreds.
- A `Written` that throws is logged, and the answer sets out at the size the Def gave it.

## Two people who write to each other (Framework 0.467.0)

`Phobos.Framework.Correspondence` keeps pairs: one of the colony's people and somebody else, how far they trust each other, and how often they have exchanged something.
It knows nothing of radio. A counsellor and a patient are one kind, [friends by letter](#friends-by-letter-of-your-own-radio-02250) another.

```xml
<Phobos.Framework.Correspondence.PhobosCorrespondenceDef>
  <defName>MyMod_ChessByPost</defName>
  <label>chess by post</label>
  <description>Two people with one game between them.</description>
  <workerClass>MyMod.ChessWorker</workerClass> <!-- leave it out if nothing has to happen by itself -->
  <mostEach>1</mostEach>                       <!-- for one colonist; 0, the default, is no limit -->
  <mostInAll>10</mostInAll>                    <!-- for the whole colony -->
  <trustEachTime>0.05</trustEachTime>          <!-- 0 to 1; 0.1 if left out -->
  <stages>                                     <!-- the least trust first -->
    <li><label>polite</label><trust>0</trust></li>
    <li><label>rivals</label><trust>0.5</trust></li>
  </stages>
</Phobos.Framework.Correspondence.PhobosCorrespondenceDef>
```

| You want | Use |
| --- | --- |
| The pair, as it is or begun now | `Correspondences.Begin(def, ours, other, keepOther)`. Null where there are too many. `keepOther` asks the game to keep a far person until it ends |
| The pair if there is one | `Correspondences.Between(def, ours, other)` |
| To count an exchange | `Correspondences.Exchanged(pair)`. For trust alone, up or down, `Closer(pair, by)` |
| How close they are | `pair.Stage` (a number from 0), `pair.StageLabel` (its name), `pair.trust` |
| Something to happen later | Set `pair.dueAt` and override `Due(pair)` in the worker. Set another time there, or it is not asked again |
| Never to say one thing twice | `pair.told`, a saved set of words of your own |
| To end it by a rule of yours | Override `Ends(pair)`. A death, or leaving the colony, always ends it |

**For people to take it up with nobody asking** (Framework 0.469.0), add to the Def:

```xml
  <byThemselves>true</byThemselves>
  <switchLabel>People play chess by post</switchLabel>            <!-- its switch in the settings -->
  <switchTip>Two people with time off begin a game by letter.</switchTip>
  <onAtFirst>true</onAtFirst>                                     <!-- whether the switch starts on -->
  <ownPeopleToo>true</ownPeopleToo>                               <!-- offers "only to our own people" for each person -->
  <folder>MyMod_Chess</folder>                                    <!-- the button "Who writes" stands beside this folder -->
```

| In the worker | What it is for |
| --- | --- |
| `Look(Map home)` | Once a game hour for each home, only while the switch is on. **Do a fixed amount of work**, however many people there are |
| `Doing(Map home)` | What it is doing there, or what keeps it from doing anything, in a sentence. Players read it in the window of who writes |

- **Ask `Correspondences.May(def, pawn, outsider)` for everybody it touches.** It answers for the switch and for what the player chose for that person. `outsider` is true where it goes to somebody who is not the colony's.
- **The player can always do it by hand.** The switch is only for what happens by itself.
- `CounsellingWorker` and `CareWriters` in the Radio Framework are a whole example.

**For two who write letters that travel** (Framework 0.470.0):

| You want | Use |
| --- | --- |
| The same pair whichever of the two is asked about | `<mutual>true</mutual>` in the Def, as friends are and a counsellor and a patient are not |
| Its numbers to follow the player's **How busy the mail is** | `<followsShare>true</followsShare>` |
| More for one person than for another | Override `MostFor(Pawn pawn)` |
| To send something | `MailCarriers.Send(pair, letter, fromOurs)`. False where nothing takes it now. Set what you keep **before** you send: a carrier may hand it over at once |
| To know it has arrived, or never will | Override `Arrived(pair, letter, fromOurs, home)` and `Lost(pair, fromOurs)`. `home` is null where it came to somebody out in the world |
| To keep something with the pair | `pair.SetFact("name", "value")` and `pair.Fact("name")`; for a time, `SetWhen`, `When` and `DaysSince` |
| One kind to become another | `Correspondences.Become(pair, def)`. What is between them stays |

**A way of your own for letters to travel**, such as a pigeon, is an `IMailCarrier`, registered once with `MailCarriers.Register(new MyPigeons())`. Its `Order` says when it is asked: a note at the same home is 0, the radio 100.
When a letter is there, call `Correspondences.Arrived(id, letter, fromOurs, home)`, or `Lost(id, fromOurs)`.

- **`Due` and `Ends` are asked in turn, four pairs each game hour.** With 40 pairs, one may wait ten hours. Do not count on the hour.
- **A worker that throws** is named once in the log, and its kind rests until the game is started again.

## Friends by letter of your own (Radio 0.225.0)

**A new kind of friendship needs no code.** Write a `PhobosCorrespondenceDef` whose `workerClass` is `Phobos.Radio.Services.PenPalWorker`, and put a `Phobos.Radio.PenPalExtension` on it with your own words, mail kind,
thoughts and figures. `PhobosRadio_PenPals` in the Radio Framework's `PenPals.xml` is the whole example, and the comment at its top says what a line of the words may ask and use.

- **`topics`** are things worth writing about, each with the game's tales that are it, by name. A tale that is not in somebody's game is no error, so tales of any mod can stand there.
- **`strangers`, `love` and `joins`** turn those parts off for your kind. Love is always held to our own rule first: both 18 or more, and never with a counsellor.
- **Every state needs a line.** Copy `tests/test_pen_letters.py` if you write many: the game says so only in the log when nothing fits.

**Other people to write to** take a small worker:

```csharp
public class OldComrades : PenPalWorker
{
    // Asked seldom, for one colonist. Whoever does not fit is left out afterwards.
    protected override IEnumerable<PenPalPerson> Partners(Pawn ours, Map home)
    {
        foreach (PenPalPerson person in base.Partners(ours, home)) yield return person;
        if (MyMod.ComradeOf(ours) is { } comrade) yield return new PenPalPerson(comrade, "visitor", 10f);   // who, how they know each other, how likely
    }
}
```

**Frenemies of your own** (Radio 0.226.0) are the same again with `Phobos.Radio.Services.FrenemyWorker` and a `Phobos.Radio.FrenemyExtension`, which adds `noteDays`, `interaction` (what the social log has of a note that was left) and `friends` (what two who have made it up go on as).
`PhobosRadio_Frenemies` in `Frenemies.xml` is the example. **The mood of a note needs one stage for each sort**, in this order: Barb, Good, Dare, Kind, Grumble, Thanks. On a friendship, `fallsTo` names the kind that some who part go on as.

## Tapes (Framework 0.466.0)

Tapes are D'thorga Framework's, in `Phobos.Framework.Tapes`, with nothing about radio in them. The Radio Framework brings the recording and the playing, through the
same doors your mod has. **A tape is a `Book`**, so the game's bookcases and haulers take it, and nobody picks one up to read.

**Something of yours that plays or records tapes** needs one comp, and no code:

```xml
<li Class="Phobos.Framework.Tapes.CompProperties_PhobosTapePlayer">
  <records>true</records>  <!-- both start as true -->
  <plays>true</plays>
</li>
```

It must have its power on, if it takes any, and not be broken down. **Gotcha:** colonists are sent to it by the Radio Framework, which seats them as at a station, so
give it an interaction cell.

**A kind of tape of your own** is a Def, and a worker if hearing it does something new:

```xml
<Phobos.Framework.Tapes.PhobosTapeKindDef>
  <defName>MyMod_Sermon</defName>
  <label>sermon</label>
  <description>A sermon, recorded for one person.</description>
  <workerClass>MyMod.SermonTape</workerClass>
  <color>(150, 130, 190)</color>
</Phobos.Framework.Tapes.PhobosTapeKindDef>
```

```csharp
public sealed class SermonTape : PhobosTapeWorker
{
    // Why it cannot be played to them, in the player's words, or null.
    public override string? Refusal(PhobosTape tape, Pawn listener) => tape.IsFor(listener) ? null : "MyMod_NotForThem".Translate().Resolve();

    // It has been heard through, and this playing is counted towards its wear already: hearing.Worth is what the playing was worth.
    public override void Played(PhobosTape tape, Pawn listener, TapeHearing hearing) { }
}

// Making one. Copies share their key, and so their wear.
PhobosTape tape = PhobosTape.Make(MyDefOf.MyMod_Sermon, "MyMod|" + speaker.ThingID + "|" + GenTicks.TicksAbs, speaker, speaker.LabelShortCap,
    listener, listener.LabelShortCap, title, words, pictures: false, strength: 0.5f);
```

| You want | Use |
| --- | --- |
| A button in the tapes window | `PhobosTapes.AddActions((home, ticked) => ...)`, once at start-up. Give a `TapeAction` with its refusal rather than leaving it out |
| A line in a tape's right-click menu | `PhobosTapes.AddMenu((tape, pawn) => ...)` |
| Every tape at a home, and where each is | `TapeArchive.At(map)`, or `For(pawn, map)`. **It searches the map's shelves**: ask when a button is pressed, never on a tick |
| Whether there are any tapes at all | `TapeRegistry.Count`, which is only a count. `TapeRegistry.Listeners` is who has one made for them |
| How fresh a recording is | `TapeWear.Worth(tape.Key)`, 1 for fresh and never under 0.2 |
| A book nobody should read, of your own | Implement `IPhobosNotRead` on its class |

- **A giver that throws** is named once in the log and not asked again. The rest of the window goes on.
- **The voice of somebody who has died** (`tape.SpeakerDied`) is never played by itself unless your worker's `PlaysByItself` says otherwise. Please leave it so.

### A shelf for hundreds of books (Framework 0.468.0)

Give your `ThingDef`, made from the game's `BookcaseBase`, the class `Phobos.Framework.Tapes.Building_PhobosTapeShelf`, and set `drawerType` to `MapMeshOnly`. `maxItemsInCell` is how many places a
cell has. D'thorga Radio Framework's `TapeHardware.xml` is a whole example.

- **It costs nothing while it stands, however full.** The game asks of each thing in a bookcase, again and again, whether it should be hauled away; this one is left out of that.
- **So haulers only bring.** Things leave by the tapes window, `ITab_PhobosTapeShelf` (put it in `inspectorTabs` in place of the game's) or a job of yours.
- **Gotcha:** `BookcaseBase` takes the whole category of books. Write `<categories Inherit="False" />` in both filters to take only your own.
- **Pictures by fullness**: the extension `PhobosTapeShelfExtension` names them without their step (`Shelf` for `Shelf1_south` and `Shelf1_east`), and how many steps there are. Only the empty one
  needs a picture from behind. Leave it out, and the Def's own picture serves.

### A thing that holds books, as a folder or a wallet does

The manila folder for research papers and the tape wallet share one base, `PhobosBookHolder<T>` in `Phobos.Framework.Items`. Give it how many it holds, its saved names and
what it is called. Gathering, taking out, naming, and fetching by haulers come with it, through `BookHolders`. **Saved names are yours to choose and to keep**
(`SavedHeld`, `SavedWanted`, `SavedName`).

## What counts as a screen (Framework 0.466.0)

A recording with pictures is worth more where there is a working screen in the same room. **By data alone**, either way:

```xml
<!-- On your thing: it wins over every list. False says it is none. A thing that says so and takes no power counts as running on its own cells. -->
<li Class="Phobos.Framework.Tapes.PhobosScreenExtension"><screen>true</screen></li>

<!-- Or a list of your own, read beside ours. Names are plain words, so a line for a mod that is not there is no error. -->
<Phobos.Framework.Tapes.PhobosScreensDef>
  <defName>MyMod_Screens</defName>
  <screens>
    <li><joyKind>Television</joyKind></li>                 <!-- by its recreation kind -->
    <li><thingClass>Building_CommsConsole</thingClass></li> <!-- by its class, or one it comes from -->
    <li><things><li>MyMod_WallDisplay</li></things></li>    <!-- by name -->
  </screens>
</Phobos.Framework.Tapes.PhobosScreensDef>
```

**A thing named by a list must take power, and have it on**: that keeps the simple research bench out. `PhobosScreens.IsScreen(thing)` and `PhobosScreens.In(room)` answer in code.

## A list of your own

`PhobosListBar<T>` is not tied to the radio. Give it a name, your orders and, for a search box, what a row holds:

```csharp
PhobosListBar<MyRow> bar = new("MyMod.MyList", new[]
{
    ListOrder<MyRow>.Given("asGiven", "MyMod_AsListed".Translate()),   // the order the rows come in
    new("name", "MyMod_ByName".Translate(), static (a, b) => string.Compare(a.Name, b.Name, System.StringComparison.CurrentCultureIgnoreCase)),
}, static (row, looked) => ListViewRule.Matches(looked, row.Name));

// Each frame, in your window:
bar.Refresh(rows, rowsVersion);          // works only when rowsVersion, the search or the choice changed
float used = bar.Draw(new Rect(x, y, width, 0f));
foreach (MyRow row in bar.Shown) { /* draw it */ }
```

- **`rowsVersion` is a number you change whenever the rows do.** With the same number the rows are not looked at again, which is what keeps a long list cheap.
- **Say how many are hidden** with `bar.Hidden`, or leave it to the bar: it shows the count and a button to show all.
- **The player's choice is saved with the game**, under the list's name.
- **`ListTicks<TKey>`** keeps tick boxes for many rows at once: one, a range to a second with Shift, all shown, and only those still shown.

## What may change

Nothing is released yet. A list's name, its row type and the public members of each row are meant to stay; say so in an issue if you rely on one, and it is
kept in mind. More in [stability](stability.md).
