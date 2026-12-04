# Mail and data for modders

How another mod adds to the radio station's mail and its lists. It covers D'thorga Radio Framework and the parts of D'thorga Framework it stands on (also spelt
dthorga). Players start at [the player guide](../player-guide/radio.md#the-inbox-from-01840); the designs and their reasons are in
[radio mail](../development/radio-mail.md) and [care, friends and frenemies by mail](../development/radio-care-mail.md). **Not yet tested in game.**

## Read this first (gotchas)

- **This guide grows with the mail.** Today it covers the lists and folders. Kinds of correspondence, buttons on letters, tapes and screens come as they are built,
  each with an example a test loads.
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
