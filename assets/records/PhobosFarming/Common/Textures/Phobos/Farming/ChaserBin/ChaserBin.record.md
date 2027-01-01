# ChaserBin textures: asset record

**AI-generated, picked by the owner.** Made on 20 Nov 2026 with OpenAI gpt-image-2 through the image API, at medium quality: attempt 3 of
3 (owner's pick, 20 Nov 2026; [record](../../../../../../../phobos-vehicles/requests/chaser-bin-pilot-record.md)). Its only
reference was our own combine body, for style. No game or other author's art was uploaded, and the near-copy check flagged none.

**Body:** `assets/phobos-vehicles/generated/farming-chaser-bin-body-north/farming-chaser-bin-body-north-3.png`, SHA-256 `66e690e26cb40cc12b99d6fec07e72a4d6960acd18311575db92403fa35c6837`,
exported by `assets/phobos-vehicles/export_farming.py` (7 cells long on a 4 by 8 picture), after the background AI looked at it on the
processor. East and south are the north turned, with paint masks (suffix m) and an icon. Checked tinted on dark ground on 20 Nov 2026.

- `ChaserBin_east.png`: SHA-256 `0600a5ad314c92089de257a7a99bfe5a0da2db50d67953de358ad72520768027`
- `ChaserBin_eastm.png`: SHA-256 `52a518bcd3432cd99ca05da0ae18f58e4de544e4ea0fbb61f2baa27aef15d058`
- `ChaserBin_icon.png`: SHA-256 `c2231c381d17bcb5e01385f11702e2ebdd4cf88798401ea4f41b0cc95c0b0680`
- `ChaserBin_north.png`: SHA-256 `4499365725d70ede08a96182b26e47efde2c0872f4f9ba357253b38bf2515e27`
- `ChaserBin_northm.png`: SHA-256 `4375295d3594cd9879c100435f6b5ceefb3984d0de4fbf91e0f51ca129769302`
- `ChaserBin_south.png`: SHA-256 `1e66a5f82434421a0ec6a3da304cc45185f399d5b8ad456a7632b19e42a2ce8c`
- `ChaserBin_southm.png`: SHA-256 `001bca537205cc815228976ff781701400b3802a63f4eed7a3d31348407eea0d`

## Own colours, no paint, clean rims (23 Nov 2026)

**Made from the shipped pictures, not from the master**, D'thorga Farming 0.7.7 (the owner's choices of 23 Nov 2026: no paint for
Farming's machines, and the white dithering at the borders fixed). `python scripts/art/bake_paint.py assets/phobos-vehicles/farming-unpainted.json
--apply`: each painted picture became what the game drew in its own colours (the grey texture times this vehicle's Def colours under the
mask, overlays and halves in their vehicle's colours), its mask was removed, and every partly transparent pixel on its outer edge paler
than the pixel inside it took that pixel's colour, keeping its transparency (the pale rim left by exports before the soft-rim fix,
5c6d04e8). Nothing moved: outlines, positions and overlays' fits are as before. East and south are the north turned. No game or other
author's art was used.

| Texture | SHA-256 |
| --- | --- |
| ChaserBin_north | `43615cf1e7c2bd22f2ffe4d87c359bad230d85f124c8b59299b3097a9bab1079` |
| ChaserBin_east | `4dbf6cad418fe6ec0928638e62048140365162a34c801a80a0e3f3b1eaeaca4a` |
| ChaserBin_south | `a15989f2bd9bbf71290de376d09fda25fa1edd488317f93c0a3d73583a0a59ad` |

## Damage pictures (17 Dec 2026)

Made free from our own bulk tanker damage masters (`bulk-tanker-damage-body-1`, `bulk-tanker-damage-tank-1`, OpenAI gpt-image-2, 8 Nov 2026): a different crop for each place, fitted with `scripts/art/export_vehicle.py overlay --marks` (darkness only) and clipped to the vehicle's outline, by `assets/phobos-vehicles/export_damage.py`, which lists every crop and box (agent placements, for the owner to revise). Shown by D'thorga Framework's damage looks below 60% part health. No game or other author's art was used.

| Texture | North SHA-256 | East SHA-256 | South SHA-256 |
| --- | --- | --- | --- |
| ChaserBin_DamageChassis | `2a234d968fc5f6c0dfc658baa908c98f642878d65e31fc866e1540b152312869` | `160da84d97a88d9abdddef9b9399b753dd013097f28422261efacb912fa2d909` | `d761d6f8c6c593998458946876b5f87e7500ed86899f042e11024e5f33b7aa41` |
| ChaserBin_DamageHopper | `614357178125e666673f660f8a518e9768927bd5e79e2aa7519d87c5dee50e19` | `05ee8c402526790974bbcfc6e840c5aed47a4a441c1a4fc3c24b91e524ba937e` | `35b7d1ebb45da75a51b2046638c8116c5b36f70ba70c0e9846e75ab2ba9db21a` |

Cut again from the same painting by the dark outline on 1 Jan 2027, at the same size and place (the owner's yes, after seeing before and after): `ChaserBin`. Only the edge and the gaps come from the painting; the colours and the paint stay as they were. East and south are the north turned. How each was cut, and the hash it replaced, are under `recut` in its export.json; `python scripts/art/recut.py check` makes it again and compares it.
