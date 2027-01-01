# AuthorityIcon

**AI-generated, then picked by the owner on 7 November 2026.** Made on 2026-11-06 with FLUX.2 Klein 4B base (Black Forest Labs, Apache 2.0) in local ComfyUI: 50 steps, guidance 4, seed 14.

**Made with a LoRA trained on game art.** The run used a private LoRA that was trained on 60 upscaled vanilla RimWorld sprites, and industrial medicine and glitterworld medicine (vanilla sprites) as references. The LoRA and its dataset are not shared and not in this repository. No game art is in this file. Ludeon's EULA allows its resources "as a basis or reference for a Mod" and does not mention AI training, so whether that covers this is unsettled. The owner chose to ship it: see the [design record](../../../../../../../../docs/development/art-and-sound/art-pipeline.md).

**Near-copy check:** passed. The closest was Pemmican_c.png (structure 0.47, hash distance 35). Flagged at a hash distance of 12 or less, or structure of 0.6 or more. A slightly tilted copy can still pass.

**Prompt:** phobosvanilla, A medical permission icon: a steel scalpel with a dark handle laid diagonally across a bold red medical cross. Draw it in exactly the art style of the reference images: a small game icon with a very thick near-black outline, bold simple shapes, flat cel shading and a muted palette, readable when shrunk to a thumbnail. One object, centred, on a plain pure white background. No text, no letters, no numbers, no hands.

- Model SHA-256: `44bab3a86fe98b85d21dd2a4729ebdc3ae51fb8a39f76e457e18c724219e6840`
- LoRA SHA-256: `392b164f1bbe52b0cfd96c629e31e3214bd2571c0de1ab1ab3e8f8d366a88ef6` (the first private LoRA, phobos-private-vanilla)
- Master SHA-256: `9bfeb79f1987f570cd1149020bc6ef9fc3c2d429e5127f717eccaf9b2d46c39a`
- This file: 128 x 128 px, from `scripts/art/export_sprite.py`. SHA-256 `7d82795f9e3592cb7ad71c7c2e10ee0f434cb2758a9ff4ff68cb6a4fdadb39f4`.

Cut again from the same painting by the dark outline round it on 1 Jan 2027, at the same size and place (the owner's yes, after seeing before and after): `scripts/art/recut.py`, as `recut` in its export.json says.
