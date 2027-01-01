# Mistakes we've made, and how to avoid them

Real faults from the D'thorga mods (also spelt dthorga), written up so your mod can skip them. Each one says what you see, why it
happens and how to fix it. The game's behaviour described here was read from the code of RimWorld 1.7, by Ludeon Studios; the faults and fixes are ours.
Most came from one bug hunt, on 14 Dec 2026 ([its record](../development/archive/bug-hunt-2026-12-14.md)), and a fault-read of the code on 16 Dec 2026
([its record](../development/archive/fault-read-2026-12-16.md)). The fault-read's cases were found by reading the code, not seen in play, and were
still waiting to be fixed when written up here.

## At a glance

| What you see | The cause | The fix |
| --- | --- | --- |
| Red "Could not resolve cross-reference" errors at start-up, only when another mod is missing | Your XML names that mod's Defs | `MayRequire` on the line, or move the line into that mod |
| The wrong text, with blank placeholders, in a letter or message | Two language entries with the same key | One key, one text; prefix every key with your mod's name |
| After a load, a thing on the world map sits in the middle of the screen and follows the camera | Its place was worked out during `PostLoadInit` from another object's `DrawPos`, which is still (0, 0, 0) then | Read other objects at the first tick; while loading, use the tile's centre |
| Something that was under way when the game was saved has ended by the time it has loaded | A check hung on a method that also runs while a save loads, when nothing stands on the map | Leave the check out until `Current.ProgramState` is `Playing` |
| Your machine takes an implant out of somebody, and what it held is gone or belongs to a stranger | A new item was made from `spawnThingOnRemoved`, and only the old one held anything | Ask the implant's own mod to take it out |
| "Game over" a few seconds after a load, with the whole colony alive | A pawn changed faction while the save loaded, and the game counted colonists before any stood on a map | Change no pawn's faction until `Current.ProgramState` is `Playing` |
| Something works until a save is loaded, then quietly forgets | A field with no `Scribe` line | Add the `Scribe` line in `ExposeData` |
| "Collection was modified; enumeration operation may not execute" | A list changed while `foreach` went through it | Loop by index, or loop over a copy |
| "Inspect string for ... contains empty lines" | One `AppendLine` too many | `Append`, like the lines beside it |
| Items lost when a building is taken down | The building held them as data, not as things | Give them back in `PostDestroy` |
| Something that should end never does, at the very end of a process | A filter hides the final state | Check what your filter leaves out |
| A thing that should do nothing does its work every tick | -1 for "never" was used as a number of ticks, and everything divides by -1 | Skip it when the answer is "never", before you divide |
| "In place of: none.", or "none" where a line should not be there at all | `ToCommaList` gives the word "none" for an empty list | `emptyIfNone: true`, or test the list itself |
| Words in a window run into each other, or a heading loses its first line | Labels drawn without measuring them | Measure, then move, cut or wrap what doesn't fit |
| A window meant to open on the main menu at start-up never does, with no error | It was opened before the game made the main menu | Wait for the main menu to settle, then open it |
| A vehicle sent off the map waits for ever, or vanishes where it stands | It was sent to a cell on the very edge, which a vehicle's body can't reach | Keep the cell a vehicle's padding inside the edge, and try other ways out |
| Shapes from the far side of the world show through the sea | Triangles drawn to face both ways | Wind each triangle one way, as the game's own tiles are |
| A friendly town shoots at an aircraft just after it takes off from that town | "Close" was a distance, with no direction | Count as coming in only what gets nearer, and let a place know what just left it |
| "System.String is not a Def" at start-up, and Defs that are null in play | `[DefOf]` sits on the wrong class | Put the attribute on the class of Defs, with nothing between |
| "Key binding conflict" in the log | Your default key is one the game's own tabs use | Check `MainButtonDef` hot keys as well as the key bindings |
| A spread-out job costs its whole time budget every tick | Its cache is thrown away by any change anywhere | Throw away only what the change touches; cap the budget per second |
| An old game's data, or its whole world, after loading another save | A `static` cache never reset per game | Reset it when the game changes, or keep a weak reference |
| Hundreds of megabytes of graphics memory for one vehicle | Small overlays drawn on the vehicle's whole canvas | Cut each to what it shows, and place it by offsets |
| A steady cost that grows with the world or the colony | A lookup done again on every call of a hot path | Test the cheap thing first, and keep what you looked up |
| A cost every frame while a letter stands or a window is open | Work in a letter's "still open" test, or in drawing | Keep those tests cheap; build text once |
| A raid named for the wrong town, or a plan used up by a raid that never came | A look ahead at a raid left something behind | Change saved state only once the raid really runs |
| Sapper or breach raids fight as plain assaults | A raid's lord rebuilt with the job's default arguments | Copy the old lord's settings, or leave it alone |
| An error when putting designations back, then a room that never opens | Thing designations saved as cell designations | Save and restore only cell designations as cells |
| Game over while colonists are safe in your own room or vault | The game counts only the places it knows | Postfix the game-over check |
| People or things stuck after a setting is turned off | The way out sits behind the same switch as the way in | Always offer the way out |
| A stopped generator still heats its room | The game's powered heat pusher asks only whether power is on | A heat pusher that also asks your output |
| The power button shows the wrong state, and the player's choice is ignored | Only half of `CompFlickable`'s switch was set | Set both halves |
| A vehicle's gun is fitted, loaded and manned, and never fires | Vehicle Framework gives the player's guns automatic aim switched off, and it checks sight along the ground even for a vehicle in the air | Switch it on as the gun is fitted; for a flying vehicle, answer the sight check yourself |
| Something a vehicle does only while parked happens in mid-air, and stays there | An aircraft flying over the map is spawned and its pather is not moving, so it reads as parked | Ask whether it is in the air too, and take up what no longer lies beneath it |
| Death a few minutes after "stops short of death" | A hediff capped just below lethal, with the need left empty | Cap with real time to spare |
| Every build takes as long as the first, and replaces every DLL though nothing changed | `DebugType` set to `none` in `Directory.Build.targets`, too late for the build tools to heed | Set it in `Directory.Build.props` or in the project |
| Something runs ten times faster than its description says | A speed-up written into both the rate and the work it is divided by | Put the speed-up in one place, and work out the result by hand |
| A tool that reads saves finds a caravan's vehicles or people missing, or takes parked ones for a caravan | A caravan's pawns are saved with the world's pawns, not inside the caravan | Look in `worldPawns`, and read what happened, not where a switch stands |
| Animals starve beside the food they eat | Food sorted without each eater's diet | Match the food's type to the eater's |
| Eggs that should never rot do | Rot written directly, skipping the game's checks | Ask `CompRottable.Active`, and use the thing's own temperature |
| The real step has your effect, the estimate doesn't | One overload patched; the game calls another | Find every overload's callers first |
| A record written only if someone was looking | Saved state written from inspect text or a button | Write it from the simulation step |
| A thing made for a trader never gets its starting state | State set only in `PostSpawnSetup` | Set it in `PostPostMake` too |
| A world-map feature that can never happen | Vehicle Framework never routes onto that ground | Check the pather's costs as patched |
| A "within X km" check that never passes | The limit is finer than the distance between world tiles | Measure from a tile's edge, or allow a tile's width |
| A message "sent" but never heard | Choosing and delivering use different rules | One rule for both |
| Pawns walk through towers; walls go up under them | Art bigger than the footprint | Give the drawn parts real cells |
| Your code acts on another mod's maps after it renames a type | "Type not found" read as "not that mod's" | With the mod active, fall back to the safe side |
| A caravan at another mod's trader gets the trader's own buttons and none of yours | Not a fault: a case nobody foresaw, as buttons that ask "is a town here?" | Ask "is a trader of another faction here?" |
| A building turns, but a fan, gauge or light drawn on it stays put | Pieces placed by an offset measured facing north | Turn each offset, and the piece, by the building's facing |
| "SaveableFromNode exception ... Constructor on type ThingOwner not found" at every load, and a container that comes back empty | Extra arguments on `Scribe_Deep.Look` that match no constructor | Give only the holder |
| "Exception registering Verse.Pawn ... same key has already been added" at a load, then two of one animal or person | A world pawn held in a container of yours that saves its contents in full | Save such pawns by reference, as the game's trader stock does |
| A null reference just as a gravship lifts off, or after a colony's map is given up; marks on the world map vanish for a few seconds | A list kept for some ticks holds a building that has left its map since | Keep the map's number with the answer, and compare it as you hand it out; tell other maps' lists in `MapRemoved` |
| "Index was out of range" from `WorldGrid`, or "Attempted to access a tile with ID -1", once somebody goes into a cave, a pit or a facility | A pocket map has no tile on the world | Ask `map.Tile.Valid` before you ask the world anything |
| A job done with less than it costs | A check that set the refusal's words and did not return | Return `null` when there is not enough |
| "Exception printing ... at MapDrawer.MapMeshDirty" once, as a save loads | Work started from drawing asked for a redraw while the map was still being drawn | Note the redraw, and ask for it at the next frame |
| A building put over your pipes leaves them under it; two of your pipe pieces end up on one cell | The game's wipe rule knows only its own conduits and its replace tags | Tell the game what your building takes up, and give same-kind pieces a replace tag |
| An order given while a colonist was busy is forgotten after a load: they go, and do nothing | What the job is for was held in its driver, and the game saves a queued job without one | Save it yourself, by the job's `loadID`, and hand it back after the load |
| A letter's "Yes" still works after what it asks about is gone, and then nothing happens | The answer never looks again at what it asks about | Grey the answer with the reason, and refuse in the service as well |
| Something saved inside your object is `null` for a moment during a load, in a save from before you added it | The game reads a missing node as `null`, and your fallback runs only after the load | Make the fallback while loading, right after the `Scribe_Deep` line |
| Your change to another mod's figure stops working after that mod updates, with no error | Its own new patch on the same method runs after yours and writes the result afresh | Give your postfix `[HarmonyPriority(Priority.Last)]`, or order it with `[HarmonyAfter]` |
| A feature never happens for anyone, with no error and a clean log | A question that always has an answer was compared with `null` | Ask the yes-or-no question by its own name |
| A detector reads far too much wherever it stands, though the same spot read low before you built it | It counts itself among what it measures | Leave the thing itself out, or mark it silent |
| A rule holds for the game's own turrets, and never for another mod's guns | It asks for a class of the game's that the other mod didn't build on | Look at the class before writing the rule, and test what the thing does |
| A vehicle carried inside another is drawn as a bare body, and the people in it freeze | Overlays laid at spawn, and needs run by whoever ticks the pawn: held, it has neither | Lay the pictures for the carry, and tick and list the people from the holder |
| A building that should turn into another thing is simply gone | It was destroyed before the new thing was placed, and placing it failed | Take it off the map first, keep it, and put it back if placing fails; try again later |
| A thing costs two engines, or steel on top of steel, with another mod active | Both mods write its cost at start-up, and the second adds to the first | Copy the XML cost in `ResolveReferences`, check again once all start-up code has run |
| Pressing 1, 2 or 3 in your window changes the game's speed instead of doing what your window says | The game's speed buttons use those keys before any window is drawn | Don't give the number keys a job in a window; use the arrows, Enter or a key binding of your own |
| A copy of another mod's job, under a work type of yours, never gives anyone work | The other mod's work giver checks the name of its own Def | Ask the other mod's Def for the work, instead of using its class again |
| Each of several alike buildings ends up holding a different item, seemingly at random | Its "fuel" filter allows several items, and haulers bring whichever they reach first | Let the player choose what each building takes, and show what each holds |
| Now and then, a null reference while a town's stock is made | Your own crate Def has a trade tag, so a trader stocks it empty | Tag the buildings, never the crate |
| One broken item in one town stops your whole daily round | Your loop reads other mods' things with nothing round each one | Guard each one: log it once, leave it out, go on |
| The same trade caravan arrives again and again, a tick apart | A patch of yours threw after the caravan came, so the game thinks it never did | Let no error out of a patch on an incident |
| A vehicle spawned in place of a building lies one cell off it, but only facing south or west | An even-sized vehicle covers other cells than a building of the same size | Ask the vehicle for its cells before you spawn it |
| A building's own picture never shows, with no error | Something else you print for it lies on a higher layer | Print one or the other |
| Goods on the ground vanish where your code puts a building | `GenSpawn.Spawn` destroys what lies there unless told otherwise | Pass `WipeMode.VanishOrMoveAside` |
| A Def that inherits from another ignores the figures in its own extension | The parent's extension is kept beside it, and is read first | `<modExtensions Inherit="False">` |
| "Could not resolve symbol" for one kind of thing only, and an alert that stops working | One text, filled by several callers that each name different placeholders | Fill it in one place that names them all |
| A vehicle upgrade that adds a gun shows as fitted, with no gun and no button for one | The vehicle's Def has no turret comp for Vehicle Framework to hold it in | Give every vehicle whose upgrades can add a gun an empty `Vehicles.CompProperties_VehicleTurrets` |
| A vehicle taken apart destroys what your comp held, though the comp sets things down "when deconstructed" | Vehicle Framework tells a vehicle's comps it vanished, whatever mode was asked for | Keep the mode in a prefix on `VehiclePawn.Destroy`, and read it from there |
| The last bomb, shell or item of a set appears in the wrong place | Where it sat was looked up after it was taken out, and an empty place is no longer listed | Read the place first, then take the thing |
| People in a carried vehicle get hungry, tired or bleed twice as fast | Two comps on one carrier each tick everyone it holds | Let only the first to ask in a tick do the work |
| An aircraft sent to a place that has since gone disappears, with everyone aboard | Vehicle Framework's arrival ends the flight first and looks for the place second | Check the place yourself before calling the arrival |
| A thing later in a list is never reached, only when a certain other one comes first | `break` where `continue` was meant | Ask of each early exit: is this over for the whole loop, or for this one? |
| Three haulers each bring everything a job needs, and most of it is carried back | Each job counts what is missing, not what is already on its way | Take off what other pawns' jobs are bringing |
| A machine that stopped still shows last hour's output, and draws working power | The round skips a stopped machine, so nothing resets it | Give every machine a turn, if only to be told it stood still |
| Things your comp held are gone with its parent, with nothing in the log | The game neither drops nor destroys what a comp holds | Say in the comp what becomes of its load, for every way its parent can end |
| A thing set down in a far corner, or on another map's cell, or lost for want of room that was plainly there | A search centred on the `Position` of a thing that is held or off the map | Take the centre from something that stands there, and read it before it leaves |
| Goods left behind on the ground when a gravship lifts off | Your `PostDeSpawn` put them down for a thing that was only being lifted | Ask `BeingTransportedOnGravship` before putting anything down |
| A research project's tooltip says what was true an hour ago, or in another game | You changed the Def's description; the game keeps the tip it first built | Empty the game's kept tip when you change the words |
| One thing has two different figures: a vehicle weighs 6 tonnes, and its wreck 78 | A method was called with `null` where it asks for what decides the answer | Give the method only the Def, and let it look the rest up |
| Another mod's upgrade says "10% faster" and makes the thing 27% faster, only with your mod | You changed the base figure, and the upgrade still adds its flat amount from the old one | Scale what upgrades add by the same share as the base |
| People run from a fire and stop in a fridge right beside it | You asked how cold the cell is, and another mod answered for the inside of the box standing there | For the air somebody stands in, ask `GenTemperature.TryGetTemperatureForCell` |
| A condition never leaves older people, long after what caused it has healed | Its score adds something that never goes away, such as age, and nothing asks whether the cause is still there | Ask whether the cause is there first; let the score say only how bad it is |
| An artificial eye gets a cataract, or an artificial heart a tumour | Your code picked the body part by its kind, and never asked whether it is still flesh | Skip a part where `PartOrAnyAncestorHasDirectlyAddedParts` is true |
| "Exception ticking world pawn", about a pack animal that carries a building of yours in its crate | A packed building's comps go on ticking, with no map under them | `if (!parent.Spawned) return;` first in every tick that looks at the map |
| "Tried to get relation between faction ... and itself", though you only ask about towns | The colony's own home is a `Settlement` too, with the player's faction | Ask for `Faction: { IsPlayer: false }` |
| The one line you are waiting for never comes, though the code runs | A sample keeps the first ten of a kind, and yours is one in hundreds | Never pick one thing out of a sampled set; give it a line of its own |
| A check or a tool reports nothing wrong after files were moved | The lists that name those files by path still point at the old folders | Hold every such path to a file on disk with a test |
| Holes in the bright parts of a picture, or a hair of white round its edge | It was cut from a white background by how bright each pixel is | Cut where the dark outline ends, and take the white out of the outline's fade |

