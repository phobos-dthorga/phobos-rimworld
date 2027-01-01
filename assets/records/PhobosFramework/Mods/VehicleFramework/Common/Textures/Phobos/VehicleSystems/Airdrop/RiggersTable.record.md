# RiggersTable

Made on 25 Nov 2026 with OpenAI gpt-image-2 through the image API, at medium quality: **AI-generated**, the rigger's table, a 4 x 1 work table drawn at (4.5, 1.5), Graphic_Multi with four facings. Picked by the owner from two attempts (attempt 2) on the Picks page (pick `airdrop-riggers-table`). Exported by `scripts/art/export_sprite.py` at 576 x 192 (3:1) after the background AI had looked at the master, by `assets/vehicle-systems/ship_airdrop.py`. The prompt and its references are in `assets/vehicle-systems/requests/airdrop-paid.json`; the master and its record go to the `art-masters` branch, the other attempt to `art-references`. The only references uploaded were our own approved art, for style only. No game or other author's art was uploaded or used.
The north facing is the master, the rigger standing at its bottom edge; east, south and west are it turned by script (90 degrees clockwise, 180 degrees and 90 degrees anticlockwise), so the four facings register exactly. The colour masks (`_northm` and the rest, red where the stuff tints, for CutoutComplex) are drawn by script (`table_mask` in the ship script): the steel frame and the wooden top only, never the canopy, pack, paddle, tools or bags on it, and turned with their facings.

- Master: `airdrop-riggers-table-2.png`, SHA-256 `ee7d444d4fcc77d9147d6ccb0d4863618b38a0ceeedbfeeb7d461591d9680662`
- `RiggersTable_north.png`: SHA-256 `f2a8e88a57dda66c9bcda957889a9c267ab7aec5040f78158d9d0114686c20f3` (see its export.json)
- `RiggersTable_east.png`: SHA-256 `4908a9526f4d2845e7751e0af334fc323182dafbc7fad20cc54af8fff16bfd17`
- `RiggersTable_south.png`: SHA-256 `7ac9334ca82528dd8ea27589ec5d99b8a148ffeaae2eba3b712656d514094264`
- `RiggersTable_west.png`: SHA-256 `1ccb93770de95b9c9ed4f0ef381c071747997b9ae36eec8892a56624e3256206`
- `RiggersTable_northm.png`: SHA-256 `ee348052ed9eb69ef8dd7106fe96d61d8e7c4bd796745b281a217232d3d39119`
- `RiggersTable_eastm.png`: SHA-256 `37d2bd1aa7b1ad527fdd9a9990322e23e6dcb5b0cfc31ec0a2567c452f0ef5a2`
- `RiggersTable_southm.png`: SHA-256 `a60e2872df897a34f0cbbd9c9fe0892ba9c15e254bf2b6b7d07f89a04d936376`
- `RiggersTable_westm.png`: SHA-256 `133b678d7d2c9a978e855eb5fea44054f4bd8b0434b3447fdaab86bbec5e1909`

On 1 Jan 2027 the other three facings were turned again from the recut north facing. The masks are the old ones joined with what `table_mask` finds on the recut picture, so the steel frame the old cut had lost is tinted too, and were turned alike.
