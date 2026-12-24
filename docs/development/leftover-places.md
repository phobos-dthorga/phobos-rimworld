# Places left open after they have gone

Built in D'thorga Framework 0.883.0 (24 Dec 2026), at the owner's word: "Yes please, add the safeguard to D'thorga Framework".

## What happened

- The owner's gravship left a quest site while an InterRim Ballistic Missile (IRBM) recon satellite was still observing it. **The owner found the cause.**
- IRBM refuses the removal of any map a satellite observes (its prefix on `Game.DeinitAndRemoveMap`, read in its 1.6 code; the owner plays a 1.7 fork
  with the same patch). The site left the world map; its map stayed open.
- In the saves: the last whole one shows the satellite observing the site's tile; every one from the landing on holds the map with no parent.
- After the next load the map had no world tile. Looking at it threw every frame and gave a **black screen**, and `StorytellerTick` threw at it, which
  stops the storyteller's look for events there.

## What it does

| State | How it is known | What the player gets |
| --- | --- | --- |
| **Left** | Its place is destroyed, still remembered until a load | The alert **Place left open** |
| **Lost** | It has no place at all, after a load | The alert, and the view turns away to a home map with the question open |

- **A click on the alert asks**, naming the eight kinds of goods worth most there. **Nothing closes without a yes.**
- **It never closes with anyone of the player's there** (people, prisoners, animals, mechanoids, vehicles, and any in its pocket maps): it names them instead.
- It closes through the game's own `DeinitAndRemoveMap`. If another mod still refuses, it says something holds the place open.
- **A pocket map is never one of these**: it keeps ground of its own.
- **No Harmony patch, and it saves no state.** The look runs in a world component's frame update, as the game reaches that before it updates its maps.

## The four questions

- **Lets the player do**: close a map the game can no longer reach, without the debug menu.
- **Stops them doing**: looking at a map that cannot be drawn.
- **Changes how they do things**: they may leave a watched place without harm to the save.
- **What outside notices**: an alert; and the storyteller works again.

**Risk: low** (agent's grade). What is lost is listed first and needs a yes, so it has no setting.

## The question as a screen

It has a title, uses no colour for meaning, gives whole counts, says in one sentence what will be lost, has one name throughout ("place left open"), uses
the game's own window and keys, and says so when nothing is there.

## Known limits

- The click that opens a lost map may still log an error or two before the view turns away.
- With no other map open, the view turns to the world map.
- It does not stop IRBM leaving the map open. Stopping the observation before leaving does.

## Who chose what

- **Owner**: that it exists, and that it offers rather than acts.
- **Agent**: turning the view away, refusing while anyone is there, no setting, the eight kinds named, and every word shown.
