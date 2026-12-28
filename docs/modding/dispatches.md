# Dispatches for modders

**How to add to what other factions send when they are asked**: a load of goods in XML, and in C# your own things that can be stuck,
work that a visitor does, or a way to get there. It is part of D'thorga Framework (also spelt dthorga). Players start at
[the player guide](../player-guide/help-from-other-factions.md); the design and its reasons are in
[the record](../development/archive/faction-dispatches.md).

## Read this first (gotchas)

- **Dispatches are in the Framework's world part**, `PhobosFramework.World.dll` in its `Mods/World` folder, which loads only while
  Vehicle Framework, D'thorga Signals and Society or D'thorga Industry is active. C# of yours refers to that file as well as
  `PhobosFramework.dll`, and your Defs are read only then: put them in a folder of your own that loads with one of those mods.
- **A new kind of load needs no code**, only a `PhobosDispatchDef`.
- **Neither end has to be the player.** A `DispatchOrder` between two other factions is an order with a start, an end and two times.
- **Nothing is worked out until a call opens or somebody arrives.** Keep it so in your own classes: `Find()` and `Wanted` should read, never search
  a map again and again.
- **Classes of yours that are saved** (tasks, targets) need a constructor with nothing in it, and keep their names once a save can hold them.

## A kind of dispatch

**A dispatch is one faction sending goods, or somebody who works, to a place.** A `PhobosDispatchDef` is a kind of dispatch:

- It shows on every comms console's call to a faction that is not hostile, and on a radio call with D'thorga Radio Framework.
- Where it does not apply, it is refused with its reason.

From `mods/PhobosFramework/Mods/World/Common/Defs/Phobos/Dispatches.xml`, trimmed to one choice:

```xml
<Phobos.Framework.Dispatches.PhobosDispatchDef>
  <defName>PhobosDispatch_SupplyDrop</defName>
  <label>supply drop</label>
  <alliesOnly>true</alliesOnly>
  <minTechLevel>Industrial</minTechLevel>
  <goodwill>15</goodwill>              <!-- what asking costs -->
  <cooldownTicks>60000</cooldownTicks> <!-- before the same faction may be asked again -->
  <delayTicks>5000~10000</delayTicks>  <!-- how long it takes to come -->
  <optionText>Request a supply drop ({GOODWILL} goodwill)</optionText>
  <askText>{FACTION} can send about {VALUE} silver's worth of supplies by air within a few hours. What do you need?</askText>
  <sentText>{FACTION} will send the supplies within a few hours.</sentText>
  <letterLabel>Supply drop</letterLabel>
  <letterText>{FACTION} is sending the {WHAT} you asked for.</letterText>
  <choices>
    <li>
      <key>Materials</key>             <!-- saved, never shown: do not change it -->
      <label>materials (steel and components)</label>
      <valueSilver>800</valueSilver>   <!-- shared out among the goods by their shares -->
      <goods>
        <li><thing>Steel</thing><share>0.5</share></li>
        <li><thing>ComponentIndustrial</thing><share>0.5</share></li>
      </goods>
    </li>
  </choices>
</Phobos.Framework.Dispatches.PhobosDispatchDef>
```

### From C#

