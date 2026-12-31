# Picture layouts: a huge building drawn from small parts

**D'thorga Framework (also spelt dthorga) can lay a building's picture out from small parts**, so a building thirty cells long is as
sharp as a small one. You draw each part once, on one sheet, and write in XML where each stands. A part can repeat in a row, wait for a
stage of building or an upgrade, or change while the building works. **It needs no code, and costs nothing while the game runs.**

This guide follows the example mod [`examples/DthorgaPictureExample`](../../examples/DthorgaPictureExample/README.md), a kiln twelve cells
long. Every marked example is taken word for word from its files. The design is
[docs/development/machines-and-chemistry/huge-pictures.md](../development/machines-and-chemistry/huge-pictures.md).
[Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Your mod needs D'thorga Framework 0.1015.0 or later**, loaded before it.
- **A building that fits in one picture needs none of this.** An ordinary picture is simpler, and stays the way for most.
- **Keep the building's own `graphicData`**: one picture of the whole. The game uses it for the blueprint and the icon.
- **Its `drawSize` must cover the layout.** The game stops drawing once that size is off the screen, so a part that reaches further would vanish
  while still in view.
- **`drawerType` is `MapMeshOnly` or `MapMeshAndRealTime`**, never `RealtimeOnly`: the parts are printed into the map.
- **A printed part cannot move.** A part that slides or turns must be drawn by a comp of your own, each frame.
- **All the parts are on one sheet.** That is what keeps the building one draw call, however many parts it has.
- **Leave a gap between parts on the sheet**, 16 pixels or more. Zoomed far out, the game blends neighbouring pixels, and a part would show
  the edge of the next.
- **A building that is not square and can be turned** needs `turns`, or `<rotatable>false</rotatable>`.
- **Mistakes are named in the log at every start**, with dev mode on: search it for `Config error in` and your Def's name.
- **These names are not promised yet.** They will be on [the stability page](stability.md) before the first public release.

## The sheet and its parts

The extension goes on the building's ThingDef. It adds its own comp.

<!-- from examples/DthorgaPictureExample/Defs/Kiln.xml -->
```xml
      <li Class="Phobos.Framework.Upgrades.PhobosPictureLayoutExtension">
        <texPath>DthorgaPictureExample/KilnParts</texPath>
        <!-- The sheet as you drew it, in pixels. The regions are measured in the same pixels, from its upper left corner. -->
        <sheetSize>(1024,256)</sheetSize>
        <parts>
          <!-- left, top, width, height in pixels; then width and height in cells. -->
          <li><name>shell</name><region>(16,16,128,128)</region><size>(2,2)</size></li>
          <li><name>tyre</name><region>(176,16,48,160)</region><size>(0.75,2.5)</size></li>
```

| Field | What it is |
| --- | --- |
| `texPath` | The sheet |
| `sheetSize` | Its width and height in pixels, as you drew it. If it is packed smaller later, the parts are still cut right |
| `parts` | Each part: its `name`, its `region` on the sheet, and its `size` on the map in cells |
| `pieces` | Where they stand; below |
| `turns` | `true`: the whole layout turns with the building. Left out, it lies as written whichever way the building faces |
| `shaderType` | The game's shader for the sheet. Left out, `Cutout`, as a building's own picture |
| `sameAs` | Another building whose layout this one shows, in place of `parts` and `pieces` of its own |

**Keep every part at the same pixels a cell**, or some will look sharper than their neighbours. The example has 64: the shell is 128 pixels
for 2 cells.

## The pieces

<!-- from examples/DthorgaPictureExample/Defs/Kiln.xml -->
```xml
          <!-- Five lengths of one shell, end to end, with three tyres over them. -->
          <li><part>shell</part><at>(-4,0.4)</at><count>5</count><step>(2,0)</step><order>1</order><stage>2</stage></li>
          <li><part>tyre</part><at>(-3,0.4)</at><count>3</count><step>(3,0)</step><order>2</order><stage>2</stage></li>
```

| Field | What it is | Left out |
| --- | --- | --- |
| `part` | The part's name | Needed |
| `at` | The middle of it, in cells from the building's middle: east, north | The building's middle |
| `size` | Its size in cells | The part's own |
| `angle` | Its turn in degrees, **anticlockwise** | 0 |
| `order` | Higher is drawn over lower. Equal ones go as they are written | 0 |
| `count` | How many stand in a row | 1 |
| `step` | How far each is from the last, in cells: east, north | Needed with a `count` |
| `stage` | How many stages must stand first, on a building made in stages | From the start |
| `with` | Upgrades that must all be fitted | None needed |
| `without` | Upgrades that must not be fitted | None |
| `when` | The state the building must be in | Any |
| `vessel` | The key of the plant's vessel that this is a picture of, on a building that runs a plant of [D'thorga Chemistry](chemistry.md). It changes nothing you see yet: it is for a drawing of the whole works, to come | Only a picture |

