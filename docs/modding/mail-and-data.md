# Mail and data for modders

**How another mod adds to the radio station's mail and its lists.** It covers D'thorga Radio Framework and the parts of D'thorga Framework it stands on (also spelt
dthorga). Players start at [the player guide](../player-guide/radio-mail.md#the-inbox); the designs and their reasons are in
[radio mail](../development/archive/radio-mail.md) and [care, friends and frenemies by mail](../development/archive/radio-care-mail.md).

## Read this first (gotchas)

- **There is a whole example mod to copy**: [`examples/DthorgaMailExample`](../../examples/DthorgaMailExample/README.md). The examples here that name a file are from it, word for word.
- **Your own code needs a reference to both DLLs**, `PhobosFramework.dll` and `PhobosRadio.dll`, and never ships them. The example's project file is set up so.
- **A worker that throws is named once in the log, and rests until a save is loaded.** The rest of the mail goes on ([more](#when-something-goes-wrong)).
- **Add an order or a filter once, at start-up**, before any window is opened. A bar reads its list's orders when it is first made.
- **The type you give must be the list's row type**, from the table below. With another type your order or filter is kept and never shown, with no error.
- **Your lists' code runs while a window draws.** Read fields; never search the map or work out a link in them.

## The lists

Each is a constant on its window, in `Phobos.Radio.UI`.

| List | Its name | Row type |
| --- | --- | --- |
| The inbox | `Window_RadioMail.InboxList`, `PhobosRadio.Mail.Inbox` | `PhobosMessage` (D'thorga Framework) |
| A folder of the mail | `Window_RadioMail.InboxListOf(folder)`: the inbox's name, a dot and the folder's defName, as in `PhobosRadio.Mail.Inbox.PhobosRadio_Care` | `PhobosMessage` |
| Towns to write to and to ask | `Window_RadioMail.TownsList`, `PhobosRadio.Mail.Towns` | `MailTownRow` |
| What can be sent | `Window_RadioMail.SendList`, `PhobosRadio.Mail.Send` | `Window_RadioMail.KindRow` |
| What can be asked | `Window_RadioMail.AskList`, `PhobosRadio.Mail.Ask` | `Window_RadioMail.AskRow` |
| What is asked every few days | `Window_RadioMail.OrdersList`, `PhobosRadio.Mail.Orders` | `MailOrder` |
| The towns' boards (Radio 0.590.0) | `Window_RadioMail.BoardList`, `PhobosRadio.Mail.Board` | `Window_RadioMail.BoardRow` |
| Under way | `Window_RadioMail.UnderWayList`, `PhobosRadio.Mail.UnderWay` | `Window_RadioMail.PieceRow` |
| Who writes | `Window_RadioMail.SendersList`, `PhobosRadio.Mail.Senders` | `Window_RadioMail.SenderRow` |
| Places that hold mail | `Window_RadioMail.PlacesList`, `PhobosRadio.Mail.Places` | `Window_RadioMail.PlaceRow` |
| Compare prices | `Window_PriceList.ThingsList`, `PhobosRadio.Prices.Things` | `PriceRow` |
| Joint research, towns | `Window_JointResearch.TownsList`, `PhobosRadio.Joint.Towns` | `JointTownRow` |
| The station's Log | `ITab_RadioLog.LogList`, `PhobosRadio.Station.Log` | `RadioLogEntry` |
| QSL album | `Dialog_QslAlbum.CardsList`, `PhobosRadio.Station.QslCards` | `QslCard` |
| Picture album | `Dialog_SstvAlbum.PicturesList`, `PhobosRadio.Station.Pictures` | `SstvPicture` |
| Papers not in a folder | `Window_PapersAndFolders.PapersList`, `PhobosRadio.Papers.Loose` | `PaperRow` |
| Tapes | `Window_PhobosTapes.TapesList`, `PhobosFramework.Tapes` | `TapeRow` (`Phobos.Framework.Interface`) |

## Add an order or a filter

<!-- from examples/DthorgaMailExample/Source/MyMailLists.cs -->
```csharp
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

namespace DthorgaMailExample;

/// <summary>An order and a filter for the list of towns, added once at start-up, before any window is opened.</summary>
[StaticConstructorOnStartup]
public static class MyMailLists
{
    static MyMailLists()
    {
        // An order: the label is what the order button shows. "reversedFirst" starts it with the largest first.
        PhobosLists.AddOrder(Window_RadioMail.TownsList, new ListOrder<MailTownRow>(
            "DthorgaMailExample.farthest", "DthorgaMailExample_Farthest".Translate(), static (a, b) => a.Tiles.CompareTo(b.Tiles), reversedFirst: true));

        // Something to tick: the group and its heading, then the tick and its label. Ticks in one group widen what is shown; groups narrow each other.
        PhobosLists.AddFilter(Window_RadioMail.TownsList, new ListFilter<MailTownRow>(
            "DthorgaMailExample.tech", "DthorgaMailExample_TechHeading".Translate(), "industrial", "DthorgaMailExample_Industrial".Translate(),
            static row => row.Town.Faction?.def.techLevel >= TechLevel.Industrial));
    }
}
```

- **Keys are yours to keep unique.** Start an order's key and a filter's group with your mod's name. The player's choice is saved under them.
- **Adding again with the same key replaces** what was added before.
- **Two ticks that are opposites** (industrial or later, earlier than that) are made in one call with `ListViewRule.AddPair`, into a list you then add one by one.
- **An order is a comparison of two rows.** Rows it calls equal keep the list's own second order.
- **Keep both cheap**: an order's comparison runs many times in one sort, and a filter's test once for each row, but only when the list changes.

## A folder of your own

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
- **A message's folder is read from its kind each time**, so messages already kept move with it.
- **A quiet folder's message that cannot wait** is delivered with `PhobosMail.Deliver(message, loud: true)`. It then tells the player as its grade says.
- **A sender the player set to "not kept" stays not kept**, in any folder and however loud.
- **When the mailbox is full, read mail of a quiet folder goes first.**
- **`PhobosMail.UnreadIn(folder)`** is a folder's unread count, and `UnreadIn(null)` the inbox's. Quiet mail counts there and nowhere else.

## A kind of mail that takes goodwill of its own

What a kind's Def costs (`goodwillCost`) comes back by itself when a piece is called back before it has left. A worker that takes more, or by its own rule,
overrides `SatelliteMailWorker.Sent(SatelliteMailItem item, Map home, Settlement town)` and writes what it took in `item.goodwillSpent`; that comes back in the same way.

## A kind of mail whose answer is not always the same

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

**For people to take it up with nobody asking**, add to the Def:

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

**For two who write letters that travel**:

| You want | Use |
| --- | --- |
| The same pair whichever of the two is asked about | `<mutual>true</mutual>` in the Def, as friends are and a counsellor and a patient are not |
| Its numbers to follow the player's **How busy the mail is** | `<followsShare>true</followsShare>` |
| More for one person than for another | Override `MostFor(Pawn pawn)` |
| To send something | `MailCarriers.Send(pair, letter, fromOurs)`. False where nothing takes it now. Set what you keep **before** you send: a carrier may hand it over at once |
| To know it has arrived, or never will | Override `Arrived(pair, letter, fromOurs, home)` and `Lost(pair, fromOurs)`. `home` is null where it came to somebody out in the world |
| To keep something with the pair | `pair.SetFact("name", "value")` and `pair.Fact("name")`; for a time, `SetWhen`, `When` and `DaysSince` |
| One kind to become another | `Correspondences.Become(pair, def)`. What is between them stays |

**A way of your own for letters to travel**, such as a pigeon, is an `IMailCarrier`, registered once with `MailCarriers.Register(new MyPigeons())`.

- Its `Order` says when it is asked: a note at the same home is 0, the radio 100.
- When a letter is there, call `Correspondences.Arrived(id, letter, fromOurs, home)`, or `Lost(id, fromOurs)`.
- **`Due` and `Ends` are asked in turn, four pairs each game hour.** With 40 pairs, one may wait ten hours. Do not count on the hour.

## Friends by letter of your own (Radio 0.225.0)

**A new kind of friendship needs no code.** It is a Def with our worker, and a `PenPalExtension` with your words, your kind of mail, the moods and the figures. This one is for people who write to each other about the sky:

<!-- from examples/DthorgaMailExample/Defs/Friends_NoCode.xml -->
```xml
<Phobos.Framework.Correspondence.PhobosCorrespondenceDef>
  <defName>DthorgaMailExample_Watchers</defName>
  <label>watchers of the sky</label>
  <description>Two people who tell each other what they have seen overhead.</description>
  <workerClass>Phobos.Radio.Services.PenPalWorker</workerClass>
  <mutual>true</mutual>                        <!-- the same pair whichever of the two is asked about -->
  <followsShare>true</followsShare>            <!-- the numbers follow the player's "How busy the mail is" -->
  <mostEach>1</mostEach>
  <mostInAll>10</mostInAll>
  <trustEachTime>0.05</trustEachTime>
  <byThemselves>true</byThemselves>
  <onAtFirst>true</onAtFirst>
  <folder>PhobosRadio_Personal</folder>
  <switchLabel>People watch the sky by letter</switchLabel>
  <switchTip>In their own time, some of your people write to somebody far away about what they have seen overhead.</switchTip>
  <stages>
    <li><label>under the same sky</label><trust>0</trust></li>
    <li><label>fellow watchers</label><trust>0.3</trust></li>
    <li><label>old fellow watchers</label><trust>0.6</trust></li>
    <li><label>one pair of eyes</label><trust>0.85</trust></li>
  </stages>
  <modExtensions>
    <li Class="Phobos.Radio.PenPalExtension">
      <words>DthorgaMailExample_WatchersWords</words>
      <mail>DthorgaMailExample_WatchersLetter</mail>
      <letterThought>PhobosRadio_PenLetterRead</letterThought>   <!-- the radio's own moods serve; one of yours needs five stages -->
      <opinionThought>PhobosRadio_PenFriend</opinionThought>
      <lostThought>PhobosRadio_PenLost</lostThought>
      <answerDays>3~6</answerDays>
      <love>false</love>                                         <!-- they are friends, and that is all -->
      <joins>false</joins>
      <topicDays>30</topicDays>
      <topics>
        <li><name>sky</name><tales><li>Aurora</li></tales></li>
        <li><name>beast</name><tales><li>TamedAnimal</li><li>BondedWithAnimal</li></tales></li>
        <li><name>journey</name><tales><li>CaravanFormed</li></tales></li>
      </topics>
    </li>
  </modExtensions>
</Phobos.Framework.Correspondence.PhobosCorrespondenceDef>
```

**Its words can take in ours whole**, so that every letter can be put together from the first day, and yours are drawn among them:

<!-- from examples/DthorgaMailExample/Defs/Friends_NoCode.xml -->
```xml
<RulePackDef>
  <defName>DthorgaMailExample_WatchersWords</defName>
  <include><li>PhobosRadio_PenPalWords</li></include>
  <rulePack>
    <rulesStrings>
      <li>told(topic==quiet)->I counted falling stars last night, and fell asleep at nine. So there were nine, or more.</li>
      <li>told(topic==quiet)->It has been overcast for days. I have been looking at the clouds instead, and they are not bad either.</li>
      <li>reply(heard==quiet)->I looked up at the hour you wrote of. I like to think that we saw the same one.</li>
      <li>fond(stage==3)->There is one star that I have come to think of as yours. Please do not move.</li>
    </rulesStrings>
  </rulePack>
</RulePackDef>
```

`PhobosRadio_PenPals` in the Radio Framework's `PenPals.xml` is the kind we ship, and the comment at its top says what a line of the words may ask and use.

- **`topics`** are things worth writing about, each with the game's tales that are it, by name. A tale that is not in somebody's game is no error, so tales of any mod can stand there.
- **`strangers`, `love` and `joins`** turn those parts off for your kind. **Love is always held to our own rule first, for every kind**: both 18 or more, and never with a counsellor.
- **Every state needs a line.** With ours taken in, every state has one. With words wholly your own, copy `tests/test_pen_letters.py`: the game says so only in the log when nothing fits.

**Other people to write to** take a small worker:

<!-- from examples/DthorgaMailExample/Source/FellowBelievers.cs -->
```csharp
public class FellowBelievers : PenPalWorker
{
    // Asked seldom, for one colonist, so a search is fine. Whoever does not fit (a child, an enemy nobody passes letters on to) is left out afterwards.
    protected override IEnumerable<PenPalPerson> Partners(Pawn ours, Map home)
    {
        if (ours.Ideo is not { } belief) yield break;   // without the Ideology expansion nobody has one
        foreach (Pawn other in Find.WorldPawns.AllPawnsAlive.Where(pawn => pawn.RaceProps.Humanlike && pawn.Ideo == belief).Take(5))
            yield return new PenPalPerson(other, "stranger", 1f);   // who, how they know each other, how likely
    }
}
```

Its Def names that worker, and is otherwise as above:

<!-- from examples/DthorgaMailExample/Defs/Friends_WithWorker.xml -->
```xml
<workerClass>DthorgaMailExample.FellowBelievers</workerClass>
...
<strangers>false</strangers>                               <!-- only whom the worker names -->
```

- **How they know each other** is one of `stranger`, `healed`, `freed`, `traded`, `radio`, `visitor`, `family`, `partner` and `ours`. It sets how much they trust each other at first, and how the first letter begins.
- **To keep ours too**, give back `base.Partners(ours, home)` as well.
- **Everything else is as ours, on purpose** ([why](#what-stays-closed)).

**Frenemies of your own** are the same again with `Phobos.Radio.Services.FrenemyWorker` and a `Phobos.Radio.FrenemyExtension`. `PhobosRadio_Frenemies` in `Frenemies.xml` is the example.

- The extension adds `noteDays`, `interaction` (what the social log has of a note that was left) and `friends` (what two who have made it up go on as).
- **The mood of a note needs one stage for each sort**, in this order: Barb, Good, Dare, Kind, Grumble, Thanks.
- On a friendship, `fallsTo` names the kind that some who part go on as.

## A joint paper of your own (Radio 0.583.0)

A project shared with a town has three papers of ours. A fourth is a Def and its words, with no code:

<!-- from examples/DthorgaMailExample/Defs/Paper_NoCode.xml -->
```xml
<Phobos.Radio.JointPaperKindDef>
  <defName>DthorgaMailExample_Outline</defName>
  <label>outline</label>                    <!-- what the lists of papers call it -->
  <order>-10</order>                        <!-- before our three, which are 0, 10 and 20 -->
  <writtenAt>0.1</writtenAt>                <!-- once a tenth of the project is done -->
  <words>DthorgaMailExample_OutlineWords</words>
</Phobos.Radio.JointPaperKindDef>
...
      <li>r_title->[project]: what we mean to find out</li>
      <li>r_title->a plan for [project], from [home] and [town]</li>
      <li>r_summary->[plan] [share]</li>
```

- **It is written when a town's notes are read in** and the project has come so far, once a game for each project, and printed like ours. It gives the same small start to research in its field, so **be sparing with kinds**.
- **Say only what is so.** Its facts and questions are listed at the top of `JointPapers.xml`; `[field]`, `[measure]` and `[against]` must ask `hasField==true`, and `[thing]` `hasThing==true`.
- **A worker decides for itself when it is due**, and may tell the words more ([joint research](radio-framework.md#joint-research)).

## A button under somebody else's letters (Framework 0.471.0)

A small Def says under which kinds of letter it stands, and a worker says what it does. This one lets everybody at home hear a letter:

<!-- from examples/DthorgaMailExample/Defs/Button.xml -->
```xml
<Phobos.Framework.Mail.PhobosMailButtonDef>
  <defName>DthorgaMailExample_ReadItOut</defName>
  <label>read it out</label>
  <description>Everybody at home hears it. It cheers them up a little for a day, and once a day is enough.</description>
  <workerClass>DthorgaMailExample.ReadItOut</workerClass>
  <kinds>                                                        <!-- leave the list out for every letter -->
    <li>PhobosRadio_LetterHome</li>
    <li>PhobosRadio_FriendsLetter</li>
  </kinds>
  <order>10</order>
</Phobos.Framework.Mail.PhobosMailButtonDef>
```

<!-- from examples/DthorgaMailExample/Source/ReadItOut.cs -->
```csharp
public class ReadItOut : PhobosMailButton
{
    // Not shown at all where there is nobody to read to.
    public override bool Shown(PhobosMessage message) => message.home is { HasMap: true };

    // Shown, and greyed out with the reason, where it only cannot be done now.
    public override string? Refusal(PhobosMessage message) =>
        message.home!.Map.mapPawns.FreeColonistsSpawned.Any(pawn => pawn.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(ExampleDefOf.DthorgaMailExample_HeardALetter) != null)
            ? "DthorgaMailExample_HeardToday".Translate().Resolve() : null;

    public override void Press(PhobosMessage message) => WorldPost.Everybody(message.home!.Map, ExampleDefOf.DthorgaMailExample_HeardALetter);
}
```

- **The letter's own buttons always come first**, then the added ones by `order`.
- **Show it and say why it cannot be pressed**, rather than hide it, wherever that can change.
- **It is asked when a letter is opened, and now and then while it is.** Read what is at hand; never search the map.
- **What a kind of your own can do** needs no such Def: give its `PhobosMailWorker` its `Actions`.

## A letter the world writes of its own accord (Radio 0.196.0; its tools are open from 0.227.0)

**New words for an old sort need no code**: a `WorldLetterDef` with one of our workers, such as `Phobos.Radio.Services.WorldLetterNews`. Every field is in [the radio's own guide](radio-framework.md).

**A new sort is a Def, its words and a worker.** Here a town has lost a mule, and writes again if you promise to send it home:

<!-- from examples/DthorgaMailExample/Defs/WorldLetter.xml -->
```xml
<Phobos.Radio.WorldLetterDef>
  <defName>DthorgaMailExample_LostMule</defName>
  <label>a lost mule</label>
  <workerClass>DthorgaMailExample.LostMule</workerClass>
  <from>Town</from>
  <weight>1</weight>                                             <!-- the radio's own letters have about 1 to 4 -->
  <everyDays>30</everyDays>
  <kind>PhobosRadio_TownAsks</kind>                              <!-- a kind of your own needs the worker Phobos.Radio.UI.RadioMailWorld -->
  <words>DthorgaMailExample_LostMuleWords</words>
  <facts><li>who</li></facts>                                    <!-- what its worker tells its words -->
  <answerDays>8</answerDays>
  <thenDays>2~4</thenDays>                                       <!-- after an answer, until they write again -->
  <goodwill>3</goodwill>
  <things>
    <li><thingDef>Pemmican</thingDef><countRange>10~20</countRange></li>
  </things>
</Phobos.Radio.WorldLetterDef>
```

<!-- from examples/DthorgaMailExample/Source/LostMule.cs -->
```csharp
public class LostMule : WorldLetterWorker
{
    // Before it is written: tell its words what they may use. False here means that nobody writes it now.
    public override bool Begin(WorldAffair affair)
    {
        Say(affair, "who", WorldPost.NameFor(affair.town!.Faction));
        return true;
    }

    // The first letter waits for an answer. The second, once there is an outcome, does not.
    public override bool Asks(WorldAffair affair) => base.Asks(affair) && affair.outcome.Length == 0;

    // The buttons under it. Each answer is a letter too, and counts when it gets there.
    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        yield return Choice(affair, home, "DthorgaMailExample_SendItHome".Translate().Resolve(), "home", GoodwillText(affair, Def.goodwill));
        yield return Choice(affair, home, "DthorgaMailExample_NotSeen".Translate().Resolve(), "no", "DthorgaMailExample_NotSeenTip".Translate().Resolve());
    }

    // The answer is there. "home" is the word given above.
    public override void Answered(WorldAffair affair, string answer)
    {
        if (answer != "home") return;
        WorldPost.Goodwill(affair.town?.Faction, Def.goodwill);
        Then(affair);   // something comes of it, after the Def's thenDays
    }

    // It has come to that: they write again. Where nothing takes a letter now, this is asked again an hour later.
    public override void Due(WorldAffair affair)
    {
        affair.outcome = "back";
        WorldPost.WriteAgain(affair, "r_thankssubject", "r_thanks");
    }

    // One of its letters is here, and about to be read.
    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (affair.outcome != "back" || affair.thing is not { } thing) return;
        message.thing = WorldPost.Bring(home, thing, affair.count);
        message.note = "DthorgaMailExample_CameWithIt".Translate(WorldPost.Amount(thing, affair.count).Named("THINGS")).Resolve();
    }
}
```

**There is one worker for the whole game.** Keep what is under way in the `WorldAffair`, which is saved, and never in the worker.

| You want | Use |
| --- | --- |
| To tell its words a fact | `Say(affair, "name", value)`, and list the name in the Def's `facts` |
| An answer under the letter | `Choice(affair, home, label, "word", tip)`. It goes as a letter, and `Answered(affair, "word")` is called when it is there |
| Something to come of it later | `Then(affair)`, and override `Due`. With nothing asked any more, the affair is over by itself |
| To write once more | `WorldPost.WriteAgain(affair, "r_mysubject", "r_mytext")`. **Throw nothing where it cannot go**: `Due` is asked again an hour later |
| To give or take goodwill | `WorldPost.Goodwill(faction, by)` |
| Things that come with a letter | In `Came`, `WorldPost.Bring(home, thing, count)`. Put what it gives back in `message.thing`, so the letter can show where it is |
| A line under the letter's text | `message.note` in `Came`, or `WorldPost.Note(affair, text)` later |
| A mood for everybody at a home | `WorldPost.Everybody(map, thought)` |
| To send one now, from code of your own | `WorldPost.Write(def, home)`, with a faction where it must be theirs. Give it a `weight` of 0 if only your code should send it |
| Somebody to write about something that happened | `WorldPost.Happened(def)`. It is written in a day or so, as soon as somebody can, and `Write` only now or never |

### A letter that waits for something to come true (Radio 0.588.0)

**It needs no code.** Name what it waits for, and give it words for the day:

<!-- from examples/DthorgaMailExample/Defs/LongAffair_NoCode.xml -->
```xml
<Phobos.Radio.WorldLetterDef>
  <defName>DthorgaMailExample_YearBet</defName>
  <label>a bet on the colony</label>
  <from>Stranger</from>                                          <!-- a stranger at some town: nobody here has met them -->
  <weight>1</weight>
  <everyDays>90</everyDays>
  <kind>PhobosRadio_StrangerWrites</kind>
  <words>DthorgaMailExample_YearBetWords</words>
  <waitsFor>PhobosRadio_FactYear</waitsFor>                      <!-- 60 days, a year in the game -->
```

- **It begins to wait when nothing more comes of it by itself.** Then it is looked at once a day. **Nothing is drawn for**, and some never come true.
- **What comes of it says which letter it goes back to and the day it came**, and that letter gains a dot. You write neither.
- **At most 24 wait for one home.** One that can't come true any more makes way first; with none of those, a new one doesn't wait.

| `waitsFor` | It is so when |
| --- | --- |
| `PhobosRadio_FactYear` | 60 days have passed |
| `PhobosRadio_FactTownFell` | The town it came from is no more, or others hold it |
| `PhobosRadio_FactLeads` | Whoever wrote leads their people. For letters `from` Met |
| `PhobosRadio_FactVictim` | 15 to 120 days after, a town within 60 tiles of the postmark does well and has as much put by as was paid |

**A fact of your own** is a `Phobos.Radio.WorldFactDef` with a `WorldFactWorker`:

| Override | What it answers |
| --- | --- |
| `Check(affair)` | Is it so? Asked once a day: read what is at hand |
| `CanBe(affair)` | Can it still come true? False ends the wait, and says so under the letter |
| `Make(affair)` | For the dev action **Mail: what waits comes true now**: set what your letter needs to know |

**When it happens, say so**: `LongAffairs.Look(fact)` looks at once, not at the day's end. A letter's own worker may refuse to wait (`MayWait`), stop waiting (`StillWaits`) or write something else (`ComesTrue`).

**Also open**:

- What a town can be asked: `TownPrices.Learn`, `TownLeads.Make`.
- What may come to a home: `ComesHere`.
- Posting to the inbox in our form: `RadioMail.Letter`, `Picture`, `Book`, `Parcel`, `HomeLetter`.
- **Our own workers for kinds of mail are not sealed**: yours can begin from one of them and change a part.

## A notice on the towns' boards (Radio 0.590.0)

**It needs no code.** Choose a part of the board, a worker, and what it may be about:

<!-- from examples/DthorgaMailExample/Defs/Notice_NoCode.xml -->
```xml
<Phobos.Radio.BoardNoticeDef>
  <defName>DthorgaMailExample_NoticeHardTimes</defName>
  <label>boots for food</label>
  <section>PhobosRadio_SectionWanted</section>
  <workerClass>Phobos.Radio.Services.BoardOwnNews</workerClass>     <!-- only where one of the topics is so -->
  <words>DthorgaMailExample_NoticeHardTimesWords</words>
  <topics><li>hard</li></topics>                                    <!-- the town has had a bad season -->
  <keepDays>15</keepDays>                                           <!-- how old it may grow; 10 days if you leave it out -->
</Phobos.Radio.BoardNoticeDef>
```

| Worker | Who has one up | What its words can use, beside `[town]`, `[faction]` and `[season]` |
| --- | --- | --- |
| `BoardOwnNews` | Every town of which one of the `topics` is so | By topic, in the table below |
| `BoardSmallNotice` | One town in four, eight days at a time. The town and the day choose the topic | Nothing: **it must claim nothing** |
| `BoardNextTown` | The nearest town with a board, about one that has none here. `events` says of what | `[other]`, `[count]` |
| `BoardWordOfTown` | A town within 40 tiles of one that did well or badly. A far one still tells last quadrum's news | `[other]` |
| `BoardCampNear` | A town with armed enemies camped within 15 tiles | `[who]`, `[distance]`, `[way]` |

| Topic of `BoardOwnNews` | It is so when | Its facts |
| --- | --- | --- |
| `boom`, `hard` | The town did well, or badly, last quadrum | None |
| `spare`, `short` | It has goods nobody has a deal for, or lacks some that no deal brings | `[goods]`, `[weight]`; `price` can be asked for: low, usual, high |
| `goodfields`, `poorfields`, `frost` | Its fields do well or badly; frost took a twentieth or more | `[share]`, for frost |
| `struck`, `burst`, `besieged` | It was hit from the air; by a nuclear weapon; its supplies are cut | None |
| `owner` | Others hold it now | `[holder]` |
| `lost`, `guests`, `away` | It lost people; people of another town live there; people of its own have left | `[count]`; `[other]`, for guests |
| `robbed` | Loads of its were robbed this quadrum | `[silver]` |
| `works` | A hall of its opened, grew or closed | `[story]` |

- **A line may use a fact only under a topic that has it.** The game's grammar gives up on any other, and the notice is empty.
- **A topic of your own is so of no town**, so `BoardOwnNews` never puts it up. Something else that can be so needs a `BoardNoticeWorker` with `Notices(reading)`: return what hangs now, with its day. It is asked once a game hour while the tab is open, and once an issue of the paper. **Read; change nothing.**
- **A town's everyday letters use the same topics**, through `WorldLetterTrueNews`. A topic there that isn't in the table is small talk.

## How somebody writes: manners (open to code from Radio 0.227.0)

How our people write home is a `LetterMannerDef`, and how a town's researcher writes a `JointMannerDef`. **More manners need only XML** ([the radio's own guide](radio-framework.md)). Where XML cannot say whom a manner fits, or what its lines should know, make a class of your own from either:

```csharp
public class SailorsManner : LetterMannerDef
{
    // How likely it is for this writer. 0 is never.
    public override float WeightFor(Pawn writer) => MyMod.HasBeenToSea(writer) ? 3f : 0f;

    // What its own lines may use and ask, beside what every letter is told. What a letter knows already stays as it is.
    public override void Tell(Pawn writer, Pawn? reader, LetterTold told)
    {
        told.Fact("ship", MyMod.ShipOf(writer));          // [ship] in a line
        told.Asked("captain", MyMod.IsCaptain(writer));   // (captain==true) before one
    }
}
```

In XML it is then `<MyMod.SailorsManner>` in place of `<Phobos.Radio.LetterMannerDef>`. For a researcher they are `CommonalityFor(Settlement town)` and `Tell(JointPartner partner, LetterTold told)`.

## When something goes wrong

**A worker that throws is named once in the log**, with its Def and its mod, and that Def rests until a save is loaded again. Everything else goes on. What it would have answered is taken as no:

| What fails | What the player sees |
| --- | --- |
| A kind of correspondence | Nobody of that kind writes. What they had stays |
| A button | It is not there |
| A letter of the world's | It is not written, or its buttons are gone |
| A kind of mail somebody sends | It cannot be sent: **Nobody here can make sense of this kind of mail at present.** |
| A manner | Its own lines are left out, or somebody writes in another manner |

**A slow worker is named too**, in dev mode: one that takes 5 ms or more, three times. It is not stopped.

- **To see it happen**, use the dev action **Mail: make one kind fail...**.
- **The same shelter for calls of your own**: `OthersCode.Ask(def, () => ..., otherwise)` and `OthersCode.Run(def, () => ...)`, in `Phobos.Framework`. Where you give back a list, make it whole inside the call.

## What stays closed

Some of our code is for one letter of ours alone. It would break for you with every change we make, so it is not offered:

- **The inner steps of friends by letter** (who writes when, how a letter is made, love and its limits, which hold for every kind). A kind of your own changes the figures in XML and the people in `Partners`.
- **The last steps of some answers**: what a town's prices, news, leads and week of HF do when they arrive, work run again and lessons in joint research, and the empty message that comes back to say how long the way is.

**Do you need one of them?** Say so in an issue, with what you want to make.

## Tapes (Framework 0.466.0)

Tapes are D'thorga Signals and Society's, with the recording and the playing. **Gotcha:** they keep the namespace `Phobos.Framework.Tapes` from when the Framework carried them (until its 0.953.0), but your
mod needs Signals and Society, and its C# refers to `PhobosRadio.dll`. **A tape is a `Book`**, so the game's bookcases and haulers take it, and nobody picks one up to read.

**Something of yours that plays or records tapes** needs one comp, and no code:

```xml
<li Class="Phobos.Framework.Tapes.CompProperties_PhobosTapePlayer">
  <records>true</records>  <!-- both start as true -->
  <plays>true</plays>
</li>
```

- It must have its power on, if it takes any, and not be broken down.
- **Give it an interaction cell**: the Radio Framework sends colonists to it and seats them as at a station.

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

- **An action or menu line that throws** is named once in the log and left out until the game is started again. The rest of the window goes on.
- **The voice of somebody who has died** (`tape.SpeakerDied`) is never played by itself unless your worker's `PlaysByItself` says otherwise. Leave it so.

### A shelf for hundreds of books

Give your `ThingDef`, made from the game's `BookcaseBase`, the class `Phobos.Framework.Tapes.Building_PhobosTapeShelf`, and set `drawerType` to `MapMeshOnly`. `maxItemsInCell` is how many places a
cell has. D'thorga Radio Framework's `TapeHardware.xml` is a whole example.

- **It costs nothing while it stands, however full**: it is left out of the game's repeated check of whether each thing in a bookcase should be hauled away.
- **So haulers only bring.** Things leave by the tapes window, `ITab_PhobosTapeShelf` (put it in `inspectorTabs` in place of the game's) or a job of yours.
- **A keeper of books that is no tape shelf** fills the Framework's `IPhobosBookKeeper` (`Phobos.Framework.Items`): the filing job `Phobos_FileBook` then brings a book to it, as it does to the shelf.
- **Gotcha:** `BookcaseBase` takes the whole category of books. Write `<categories Inherit="False" />` in both filters to take only your own.
- **Pictures by fullness**: the extension `PhobosTapeShelfExtension` names them without their step (`Shelf` for `Shelf1_south` and `Shelf1_east`), and how many steps there are. Only the empty one
  needs a picture from behind. Leave it out, and the Def's own picture serves.

### A thing that holds books, as a folder or a wallet does

The manila folder for research papers and the tape wallet share one base, `PhobosBookHolder<T>` in `Phobos.Framework.Items`.

- Give it how many it holds, its saved names and what it is called.
- Gathering, taking out, naming, and fetching by haulers come with it, through `BookHolders`.
- **Saved names are yours to choose and to keep** (`SavedHeld`, `SavedWanted`, `SavedName`).

## What counts as a screen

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

- **`rowsVersion` is a number you change whenever the rows do.** With the same number the rows are not looked at again.
- **Say how many are hidden** with `bar.Hidden`, or leave it to the bar: it shows the count and a button to show all.
- **The player's choice is saved with the game**, under the list's name.
- **`ListTicks<TKey>`** keeps tick boxes for many rows at once: one, a range to a second with Shift, all shown, and only those still shown.

## What may change

Nothing is released yet. A list's name, its row type and the public members of each row are meant to stay, and a row may gain members, never lose them. Say so in
an issue if you rely on one, and it is kept in mind. More in [stability](stability.md).