| Use | What it does |
| --- | --- |
| `workerClass` on the Def | A `DispatchWorker` of yours that works out what to offer. Its `Page(ask)` gives the text, the refusal and the offers, or null to say nothing |
| `DispatchWorker.Misheard(offer)` | What somebody on a bad line takes down instead. By default one thing on the list is lost or halved; `What(key, goods)` says it in words |
| `DispatchTalk` | Lays the pages out in the game's negotiation window. Override `Price`, `Lines` or `Ask` for a way of asking of your own |
| `DispatchOffers.For(ask)` | Every kind's page for a call, as plain data, to show in a window of your own |
| `GameComponent_PhobosDispatches.Current.Ask(offer, goodwill, favour)` | Takes an offer up: pays, and it is on its way. `goodwill` is your own price, or leave it out; `favour` is what something else paid besides, given back through `FactionThanks.GiveBack` if they never find the place |
| `GameComponent_PhobosDispatches.Current.Add(order)` | Sends a `DispatchOrder` as it is, nothing asked or paid. **Neither its sender nor its receiver need be the player** |
| `PhobosCourierDef` with a `DispatchCourier` worker | A way to bring goods, for every kind of dispatch: `order` (the lowest goes first), `ground`, `space`, and `road` for a convoy with no map, whose `DispatchPlace` has a `Road` and no `Map`. `Refusal` says why not now, an empty text for a reason not worth saying |
| `DispatchTarget` | Where it goes, found as it arrives. `DispatchTarget_Colony` follows a gravship, and `DispatchTarget_Thing` any thing that can be referred to in a save; a class of yours can follow anything. It is saved with the order |
| `DispatchAim.Register(at, hint)` | A marker of yours that goods should come down by, and how the player is told of it |

### More a Def can say

| Field | What it does |
| --- | --- |
| `silverPerGoodwill`, `mostGoodwill`, `allyShare` | The price goes by what is sent: a point for so much silver's worth, between `goodwill` and `mostGoodwill`, and an ally pays this share. For a worker that calls `def.Price(goods, sender, receiver)` |
| `ticksPerTile` | The time goes by the distance: an hour to set out and so many ticks a world tile, kept within `delayTicks`. Another layer of the world takes the longest |
| `refundIfGone` | The share of the goodwill that returns when what it was for no longer exists |
| `setting` | The name of a `PatchFlags` flag that switches the kind off, read each time a call opens |

## Something of yours that can be stuck

It joins the offer of help with one Def and one class:

```xml
<Phobos.Framework.Dispatches.PhobosTroubleSourceDef>
  <defName>MyMod_StrandedWalkers</defName>
  <label>stranded walkers</label>
  <workerClass>MyMod.TroubleSource_Walkers</workerClass>
</Phobos.Framework.Dispatches.PhobosTroubleSourceDef>
```

The class is a `DispatchTroubleSource`:

- `Find()` gives a `DispatchTrouble` for each of the player's things that cannot go on: the thing, its name, what is wrong in whole
  sentences, the goods that would mend it, and what nobody can bring.
- `DispatchTroubles.Lacking(map, needs)` takes off what the player has there.
- **With no goods and no work there is no offer.**
- It is asked only as a call opens, so it keeps nothing.
- The price, the journey and the letters are the rescue's own.

## Somebody who comes and works

The same for every kind of dispatch:

| From C# or XML | What it does |
| --- | --- |
| `DispatchTask` | One piece of work at a thing: `Label`, `WorkTicks`, `Wanted` (whether it still needs doing) and `Do(visit)`. It is saved, so a class of yours needs a constructor with nothing in it. `visit.Use(def, count)` takes what it needs from what was brought |
| `DispatchTrouble.Tasks`, `WorkGoods`, `OnlyWork` | What a mechanic could do for a thing of yours, in order; what they bring for it; and what goods alone would not mend, said where nobody can come |
| `DispatchOffer.Visit` | For an offer of your own worker: the tasks, the visitor's part of the price, and whether they land among enemies. `def.VisitorPrice(sender, receiver, danger)` is the price |
| `visitorGoodwill`, `dangerGoodwill`, `lostRideGoodwill`, `visitorSetting` on a `PhobosDispatchDef` | What a visitor costs, what landing among enemies adds, what their lost ride costs, and the flag that switches them off |
| `PhobosCarrierDef` with a `DispatchCarrier` worker | A way for people to come and go, as a courier is for goods: `Arrive`, `Board`, `Leave`, and `Fetch` for somebody whose own ride is gone. With `road` it goes to a convoy with no map: `Arrive` calls `visit.OutOnRoad(convoy)`, and `Stands` says whether the work can go on |
| `PlaceDanger.To(faction, place)` | The nearest enemy of a faction that could reach a spot, or null. For any use |
| `GravshipLaunchNotes.Register(heading, names)` | A paragraph of yours in the window before a gravship launches, when you have something to name |

