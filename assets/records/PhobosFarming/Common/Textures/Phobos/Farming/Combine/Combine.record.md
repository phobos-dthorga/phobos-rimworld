# Combine textures: asset record

**AI-generated, picked by the owner.** Made on 19 Nov 2026 with OpenAI gpt-image-2 through the image API, at medium quality: the body is
attempt 1 of 3 (owner's pick, 19 Nov 2026; [record](../../../../../../../phobos-vehicles/requests/combine-pilot-record.md)); the
fronts were made on 20 Nov 2026, the standard front attempt 2 and the wide front attempt 2 (owner's picks;
[record](../../../../../../../phobos-vehicles/requests/combine-fronts-record.md)). Their only reference was our own art (the Talus
tipper's body for the combine, the combine's body for the fronts). No game or other author's art was uploaded, and the near-copy check
flagged none.

**Body:** `assets/phobos-vehicles/generated/farming-combine-body-north/farming-combine-body-north-1.png`, SHA-256 `d5085ee3d88b943a030f848a3d9ddd40424d88cfd0012afbdbee0144663d509d`,
exported by `assets/phobos-vehicles/export_farming.py` (export_vehicle.py's body export: 9 cells long on an 8 by 14 picture, harvest
green as the main paint, the yellow as the accent), after the background AI looked at it on the processor. East and south are the north
turned, with paint masks (suffix m) and an icon. Checked tinted on dark ground on 20 Nov 2026.

**Fronts (first picks, superseded 20 Nov 2026):** `farming-combine-front-standard-2.png` (SHA-256 `413778d6f18e9cf3fede8660ab126c4a7173bf7371753137a9596dd9362f83ec`) and
`farming-combine-front-wide-2.png` (SHA-256 `c80cb5f167e7339db8446e876d6b25910f97b0ba82d6c7ea41c4c97f94ad5956`), cut from the white with
the background AI's mask and placed by the same script: each exactly as many cells wide as it cuts (6 and 8), centred across the combine,
its throat just over the body's front edge.

- `Combine_east.png`: SHA-256 `62b5d0ae5a45ef5c33f8f48a140b5cdefa4c9fb7cc03becb6be909f4f4ddf674`
- `Combine_eastm.png`: SHA-256 `9a938700a2861d6c513baa98451721fa75143285992c83cb6b7f02166075b08a`
- `Combine_FrontStandard_east.png`: SHA-256 `3faaf016e63bf511dd0d49a8769cda4fbc94ceb4a6b6d4120705179927171f87`
- `Combine_FrontStandard_north.png`: SHA-256 `b61a7e67e474a5d7d56d1c825defc2974eb82b9e9fbba2d9a3313115dba56120`
- `Combine_FrontStandard_south.png`: SHA-256 `fb568394e3e69f9e9b30ed174ef35e3f1d26ce6d04f38656f9da77ee4048d219`
- `Combine_FrontWide_east.png`: SHA-256 `17514ba12c30064180fe2948cb8ab57bc665c0213a00da223041e423a995baf8`
- `Combine_FrontWide_north.png`: SHA-256 `0a074f72b114f28cfc1626eea45574fd8c0e9f7f8734c70b0bea9e10672ace30`
- `Combine_FrontWide_south.png`: SHA-256 `abe9fa8ad7c5de11d06f8fd75b1bb62c535fee95570ec202f53f86a42180368e`
- `Combine_icon.png`: SHA-256 `7d6c4e1b513560468a9704aeaf477659d3ea921d7acd480c22d9979ff92b1060`
- `Combine_north.png`: SHA-256 `b1a21c720b992af6370bd8a676723fd15cb68ee3f59b5a417e7cb70e2ce2d67d`
- `Combine_northm.png`: SHA-256 `d10b1d3973932f2aa8390a6cf599ccc30a24f534e85d1af9d000e5f36bc65866`
- `Combine_south.png`: SHA-256 `a262fed82b96967e618b0846955d4710ed55683e299e263c2bbaa5c96931ca5b`
- `Combine_southm.png`: SHA-256 `3bee72b67d52a61a35546562f556295c2169813f7bbaadda8c921fd93dbfa25a`

**Corn header** (20 Nov 2026): `farming-combine-front-corn-sharp-2.png` (SHA-256 `5ab73bbad559a2acc09a33877af509973784d85d55166995193c0ae85f54f949`), high quality at 3072 x 1024 after the owner found the first round blurry ([record](../../../../../../../phobos-vehicles/requests/combine-front-corn-record.md)); placed by the same script, 6 cells wide.

- `Combine_FrontCorn_east.png`: SHA-256 `7dc846a484fc1d3435364746150651b58bd8fd6e541222163053f88e6ce33c9d`
- `Combine_FrontCorn_north.png`: SHA-256 `5898aafe57eaf3fcc35aa20b6153c8a0400bd3d5c54a4ed670a4537e4c1ca294`
- `Combine_FrontCorn_south.png`: SHA-256 `2e0a71ed7806c9fc3468d5d4e53a3187cd77c8d15686378bd9091a16cbd6118c`

**Fronts since 20 Nov 2026** (Farming 0.3.1): remade at high quality and about twice the size, attempt 2 of each the owner's pick
([record](../../../../../../../phobos-vehicles/requests/combine-fronts-record.md)): `farming-combine-front-standard-sharp-2.png` and
`farming-combine-front-wide-sharp-2.png`, placed by the same script.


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
| Combine_FrontCorn_north | `4e0df11a4f26c2e77f8f4e2b688b64a927a47e495828129c49d0dc6847a29e5f` |
| Combine_FrontCorn_east | `f92ecfe44ff42dc6c8611c8e7498ad489eb44b66a8da725b656c992c4f1ea051` |
| Combine_FrontCorn_south | `ed68e0c89b064c83357cdcd4231b933b4d60cac8fe97fa06c79898176c1739a9` |
| Combine_FrontStandard_north | `a58a2f6b6688d40af89f955d85d2f51dcec4421f20e96782d989df71fcd080ac` |
| Combine_FrontStandard_east | `3620d315a966bb6c0436af550bb229047c11bc204b3a95dc65a9c06a02341266` |
| Combine_FrontStandard_south | `06224dd3e5ae3d0be528293e29ae6c56a85c59d63656fa46b6d22b826d3bf519` |
| Combine_FrontWide_north | `a0ffed04052dd2cc78ef0a930bf9201030d85cb4e44c1189349d5803df836b1d` |
| Combine_FrontWide_east | `932bfca72ea0aec2c2900289e48ec964619e5962c0d06346caba6dff6b23829e` |
| Combine_FrontWide_south | `3c21644138d019d39e7386fb86b29bf0ba797c360a7da37ae6ac3b9fcde092f1` |
| Combine_north | `b4ec5c548100e17caad319143d7a370f5a9719d9b72552896b289590bb90c557` |
| Combine_east | `c4138ad7f9b52e82750617bf7bca02299d5c57a0a9c6b82312e58c25f265bcca` |
| Combine_south | `406f4e6cb0215bccc1834210afb0e0b42b21be050eab0fdbd78ce16095b1423f` |

## Damage pictures (17 Dec 2026)

Made free from our own bulk tanker damage masters (`bulk-tanker-damage-body-1`, `bulk-tanker-damage-tank-1`, OpenAI gpt-image-2, 8 Nov 2026): a different crop for each place, fitted with `scripts/art/export_vehicle.py overlay --marks` (darkness only) and clipped to the vehicle's outline, by `assets/phobos-vehicles/export_damage.py`, which lists every crop and box (agent placements, for the owner to revise). The cracks over the glass (`_DamageGlass`) are laid from our cracked windscreen master (`cracked-windscreen-1`, picked by the owner on 23 Nov 2026) by `assets/vehicle-systems/lay_cracked_glass.py`, kept to the vehicle's own panes. Shown by D'thorga Framework's damage looks below 60% part health, the glass below 70%. No game or other author's art was used. Clipped to the body alone, so no mark falls on a grain front.

| Texture | North SHA-256 | East SHA-256 | South SHA-256 |
| --- | --- | --- | --- |
| Combine_DamageCab | `075b63b00d74170afaeadf52bee0963a8457474106c176ea6cb3336a0a9f09ff` | `fc3d78e057be1f81cb7d5f19588503e9b1c029329da90a0c5b5b8231f12642a3` | `7dcb64c619976aaf09206aafce60a1c9c5490b3defe1373e62ab7c44477b85e3` |
| Combine_DamageChassis | `cb42f5f0beefd9addc917479b6e023375eba48d23d4ae6805cc3eeed4fe332ca` | `f530f3db648db67c98268435a8c8141c21f74c1cb6bc56bd0195e463bcce07ac` | `33bb6ab1bff0adea4efe2b70da187f6a38d22c6a0300581072a74ea7c87e1005` |
| Combine_DamageGlass | `2bff06ae65e6cab985ed45ebf78dcbd1e1dcf0ba9e2637dfc06fad4d639c79e6` | `dc3792250ee75e9d0f708b4fec584b286cab32e6685998dcb106780717fd122e` | `947e85b3c3f4a6b58c63587348e71522de67e9c1a39c977478e4f207cbc3b78f` |
| Combine_DamageGrainTank | `e78577f8296eda9400d1a105d42e819afeece0f59dd236ea15b1eae332af3efb` | `91ad2ef35372f099d2a3139ec3875af5c54aaf35b82aa62006ef1c972767125b` | `754d03c13f2933e9b4c8c5851f11605140259cc030f03f7a893e132704a5c2bc` |

Cut again from the same painting by the dark outline on 1 Jan 2027, at the same size and place (the owner's yes, after seeing before and after): `Combine`. Only the edge and the gaps come from the painting; the colours and the paint stay as they were. East and south are the north turned. How each was cut, and the hash it replaced, are under `recut` in its export.json; `python scripts/art/recut.py check` makes it again and compares it.
