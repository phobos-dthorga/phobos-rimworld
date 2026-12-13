# CoastStationRadome

Made with OpenAI gpt-image-2 through the OpenAI image API (paid per image): **AI-generated**, an image edit of our own coast station master.
The coast station's weather radar (PhobosRadio_UpgradeCoastWeatherRadar; living-region.md, LR66), a white faceted radome on a short lattice
tower beside the station's pad, drawn over the station by its upgrade looks. The request is `assets/phobos-radio/requests/coast-station-radome-paid.json`,
one try (US$0.049; the owner's card C of 14 Dec 2026, "Paid try on Picks"). Its one reference was our own approved coast station master
(`coast-station-1.png`, the master of `CoastStation.png`), asked to be returned unchanged with only the radar added; no game or other author's
art was uploaded or used. OpenAI's Services Agreement (sections 4.1 and 4.4, as quoted in the Banking record): API customers own Output,
OpenAI assigns any rights it has, and Output may not be unique.

Cut by `assets/phobos-radio/cut_coast_radome.py`, after the background AI had looked at the edit (14 Dec 2026, on the processor):
`export_overlay.py`'s difference lost the dome's white panels where they matched the base's white background, so the radar is taken whole
from the edit inside its own box, the dome's disc kept opaque and loose specks dropped, then framed and scaled exactly as `export_sprite.py`
framed the station (1024 by 2048, drawSize 8 by 16, the station's drawOffset). The edit redrew the mast a hair higher, so nothing outside the
radar's box is kept; the station's own guy wire runs behind the dome. Shipped by the session that built LR66, the one try, and offered on the
Picks page, where the owner may pick again. The master and its record go to the `art-masters` branch.

- Master: `coast-station-radome-1`, SHA-256 `171a89009646da81d2779811d918e91d929ae23f3d08d81bce032be83b53f643`
- `CoastStationRadome.png`: SHA-256 `7c9b988f811386dca31cceb9cf5a34fc2cfff81dcfc75ce44c966a18dac953ee` (see its export.json)
