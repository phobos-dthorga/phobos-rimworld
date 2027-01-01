# OxygenTrolley

**AI-generated, then picked by the owner on 12 November 2026** (from night 3's candidates, judged that day). Made on 2026-11-08 with ComfyUI 0.41.0, local, FLUX.2 Klein 4B base fp8 (Black Forest Labs, Apache 2.0): 50 steps, guidance 4, seed 12.

**Made with a LoRA trained on game art.** The run used a private LoRA (the v1 style model, phobos-private-vanilla) that was trained on 60 upscaled vanilla RimWorld sprites. The generator was given our own stand-in drawing `OxygenTrolley-large.png`, and the game's VitalsMonitor sprite (local only, never uploaded) as references. The LoRA and its dataset are not shared and not in this repository. No game art is in this file. Ludeon's EULA allows its resources "as a basis or reference for a Mod" and does not mention AI training, so whether that covers this is unsettled. The owner chose to ship it: see the [design record](../../../../../../../../docs/development/art-and-sound/art-pipeline.md).

**Near-copy check:** passed. The closest was FleshmassPieceC.png (structure 0.297, hash distance 30). Flagged at a hash distance of 12 or less, or structure of 0.6 or more. A slightly tilted copy can still pass.

**Prompt:** phobosvanilla, The machine in the first reference image, an oxygen cylinder trolley: a dark wheeled steel frame with a push handle carrying two gold oxygen cylinders seen end-on with their valves, a regulator with a blue gauge, and a coiled clear mask tube. Keep its shape, layout and colours. Draw it in exactly the art style of the second reference image: a game sprite seen from directly above, south face hinted, with a thick near-black outline around every shape, soft flat cel shading, a muted palette, rounded panel corners and a few small clean details. One object, centred, on a plain pure white background. No floor, no cast shadow, no text, no labels, no people.

- Model SHA-256: `44bab3a86fe98b85d21dd2a4729ebdc3ae51fb8a39f76e457e18c724219e6840`
- LoRA SHA-256: `392b164f1bbe52b0cfd96c629e31e3214bd2571c0de1ab1ab3e8f8d366a88ef6`
- Master `oxygen-trolley-12.png`, SHA-256 `c280cd1a1b565a320979ea9e1c79972e62f650a8aa12740feb7c06960ef33782`
- `OxygenTrolley.png`: 256 x 256 px, from `scripts/art/export_sprite.py`. SHA-256 `f0dd4e627392a420539d92410043ddb4ddddf4bdc78fb8bdac968a410dd11ae9`

Cut again from the same painting by the dark outline round it on 1 Jan 2027, at the same size and place (the owner's yes, after seeing before and after): `scripts/art/recut.py`, as `recut` in its export.json says.
