"""Draw the buttons for chaining a vehicle to a ship's deck by script: a vehicle held at its four corners, and one whose chains are off.

    python scripts/art/draw_deck_chain_icons.py                  draw them to the art working folder
    python scripts/art/draw_deck_chain_icons.py --ship FOLDER    write the shipped icons into FOLDER and their records beside the mirror

Why by script (agent's choice, 30 Dec 2026, for the owner to revise; docs/development/secured-aboard.md, SA4): buttons only, drawn the same way as
the anchor buttons, with no graphics card, the same files every time. Shapes come from icon_shapes.py.
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import art_paths  # noqa: E402
import icon_shapes as shapes  # noqa: E402

DECK = (92, 98, 106)       # a dull steel deck
RING = (150, 154, 158)     # a lashing ring let into it
CHAIN = (186, 190, 194)    # galvanised chain
BODY = (150, 122, 74)      # a plain tan truck
CAB = (176, 146, 92)
GLASS = (92, 132, 152)
TYRE = (58, 60, 64)
ARROW = (236, 234, 228)    # a white arrow, as the game's own

RECORD = """# {name}

**Drawn by script, no image generator** (30 Dec 2026), by `scripts/art/draw_deck_chain_icons.py`: {what} (vehicles chained aboard a gravship,
`docs/development/secured-aboard.md`, SA4), drawn at eight times and shrunk to 128 x 128 px with Lanczos. Drawn by script as the agent's choice, for the
owner to revise, to match the anchor buttons. The look follows vanilla's icons (thick near-black outline, flat two-tone shading, rounded corners). No
game or other author's art was used; running the script again draws the same file.

- `{name}.png`: SHA-256 `{{sha}}`
"""

RINGS = [(18, 18), (110, 18), (18, 110), (110, 110)]
CORNERS = [(44, 40), (84, 40), (42, 90), (86, 90)]


def chain(d, start, end):
    """A run of chain links from one point to another, alternately seen flat and edge on."""
    (x0, y0), (x1, y1) = start, end
    length = ((x1 - x0) ** 2 + (y1 - y0) ** 2) ** 0.5
    ux, uy = (x1 - x0) / length, (y1 - y0) / length
    at, flat = 4, True
    while at < length - 2:
        if flat:
            shapes.disc(d, (x0 + ux * at, y0 + uy * at), 5, CHAIN, lit=False)
        else:
            shapes.pipe(d, [(x0 + ux * (at - 4), y0 + uy * (at - 4)), (x0 + ux * (at + 4), y0 + uy * (at + 4))], CHAIN, width=3)
        at += 7
        flat = not flat


def deck(d):
    """A steel deck from above, with a ring at each corner."""
    shapes.block(d, (4, 4, 124, 124), DECK)
    for ring in RINGS:
        shapes.disc(d, ring, 8, RING, lit=False)


def truck(d):
    """A small truck from above, its cab to the top."""
    for y in (30, 84):
        for x in (37, 91):
            shapes.pipe(d, [(x, y), (x, y + 10)], TYRE, width=5)
    shapes.block(d, (40, 18, 88, 56), CAB)
    shapes.pipe(d, [(51, 44), (77, 44)], GLASS, width=7)
    shapes.block(d, (38, 58, 90, 110), BODY)


def chained():
    """The truck with a chain from each corner to the deck: chained down."""
    big, d = shapes.canvas()
    deck(d)
    for ring, corner in zip(RINGS, CORNERS):
        chain(d, ring, corner)
    truck(d)
    return big


def unchained():
    """The truck with its chains lying loose at the rings, and a white arrow ahead of it: free to go."""
    big, d = shapes.canvas()
    deck(d)
    for x, y in RINGS:
        side = 1 if x < 64 else -1
        chain(d, (x, y), (x + side * 2, y + (26 if y < 64 else -26)))
    truck(d)
    shapes.pipe(d, [(64, 98), (64, 70)], ARROW, width=8)
    shapes.arrowhead(d, (64, 48), (0, -1), 22, ARROW)
    return big


PICTURES = {"ChainToDeck": (chained, "the Chain down button, a truck from above on a steel deck with a chain from each corner to a ring"),
            "UnchainFromDeck": (unchained, "the Unchain button, the same truck with its chains lying loose and a white arrow pointing ahead")}


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--ship', help='write the icons into this folder, and their records beside the mirror')
    args = parser.parse_args(argv)
    for name, (draw, what) in PICTURES.items():
        shapes.ship(draw(), art_paths.work('deck-chain-icons'), name, art_paths, RECORD.format(name=name, what=what), args.ship)
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
