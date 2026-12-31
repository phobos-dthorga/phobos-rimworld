"""The blast furnace's two upgrades, from pictures we have already: its standby blower is the rotary kiln's standby drive, and its lances in the cutaway are the
lime kiln's oil burner, turned to face the other way. Writes the two textures and their records.

    python assets/phobos-chemistry/cut_furnace_upgrades.py
"""

import hashlib
from pathlib import Path

from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parents[2]
TEXTURES = ROOT / "mods/PhobosChemistry/Common/Textures/Phobos/Chemistry"
RECORDS = ROOT / "assets/records/PhobosChemistry/Common/Textures/Phobos/Chemistry"


def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write(picture: Image.Image, to: str, source: str, how: str) -> None:
    out = TEXTURES / f"{to}.png"
    picture.save(out)
    record = RECORDS / f"{to}.record.md"
    record.parent.mkdir(parents=True, exist_ok=True)
    record.write_text(
        f"# {Path(to).name}\n\n"
        f"{how} **AI-generated**, as its source is (its own record has the model and the masters); nothing new was generated, and no game or other author's art was used. "
        "Made by `assets/phobos-chemistry/cut_furnace_upgrades.py`.\n\n"
        f"- Source: `{source}.png`, SHA-256 `{digest(TEXTURES / f'{source}.png')}`\n"
        f"- `{out.name}`: SHA-256 `{digest(out)}`\n",
        encoding="utf-8",
        newline="\n",
    )


def main() -> None:
    with Image.open(TEXTURES / "Things/RotaryKilnParts.png") as sheet:
        engine = sheet.convert("RGBA").crop((820, 1290, 970, 1453))
    # A square canvas, as the game wants of a texture it scales.
    square = Image.new("RGBA", (176, 176))
    square.alpha_composite(engine, ((176 - engine.width) // 2, (176 - engine.height) // 2))
    write(square, "Upgrades/Map/StandbyBlower", "Things/RotaryKilnParts", "The blast furnace's standby blower, on the map: the rotary kiln's standby drive, cut out of that kiln's sheet.")
    with Image.open(TEXTURES / "Upgrades/Cutaway/OilBurner.png") as burner:
        write(ImageOps.mirror(burner.convert("RGBA")), "Upgrades/Cutaway/FurnaceLances", "Upgrades/Cutaway/OilBurner", "The blast furnace's oil and gas lances, in its window: the lime kiln's oil burner, mirrored.")


if __name__ == "__main__":
    main()