You need not think about height. The whole layout lies against walls and people as one picture would.

## A part that changes

**Write both looks as pieces in one place**, and let only one show at a time:

<!-- from examples/DthorgaPictureExample/Defs/Kiln.xml -->
```xml
          <!-- The same end of the kiln twice: cold, and with its fire lit. Only one shows at a time. -->
          <li><part>hoodCold</part><at>(4.75,0.3)</at><order>3</order><stage>3</stage><when>idle</when></li>
          <li><part>hoodLit</part><at>(4.75,0.3)</at><order>3</order><stage>3</stage><when>working</when></li>
```

- **Any building knows `working` and `idle`**: from its heat pusher where it has one, else from its power and switch.
- **It is looked at every 250 ticks**, about four seconds at normal speed, and at once when the power goes on or off, or fuel runs out.
- **A state of your own** (`lit`, `cold`) needs a little code: your building or a comp on it implements `IPhobosPictureStates`, and answers
  true, false, or null for a state that is not its own. Call `Look()` on `CompPhobosPictureLayout` to show a change at once.

**An upgrade's part** waits for the upgrade, and the Upgrades window draws it before the player orders it:

<!-- from examples/DthorgaPictureExample/Defs/Kiln.xml -->
```xml
          <!-- Behind everything, and only with the upgrade. -->
          <li>
            <part>chimney</part>
            <at>(-5.2,1.5)</at>
            <order>-1</order>
            <with><li>DthorgaPictureExample_Chimney</li></with>
          </li>
```

The building needs the upgrades comp for that, as [upgrades for buildings](../framework-modding.md) shows. **Do not give such a building an
upgrade look with `replaces`**: use `with` and `without` on the pieces.

## Built in stages

A [frame built in stages](ships-in-a-dock.md#the-frame) can show the layout of what it becomes. No stage needs a picture of its
own. **A stage's pieces come one by one as it is worked**, along the building's long side, and all of them stand once it does (Framework 0.1051.0):

<!-- from examples/DthorgaPictureExample/Defs/KilnFrame.xml -->
```xml
      <!-- The kiln's layout, shown here too. Its pieces say which stage they wait for. -->
      <li Class="Phobos.Framework.Upgrades.PhobosPictureLayoutExtension">
        <sameAs>DthorgaPictureExample_Kiln</sameAs>
      </li>
```

- **Until the first piece shows, the frame looks as the game's own frames do.** After that, only the layout is drawn.
- **On the finished building every stage stands**, so `stage` hides nothing there.
- **The frame has no upgrades**, so a piece with `with` waits for the finished building.

## Look at it with the game closed

From a copy of this repository, with Python and Pillow:

```text
python scripts/art/compose_picture_layout.py Kiln.xml DthorgaPictureExample_Kiln KilnParts.png --out whole.png
```

It puts the parts together as your XML says. Use it for the one picture of the whole, and to check a layout: `--stage 2`, `--when working` and
`--with` an upgrade's name show the rest. It is a drawing, so still look in the game.
