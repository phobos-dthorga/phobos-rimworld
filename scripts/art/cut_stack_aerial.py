"""The aerial on a stack (Radio 0.634.0, slice hm-s12.4): the full-size ground-plane's own picture without its concrete footing.

The pole is kept down to where it met the footing and stands behind the rim of the stack's mouth, so its cut end never shows.
Run: python scripts/art/cut_stack_aerial.py
"""
from pathlib import Path

from PIL import Image

THINGS = Path(__file__).resolve().parents[2] / "mods/PhobosRadioFramework/Common/Textures/Phobos/Radio/Things"
# As shares of the picture: where the footing begins, the pole's lowest row, and half the pole's width with its outline.
FOOTING_TOP, POLE_END, POLE_HALF = 0.60, 0.70, 0.043


def cut(source: Image.Image) -> Image.Image:
    picture = source.convert("RGBA")
    wide, high = picture.size
    clear = (0, 0, 0, 0)
    top, end = round(high * FOOTING_TOP), round(high * POLE_END)
    left, right = round(wide * (0.5 - POLE_HALF)), round(wide * (0.5 + POLE_HALF))
    picture.paste(clear, (0, end, wide, high))
    picture.paste(clear, (0, top, left, end))
    picture.paste(clear, (right, top, wide, end))
    return picture


if __name__ == "__main__":
    cut(Image.open(THINGS / "WhipFullSize.png")).save(THINGS / "StackAerial.png", optimize=True)
    print("wrote", THINGS / "StackAerial.png")
