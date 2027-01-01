# Signal

**AI-generated, then picked by the owner on 7 November 2026.** Made on 2026-11-07 with ComfyUI 0.41.0, local, FLUX.2 Klein 4B base fp8 (Black Forest Labs, Apache 2.0): 50 steps, guidance 4, seed 12.

**Made with a LoRA trained on game art.** The run used a private LoRA that was trained on 60 upscaled vanilla RimWorld sprites. The generator was given the game's industrial medicine and glitterworld medicine sprites as references. The LoRA and its dataset are not shared and not in this repository. No game art is in this file. Ludeon's EULA allows its resources "as a basis or reference for a Mod" and does not mention AI training, so whether that covers this is unsettled. The owner chose to ship it: see the [design record](../../../../../../../../docs/development/art-and-sound/art-pipeline.md).

**Near-copy check:** passed. The closest was FleshmassPieceC.png (structure 0.402, hash distance 33). Flagged at a hash distance of 12 or less, or structure of 0.6 or more. A slightly tilted copy can still pass.

**Prompt:** phobosvanilla, A radio signal icon: a small antenna with three curved signal arcs spreading from its tip. Draw it in exactly the art style of the reference images: a small game icon with a very thick near-black outline, bold simple shapes, flat cel shading and a muted palette, readable when shrunk to a thumbnail. One object, centred, on a plain pure white background. No text, no letters, no numbers, no hands.

- Model SHA-256: `44bab3a86fe98b85d21dd2a4729ebdc3ae51fb8a39f76e457e18c724219e6840`
- LoRA SHA-256: `392b164f1bbe52b0cfd96c629e31e3214bd2571c0de1ab1ab3e8f8d366a88ef6` (the first private LoRA, phobos-private-vanilla)
- Master SHA-256: `6a1d8cf62a622f40d0f32154a0f6e2d78346444964b34a78cbf6277b7b66b2fb`
- This file: 128 x 128 px, from `scripts/art/export_sprite.py --all-white --threshold 250 --soft 20`. SHA-256 `457b1bd420fb72043762d27946872b5ff83671887477a1bca556ef411055820f`.

Cut again from the same painting by the dark outline round it on 1 Jan 2027, at the same size and place (the owner's yes, after seeing before and after): `scripts/art/recut.py`, as `recut` in its export.json says.