## Red errors when another mod is missing

**What you see.** At start-up, one red error for each name, such as "Could not resolve cross-reference to Verse.ThingDef named
PhobosRadio_BandJammer". It only happens when a player runs your mod without the other one.

**Why.** Your XML (often a patch adding stock to a trader) names a Def that belongs to another mod. When that mod isn't running, the
game looks for the name, can't find it, and logs an error for each one.

**The fix, two ways:**

- **Mark the line with `MayRequire`**, giving the other mod's `packageId`. The game skips that line when the mod isn't active:

  ```xml
  <li MayRequire="PhobosDthorga.Medical">PhobosMedical_Ventilator</li>
  ```

  `MayRequire` takes several IDs separated by commas, and needs all of them. `MayRequireAnyOf` needs any one.
- **Move the line into the other mod**, if you write both. As a rule, the mod that owns the goods says where they're sold. Its
  file only loads when it does.

**Ours:** D'thorga Framework's trader patch named about 25 Defs from two other mods of ours.

## The wrong text, with blanks

**What you see.** A letter or message shows another message's words, with its placeholders, such as `{TOWN}`, left blank.

**Why.** Two entries in your `Languages/<Language>/Keyed/` files have the same key. What the game does depends on where they are:

- **In one file**, it keeps the first and skips the second. The only sign in the log is a warning that the language "has N errors",
  pointing you to the translation report.
- **In two files**, the one that loads later **replaces the earlier one silently**. There's no error at all.
- **Keys are shared by every mod.** If another mod uses the same key, one of you gets the other's text.

**The fix.** Give each text its own key, and start every key with your mod's name (ours start `PhobosRadio_`, `PhobosRadioWar_` and
so on). To find clashes in one file, turn on dev mode, open the debug actions on the main menu, and run **Translation → Save
translation report**. It writes `TranslationReport.txt` to the game's save data folder. In English, it only runs when there is an error to
report.

**Ours:** the news of a beaten side making peace used the same key as the letter about a town falling to the colony.

## Something forgotten after a load

**What you see.** It all works, until a save is loaded. Then something quietly goes back to its default: a flag is off, a count is
zero, a list is empty. Players tend to blame the save.

**Why.** RimWorld saves only what your `ExposeData()` method names. Each `Scribe_Values.Look(ref field, "Name")` line writes the
value when saving and reads it back when loading. A field with no such line is never saved, and comes back as its default.

**The fix.** For every field, ask: **is it still needed after a load?** If it is, give it a `Scribe` line:

```csharp
Scribe_Values.Look(ref keepOnArrival, "PhobosKeepOnArrival");
```

Be wary of a comment that says a field doesn't need saving. Check it against every place that reads the field.

**Ours:** a letter with choices still to make was marked to be kept when a computer's store filled up. The mark wasn't saved, so
after a load the store could throw the letter out.

**Watch out for side tables.** A `ConditionalWeakTable` or dictionary keyed by an object, such as a raid's `IncidentParms`, is never saved,
and after a load the game makes new objects, so every link is gone. A raid queued or held across a save comes back as new parms. Save an ID
beside whatever holds the raid, and put the link back when it is released. Ours: a planned raid held for a radar warning lost its plan
after a load (found by reading on 16 Dec 2026).

**A mark that can be worked out again need not be saved, but then it must be worked out again.** A machine kept "my service is on the map's list of work" as a field that was not
saved, and after a load took "not wanted, and not listed" to mean nothing was owed. Steel already brought for the service stayed inside unseen. At spawn, set such a mark from what
was saved (a service already begun is listed), never from its default. Ours: `CompPhobosRunningDays`, Framework 0.959.0.

## "Collection was modified"

**What you see.** An error: "Collection was modified; enumeration operation may not execute".

**Why.** C# doesn't allow a list to change while a `foreach` loop is going through it. The change is often hidden: a method
called inside the loop removes something from the same list.

**The fix, two ways:**

- **Loop by index.** `Count` is read again on every pass, so a shorter list is no problem:

  ```csharp
  for (int i = 0; i < waiting.Count; i++)
      if (waiting[i] is { } print && print.HomeMap == map) return print;
  ```

  If items earlier in the list are removed, the loop can skip one on that pass. That's fine when you're only looking for one item.
- **Loop over a copy**, with `.ToList()`, when the loop itself may add or remove items: `foreach (var war in wars.ToList())`.

**Ours:** a check for whether a file was still on a computer's store could find a failed disk, and remove its lost files from the
very list being looped over.

## "Inspect string contains empty lines"

**What you see.** "Inspect string for <your thing> contains empty lines", with the text between START and END.

**Why.** The text in the box at the bottom left, when something is selected, must have no empty lines. In a `StringBuilder`,
`AppendLine` adds text and a line break, and `Append` adds text alone. Use `AppendLine` where the code that follows also adds a
break, and you get two breaks, and so an empty line.

**The fix.** Use the same call as the branches beside yours. Look at the text between START and END, which shows where the empty
line is.

**Watch out:** the game logs this error only **once per session, for all things together**. Fix one, and the next thing with the
same fault may only show up in your next session.

**Ours:** one branch of a radio desk's details used `AppendLine` where its neighbours used `Append`.

## Items lost when a building is taken down

**What you see.** A colonist brings an item to a building to be used or fitted. The building is taken down before the job is
finished, and the item is gone.

**Why.** If the building took the item in and kept it as data (a Def and a number) rather than as a real thing, nothing else will
give it back. The game only drops real things.

**The fix.** In your Comp's `PostDestroy(DestroyMode mode, Map previousMap)`, put down everything the building holds as data, at its
position on `previousMap`, then clear the list so nothing is given back twice.

**Ours:** a machine gave back the parts it had fitted, but not the ones brought and waiting to be fitted.

**The same fault when emptying a space, not destroying a building.** Code that moves things out of a room of its own (a walk-in machine's
inside, a vehicle's cabin) loses whatever it does not expect: it moved items only, so a shelf built inside was lost, and it took a thing off
the map before checking it could be put down, then ignored the failure. A move that can fail halfway should keep a list of what it took and
put back from that list, never from where it meant to put them. Found in D'thorga Framework's walk-ins and closing cabins on 16 Dec 2026.

## Something at the very end never ends

**What you see.** A process that should finish at its last step, such as a war ending once the enemy has no towns left, never
finishes.

**Why.** The code that checks for the end goes through a filtered list, and the filter leaves out exactly the case that matters.
In RimWorld, when a faction loses its last settlement, the game marks it defeated (`Faction.defeated`). A helper that leaves out
defeated factions will never see the war in which the enemy was beaten.

**The fix.** For each filter, ask: **what does it leave out, and could that be the final state?** In the code that checks for the
end, include the final state on purpose.

**Ours:** a war against a faction that was beaten down to its last town never ended in peace.

## Labels written over each other

**What you see.** Words in a window run into each other and can't be read, often only with long names, or in another language. Or a
heading shows only its second line, its first lost above the bar it sits in.

**Why.** Two cases, both from trusting a label to fit:

- **Three labels drawn into one rect**, one anchored left, one centred and one right. Each `Widgets.Label` call draws on its own and
  knows nothing of the others, so when the three together are wider than the rect, they are drawn over one another.
- **A label wider than a one-line rect.** The game's labels wrap long text onto a second line, and the rect has room for one, so
  the text spills out of it.

**The fix.** Measure before drawing (`Text.CalcSize`, with the font set). When the pieces don't fit side by side, give one a line of
its own, or cut it short (`Truncate`) and show its full text as a tooltip (`TooltipHandler.TipRegion`). Write it once, in a helper,
and test it with a long name.

**Ours:** the side view of a radio path wrote two long relay names and the distance over one another, and a section heading too
long for its bar lost its first line. D'thorga Framework's `KitText.Spread` now sets out such a line (the middle label moves to a
second line when there is no room), and its `KitRows.SectionBar` cuts a long heading to fit.

## A window that never opens at start-up

**What you see.** A window your mod should open on the main menu when the game starts (news, a welcome, a setup wizard) never
appears, and the log says nothing.

**Why.** `LongEventHandler.ExecuteWhenFinished`, called from your `Mod` constructor, runs when the game finishes loading the Defs.
The game makes the main menu, and its list of windows, in the step after that ("InitializingInterface"). So at that moment
`Find.WindowStack` is null, and a careful `if (Find.WindowStack == null) return;` gives up quietly.

**The fix.** Start a coroutine instead (`Find.Root.StartCoroutine`), and have it wait until `Current.ProgramState` is
`ProgramState.Entry` and `LongEventHandler.AnyEventNowOrWaiting` is false, plus a few frames for the menu to settle. Then open the
window.

**Ours:** D'thorga Framework's news and its setup wizard both did this until 0.691.1, so they opened only from their buttons. They
now wait in `KitPictures.SettleAtMainMenu`, the same wait the tools' runs use.

## A vehicle that can't find its way off the map

**What you see.** A vehicle of Vehicle Framework's that your code sends off the map stands still, says it found no way out, or (if your
code gives up after a while) disappears where it stands, though open ground runs to the edge.

**Why.** A vehicle is wider than one cell, so Vehicle Framework keeps its centre a few cells inside each edge (`PadForHitbox`: about half
its length, plus one for an even length). A cell on the very edge, from `CellFinder.TryFindRandomEdgeCellWith`, can't be reached by its
centre, so the path fails, and a check such as "within a cell of the edge" is never true. Relying on one random spot is fragile too: if
it, or the drive there, fails, nothing else is tried.

**The fix.** Pad the cell for the vehicle's size (`cell.PadForHitbox(map, vehicle)`), and test it as Vehicle Framework's own caravan
window does: not fogged, `DrivableRectOnCell`, `CanReachVehicle`. Try more than one side and place, nearest first, and let a vehicle that
already stands within its length of that padded line leave from where it is.

**Ours:** D'thorga Framework's supply runs took one spot and gave up, and a town's truck leaving our map drove to a raw edge cell and
left only after an hour's wait. Since 0.694.1 both use `VehicleMapExit`, which works this way.

## Shapes showing through the globe

**What you see.** Something your world draw layer draws (a shading, a line, an outline) shows faintly through the oceans from the far side
of the planet, where it should be hidden.

**Why.** A triangle has a front and a back, set by the order its three corners are listed in. The game draws only fronts on the world, so
a triangle on the far side, turned away from you, is left out. A triangle listed both ways round (to be "seen whichever way the corners
go") always has one face turned towards you. Over land the ground hides it, but the sea is see-through enough that it shows.

**The fix.** List each triangle once, the same way round as the game's own tiles (`WorldDrawLayer`s list a tile's corners as `v + 2,
v + 1, 0`). Where the order of your corners is not known in advance, compare the direction of each triangle's cross product with the
tile's outward direction, and flip it to match the fill.

**Ours:** D'thorga Framework's territory borders (0.695.0) were laid both ways round, and showed through the sea from the other side of
the world. Since 0.698.1 each strip is wound to match the tile's fill.

## A threat test with no direction

**What you see.** A friendly town fires at an aircraft a moment after it takes off from that very town.

**Why.** A rule that says something "comes in close" by checking a distance alone has no sense of direction. Anything that starts
close, such as an aircraft leaving the runway, passes the test however fast it flies away. And a place that watched the aircraft land
and take off was asked to identify it as if it had never seen it.

**The fix.** Compare the distance with the one at the last look, and count only what is getting nearer. Remember where a journey
started, and let that place, and anyone who should already know (allies, a client), skip the question.

