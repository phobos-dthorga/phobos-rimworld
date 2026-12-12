"""The server rack's fill pictures, from the owner's picked master: 0 to 8 server units, the rest of the rack left bare.

Units come out from the top down (a rack fills from the bottom): each removed unit's rows inside the rack's rails are painted over with the
rack's own bare back, copied from the empty band under its top (row 275), so the rails and their screws stay.
"""
import sys
from pathlib import Path
from PIL import Image

master = Path(sys.argv[1])
out = Path(sys.argv[2])
LEFT, RIGHT = 350, 700          # inside the rails' outlines (348 and 700 are outline)
FIRST_TOP, PITCH, UNITS = 285, 75, 8
BARE_ROW = 275

im = Image.open(master).convert('RGB')
bare = [im.getpixel((x, BARE_ROW)) for x in range(LEFT, RIGHT)]
for shown in range(UNITS + 1):
    removed = UNITS - shown
    copy = im.copy()
    px = copy.load()
    for y in range(FIRST_TOP, FIRST_TOP + PITCH * removed):
        for i, x in enumerate(range(LEFT, RIGHT)):
            px[x, y] = bare[i]
    target = out / f'{master.stem}-fill{shown}.png'
    copy.save(target)
    print(target)
