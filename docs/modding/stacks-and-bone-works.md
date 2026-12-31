# Stacks and bone works for modders

How your own machine smokes at home, how a building of yours carries smoke off, and how a machine is fed with animals' bodies. Everything here is XML, on top of
[a machine of your own](chemistry.md#a-machine), and needs D'thorga Chemistry active. Players start at [the player guide](../player-guide/stacks-and-bone-works.md).

## Smoke and stacks

- **`<smoky>true</smoky>`** in a plant's `<map>` makes its smoke hang about at home, and counts it for the land around (Framework 0.1046.0). It needs a look of the kind Smoke. A stack
  serves anything that smokes, smoky or not. With the player's setting **Works' smoke at home makes people ill** (Framework 0.1048.0), weeks in that haze
  give `PhobosFramework_SmokeOnChest`, then the game's `Asthma`. A lung part of yours with `preventsLungRot` is spared, and so is whoever a gas mask covers.
- **A stack** is any building with `CompProperties_PhobosHeight` and `CompProperties_PhobosStack`, whose `mouth` is how wide its top is drawn, in cells. An upgrade with the figure
  `heightMetres` makes it taller, `tallerTop` says where its top is then, and the figure `smokePasses` is the share of the smoke a filter lets through.

## Bodies as feed

A plant whose building has `CompProperties_PhobosRenderer` is loaded by bills (Framework 0.1046.0): its `thingClass` is `Building_PhobosWorkTable`, and the comp names a store and
the substances a body goes in as (`tallow`, `bone`, `water`, `leavings`). The bill's recipe has the worker `Phobos.Framework.Plants.RecipeWorker_PhobosRender`. An animal fatter or
leaner than a cow says so on its race:

```xml
<li Class="Phobos.Framework.Plants.PhobosBodyExtension"><fat>0.25</fat><bone>0.08</bone></li>
```

Both are shares of its weight. Of what is left, 78 parts in 100 are water. A burner with `<kindledBy>` is set alight by another in the same fire box.

## When word gets out about the human dead

From D'thorga Framework 0.1047.0, a bone works can take a dead person when the player allows it. When a witness has told their own side, the Framework raises
`Phobos.Framework.Identity.DeadUse.Learned`, once a side for the same dead side in three days.

```csharp
DeadUse.Learned += word => { /* word.Learner, word.Dead, word.Witness, word.OwnDead */ };
```

`Learner` is the side that knows now, `Dead` the side the dead belonged to, or null, and `OwnDead` says whether they are the same.