**Ours:** D'thorga Framework's air defences judged "coming in close" by distance alone, and a client town fired at the owner's Osprey
as it left. Since 0.704.0 coming in close means getting nearer, and the town an aircraft left, its allies and client states all know it.

## "System.String is not a Def"

**What you see.** Red errors at start-up, "System.String is not a Def", one for each constant of a class, twice over. Then, in play, things
that name a Def through a `DefOf` class fail with null errors.

**Why.** The game binds every class marked `[DefOf]`: it fills each public static field with the Def of that name, and complains of any
field that is not a Def. An attribute belongs to the next class written after it. Put a new class between `[DefOf]` and the class it was
meant for, and the attribute moves to the new class. The class of Defs is then never filled: its fields stay null. Calling
`DefOfHelper.EnsureInitializedInCtor` in its static constructor only checks; it fills nothing.

**The fix.** Keep `[DefOf]` directly above its class, and a class of constants somewhere else. A test that every `[DefOf]` class holds only
Def fields catches it before a player does.

**Ours:** Signals and Society's newspaper (16 Dec 2026, from the owner's log): a class of story keys was added between the attribute and the
newspaper's Defs.

## A default key the game already uses

**What you see.** "Key binding conflict: MainTab_Work and YourKey are both bound to F1" in the log. One of the two no longer answers the key.

**Why.** The game's own key-bindings file is not the whole list. Each main tab's key comes from its `MainButtonDef`'s `defaultHotKey`, and
the game makes a binding from it. The Work tab has F1.

**The fix.** Before choosing a default key, check the `MainButtonDef`s (the game's and your list's) as well as the key-binding Defs, and look
for the warning in the log after a start.

**Ours:** the D'thorga Guide's key was F1 (16 Dec 2026), chosen as "a key the game leaves free".

## A time budget that becomes a fixed cost

**What you see.** A job that spreads its work over ticks, "at most 0.5 ms a tick", shows in a profile at about 0.5 ms on every tick.

**Why.** A budget caps each tick, not the work asked for. If the work is thrown away and queued again faster than the budget clears it, the
queue never empties, and the budget is spent every tick. A cache keyed with one counter for the whole map (any wall, frame or roof
anywhere) is thrown away by every change, and a colonist's cell in the key changes as they walk. A queue rebuilt in the same order each
round, and served from its head, also never reaches its tail.

**The fix.** Throw away only what a change touches: the links whose path it crosses, or the region it is in. Let small moves pass. Serve the
oldest first. Make the budget a cap per second, across all maps, and count what is left in the queue so a recording shows the demand.

**Ours:** Signals and Society's radio net (16 Dec 2026): 0.52 ms on every tick in the owner's colony.

## A static cache that outlives the game

