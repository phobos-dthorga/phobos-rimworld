# Mistakes we've made, and how to avoid them

Real faults from the D'thorga mods (also spelt dthorga), written up so your mod can skip them. Each one says what you see, why it
happens and how to fix it. The game's behaviour described here was read from the code of RimWorld 1.7, by Ludeon Studios; the faults and fixes are ours.
Most came from one bug hunt, on 14 Dec 2026 ([its record](../development/bug-hunt-2026-12-14.md)).

## At a glance

| What you see | The cause | The fix |
| --- | --- | --- |
| Red "Could not resolve cross-reference" errors at start-up, only when another mod is missing | Your XML names that mod's Defs | `MayRequire` on the line, or move the line into that mod |
| The wrong text, with blank placeholders, in a letter or message | Two language entries with the same key | One key, one text; prefix every key with your mod's name |
| Something works until a save is loaded, then quietly forgets | A field with no `Scribe` line | Add the `Scribe` line in `ExposeData` |
| "Collection was modified; enumeration operation may not execute" | A list changed while `foreach` went through it | Loop by index, or loop over a copy |
| "Inspect string for ... contains empty lines" | One `AppendLine` too many | `Append`, like the lines beside it |
| Items lost when a building is taken down | The building held them as data, not as things | Give them back in `PostDestroy` |
| Something that should end never does, at the very end of a process | A filter hides the final state | Check what your filter leaves out |
| Words in a window run into each other, or a heading loses its first line | Labels drawn without measuring them | Measure, then move, cut or wrap what doesn't fit |
| A window meant to open on the main menu at start-up never does, with no error | It was opened before the game made the main menu | Wait for the main menu to settle, then open it |
| A vehicle sent off the map waits for ever, or vanishes where it stands | It was sent to a cell on the very edge, which a vehicle's body can't reach | Keep the cell a vehicle's padding inside the edge, and try other ways out |
| Shapes from the far side of the world show through the sea | Triangles drawn to face both ways | Wind each triangle one way, as the game's own tiles are |
| A friendly town shoots at an aircraft just after it takes off from that town | "Close" was a distance, with no direction | Count as coming in only what gets nearer, and let a place know what just left it |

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

## Catching these before players do

- **Run the game with only your mod and its hard dependencies**, as well as with your usual list. Missing-mod errors only appear
  that way.
- **Save, load, and check again.** Anything that depends on state should survive a load.
- **Watch the log in dev mode**, and run the translation report once in a while.
