# D'thorga Framework's Workshop page scenes: paid request record

**Decision (owner, 30 Nov 2026, on the Companion's Picks page):** the header, attempt **2**; room gases and fire, attempt **1**;
standby power, attempt **2**.

- **Request:** `workshop-framework-paid.json`, three scenes, OpenAI's image model at medium quality, two attempts each, at
  1536 x 1024, no references.
- **Why paid:** the owner, 30 Nov 2026, choosing how the Workshop pages carry so much content: "We'd have to use paid services for
  the images, I think, along with a mix of the assets we already have", after choosing pictures first with text behind, hosted from
  this public repository.
- **Cap:** US$0.50, the owner's card of 30 Nov 2026 ("Run it, cap US$0.50"), after a dry run that said at most about US$0.32.
  **Spent:** about US$0.25 (US$0.042 an image).
- **References:** none. Nothing was uploaded but the prompts.
- **Shipped by** `scripts/art/workshop_cards.py workshop/PhobosFramework/cards.json`: each scene cropped wide, with the house crest
  (the header) and every word laid on by script, never generated, into `workshop/PhobosFramework/images/`, each with its record.
- **Terms:** OpenAI's Services Agreement as summarised in `docs/development/art-and-sound/paid-image-generation-rules.md` (API customers own Output;
  it may not be unique); not re-read for this run.

| Scene | Attempt | Review at native size | Outcome |
| --- | --- | --- | --- |
| Header | 1 | The shed, a helicopter and the mast at dusk, a colonist walking in from the left; the sky a little flat | Not picked. Archived on `art-references` |
| Header | 2 | The same scene closer, the rotor and the mast's red light clear, a brighter sky low down | **Picked** |
| Gases | 1 | A stone storeroom, a thick layer of smoke under the roof, a sealed helmet at the vent, a colonist with a cloth by the door | **Picked** |
| Gases | 2 | The same room with shelves; the smoke thinner | Not picked. Archived on `art-references` |
| Power | 1 | A wide dark workshop, one bench lit, a battery cabinet with green lights | Not picked. Archived on `art-references` |
| Power | 2 | A long workshop and a dark corridor, one bench lit, a row of battery cabinets with green lights | **Picked** |

No try held lettering, a logo or a watermark. Masters of the picks are on `art-masters` (b836bcb), the other tries on
`art-references` (7555ede).