**What you see.** After loading another save, or starting a new game, old data turns up (last game's ice, bearings, a held raid), memory
stays high, or a "nothing to do" shortcut stays switched off.

**Why.** A `static` field lives as long as the program, not the game. Quitting to the main menu and loading another save leave it as it was.
A static reference to `World`, `Game` or a `Map` keeps the whole old world in memory until something replaces it.

**The fix.** Reset static caches when the game changes: in a `GameComponent`'s constructor, or by noting which `Current.Game` a cache was
filled for. Key a cache by a stamp or a `WeakReference`, never by holding the world itself.

**Ours:** five cases in D'thorga Framework and Signals and Society on 16 Dec 2026: sea finding, hidden submarines, territory, a raid's
aim and resting places. On 28 Dec 2026, two dev-mode sets (sensors put on test, by a thing's ID number, which another game uses again for another thing; and test transmitters, which held the things themselves)
(Framework 0.959.0, through `PerGame`).

## A kept list that outlives its building's stay on the map

**What you see.** Now and then, a null reference from code that has worked for weeks. It comes just as a gravship lifts off, as a building is
packed up, or after another colony's map is given up. What that code draws on the world map is missing for a few seconds.

**Why.** To save looking again, you keep a list of comps for some ticks. In the middle of them a building leaves its map. The list still holds
it, and its `parent.Map` is now null. There are two ways out, and they don't tell you the same thing:

- **One building goes** (destroyed, packed up, or aboard a gravship). Its comps get `PostDeSpawn`. At a launch the game takes everything aboard
  off the map, then jumps the camera to the world map. So code that draws there is the first to ask your list.
- **The whole map goes.** The game sets every thing's map to none, and calls **no `PostDeSpawn`**. A comp hears of it by `Notify_MapRemoved`, and only
  when its ThingDef has `notifyMapRemoved` set.

**The fix.** Don't stop at a null check where it broke: the next reader of the list falls into the same hole.

- **Keep the map's number and tile with the answer**, and compare as you hand the answer out. That covers every way of leaving, and a building that
  has landed on another map as well.
- **Take a building off your live lists in `PostDeSpawn`**, and mark anything worked out from them to be done again.
- **If one map's list names buildings on another map**, override `MapRemoved` in your `MapComponent`, and tell the others there.

```csharp
// Kept for 250 ticks, and handed out only while each still stands where it was worked out.
held.RemoveAll(eye => eye.Station.parent.Map?.uniqueID != eye.MapThen);
```

**Ours:** the passive radar in Signals and Society (fixed in 0.590.2). On 28 Dec 2026 a gravship took off with a radio terminal aboard, and the
radar's marks on the world map asked for that terminal's tile. Reading the code for the same mistake found two more, both after a map is
removed: radars shared by data link, kept for a game hour, and a radio telescope that stayed on its list until the next load.

## A map that stands nowhere on the world

**What you see.** "Index was out of range", from `WorldGrid`, again and again. It starts when a colonist walks into a cave, a pit or an
underground facility, and stops when they come out. Code that has worked for weeks on camps and quest sites does it.

**Why.** Those places are **pocket maps**. The game makes one with `PocketMapUtility.GeneratePocketMap`, which gives it a parent and never gives
that parent a tile. So `map.Tile` is `PlanetTile.Invalid`, number -1. Your `MapComponent` runs there too: the game makes one for every map. What
you ask next decides what goes wrong:

- **`Find.WorldGrid[tile]` throws.** You find that one quickly.
- **`Find.WorldGrid.GetTileCenter(tile)` does not.** It logs an error and answers (0, 0, 0), the middle of the planet. Any angle or distance worked
  out from there is wrong and looks real.

**The fix.** Ask `map.Tile.Valid` where your code first turns a map into a place on the world, and give a plain answer without one: no height, no
link, not in range. **Then follow what runs after it.** A guard on the first line alone lets the code go on to the next question.

```csharp
public static double SiteOf(PlanetTile tile) => tile.Valid ? HeightFor(Find.WorldGrid[tile].hilliness) : 0.0;
```

If your feature should work down there, `map.PocketMapParent?.sourceMap` is the map it was entered from, and that one has a tile.

**Ours:** the radio in Signals and Society (fixed in 0.591.1). On 29 Dec 2026 a colonist with a hand-held rode a facility's lift shaft down, and
the radio asked how high the ground stood there. With only that line guarded, it would have gone on to measure the way to each satellite from the
middle of the planet, found every one straight overhead, and let them call home through solid rock.

## A small overlay on a whole canvas

**What you see.** Nothing looks wrong. A memory profiler shows one large vehicle holding hundreds of megabytes of textures.

**Why.** An overlay is easiest to draw on the same canvas as the body: the same `drawSize`, no offset, and it always fits. But an empty pixel
costs as much memory as a drawn one, in every facing. RimWorld 1.7's engine adds to it: it unpacks a compressed picture to four times
the memory if the picture, or any of its smaller copies four or more pixels tall, has a height that is not a multiple of four.

**The fix.** Cut each overlay to what it shows, and place it with its own `drawSize` and `drawOffsetNorth`, `East`, `South` and `West`. Use
heights such as 512, 640 or 1024. For a Vehicle Framework overlay, keep `Vehicles.Graphic_Vehicle`, which turns the offset with the
vehicle, and mirror the east offset for west. In its portraits a long thin cut can be scaled differently from the body, so check those too.
A vehicle wider than it is long also needs `displayRotation` `North` in `drawProperties`, or its portraits draw every overlay too small.

**Ours:** twelve damage pictures for the C-27J in D'thorga Vehicles, each 4,080 by 3,240 pixels in three facings: 605 MiB of files, now 32
(fixed in 0.192.1, 29 Dec 2026). Her body needed only the height: a clear border made it 3,328, and about 403 MiB became 78 (0.192.3).

## Looking things up again on a hot path

**What you see.** A steady cost that grows with the size of the world or the number of vehicles, even for a feature nobody uses.

**Why.** Some lookups are searches. `Game.GetComponent<T>()` goes through every game component in turn. `GetComp<T>()` and Vehicle
Framework's `GetCachedComp<T>()` go through a thing's comps, and a miss goes through them all. `ListerThings.GetThingsOfType<T>()` goes
through every thing on the map. In a patch on something that runs for every settlement, every vehicle step or every work scan, each call
adds up.

**The fix.** Test the cheap fields first (has this town a map at all?). Keep a component you found against the game it belongs to. Keep a
set of the Defs that carry a rare comp, and ask it before searching the comps. Scan the map once, by `ThingsOfDef` over Defs gathered at
start-up, never inside a loop.

**Ours:** a client-state patch on every settlement's tick, a submarine lookup on every vehicle, a book scan four times over (16 Dec 2026). On 28 Dec 2026: a carrying job's `FailOn`, which the
game asks every tick, worked out everything its building still lacked each time (now once a second), and a cable's picture asked `Map.GetComponent<T>()` for every neighbour it drew.

## Work every frame in a letter or a window

**What you see.** A cost every frame for as long as a letter sits in the stack, or while a window is open.

**Why.** The letter stack asks every letter `CanShowInLetterStack` every frame. Windows draw every frame, so text built in `DoWindowContents`,
or a tooltip given as a finished string to `TooltipHandler.TipRegion`, is built every frame.

**The fix.** Keep a letter's "still open" test to a field check, or keep its answer for the tick. Build a window's lists when something
changes, and give tooltips as a `TipSignal` built only when the mouse is over them.

**Ours:** a peace letter that walked every settlement each frame, and two windows (16 Dec 2026). On 28 Dec 2026, three radio screens that put a testing note together at every
frame while the notes were switched on; they now do so at one frame in fifteen (`Seen.OnThisFrame`, Signals and Society 0.580.0).

## A look ahead that leaves something behind

**What you see.** A raid said to come from a town of another faction than the one attacking; a plan used up by a raid that never came.

**Why.** To warn of a raid early, code may ask the game to choose the raid's faction before the raid runs, then put the choice back. If
anything it called on the way changed saved state (marked a plan used, linked a town to the raid), putting back the faction does not undo
that. The game then chooses again, perhaps differently.

**The fix.** Treat everything a look ahead learns as tentative until the raid really runs (`IncidentWorker_Raid.TryExecuteWorker` returns
true). When the look ahead puts its choice back, clear everything keyed by that raid, and check the faction when using it later.

**Ours:** D'thorga Framework's attack plans and the radio's warnings (16 Dec 2026).

## A raid's lord rebuilt with default arguments

**What you see.** Sapper, breach and smart raids fight as plain assaults after your code gives them a new task, and may flee or kidnap
where they could not before.

**Why.** Each raid strategy makes its `LordJob_AssaultColony` with its own arguments: sappers, breachers, the smart avoid grid, whether it
may flee, kidnap or steal. A new `LordJob_AssaultColony(faction)` built inside your own lord job takes the defaults, so the raid's kind
changes.

**The fix.** Read the old lord's settings and pass them on, or leave lords of those strategies alone.

**Ours:** Signals and Society's raids that make for the colony's stores (16 Dec 2026).

## Designations put back as cells

**What you see.** Putting a room's designations back throws, with "Designations of type X are indexed by Thing only" in the log, and
whatever came after in your code never runs.

**Why.** `DesignationManager.AllDesignationsAt(cell)` returns the designations on the cell and those on things standing in it (haul,
deconstruct, uninstall, flick). A thing's designation re-made as `new Designation(cell, def)` makes the game index it under no thing,
which throws.

**The fix.** Save and restore as cells only designations whose `def.targetType` is `TargetType.Cell`; save a thing's designations with
the thing. Catch a failure in a restore, and leave things as they were.

**Ours:** D'thorga Framework's closing cabins (16 Dec 2026).

## Game over with colonists safe inside

**What you see.** "Game over" while colonists are held safely in a room, vault or cabin of your mod, with nobody else left on a map.
If it comes a few seconds after a load instead, with colonists on the map, see
[a check that also runs while the save loads](#a-check-that-also-runs-while-the-save-loads).

**Why.** `GameEnder.CheckOrUpdateGameOver` looks for free colonists only where the game knows to: spawned on a map, in eject-able pods and
caskets, in caravans and transporters. Vehicle Framework adds its seats. Pawns in your own `ThingOwner` count as gone. The check runs
whenever a pawn spawns.

**The fix.** A postfix on `CheckOrUpdateGameOver` that cancels the ending while your holder has a living free colonist, as Vehicle Framework
does for seats.

**Ours:** D'thorga Framework's closing cabins (16 Dec 2026).

## A way out hidden behind the switch that turns a feature on

**What you see.** After a setting is turned off, or after the thing that allowed a mode is lost, people are stuck inside, or the mode can't
be turned off.

**Why.** The button that lets them out, or turns the mode off, is behind the same test as the button that lets them in or turns it on.

**The fix.** Always offer the way out. Test the setting, or the precondition, only for going in or turning on.

**Ours:** closed cabins with their setting off, and an air zone whose station lost its guard band (16 Dec 2026).

## A generator that heats while it gives nothing

**What you see.** A stopped, broken or lightly loaded generator heats its room at full.

**Why.** The game's `CompHeatPusherPowered` pushes heat while its power comp says `PowerOn`, it has fuel, it is not broken down and its
switch is on. A `CompPowerPlant` stays `PowerOn` at zero output.

**The fix.** A heat pusher of your own that also asks whether the machine is producing, and scales its heat by how much.

**Ours:** D'thorga Framework's generator halls (16 Dec 2026).

## Half of a power switch

**What you see.** The power button shows On while the thing is off, and a player's later choice is overridden.

**Why.** `CompFlickable` has two halves: `SwitchIsOn`, which the thing obeys, and `wantSwitchOn`, which the button shows and the player's
click changes. Setting the first alone leaves them disagreeing.

**The fix.** Set both together. Before switching something back on yourself, check whether the player has since asked for off.

**Ours:** D'thorga Framework's walk-in lock-out (16 Dec 2026).

## "Stops short of death", then death

**What you see.** Pawns die minutes after code promised a hediff would stop short of killing them.

**Why.** The cap was just below the lethal severity, and the need behind it was left empty. The game's own tick carries on from there.
Malnutrition rises about 0.001 every 150 ticks while the food need is empty, so 0.99 is about half an in-game hour from death.

**The fix.** Cap with real time to spare at the pawn's own rate (a day, say), and leave the need a little above empty.

**Ours:** D'thorga Framework's settling of a resting place (16 Dec 2026).

## Food sorted without the eater's diet

**What you see.** Animals go hungry beside kibble or meat; people "eat" kibble; trees are counted as pasture.

**Why.** Kibble and raw meat are edible by people, so a test of "humans can eat it and it is better than desperate" counts them as people's
food. What an animal can eat is its `RaceProps.foodType`, matched against the food's `ingestible.foodType`. `Plant.IngestibleNow` is true for
every tree, though grazers cannot eat trees.

**The fix.** Feed each eater only from food whose type its diet allows, and look at the plant's food type before counting it as grazing.

**Ours:** D'thorga Framework's food sums for a resting place (16 Dec 2026).

## Rot written directly

**What you see.** Things that should never rot do (fertilised eggs that can still hatch), and another mod's fridge makes no difference.

**Why.** The game rots a thing only while `CompRottable.Active` is true (a hatchable egg is not), at the thing's own `AmbientTemperature`,
which other mods may change. Adding to `RotProgress` yourself skips both.

**The fix.** Ask `Active` first, and read the thing's own temperature.

**Ours:** D'thorga Framework's spoiling over a rest (16 Dec 2026).

## One overload patched; the game calls another

**What you see.** Your effect changes the real thing (a caravan's step) but not the game's estimate of it (the arrival time).

**Why.** A method often has several overloads, and different callers use different ones. The arrival-time estimate calls
`Caravan_PathFollower.CostToMove`'s overload that takes ticks per move, not the one that takes the caravan.

**The fix.** Before patching, look up every caller of every overload, and patch the one they all reach, or each of them.

**Ours:** D'thorga Framework's night-time way-finding (16 Dec 2026).

## Saved state written from the screen

**What you see.** A record that exists only if someone happened to be looking, dated when they looked.

**Why.** Code reached from `GetInspectString`, a gizmo or a window wrote to saved state. That code runs only when drawn.

**The fix.** Write from the simulation: the tick or step where the thing happens. Screen code only reads.

**Ours:** a convoy's logbook and a place's "last visited" hour in D'thorga Framework (16 Dec 2026).

## Another object's place read while the world still loads

**What you see.** After a load, something on the world map sits in the middle of the screen and follows the camera, or is nowhere to be
seen. Each load makes it worse.

**Why.** While a save loads, the game runs every object's `ExposeData` in its last pass (`PostLoadInit`) first, and only then calls
`SpawnSetup` on each world object. A caravan's drawn place (`DrawPos`) comes from a small helper that `SpawnSetup` fills in; before that it
is (0, 0, 0), the planet's middle. Code in `PostLoadInit` that reads another object's `DrawPos` and keeps the answer keeps the planet's
middle. The world camera always looks at the middle, so a point there is drawn at the centre of the screen from every side.

**The fix.** In `PostLoadInit`, set up only what is your own. Work that reads other objects waits for the first tick. Your own
`SpawnSetup` is not late enough: the game calls it on world objects from the end of its list, so an object made after the one you read is
set up before it. If you must read a place while loading, use the tile's centre (`Find.WorldGrid.GetTileCenter`), which is ready.

**Ours:** a fault in Vehicle Framework, patched by D'thorga Patches (23 Dec 2026): an aircraft flying to a caravan was restarted during
`PostLoadInit` from a place mixed with the caravan's, and sank a little further into the planet at every load.

## An implant that holds something, made new by your machine

**What you see.** Your machine takes the implants out of a body. A bionic arm comes out as it should. An implant that held something of its own, such as Altered
Carbon 2's neural stack with a whole person in it, comes out empty, or holding somebody nobody has ever met. The one who was in it is gone for good.

**Why.** `HediffDef.spawnThingOnRemoved` names a kind of item, not this one. `ThingMaker.MakeThing(hediff.def.spawnThingOnRemoved)` makes a new one straight
from the factory. For an arm that is the same thing. For a stack, whatever the hediff itself held stays on the hediff, and is destroyed with the body. A mod that never
expects an empty item may even fill it for you, which is where the stranger comes from.

**The fix.** Before you use up a body, let an implant that is more than an item leave by its own mod's way: look for a hediff whose class is not the game's own, and
call what that mod calls, or leave it out. With D'thorga Framework, `NeuralStacks.KeepFrom(pawn, map, cell, "my machine")` does it for neural stacks and does nothing when there are none.
**Better still, offer a list others can add to**, as Implants Ripper does with its `RipperBlacklistDef`: then another mod can say "not this one" with four lines of XML.

**Seen in** another author's mod, patched by D'thorga Patches, and in our own bone works, which cooked the stack with the rest (both 1 Jan 2027).

## A check that also runs while the save loads

**What you see.** Something lasting is under way when you save: a link, a bond, a remote control. The save holds it whole. By the time the save has loaded, it
has ended, as if its other end had been lost. It happens only with some mods beside yours, so you may never see it yourself.

**Why.** The check hangs on a method the game calls whenever something changes, such as `HediffSet.DirtyCache`. That method runs during a load too. In the
last pass (`PostLoadInit`) people and buildings have been read, but none is spawned: `Map` is null, `CompAffectedByFacilities` has no links, and power nets do not exist. A check that asks "is my
machine linked and powered?" gets "no" for everything, and ends what it should only have looked at. It takes one mod that gives a body a condition again in that pass to set it off.

**The fix.** Ask nothing about the map until there is one:

```csharp
if (Current.ProgramState != ProgramState.Playing) return;
```

`Scribe.mode` alone is not enough: after the last pass it is `Inactive` again, and the maps' things are still being spawned. If the check also runs on a tick, nothing is lost by waiting, as the first tick asks again.

**It can look like a lost colony, too.** If what you end gives a pawn another faction, the game's `Pawn.SetFaction` calls
`GameEnder.CheckOrUpdateGameOver`, and neither asks whether a save is loading. No colonist stands on a map yet, so unless a caravan or a
transporter holds one, the game counts none and starts its 400-tick countdown. The colonists coming back to the map don't stop it, as the game
skips the count for a pawn a load puts back. Only the next pawn to be spawned, destroyed or kidnapped, or to change faction, makes it count
again. If none is in time, "Game over" appears over a living colony. Any `SetFaction` on a pawn during a load can do this, not only one behind a check.

**Seen in** another author's mod, patched by D'thorga Patches (29 Dec 2026): a person working a far body from a distance woke up at home each time the save was loaded.
The next day the same fault showed "Game over" after two loads of one save, with the colony alive and well.

## State set only at spawn

**What you see.** A thing made for a trader's stock, a reward or a packed load never gets its starting state (here, an RTG that never ages).

**Why.** `PostSpawnSetup` runs when a thing is put on a map. A thing made by `ThingMaker` and held in a stock, a caravan or a vehicle's cargo
is never spawned.

**The fix.** Set starting state in `PostPostMake`, and keep a fallback in `PostSpawnSetup` for things from older saves.

**Ours:** D'thorga Framework's radioisotope generators (16 Dec 2026).

## A world-map feature on ground the pather never enters

**What you see.** A feature on the world map that can never happen: a submarine never under the pack ice.

**Why.** Vehicle Framework plans a vehicle's world route from its biome costs, as the player's mods have patched them. A biome with no
cost is impassable: its sea ice is allowed only beside an ocean tile.

**The fix.** Read the vehicle's costs as patched in a real game before building on a biome, and give your vehicles a cost there.

**Ours:** D'thorga Framework's submarines (16 Dec 2026).

## A distance limit finer than the world's tiles

**What you see.** A "seen within X km" test that never passes between two different tiles.

**Why.** World distances step by whole tiles. If the limit is under a tile's width, only the same tile can pass, and a ship at sea is never
on a land tile.

**The fix.** Measure from a tile's edge, or allow for a tile's width in the limit.

**Ours:** spotting ships from the coast, in D'thorga Framework and Signals and Society (16 Dec 2026).

## Choosing and delivering by different rules

**What you see.** A message "sent" that is never heard, or a "has room" test that is always true.

**Why.** The code that chose a sender left out a case the delivering code refuses, so it chose the same refused sender every time.
Separately, a test read a cache in the same pass that had just emptied it.

**The fix.** One rule for who may send, used by both. Decide after the cache is filled, or read the last round's copy.

**Ours:** Signals and Society's VLF timetable and its networked desks (16 Dec 2026).

## Art bigger than the footprint

**What you see.** Pawns walk through towers, walls go up under them, and the art covers other buildings.

**Why.** `drawSize` only draws. The cells a building takes are its `size`.

**The fix.** Give the drawn parts real cells, or a set area the building's comp checks is open and unbuilt. Don't make it `rotatable` until it
has a turned picture.

**Ours:** Signals and Society's VLF stations (16 Dec 2026).

## A tie-in that reads "not found" as "not that mod's"

**What you see.** After another mod renames a type, your code starts acting on that mod's things, maps or pawns.

**Why.** A guard asked "is this the other mod's map?" by finding the other mod's type. When the type is not found, it answered no.

**The fix.** When the other mod is active but its type is missing, take the safe side: leave its things alone, and warn once.

**Ours:** D'thorga Framework's resting places and Custom Base Framework's dungeon levels (16 Dec 2026).

## A trader that is not a town

**Not a fault, but a case nobody foresaw.** Nothing here is broken: every button does what it was built to do. It belongs on this page
because the assumption behind it is an easy one to make, and when it stops holding, nothing says so.

**What you see.** A caravan stands at another mod's trader on the world map, such as a travelling merchants' guild. It gets that
trader's own buttons, but none of the town buttons your mod adds.

**Why.** Your buttons look for a town with `SettlementAt` or `is Settlement`, which was the right question while towns were the only
places to trade. Another mod's trader can be a `MapParent` that is also an `ITrader`, and not a town, so every one of those checks says
no. The game's own gift button takes only a town as well.

**The fix.** Ask for a place of another faction's that trades, a town or not (a `MapParent` that is an `ITrader`), and trade through
`ITrader`, which every trader has, rather than through a town's own trader. For gifts, open the game's trade window in its gift mode on
the trader.

**Ours:** D'thorga Framework's convoy buttons at Vanilla Factions Expanded - Medieval 2's Merchant's Guild (17 Dec 2026). They were built
on 3 Dec 2026, when a town was the only place a convoy could stop to trade; our aircraft could reach the guild only from 16 Dec 2026.

## Pieces that stay put when their building turns

**What you see.** You let a building turn. Its picture turns, but something your code draws on it (a spinning fan, a gauge, a glow, a
camera, a dish head) stays where it sits when the building faces north, and floats off the turned picture.

**Why.** The game turns the building's own picture for you: a `Graphic_Single` is drawn turned by the building's facing unless its
`drawRotated` is off. It does not know about anything else you draw. An offset like `(0.8, 0, -0.4)` added to `DrawPos` is a place on
the map, not a place on the building. The building's own `drawOffset` is not turned either: the game uses `drawOffsetEast`, `South`
and `West` where you give them, and the plain one for every side where you don't.

**The fix.** Turn each offset by the facing before adding it (`offset.RotatedBy(parent.Rotation)`, or a `Quaternion.AngleAxis` of
`Rotation.AsAngle` about up), turn the piece's picture by the same angle, and take the building's offset with
`graphicData.DrawOffsetForRot(parent.Rotation)`. Give a picture with an offset its own offset for each side. Leave an aim alone: a dish
that points at a satellite points there whichever way its base faces. And check whether something already turns for you: effects
given in the building's own frame may be turned by your effects code already, and turning them again sends them the wrong way.

**Ours:** D'thorga Framework's plant looks, on the hydrogen cell and air separator, made to turn on 13 Dec 2026, found on 17 Dec 2026
while making the tank farm's tanks turn.

## Pipes of your own that buildings don't clear

**What you see.** A player builds one of your machines over one of your pipes. The pipe stays under it, so the run passes the machine
by underneath, and two goods can meet there. Or a valve and a pipe both end up built on the same cell, and only one of them counts.

**Why.** When something is built, the game asks `GenSpawn.SpawningWipes` what it takes up on its cells. That knows its own cases: a
power building takes up the power conduit under it, an edifice takes up an edifice, and pieces whose Defs share a `replaceTags` entry
replace each other (that is how a hidden conduit replaces a conduit). A pipe network a mod makes itself is in none of those, and a
pipe is no edifice, so nothing is taken up. A placement check that only looks at what is already built lets a second plan go on a
cell where a plan is waiting, and both get built. And a network that keeps one piece per cell in a dictionary then keeps whichever
was added last.

**The fix.** Give every piece of one network a shared `replaceTags` entry, a tag for each network, so a valve replaces a pipe and a
pipe under the floor replaces one above, the game's own way. For a building that should clear the pipe beneath it, add to the game's
answer with a small postfix on `SpawningWipes`: only ever turn a "no" into a "yes", and leave at once for everything else, as it is
asked often. Follow the game's own order for plans: a building's plan clears only plans of the pipe, and the pipe itself goes as
building starts, with the refund a deconstruction gives. Then, for saves made before, have the network ignore any piece left under
such a building, so the fix holds without deleting anything of the player's.

**Ours:** D'thorga Framework's pipes, from the owner's report of 18 Dec 2026, fixed in Framework 0.775.0 (PipeUndersides).

## A redraw asked for while the map is being drawn

**What you see.** One red error as a save loads, "Exception printing <your thing> at (x, 0, z): System.NullReferenceException", with
`MapDrawer.MapMeshDirty` at the top of its stack and your thing's `Print` or its graphic's `ShouldLinkWith` further down. Nothing is
lost, and the map looks right once it plays.

**Why.** When a map first appears, `MapDrawer.RegenerateEverythingNow` makes its drawing sections one at a time and prints each as it
goes. `MapMeshDirty` looks up the section of the cell it is given, and for a section not yet made that is null. So anything that asks
for a redraw from inside printing, such as a linked graphic whose `ShouldLinkWith` works out a lazy cache, which then calls
`Notify_ColorChanged` on a thing whose colour it changed, can land on a section that does not exist yet. `MapMeshDirty` does nothing
before the game counts as playing, but that is no guard here: at a load, `Game.FinalizeInit` sets the game playing, and `Map.FinalizeInit`
leaves the drawing to run once loading finishes (`ExecuteWhenFinished`). Mods that change how loading runs, such as Loading Progress,
do the same drawing in their own steps.

**The fix.** Never ask for a redraw from work that printing started. Note what would need redrawing, and ask for it at the next frame,
from a `MapComponentUpdate` or a tick: the game runs neither while a long event such as loading is going, so the drawing is over by
then. Keep the work itself, so the picture printed now is as right as it can be; only the redraw waits.

**Ours:** D'thorga Framework's pipes, at the owner's load of 18 Dec 2026, fixed in Framework 0.777.2 (`UndersideRule.RedrawsNow`).

## Arguments on a saved container that match no constructor

**What you see.** At every load, a red "SaveableFromNode exception: System.MissingMethodException: Constructor on type" naming
`Verse.ThingOwner`, then "not found", with your class's `ExposeData` in the trace. Then the container is empty: whatever your building or
comp held is gone, and nothing says so afterwards.

**Why.** `Scribe_Deep.Look(ref held, "label", args)` hands your extra arguments to the game, which makes the object at a load by asking
.NET for a constructor taking exactly those arguments (the trace shows `ScribeExtractor.SaveableFromNode` calling
`RuntimeType.CreateInstanceImpl`). That lookup does not fill in a constructor's default values as the compiler does when you write
`new ThingOwner<Thing>(this, false)`. So `Scribe_Deep.Look(ref held, "label", this, false)` compiles, saves without complaint, and
fails only when read back. A line such as `held ??= new ThingOwner<Thing>(this)` after it hides the failure: the load carries on with
an empty container.

**The fix.** Give only the holder: `Scribe_Deep.Look(ref held, "label", this)`. The container saves its own settings (how many stacks
it takes among them), so nothing else is needed. And **read the log after a load with something in the container**, not only with it
empty: the error is there both times, but only the full one loses anything you would notice.

**Ours:** D'thorga Framework's cargo net, found in the owner's log on 20 Dec 2026 and fixed in Framework 0.802.1; every other holder of
ours gave the holder alone.

## A world pawn saved a second time by your own container

**What you see.** At a load, "Exception registering Verse.Pawn ... An item with the same key has already been added", once or more for
the same animal or person. Later, two of them: one in a caravan, one somewhere else.

**Why.** The game saves every pawn out in the world in full, in its own list (`WorldPawns`). Putting such a pawn into a `ThingOwner` of
yours does not take it off that list. If your container also saves its contents in full (the default, `LookMode.Deep`), the pawn is
written twice, and the next load builds two pawns with one ID. Caravan members are world pawns; so is anything you pass to the world
yourself, such as a trader's animals. The game's own trader stock (`Settlement_TraderTracker`) and transport pods
(`ActiveTransporterInfo`) avoid it the same way: as they save, they take pawns out of the container, write only who they are
(`LookMode.Reference`), and put them back.

**The fix.** Do as the game does. For a container of pawns only, `LookMode.Reference` from the start is enough, as a caravan's own list
is. For a mixed one, take the world's pawns out for the moment of saving and write them by reference under a second label. Ours is
`WorldPawnHolds.Look` in D'thorga Framework, which also mends a save that already holds a pair. **Look for it by saving with an animal in
the container and searching the save for its ID**: it should be there once in full.

**Ours:** a road party's trade stock and passengers on a passage by sea, found on 20 Dec 2026 (one bison was in the owner's save twice)
and fixed in Framework 0.802.1.

## A refusal that sets its words and carries on

**What you see.** A job is done with less than it should cost: a tool renewed for three steel when it needs ten.

**Why.** A work giver's check read `if (supply == null || supply.stackCount < needed && !forced) { JobFailReason.Is(...); if (supply ==
null) return null; }`. The short stack set the refusal's words, but only the missing stack returned, so the job was made anyway and took
whatever the stack held. `JobFailReason.Is` only says why; it stops nothing.

**The fix.** Look for a stack that holds enough (a validator on the search), and return `null` whenever none is found. Where a job
may take from several stacks, queue them, as the game's own hauling to a blueprint does.

**Ours:** renewing a digging tool, found on 20 Dec 2026 by reading it beside its near-copy, and fixed in Framework 0.802.1.

## State held only by a queued job's driver

**What you see.** A player gives an order while the colonist is busy (the order waits behind what they are doing), saves, and loads. The
colonist then goes where they were sent and does nothing there, or nothing that was asked.

**Why.** An ordered job that cannot start yet goes into the colonist's queue (`Pawn_JobTracker.TryTakeOrderedJob`), and the game makes its
driver at once, to reserve what it needs (`Job.TryMakePreToilReservations` calls `GetCachedDriver`). If your driver takes extra state when it
is made (ours took the errand from a table keyed by the job), that state lives only in that cached driver. A save writes a queued job
(`Job.ExposeData`) but not its driver: only the job being done has its driver saved. After the load the queued job makes a new driver, with
nothing in it.

**The fix.** Keep what the job is for somewhere the game saves. Ours is a small game component that, as the game saves, walks every map's
pawns' queues, writes each such job's state by the job's `loadID` (which the job saves), and in `LoadedGame` hands each back to the queued job
with that ID before any job can start. A job saved before the fix still has nothing, so the driver says so and ends at once rather than
working for nothing. **Look for it by ordering a job with a colonist mid-way through another, saving, loading and letting them get to it.**

**Ours:** a radio desk errand in D'thorga Signals and Society, found by the mid-work review of 20 Dec 2026 and fixed in Signals and
Society 0.526.1 (`GameComponent_PhobosQueuedErrands`).

## A letter's answer that never looks again

**What you see.** A letter asks something, and its "Yes" still works after the town it asks about was destroyed or turned hostile. The
player says yes, and nothing more is ever heard.

**Why.** The letter's answers were made from what was true when it came. Later code dropped the request it made, rightly but silently,
because the town no longer stood.

**The fix.** Make the answers test the same thing as the code that would drop the request, and grey them out with the reason
(`DiaOption.Disable`). Refuse in the service too, in case anything else calls it.

**Ours:** a runner's request for help in D'thorga Signals and Society, found by the mid-work review of 20 Dec 2026 and fixed in Signals and
Society 0.526.1 (`RadioRunners.Gone`).

## A saved object that is empty until the end of the load

**What you see.** Nothing at once. Code that asks about the object while the save loads (another `ExposeData`, a cross-reference step) finds
`null`, or a holder with no parent, but only for saves made before the object was added.

**Why.** `Scribe_Deep.Look` reads a missing node as `null` (`ScribeExtractor.SaveableFromNode` with no node). A line such as
`if (Scribe.mode == LoadSaveMode.PostLoadInit) thing ??= new Thing();` puts it right, but only in the last step of the load. Without the
holder in the constructor arguments, the object's parent is also unset until then.

**The fix.** Pass the holder (`Scribe_Deep.Look(ref stowage, "label", this)`) and make the fallback in `LoadSaveMode.LoadingVars`, right
after the line, so the object is never missing.

**Ours:** D'thorga Framework's room ledger and walk-in stowage, found by the mid-work review of 20 Dec 2026 and fixed in Framework 0.804.5.
No code of ours asked in that moment yet. The same holds for a list read with `Scribe_Collections.Look`: an aircraft's list of weapon stations was null until the end of the load in a save
that wrote none (found 28 Dec 2026, fixed in Framework 0.958.3).

## A building destroyed before what replaces it is placed

**What you see.** A building that should turn into another thing (here, a finished frame into a vehicle) is gone, and nothing stands in its
place; or it stays, finished, and never turns.

**Why.** It destroyed itself to free its cells, then placed the new thing. If placing threw, both were lost. And the change was tried only once,
as the last work finished: a failed try, or a save whose Def later lost a step (so the building loads as already finished), was never tried
again.

**The fix.** Take the building off the map (`DeSpawn`) instead of destroying it, place the new thing, and only then destroy the old one; if
placing fails, spawn the old building back. Keep a list of such buildings and try them again after a load and now and then. A building that
does not tick needs something else to do this: ours is a game component.

**Ours:** D'thorga Framework's staged build, the strategic submarine's frame, found by the mid-work review of 20 Dec 2026 and fixed in
Framework 0.804.5 (`StagedBuildsGivingWay`).

## A building loaded with whichever item comes first

**What you see.** Several buildings of one kind are each meant to hold one of a few different items (here, satellites in launch silos).
Each ends up holding a different item, and which one looks random. The player plans around one building and finds it holds the wrong
thing.

**Why.** The building takes its items as fuel, through `CompRefuelable`, whose fuel filter allows every item it can hold. The filter
belongs to the Def, so the game gives the player no way to limit one building. With auto-refuel on, haulers keep it filled through
`RefuelWorkGiverUtility.FindBestFuel`, which takes the nearest allowed item it can reach. With several kinds in store, where the haulers
are decides what each building gets.

**The fix.** Let each building say what it takes (a choice saved on its comp, with "any" as the default), and narrow the hauler's search
to it; a launch bay in D'thorga Framework does this with its chosen load. Show what each building holds wherever the player picks one.

**Ours:** D'thorga Radio's satellite launch silo, where the owner found it "completely random what satellite silo is chosen". The cause was found
by reading the code while planning the fix on 20 Dec 2026 ([launch control](../development/space/launch-control.md#lc6-what-was-found), LC6);
nothing in play recorded which launch went wrong. Fixed in Radio 0.535.0 (LC6a): each silo has a **Load** button, a postfix on `FindBestFuel`
searches again for the chosen kind alone, and each launch writes a line to the log, so the next wrong one can be traced.

## A build cost two mods both write at start-up

**What you see.** A thing costs more than either mod says: two kinds of engine where one is meant, or extra steel on top of a cost
already worked out. Nothing appears in the log.

**Why.** Each mod sets the cost in a class marked `[StaticConstructorOnStartup]`. The game runs all of these in one pass, in the order
the mods' assemblies load. The second mod edits the list the first one wrote, adding its own engine beside the first mod's. Swap the
order and it is just as wrong: the first mod now reads the second mod's additions as the XML cost, and adds its own on top.

**The fix.** Take the cost from the XML before any start-up code runs, in your Def's `ResolveReferences`. Then, from your static
constructor, queue a check with `LongEventHandler.ExecuteWhenFinished`. It runs once every mod's start-up code has finished: if
the cost is not what you wrote, work it out again from your copy. Log what you put back, so the other author can see it.

**Ours:** D'thorga Framework's parts bills for aircraft. The other mod was Supplemental Framework for VTOL Vehicle, after its update
of 21 Dec 2026 began writing engines and steel into aircraft costs. The fault was found by reading both mods' code on 22 Dec 2026, and
fixed in Framework 0.846.1.

## A patch that another mod's patch undoes

**What you see.** A change you make to another mod's figure worked for months. After that mod updates, the figure is the other mod's own
again, as if your patch were not there. Nothing appears in the log, and your patch still reports that it found its target.

**Why.** Several patches on one method run in a set order: by priority first, and among equal priorities in the order they were applied.
A postfix that *writes* the result (`__result = mine`) wipes whatever an earlier postfix did to it. When the other author adds such a
postfix to their own method, and applies it after yours, yours still runs, and its work is thrown away a moment later. Applying late is
common: patches applied from a class marked `[StaticConstructorOnStartup]` go on after every patch applied from a `Mod` constructor.

**The fix.** Say where your patch belongs instead of leaving it to load order.

- A postfix that adjusts another patch's answer: `[HarmonyPriority(Priority.Last)]`, so it runs after every postfix of ordinary priority.
- A patch that must come after one known mod's: `[HarmonyAfter("their.harmony.id")]`. It does nothing when that mod is absent.
- **Adjust, never replace**, where you can: multiply or add to `__result`, so that the order matters less to the next mod along.
- **A prefix that skips the original hides the call from every prefix after it.** Where another mod must see the thing fresh, as one that
  turns a raid into something else must, order yours after theirs.
- After another mod updates, list every patch on the methods you patch (`Harmony.GetPatchInfo(method)` gives them; we use
  `python scripts/query-patches.py who METHOD`) and look for a new neighbour.

**Ours:** D'thorga Patches cut a damaged Harrier's or Prowler's dodge below its author's figure. On 29 Dec 2026 Supplemental Framework
for VTOL Vehicle gained a postfix on the same methods that sets the dodge from its new sliders, applied at start-up after ours, so a
damaged aircraft dodged as well as a sound one. Found by comparing the two builds' code; fixed in Patches 0.67.3 with
`Priority.Last` ([the record](../development/other-mods/potemkinvillager-updates-2026-12-29.md), PV2).

The other way round, the same day: D'thorga Signals and Society holds a raid back for its warning by skipping `Storyteller.TryFire`, and the
game fires it again later from its queue. Hard Burn turns a fresh raid on a ship in space into a ship fight from a prefix on the same method,
and passes over a raid that somebody has already skipped or that comes from the queue. Whichever loaded first decided. Found by reading both
mods' code before the two were ever run together; ordered with `HarmonyAfter` in 0.594.1
([the record](../development/archive/hard-burn-review-2026-12-29.md), HB1).

## A copied job that never gives work

**What you see.** You add a second `WorkGiverDef` for another mod's job, so it also counts under your own work type. Nobody ever does it
there, though the same job still gets done under Hauling. Nothing appears in the log.

**Why.** Your Def names the other mod's class in `giverClass`, and that class checks which Def it belongs to: `def.defName` is not the
name it expects, so it answers "no job". Authors write such a check when a mod replaces another's job and must not hand it out twice.

**The fix.** Give your Def a small `WorkGiver_Scanner` of your own. It finds the other mod's Def by name, once, and passes every question
(`ShouldSkip`, `PotentialWorkThingsGlobal`, `HasJobOnThing`, `JobOnThing` and the rest) to that Def's `Worker`. It then works with
whichever class that Def carries, and does nothing when the Def is missing.

**Ours:** D'thorga Patches' Rearm and refuel, for the Hind, the Mongoose and the transport helicopters' flares, once Supplemental
Framework for VTOL Vehicle had taken their loading over. Found on 22 Dec 2026 by reading both mods' code while taking in the Apache, and
fixed in Patches 0.66.0.

## Number keys a window never gets

**What you see.** Your window says 1 to 9 do something, such as pick a tile, but 1, 2 and 3 change the game's speed instead (and 4 does too
in dev mode). Your window never sees those keys. Nothing appears in the log.

**Why.** Each frame, `UIRoot_Play.UIRootOnGUI` draws the map's own controls first. Its `GlobalControls` (on the globe, `WorldGlobalControls`)
reach `TimeControls.DoTimeControlsGUI`, which sets the speed for those keys and uses up the key press. Only after that does
`windows.WindowStackOnGUI` draw the windows. The speed buttons leave the keys alone only while a window pauses the game
(`WindowsForcePause`).

**The fix.** Don't give the number keys a job in a window that leaves the game running. The arrows, Enter and Tab reach your window, and
so does a key binding of your own (check that no one else uses its default first, as above). Taking the speed keys away with a patch
costs the player their speed keys whenever the window is open.

**Ours:** D'thorga Framework's `KitBoard`, and the Fleet tab's Board view built on it (Framework 0.843.0 and 0.845.0), said 1 to 9 picked the
first nine tiles. A session planning launch control found the fault by reading the code on 22 Dec 2026, before anyone saw it in play. The
owner chose to drop the number keys, and Framework 0.846.2 took them out.

## A test for "nobody" that is never true

**What you see.** A whole feature never happens, for anyone. There is no error and nothing in the log, and the rules behind it pass every test.

**Why.** The code asks "who has this town now?" and takes `null` to mean "nobody has occupied it". But that question falls back to the owner when
there is no occupier, so it answers for every town and the test for `null` is never true. The name reads as if it answered the other question, and
a condition that is always false looks just like a patient world.

**The fix.** Ask the yes-or-no question by its own name (`Occupied(town)`), and keep "who has it" for when you want a name. When a feature waits on
several conditions at once, log which of them said no, so "always no" shows up.

**Ours:** D'thorga Industry's halls. No town could start one from 0.2.0 on, and any hall made another way would have closed at the next quadrum. Found on
23 Dec 2026 by reading the code before copying it, and fixed in Industry 0.4.1; `tests/test_town_occupied_question.py` refuses the pattern.

## A vehicle inside a vehicle: bare, with frozen people

**What you see.** Your trailer or helicopter carries another vehicle. It is drawn without its fittings, and whoever sat inside it stops being
hungry or tired and is missing from the caravan. Nothing appears in the log.

**Why.** A thing kept in your comp's container is not on a map, so the game no longer runs it. Pictures a comp laid at `PostSpawnSetup` were taken off
at `PostDeSpawn`. A caravan lists only the people aboard its own vehicles (Vehicle Framework's `VehicleCaravan.RecacheVehicles`), and a pawn in no
caravan and on no map has its needs stopped.

**The fix.** Whoever holds a thing answers for it. Lay the pictures again for the carry, but don't call the held vehicle's `PostDraw`: Vehicle
Framework's fuel comp reads the map there. Add the people to the caravan's list after it is rebuilt, and tick their seats yourself. With D'thorga
Framework, make your comp an `IPhobosVehicleHolder` and draw with `CarriedLooks.Draw`; it does all of this.

**Ours:** the hitch, the recovery tow and the sling. Found on 24 Dec 2026 by reading the code for a new trailer, and fixed in Framework 0.898.1.

## An empty crate in a trader's stock

**What you see.** A null reference in `MinifiedThing.CanStackWith`, under `Settlement_TraderTracker.RegenerateStock`. It comes now and then, whenever
something first asks what a town has for sale, and the error names whoever asked. From a colony's 30th day the next tick throws the broken stock away,
and a load drops empty crates, so you won't find one afterwards.

**Why.** Your buildings pack into a crate Def of your own (their `minifiedDef`), and that crate has a trade tag or a thing category. A stock line that
goes by tag or category then picks the crate itself, and the game makes it with `ThingMaker`, with nothing inside. The game packs the shop's real buildings
last, into that same Def, and when one is added after the empty crate the two are compared. An empty crate alone goes in quietly, and
fails when its name is read.

**The fix.** Put trade tags and thing categories on the buildings and leave the crate bare, as the game's own `MinifiedThing` is. If the crate must have a
category, make sure no stock line for it can sell: Combat Extended's packed turrets have one, and its lines for it make a count of 0, so traders only buy.

**Ours:** D'thorga Signals and Society's packed wire antenna, given the antennas' trade tag with them on 14 Dec 2026. The trade net met it on 27 Dec 2026,
and 0.559.1 took the tag off; `tests/test_def_checks.py` refuses it now.

## One broken item that stops the whole round

**What you see.** A red error from your own daily or hourly code, on a day when some mod's item is broken. Everything your code would have done after
it in that call doesn't happen either, and nothing says so.

**Why.** Reading a thing runs its mod's code. `MarketValue` and `LabelNoCount` can throw, and so can a town's `StockListForReading`, which makes the
stock when first asked. The game catches an error in `GameComponentTick` only round the whole call, so the first one ends it.

**The fix.** Put the `try` round each item and each town, not round the loop. Log the error in full once, with whose item it was, leave that one out and
go on. Never catch it in silence, and still look for the broken item: the guard only keeps the damage small.

**Ours:** the evening trade net. On 27 Dec 2026 the empty crate above, in one town's stock, silenced every town and skipped the rest of that hour's
radio work. Guarded in D'thorga Signals and Society 0.571.1 (`TradeNetRule`, `RadioTradeNet.CallOut`).

**The same gap in three more places**, found by reading the code and not seen in play: the market circular, where one town's goods lost the prices of all;
the credit unions' daily round, where one lost every other town's dividend and all the loans; and the caravan below. By then it was a guard to write
four times, so it's written once: `SellerGoods.Ask` in D'thorga Framework 0.945.2 reads a town's goods for all of them, and Signals and Society
0.572.2 uses it. **When you mend a gap like this, search your code for the same call** and mend every place together.

## An error after an incident sends it again

**What you see.** A trade caravan arrives, and then the same one again on the next tick, and the next, each with a red error. Or only the error, and the
storyteller carries on as if nothing had come.

**Why.** You patch an incident's `TryExecuteWorker` with a postfix, and the postfix throws. The incident is over by then: the people are on the map. But
the error goes on up through the game's `IncidentQueue`, which takes an incident off its list only after the call comes back. A queued one, such as a
trader who was asked for, is still on the list, and it's still due. Code of your own that sends an incident and then crosses it off has the same gap.

**The fix.** Let no error out of a patch on an incident. Put one `try` round everything your postfix does, log the error in full, and let the incident
stand as it came. When your own code keeps a list of what to send, cross each off before you send it.

**Ours:** D'thorga Signals and Society's newspaper, whose postfix takes goods out of a town's shop for the caravan to bring. One broken item there would have done it.
Found by reading the code and not seen in play; guarded in 0.572.2 (`GazetteTowns.CaravanCame`).

## A detector that measures itself

**What you see.** A machine that listens, senses or measures gives a poor reading wherever it stands. While you place it the reading is good, and once it's
built it's bad, so it looks as if the spot was at fault.

**Why.** The machine is also one of the things being measured. It draws power, so it makes noise (or heat, or pollution), and it reads from its own cell, where its
own share is as strong as it can be. Everything around it is lost under that. Before it's built it isn't in the sum, so the preview is right.

**The fix.** Leave the asking thing out of its own sum, or give things that measure no output of their own. Then compare the reading before and after
building on one spot: the two should be about the same.

**Ours:** D'thorga Signals and Society's great dish telescope heard its own power supply from 0.193.0 on: about 21,000 K of noise where its place alone gives about 180. Tracking beams,
satellite dishes and the bounce array did the same, more quietly. An assessment of every noise source found it on 27 Dec 2026, from a tape in a save that read exactly the
loudest a machine may be, and 0.563.1 made what listens quiet. `python scripts/machine-noise.py colony` now warns of it.

## A rule for turrets that another mod's guns never meet

**What you see.** Something you do for turrets works on the game's own and on most mods', and never on one mod's guns. There's no error.

**Why.** `building is Building_Turret` asks what a thing was built on, not what it does. A mod can write its gun straight on `Building`, with a target and a barrel of its
own, and the test is then quietly false. A `false` that means "not idle" reads just like a gun that is always firing.

**The fix.** Before you name another mod's thing in a rule, read what its class derives from. If it isn't the class your rule asks for, use a rule that doesn't ask, or read
that mod's own field in a tie-in.

**Ours:** the missile-defence guns of the IRBM mod counted as radio noise at full power day and night from 0.158.0 on, in a rule written for them by name. Found on 27 Dec 2026 by
reading their class, and fixed in 0.563.1 with the rule doors use, as they wait nearly all the time.

**The other way round:** a rule for guns that also catches what is no gun. A flight mod's searchlight is a turret with a range of 40, so our rule that a gun must reach the ground from the air
stopped the lamp being aimed. Fixed on 30 Dec 2026 (Framework 0.1007.2). Before you patch every turret, list the ones that never fire.

## A speed-up counted twice

**What you see.** A machine works far faster than its description says. There's no error, and everything else about it is right.

**Why.** Time taken is work divided by rate. Make the rate ten times higher **and** the work ten times smaller, and the machine is a hundred times faster. Each change
looks right on its own.

**The fix.** Change one of the two. Then work out one real case by hand, from the Def to the finished item, and compare it with the words players read.

**Ours:** one change on 9 Nov 2026 gave the drill rig a rate of 10 and cut its work for a unit of deepchem from 60 to 6. Its description was found to be wrong on 28 Dec 2026, and
checking the true figure in the code showed the fault. Framework 0.914.2 put the work back to 60.

## A caravan looked for in the wrong part of the save

**What you see.** A script that reads saves finds no caravans, or judges a vehicle nobody is with as if it were in one.

**Why.** A caravan saves only references to its pawns. The pawns themselves, vehicles too, are under `world/worldPawns`. A vehicle saved inside a world object is one **left
parked** on the world map, by Vehicle Framework.

**The fix.** Look in `worldPawns` for a caravan's own. And check that the thing you're judging really happened: a heater switched on isn't a heater burning.

**Ours:** a check of the night heater read one parked tractor for five days. It called the heater good while the weather was mild and faulty once it turned cool. Framework 0.914.4
saves when the heater burned, and the check reads that.

## Debug files switched off too late

**What you see.** Building takes just as long when nothing changed, and every DLL is written again each time. Now and then something reading a DLL finds it missing or
locked, because a build is replacing it at that moment.

**Why.** `Directory.Build.targets` is read after .NET's own build files have decided that a `.pdb` file will be made. `<DebugType>none</DebugType>` there still stops the
file, but the build goes on expecting it. It never finds it, so it takes the project as out of date and compiles it again.

**The fix.** Put that line in `Directory.Build.props`, which is read first, or in the project file. Then build twice: the second build should leave the DLL's time alone.

**Ours:** all 40 of our projects compiled again at every check before a commit, and checks running beside them met DLLs half replaced and failed at random. Fixed on
28 Dec 2026: the checks went from 206 seconds to about 75, and the ones that read our DLLs now wait for the builds.

## A vehicle one cell off the building it replaces

**What you see.** You spawn a vehicle where a building of the same size stood. Facing north or east it lies right. Facing south or west it lies one cell off, into a wall or over a pipe. Sizes
that are odd both ways are always right.

**Why.** A thing an even number of cells wide has no middle cell, so the game picks one side of it, and which side depends on how it faces. For a vehicle, Vehicle Framework works out the cells as if west
were east and south were north. A building of that size facing the same way covers the cells on the other side.

**The fix.** Don't work it out yourself. Set the vehicle's `Rotation` and `Position` before you spawn it, read `OccupiedRect()` (Vehicle Framework answers it for vehicles), and compare that with the
cells you want. If they differ, try the eight cells round it. D'thorga Framework has this as `Footprints.CellCovering`.

**Ours:** a ship built in a dock takes the place of its frame. Our own submarine is 9 by 45, odd both ways, so it never showed. It was found by reading the code when the dock was opened to other mods'
ships, and fixed in Framework 0.945.0.

## Goods that vanish where a building lands

**What you see.** A button of yours puts a building on the map at once. Steel or meals lying there are gone, with no message and no error.

**Why.** `GenSpawn.Spawn` clears the cells for a building nobody can walk through, and by default that destroys goods too. The game's own construction never meets this: haulers carry goods away before a
frame goes up.

**The fix.** Pass `WipeMode.VanishOrMoveAside`, which puts goods down beside the building. Checking for a building or a person in the way isn't enough: goods are neither.

**Ours:** the button that lays a submarine down in a dry dock, from Framework 0.934.0. A dock floor is just where people leave a hull's steel. Found by reading the code, and fixed in 0.945.1.

## An extension that is there twice

**What you see.** A Def of yours takes another as its parent and gives its own `modExtensions`. It behaves exactly like its parent, and nothing is said in the log.

**Why.** A list in a child is added to its parent's. The Def then has two extensions of the same class, the parent's first, and `GetModExtension` returns the first it finds.

**The fix.** Write the child's list as `<modExtensions Inherit="False">`, and repeat in it whatever you still want from the parent. The same goes for `comps`.

**Ours:** Framework 0.945.0 let other mods make a dry dock from our gate, and told a gate with this mistake to add the pumps it had already written. Since 0.945.1 the log names the mistake itself.

## A picture hidden under your own tiles

**What you see.** You give a building a picture for one state, and it never appears. The game finds the picture, and there's no error.

**Why.** Everything a building prints goes into the map at an altitude. The game's look for an unfinished frame is made of tiles printed above everything built. A picture printed as well, at the
building's own altitude, lies under them.

**The fix.** Print one or the other, not both. If you want both, give the picture the higher altitude yourself.

**Ours:** the frames of our builds in stages could take a picture for each stage from the start, and would have hidden it. No stage had a picture yet, so nobody saw it. Fixed in Framework
0.945.0.

## One text, filled by several callers

**What you see.** A red error, `Could not resolve symbol "MACHINE" for string ...`, and an alert or message that stops working for one kind of thing only: vehicles, say, and never buildings.

**Why.** The text's key is chosen in XML, and more than one piece of code fills it in. Each names the placeholders it needed when it was written (`{VEHICLE}` in one, `{MACHINE}` in another). A
text written with one caller in mind breaks in the other. A check that compares a key with its C# call can't see it, because the key is data.

**The fix.** Fill the text in one place that names every placeholder such a text may ask for, and send every caller through it. Then hold the texts to that one list with a test.

**Ours:** when vehicles and buildings came to share one hydraulics model (Framework 0.784.0), its texts said `{MACHINE}`. The vehicles' "need attention" alert named only `{VEHICLE}` and
`{SYSTEM}`, so a vehicle low on hydraulic fluid broke the alert. Found on 28 Dec 2026, when the test list took a row back for it. Fixed in Framework 0.958.1: `MachineAttention.Words` fills
every stage text, and `tests/test_stage_words_placeholders.py` holds the texts to its three names.

## A gun upgrade on a vehicle that cannot hold a gun

**What you see.** A vehicle's upgrade that adds a gun is paid for, built and shown as fitted. The vehicle has no gun, no button for one and nothing drawn. The log has one red error from the
moment it was fitted, `[VehicleFramework] Unable to unlock Vehicles.TurretUpgrade`, with a `NullReferenceException`, and nothing after that.

**Why.** Vehicle Framework keeps every gun of a vehicle in one comp, `CompVehicleTurrets`. A vehicle with no gun as built does not need it, so its Def leaves it out. A `Vehicles.TurretUpgrade`
then has nowhere to put its gun: it throws, Vehicle Framework catches the error, and the node is still written down as fitted. It mounts a node's guns only at that one moment (after a load it
reads them from the save), so adding the comp to the Def later does not help a vehicle already fitted.

**The fix.** Give every vehicle whose upgrade tree can add a gun an empty `<li Class="Vehicles.CompProperties_VehicleTurrets" />` in its `comps`. Check it without the game: for each tree with
a `TurretUpgrade`, find the vehicle that names the tree and look for the comp.

**Ours:** the C-27J Spartan's gun kit and the survey truck's smoke dischargers, found on 28 Dec 2026 when the owner fitted the kit and saw no gun. The Osprey had the same fault on 19 Nov 2026;
it was fixed for that one vehicle, with no check, so it came back twice. Fixed in D'thorga Vehicles 0.184.1. `scripts/check-upgrade-trees.py` now refuses such a tree, and D'thorga Framework
0.958.2 mounts the missing gun on a vehicle already fitted, when its save is loaded (`FittedGunMend`).

## A vehicle taken apart that tells its comps it vanished

**What you see.** A vehicle is taken apart, and things your comp held on it are gone: weapons on its stations, a pitched camp, a load set out beside it. Your comp's `PostDestroy` drops them for
`DestroyMode.Deconstruct`, and the code looks right. Nothing is in the log.

**Why.** Vehicle Framework's `VehiclePawn.Destroy` hands on only two modes. "Vanish" and "killed" go through; every other mode (deconstruct, refund, cancel) becomes "vanish" before `Pawn.Destroy`
runs. It drops the vehicle's cargo itself, so its own things are safe, and a comp's `PostDestroy` and `PostDeSpawn` hear "vanish": the same as for a vehicle that was sold or drove off the map.

**The fix.** Put a prefix on `VehiclePawn.Destroy(DestroyMode)` that keeps the mode asked for against the vehicle, and a finalizer that forgets it. In `PostDestroy` and `PostDeSpawn`, read that
mode where there is one, and the mode you were handed otherwise. A vehicle that only leaves the map (a gravship lifting it, with "will replace") is de-spawned directly and hears the true mode.

**Ours:** three comps read a mode they never heard, found by reading the code on 28 Dec 2026: an aircraft's hung weapons were destroyed, a pitched camp was packed into a vehicle about to be
gone, and a set-out trailer lost what it held. Fixed in Framework 0.958.3: `VehicleAccess.ModeOf` gives the true mode, and `tests/test_vehicle_destroy_mode.py` refuses a vehicle comp that
reads a hidden mode without asking it.

## A place looked up after the thing left it

**What you see.** The last of a set behaves differently from the rest. The last bomb off a pylon is drawn leaving from the middle of the aircraft; the others leave from the pylon.

**Why.** The code takes the thing out, then asks where it was. A list of "places that hold something" no longer has the place once its last thing is gone, and the look-up falls back to a
default. With two or more things there, the look-up still finds it, so most tests pass.

**The fix.** Read everything you need about where a thing is before you take it. Hand what you read on as an argument, so the later step cannot look it up again.

**Ours:** an attack run's release, found by reading the code on 28 Dec 2026 and fixed in Framework 0.958.3.

## Two comps that each do one shared job

**What you see.** Something runs at twice its speed on one kind of thing only: hunger, rest and bleeding for people sitting in a vehicle that a certain carrier holds.

**Why.** The job belongs to the carrier ("tick everyone in the vehicles I hold"), but it was written as a helper that each holder comp owns and ticks. A carrier with one such comp is right. One
with two (a hold and a sling) runs the whole job twice, since each helper walks everything the carrier holds, not only what its own comp holds.

**The fix.** Either make each helper walk only its own comp's things, or let the first to ask in a tick do the work and the rest stand down: a static tick number and a set of carrier IDs is
enough. Then check every Def that could carry two of the comps.

**Ours:** the tiltrotor, which has a hold and a sling. Found by reading the code on 28 Dec 2026 and fixed in Framework 0.958.3.

## An arrival that ends the flight before it checks the place

**What you see.** An aircraft sent to a camp or a quest's site never arrives and is nowhere: not on a map, not in flight, not in the world's lists. Its crew are gone with it.

**Why.** Vehicle Framework's `ArrivalAction_LoadMap.Arrived` calls its base first, which destroys the flight's world object, and only then asks `Find.WorldObjects.MapParentAt` for the place. A
place that left the world while the aircraft was on its way (a camp with a time limit, a site that ended) gives null, and the method returns with the vehicle held by nothing.

**The fix.** In your own arrival action, override `Arrived` and look for the place yourself before calling the base. With none, leave the aircraft in flight, tell the player, and send it home.

**Ours:** the mission arrival, found by reading the code on 28 Dec 2026 and fixed in Framework 0.958.3.

## `break` where `continue` was meant

**What you see.** A thing is left out, but only when another thing comes before it in a list. Change the order (load a different save, build things in another order) and it works.

**Why.** Inside a loop over mixed cases, a line gives up on the first case that cannot work: "this map has no antenna, so stop". That is true for things that need the antenna, and wrong for the
ones later in the list that do not.

**The fix.** For each early exit in a loop, ask whether it ends the matter for every later item, or only for this one. Write `continue` unless you can say why no later item could differ.

**Ours:** a linked vehicle standing at a colony with no antenna was not counted as home there, when a linked vehicle elsewhere came first. Found by reading the code on 28 Dec 2026 and fixed in
Signals and Society 0.579.1.

## Several haulers each fetching the whole amount

**What you see.** A building wants 60 steel. Three colonists each walk off for 60, the first to arrive delivers it, and the other two carry theirs back or drop it.

**Why.** A work giver that lets several pawns serve one target (as it should) gives each of them a job for everything still missing. What is missing only changes on delivery, so every job given
before the first delivery asks for all of it.

**The fix.** Before giving a job, count what other pawns are already bringing: for each pawn on your delivery job to the same target, its job's count and what it carries. Ask for the rest, and
give no job when the rest is nothing. The game's own construction deliveries do the same.

**Ours:** building upgrades, found by reading the code on 28 Dec 2026 and fixed in Framework 0.958.3 (`BuildingWorks.AlreadyComing`).

## A machine left out of the round keeps last round's figure

**What you see.** A pump with no power shows the flow of its last working hour, and its power draw stays at the working figure.

**Why.** An hourly round works out each machine's figures from what it did. A machine that is off is skipped early, as it has nothing to do, so nothing writes its figures at all, and they stay
at whatever the last working round left.

**The fix.** Give every machine a turn in the round. The ones that did nothing are told so, and set their figures to "stood still".

**Ours:** the pumps of a pipe on the world map, found by reading the code on 28 Dec 2026 and fixed in Framework 0.958.3.

## What a comp holds goes nowhere by itself

**What you see.** A vehicle or building is destroyed or taken apart, and what one of its comps held is simply gone: no items on the ground, no error. Or the reverse: taking it apart
destroys things a player would expect back.

**Why.** `Thing.Destroy` tells whoever holds the thing that it is gone, calls each comp's `PostDestroy`, and stops there. It never looks inside a comp's `ThingOwner`, so nothing drops
those things and nothing destroys them either: they are left held by a comp nobody can reach. A load kept as a number (litres in a tank) is lost the same way. The game's own holders
(a casket, a transporter) each empty themselves in their own code; a comp of yours has to as well. It is easy to write the "destroyed" case and forget the
others, or to write none because the comp "only carries" things.

**The fix.** For every comp that holds things, or a load as a number, write down what becomes of the load for each way its parent can end: killed, taken apart, given back, sold or flown
off. Then put it in `PostDestroy` (or, for a Vehicle Framework comp, `OnDestroy`, which runs while the vehicle still stands on its map). Drop with `TryDropAll(parent.Position,
previousMap, ThingPlaceMode.Near)`; `parent.Position` is still good there. Never destroy for want of room what a player could have kept: put it somewhere it can be fetched from.
Then write a test that lists every such comp and fails for one with no ending at all.

**Ours:** found by reading on 28 Dec 2026 and fixed in Framework 0.959.0. A tank had no ending at all, so its load vanished; chaff, flares and ammunition waiting to be loaded were destroyed
even when their aircraft was taken apart; and a trailer still on the tow bar was destroyed with its tractor, cargo and riders too. `tests/test_vehicle_destroy_mode.py` now reads every
vehicle comp that holds things and refuses one that neither sets its load down nor is named in its table with the reason.

## A search centred on a thing that is not there

**What you see.** Something is set down far from where it should be, or the code says there was no room when the ground was plainly clear. With bad luck the place is a cell number
from another map.

**Why.** A thing that is held (carried, slung, inside a container) keeps the `Position` it last stood at, and a thing just taken off the map keeps its own. A helper written as "find a
spot near this vehicle" asks the vehicle for its place; called once the vehicle is gone or held, it may quietly fall back to another thing's place, such as the load's, which is the
cell the load was lifted from days ago.

**The fix.** In `PostDestroy`, take the centre from `parent.Position` and the map from `previousMap`, and pass both to the search as arguments. A helper that takes a thing and reads
its place should refuse a thing that is not spawned, not guess.

**Ours:** a helicopter destroyed with a load on its sling. The load came down where it had first been picked up, or was destroyed when that place had no room (Framework 0.959.0).

## Goods put down as a gravship lifts

**What you see.** After a gravship takes off, materials lie on the ground where a building of yours stood, and the work they were brought for has been called off aboard.

**Why.** A gravship takes each thing off its map with `DeSpawn(DestroyMode.WillReplace)` and spawns the same thing again where it lands. A comp whose `PostDeSpawn` tidies up ("the
building is leaving, put down what was brought for its upgrade") runs for that too. The goods become new stacks on the map being left, after the ship has already listed what it
takes. The mode alone cannot tell you: a building replaced by a blueprint leaves with "will replace" as well, and its goods should be put down.

**The fix.** The ship calls `Thing.PreSwapMap()` first, which sets `BeingTransportedOnGravship`. Ask it in `PostDeSpawn`, and when it is true leave work under way and its goods as
they are: the thing comes back with them. If you lift things yourself (a room that closes), call `PreSwapMap` and `PostSwapMap` as the ship does, so every mod's comps can tell.

**Ours:** building upgrades, a machine's service, a plant's mending and a vehicle's upgrade queue (Framework 0.959.0: `BuildingWorks.GoesAlong`, held by
`tests/test_work_goes_along.py`).

## A tooltip the game built once

**What you see.** You change a research project's description in play (to add a line about progress, say). The research tree's tooltip goes on showing the words from the first time
the mouse was over the project, even after another save is loaded.

**Why.** `ResearchProjectDef.GetTip` puts the tip together once and keeps it in a private field, `cachedDescription`. A Def lives as long as the program, so the kept tip outlives the
game it was built in. Other Defs keep built text the same way.

**The fix.** When you change words the game may have built on, empty what it kept (here, set that field to `null` through `AccessTools.FieldRefAccess`), and only when the words
really changed. Better still, leave the Def's own text alone and show your line somewhere you draw yourself.

**Ours:** research studied faster from an example (`ResearchStudy.Look`), fixed in Framework 0.959.0.

## Picking one out of a sample

**What you see.** A line you are waiting for in a log, or a note a check needs, never appears, though the code that writes it runs every time.

**Why.** To keep a log short, a kind of line is cut to its first ten in a session. Later somebody waits for one particular line of that kind (the one for the radar, among every
machine's), found by its words. Which ten are written depends on the order the code reaches things in, so the one wanted may never be among them.

**The fix.** A sampled line shows that a thing works, nothing more. Give a thing you need to see a line or a key of its own, outside the sample, and test that nothing picks from a
sampled kind by its words.

**Ours:** a test row waited for a radar among about 950 noisy machines after their note was sampled on 23 Dec 2026 (found 28 Dec 2026; `tests/test_test_evidence.py` now refuses it,
and the row's own answer waits for the owner).

## Lists that name files after the files moved

**What you see.** Nothing, at first. Much later a tool writes a file into a folder that no longer ships, or skips work because "the file is missing".

**Why.** When folders are reorganised, code moves with the compiler's help and the files move with it. Data that names those files by path (a request for a picture, a list of
textures to check) is plain text that nothing compiles, so it goes on pointing at the old place.

**The fix.** After a move, search every data file for the old folder's name. Then add a test: each path such a file names either is a file, or no file of that name exists anywhere
else (which means it is not made yet, not moved).

**Ours:** 62 paths in 17 picture requests after code and textures left the Framework's core on 28 Dec 2026 (`tests/test_request_paths.py`).

## An aircraft in flight that counts as parked

**What you see:** things meant for a parked vehicle turn up on the ground an aircraft flew over. In our case, patches of hidden power conduit in the middle of nowhere, and an aircraft whose battery never charged although it
stood on a powered grid.

**Why:** we asked "is it on the map, and is its pather not moving?". Mods that fly aircraft over the map keep them spawned and move them by setting their position. The pather never moves, so an aircraft at full speed answers
"parked". Ours laid its conduits under itself in the air. It then landed elsewhere and never looked at them again, because our code only ever added missing pieces. The first piece in its list was its power meter, and that one
now stood on a dead patch.

**The fix**, in two halves:

- Ask whether it is in the air as well. Each flight mod has its own sign for that, so keep the question in one place.
- **Anything a moving thing lays down must check, each time it looks, that what it laid still lies beneath it.** That also mends old saves, and covers every other way a vehicle can come to stand somewhere else.

## A gun with everything it needs that never fires

**What you see:** the gun shows, it has rounds, its gunner sits at it, enemies are in range, and nothing happens. There is no error.

**Why, first:** a `VehicleTurret` with `<autoTargeting>true</autoTargeting>` may aim by itself, but whether it does is a switch, `AutoTarget`. Vehicle Framework turns that switch on for other factions and leaves it off for the
player's own. It is written to a save only while on, so look for `autoTargetingActive` there. If it is missing, the gun is not looking for anything.

**Why, second, for a vehicle that flies over the map:** Vehicle Framework asks the game's `CanSee`, which draws a line along the ground from the cell beneath the vehicle, so any wall hides the target. Combat Extended has the same
trouble in another place: a shell starts at the `shotHeight` in the gun's Def, chest height for a turret on a truck, and hits the first wall.

**The fix:** set `AutoTarget` once, as the gun is fitted, never at every load, or you overrule the player. For the flying case, answer "yes" after `CanSee` says no when your vehicle is in the air and no roof covers the target, and
raise `shotHeight` for the length of that one shot. Combat Extended draws a shell north of its place by its height, so do not use the true height of an aircraft.

## An empty list that says "none"

**What you see:** a line such as "In place of: none." on things it has nothing to do with, or a message about "none".

**Why:** the game's `ToCommaList` returns the translated word "none" for an empty list, never an empty text. A test such as
`!text.NullOrEmpty()` is then always true.

**The fix:** ask for an empty text, or test the list before making the words.

```csharp
string rivals = others.Select(o => o.label).ToCommaList(emptyIfNone: true);
if (!rivals.NullOrEmpty()) DrawLine("In place of: " + rivals);
```

Ours was in every building's Upgrades window, and showed the first time that window was drawn without the game.

## "Never" that comes round every tick

**What you see:** something that ought to do nothing does its work every tick. In the case we met, a vehicle with two fuel tanks and a small hole in one of them ran dry in under a minute.

**Why:** a method worked out how many ticks lie between two events, and answered `-1` for "never". Its caller asked the usual question, `TicksGame % interval == 0`. Every whole number divides by -1 with nothing left over, so
"never" became "always". Zero is no better: it throws a `DivideByZeroException`.

**The fix:** test for "never" before the division, or answer with `int.MaxValue`.

```csharp
if (interval <= 0 || Find.TickManager.TicksGame % interval != 0) return;
```

A test with one tank could not show it, as nothing was asked until a tank leaked, and then the only tank was the leaking one. **When a rule runs over a list, test it with one that applies beside one that does not.**

## One question with two answers

**What you see:** the same thing has one figure in one place and another elsewhere, with no error. In our case a helicopter weighed 6.5 tonnes in the air, and its wreck 78 tonnes on the hook that came to fetch it.

**Why:** the method that worked out the weight took the vehicle's Def and two more things, both allowed to be `null`. Those two held the real weight. Code that had a vehicle in hand passed them. Code that had only the
Def (a wreck, a build cost, an upgrade's price) passed `null, null`, which compiles, and got the rough answer kept for vehicles nobody has weighed.

**The fix:** ask for the least a caller can have, and look the rest up inside.

```csharp
// Before: every caller has to know that null means "roughly".
public static double KerbFor(VehicleDef vehicle, DrivetrainDef? drivetrain, ParameterSet? overrides)

// After: nobody can leave anything out.
public static double KerbOf(VehicleDef vehicle)
```

Whenever `null` is allowed for an argument, search for the calls that pass it, and ask of each whether the caller knew what it gave up. Ours was in three places at once. Fixed in Framework 0.1007.3.

## A base figure changed, and the amounts added to it left alone

**What you see:** another mod's upgrade gives far more, or far less, than its description says, and only while your mod is on. Nothing is in the log.

**Why:** an upgrade is often written as a flat amount: `+1` on a flight speed of 10, "about 10% faster". Your mod puts another figure in place of the 10, such as a real cruising speed that comes to 3.65. The `+1` is still added,
and is now 27%. Vehicle Framework makes this easy to miss: it adds an upgrade's amount after every `VehicleStatPart`, so a stat part of yours never sees it.

**The fix:** whatever share you change the base by, change the added amounts by it too.

```csharp
float share = newBase / authoredBase;                 // 0.365
float added = vehicle.statHandler.GetStatOffset(stat); // 1
result += added * (share - 1f);                        // the 1 already added becomes 0.365
```

Do it where the figure is worked out, not in the other mod's Def, so that switching your change off puts everything back. Then look for places that show the amount to the player, and mend those as well: the upgrade's own tab still said "+1.0".

**Before you rescale a figure of somebody else's, search for everything that adds to it.** Ours was the real speeds of aircraft between places, from 9 Dec 2026 on. Fixed in Framework 0.1007.4.

## The cold of a box taken for the air around it

**What you see:** a person or an animal chooses a badly wrong place because its temperature looks right. In our case, running from burning air, they could stop at a freezer right beside the fire.

**Why:** the game has two methods that sound alike. `GenTemperature.GetTemperatureForCell` (and `cell.GetTemperature(map)`, which calls it) is the one everybody asks, so mods with fridges patch it to answer for what lies inside
them. `GenTemperature.TryGetTemperatureForCell`, which the first one calls, works out the air of the room or the open. One such mod answers -5 °C for the cell its freezer stands in, and never lets the game's method run. Its
freezer can be stood on, so the cell counted as a place to go.

**The fix:** decide which question you are asking. For a thing lying in the cell, ask the first. For the air a person stands in, ask the second.

```csharp
if (GenTemperature.TryGetTemperatureForCell(cell, map, out float air) && air > tooHot) continue;
```

The same goes for a patch: we add a fire's heat to the second method, so it stays out of those freezers. We had written that down as a fault of ours. It is right: a fire in the kitchen should not thaw what is inside a working freezer. **Before you mend a
"missing" effect, ask what the other mod's answer means.** Fixed in Medical 0.57.3.

## A score that never comes back to nothing

**What you see:** older colonists carry a condition for years after what caused it has healed. Younger ones get over it, so it looks like bad luck. Nothing is in the log.

**Why:** the condition heads for a target worked out from a score, and the score adds things together. Ours is a real one used for burns: age, plus the percent of the body burned. It was made for patients who *are* burned. With no burn left
it still gives a 67-year-old 67 points, and our scale starts at 36.

**The fix:** ask first whether the cause is there at all, and only then how bad it is.

```csharp
float target = burned < 0.15f ? 0f : TargetFromScore(age + burned * 100f);
```

**Test a formula with its cause at nothing**, for the oldest, the smallest and the sickest it can meet. Our tests tried a 20-year-old with a small burn, whose score is under the scale, and so they passed. Ours was burn shock. Fixed in Medical 0.57.4.

## A sickness of flesh on a part that is not flesh

**What you see:** a colonist with artificial eyes has a cataract on each. Nothing is in the log, and the health tab shows the artificial eye and the cataract on one line.

**Why:** the code looked for the body's eyes by their kind and gave each a cataract. A body part is still there once an artificial one is fitted: only a condition says what fills it. The game's own ageing asks before it gives
anything. Code that adds a condition itself has to ask too.

**The fix:**

```csharp
if (pawn.health.hediffSet.PartOrAnyAncestorHasDirectlyAddedParts(part)) continue;
```

It is true for the part itself and for anything under a fitted part, such as the hand of an artificial arm. **A save can hold what the fault already gave**: take it away once at load, and only what the game itself could never have
put there. Ours was radiation's late effects. Fixed in Medical 0.57.5.

## A building that ticks inside its crate

**What you see:** "Exception ticking world pawn Muffalo", once, while a caravan travels. The game then hides every further error from that animal. The trace ends in a comp of yours, though no building of yours stands anywhere near.

**Why:** a thing ticks what it holds, and a packed building is held by its crate (`MinifiedThing`, which ticks normally). So its comps tick in a stockpile, in a pod and on a pack animal. `parent.Spawned` is false and `parent.Map` is
`null` there, and the error travels up through the crate to whoever carries it.

**The fix:** ask first, in `CompTick`, `CompTickRare` and `CompTickLong` alike:

```csharp
public override void CompTickRare()
{
    base.CompTickRare();
    if (!parent.Spawned) return;
    Fill();
}
```

**Look at every building that has a `minifiedDef`**, not only the one in the log. Ours was the water bottle tap. Fixed in Water Tap 0.6.2. `tests/test_packed_buildings_tick.py` now lists each such tick of ours that has no check, so a new one is read by somebody.

## Your own home taken for a town

**What you see:** "Tried to get relation between faction House D'thorga and itself", when a player with two homes uses something meant for towns.

**Why:** a player's home on the world map is a `Settlement`, as a town is. Only its faction tells them apart, so `place is Settlement { Faction: { } faction }` is true for both. Goodwill, hostility and relations with oneself do not exist, and the
game says so in red.

**The fix:** ask for somebody else's settlement by name.

```csharp
if (place is Settlement { Faction: { IsPlayer: false } faction } town) AskTheTown(town, faction);
else AskOurOwn(place.Map);
```

**Test anything that is for towns with a second home of your own.** Ours was a patient's readings sent from home to home. Fixed in Signals and Society 0.634.0.

## Polished metal cut away with its white background

**What you see:** a picture painted on white comes out with holes where its metal shines, real gaps that are still white, and a hair of white all the way round it. On a dark floor it shows at once; on a white page you would never
know.

**Why:** "clear every pixel that is nearly white" cannot tell a shine from the background, as both are nearly white. It works for years on dark things, and fails on the first pale or polished one. The hair of white has a cause of its own: an
outline fades into the background over three or four pixels, and each of those is part outline and part white. Kept whole, they make a pale line.

**The fix:** two rules, neither of which asks how bright a thing is.

- **A gap is ringed by the outline; a shine fades out through grey.** So a white patch is background only where nearly all of its edge has something dark within three pixels. In twelve pictures every true gap came to 0.98 or more, and we cut from 0.95.
- **Follow the outline's fade inward for as long as it darkens, and take the white out of it.** A pixel that is half white becomes half clear, in the outline's own colour. Stop where it gets lighter again: that is the thing itself.

```python
share = (WHITE - light) / (WHITE - DARK)             # How much of this pixel is outline.
colour = (pixel - 255 * (1 - share)) / share         # The outline's own colour, with the white taken out.
alpha = share
```

**Look at every cut picture at its full size, on a strong colour that is not in it**, such as green. White on white, or a small picture on a grey page, hides all of this. Ours were six machines of steel and white enamel, shown to the owner with holes in them;
the paintings themselves were whole, and only the cutting had to be done again. The cutter is `scripts/art/painted_cutaway.py`, and a request asks for these rules with `art_plan.gaps` set to `outlined`.

**White of the thing's own can be ringed by an outline too**: a clipboard's paper, an enamel door, a radar dish. No rule tells those from a gap, so somebody has to look. Ours has a second way for them, `outer`, which cuts only the outside. We then measured
every older picture against a cut made this way, and mended 157, then 54 more: vehicles, farm machines, masts and hulls.

**Mending a picture that was worked on after it was cut** took three more rules, each learnt from a try that looked worse than the fault:

- **Never mix two cuts pixel by pixel.** Two cuts of one painting can lie half a pixel apart. Choosing the better of the two at each pixel made our seed drill's thin tow bars speckled. Keep the old picture whole, and take only its outermost ring from the new cut.
- **Keep the colours it ships with.** Our farm machines were recoloured after they were cut, and pixels straight from the painting brought the old orange back in spots.
- **The paint mask moves with the edge.** A new outline pixel takes no paint, and no painted pixel may be clear, or the game tints a rim of nothing.

## Catching these before players do

- **Run the game with only your mod and its hard dependencies**, as well as with your usual list. Missing-mod errors only appear
  that way.
- **Save, load, and check again.** Anything that depends on state should survive a load.
- **Watch the log in dev mode**, and run the translation report once in a while.
