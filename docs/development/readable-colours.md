# Readable colours: paper standards and the contrast rule (7 Dec 2026)

**Status (7 Dec 2026):** **RC1 to RC4 are built** (Framework 0.530.0, Radio 0.316.0, test row 2090). RC5 is open: other screens with
fixed colours are moved onto the rule when next touched, not in a sweep.

The owner, 7 Dec 2026 [O], with two screenshots of Mail and data: **"foreground colours being obscured by background colours within the
letters"**, and of the typed letter on cream paper: **"a better portrayal of how letters in Mail & Data should suit as one of a few
standards (stating a few so the player doesn't get bored of there being simply one type for everything but regardless, we need to create
standards)"**. And: their earlier Svelte, TypeScript and Rust projects "coded up how themes/styles that are provided from an external source
should be enforced for applicable contrast", to take inspiration from "for our unit tests or even perhaps, beyond".

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [S] a figure from a named source.

## What was wrong

A letter's words take its paper's own ink (`PaperStock`), and read on every stock. But **its signature and its postmarks were always drawn
in three fixed dark inks** (navy, oxblood, near-black), whatever the paper. On the two dark stocks they all but vanished:

| Stock (who writes on it) | Words | Signature (3:1 needed) | Postmarks at their faintest (3:1 needed) |
| --- | --- | --- | --- |
| Hide (tribal) | 7.65:1 | **1.59:1** | **1.31 to 1.61:1** |
| Parchment (medieval) | 8.99:1 | 6.99:1 | 3.64 to 4.36:1 |
| Card (industrial) | 14.03:1 | 8.91:1 | 4.21 to 4.95:1 |
| Glossy (spacer, ultra: the Fallen Empire's) | 14.45:1 | **1.04:1** | **1.03 to 1.08:1** |
| Typing (the colony's own homes) | 11.31:1 | 8.16:1 | 3.99 to 4.74:1 |

The owner's Berprokepho Kasne letter, from the Fallen Empire, is glossy stock: its signature and postmarks were dark navy on dark navy.
The stamp's face, in its people's colour from any mod, could also leave its cream value at under 3:1 (yellow, green and cyan faces: 2.9 to 3.4:1).

## The rule (RC1)

**`ContrastRule`** in D'thorga Framework's `Rules/` (game-free, tested): WCAG 2.2's relative luminance and contrast ratio [S: W3C, WCAG 2.2,
success criteria 1.4.3 and 1.4.11], with the same three figures D'thorga Companion holds its themes to (`src-tauri/core/src/themes.rs`,
`TEXT_MIN`, `GRAPHIC_MIN`, `LINE_MIN`):

- **4.5:1 for words** (WCAG's text figure).
- **3:1 for marks that are not words**: a signature's stroke, a postmark, a bar (WCAG's figure for graphics). A postmark's small date is
  counted as a mark here, being worn ink [A].
- **1.5:1 for a line that only has to show**: an edge, the rule under a heading (the Companion's divider figure).

A faded colour is judged as it is drawn: laid over its ground at its share (`RatioFaded`), as the Companion's `mix` does.

## Paper standards (RC2)

**`PaperRule`** holds five standards, each a sheet, its ink, a pen, three postmark inks and an edge: **hide, parchment, card, glossy and
typing**. A faction's papers follow its tech level, as before; the colony's own homes type on typing paper, the owner's example [O]. The
light stocks keep their dark inks; **hide and glossy now sign and stamp in light inks** [A]: bone, ochre and pale red on hide; cyan, pale
blue and amber on glossy. Every standard's every ink is held to the rule by the tests (`PaperRuleTests`), at the faintest share it is ever
drawn at: a new standard that cannot be read fails the gate.

## Colours from elsewhere (RC3)

Like a theme brought into the Companion, a faction's colour comes from whatever mod made the faction. It is **made readable as it is drawn,
moved only as far as it must be** (`ContrastRule.Readable`, `GroundFor`): towards black or white, whichever reads better, by the least step
that reaches the figure.

- A card's edge in its faction's colour, and a gilt edge, are held to 1.5:1 on the sheet (`PaperRule.Edged`). This touches every user of
  `PaperStock.Of`: QSL cards, Identity cards and joint research papers keep their look except where an edge did not show.
- A stamp's face is darkened or lightened until its cream value reads at 4.5:1.

## Where it is used (RC4)

`MailPaper` (letters: signature, postmarks, stamp faces, the quieter lines and the rule under the heading), `AskedLetters` (its red "now"
box, which was 1.33:1 on hide). Cost: a stamp face's adjustment is a few dozen powers a frame for the one letter open; nothing else is new.

## Still open (RC5)

Other screens draw fixed colours on our own dark windows, which the game's theme decides (`PricePastView`'s lines, the machine report's red
for unknown contacts, which shows only on typing paper). They take up the rule when next touched [A]. A gate check that finds fixed colours
on paper, in the spirit of the Companion's theme check, would be the next step if more come up.