A task of your own, whole:

```csharp
public sealed class Task_ChargeWalker : DispatchTask
{
    public Task_ChargeWalker() { }                          // a save needs it
    public Task_ChargeWalker(Thing walker) => thing = walker;

    public override string Label => "MyMod_TaskCharge".Translate();
    public override int WorkTicks => 2500;
    public override bool Wanted => base.Wanted && thing.TryGetComp<CompWalker>()?.Flat == true;

    public override bool Do(DispatchVisit visit)
    {
        if (!visit.Use(ThingDefOf.ComponentIndustrial, 1)) return false;   // false: tried, and said so in the letter
        thing.TryGetComp<CompWalker>()!.Charge();
        return true;
    }
}
```

Give it in `Tasks` of your `DispatchTrouble`, with the component in `WorkGoods`. How the visitor comes, walks, works, is shot at and leaves is not
yours to write.

## Dangers on the way

**Anything that flies across the world map can ask whether it gets through**, and every kind of dispatch does: a kind of yours needs
nothing for it. It happens only where the player has turned it on. The types are in `Phobos.Framework.Skies`.

| Use | What it does |
| --- | --- |
| `flightMetres`, `flightSquareMetres` on a `PhobosDispatchDef` | How high it flies (1,000) and how large a radar sees it (10 m², a helicopter). Low or small is hit less |
| `PhobosSkySiteDef` | **A kind of air defence, with no code**: `missileTiles`, `radarTiles`, `hitChance`, the tech levels, and either `townSizes` with `townChance`, or `townsForOne` for stations on their own. `radarMegahertz` (9,400) says which aircraft can jam its radar. `warnsTiles` helps its side's missiles |
| `PhobosSkyDangerDef` with a `SkyDanger` worker | A danger of your own (a storm, a blockade, a dragon): `Along(way)` gives a `SkyThreat` for each that the way passes, with its chance. `way.TilesFrom(tile, out share)` is how near it passes |
| `Skies.Along(way, share)`, `Skies.Chance`, `Skies.Fly`, `Skies.Round` | For a flight of yours: what threatens it, the chance, flying it once, and the safest way round |
| `SkyThreat.Fires` | What is seen of a danger of yours when it is what brought a flight down |
| `SkySight.Register(sum)` | A radar sum of your own, asked besides the simple one for the player's aircraft near a site |
| `CrashSites.Make(new CrashNews(faction, tile, people, goods))` | Puts a crash site on the world map, with people to save and goods to find, or gives null over open sea. `ShotBy` is who may send people after them. **You tell the player of it** |
| `StoryMercy.Share()` and `StoryMercy.Note()` (`Phobos.Framework.Incidents`) | The chosen storyteller's say, by the gaps they leave between large threats, their own Def and the difficulty; some leave no peace at all. A storyteller of yours needs nothing for it. Multiply any chance of trouble that is not an incident by the first; tell the second when it came to the player |

A missile of your own at cities, whole:

```xml
<Phobos.Framework.Skies.PhobosSkySiteDef>
  <defName>MyMod_HeavyMissiles</defName>
  <label>heavy missiles</label>
  <description>A spacer city's batteries.</description>
  <minTechLevel>Spacer</minTechLevel>
  <missileTiles>7</missileTiles>   <!-- about 210 km -->
  <radarTiles>12</radarTiles>
  <hitChance>0.5</hitChance>       <!-- straight over it, warned by a radar station -->
  <townSizes><li>City</li></townSizes>
  <townChance>0.25</townChance>
</Phobos.Framework.Skies.PhobosSkySiteDef>
```

## What you can rely on

- **An order that finds no place, or no courier, waits two days** and then gives up: the goodwill returns and a letter says so.
- **Save-safe:** an order whose Def, faction or target class is gone is dropped when the save loads.
- The sums are in `Phobos.Framework.Rules.DispatchRule` and do not touch the game.
