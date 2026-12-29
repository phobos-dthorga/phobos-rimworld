# Satellites, paid pictures (30 Nov 2026)

- **Owner's direction** (30 Nov 2026, before bed): "we can create some missile silos similar to that of IRBM for now", and "You can spend a
  few dollars if needed to create the paid art, and I'll do the pickings in the morning". Design: `docs/development/archive/radio-orbit-and-satellites.md`.
- **Scope**: two subjects in the game world (assets/AGENTS.md: paid), two tries each, OpenAI medium, 1024 square. Cap US$1.00.
  - `sat-launch-silo`: the 3 by 3 launch silo, doors closed, seen from directly above. Reference: our approved long-range launcher base, style only.
  - `sat-satellite-item`: the packed satellite on its cradle, as it lies in a stockpile. Reference: our approved long-range missile item, style only.
- **Inputs**: only our own shipped art (rule 1). No game texture or screenshot was supplied.
- **Not a family**: two separate subjects, so no pilot-then-family step; each subject's two tries are alternatives for the owner's pick.
- **Run** (30 Nov 2026, 06:12): four pictures, US$0.237 of the US$1.00 cap; all four on brief, clean white, no tilt or side faces.
- **Review**: background masks on the processor, then `review_cards.py sprites` (x3 and actual size, soil and stone): 0 loose specks on
  every try; offered on the Picks page. Agent's leans: silo 2 (its hazard ring reads at actual size), satellite 2 (cleaner shape).
- **Shipped provisionally** (Radio 0.101.0): the leans, so the build loads.
- **The owner's picks** (30 Nov 2026, the same night): silo try 1 (not the agent's lean), satellite try 2. Shipped in Radio 0.101.1;
  masters on art-masters (c43f39f), the unpicked tries on art-references (b2c823d); picks settled.
