# Help by radio, and favours owed (3 Dec 2026)

**Status (3 Dec 2026):** built in Radio Framework 0.159.0 (test rows 1072 and 1073) and 0.166.0 (rows 1097 and 1098; paying ambushers is row 1099). Not yet tested in game.

The owner, 3 Dec 2026, of a letter saying Barracuda's Stream had lost its healer, which offered only to send someone or not: "I would think
that a middle-of-the-road option should be given for things like this, especially given the features that we now have such as remote
doctoring over radio." The same screenshot showed the faction already at +100 goodwill, the game's limit, so the 12 goodwill offered for a
journey of days would have given nothing.

Every figure marked [A] is an agent default, authored, for the owner to revise; [O] marks the owner's choices.

## The owner's choices

| Question | Chosen | Not chosen |
| --- | --- | --- |
| Build the radio choice: an hour for 5 goodwill, the request staying open for the other 7? | **Yes** (the agent's lean) | Leave it as two choices |
| What should a faction at the goodwill limit give? | **A trader caravan for nothing, when the player asks** (the agent's lean) | A small gift of medicine with their next caravan. Leave it as it was |

## Help by radio

- **The letter has three answers** (RN46, RE9): come in person, **talk them through it by radio**, or no. The radio choice names who would
  do it: the best at the skill, at the level asked, who is free to take a call. It is the neighbours' call that already exists
  ([neighbours ask for yours](radio-friends-school-medevac.md#neighbours-ask-for-yours)): an hour, on a hand-held beside other work or
  at a desk, for 5 goodwill and a little of the skill.
- **The request stays open** [O]: someone may still go within the ten days, for what is left of the 12 goodwill. Both together never earn more
  than going. A call cut short earns nothing and leaves the request as it was.
- **Offered again on a radio call** [A]: while the town waits and has not been helped by radio, calling that faction shows the same choice.
  So a "yes, we will come" may become radio help later, and so may a runner's request, once the town can be reached.
- **It needs the faction in reach by voice**, from a home with a station. A choice that cannot be made says why. **A town out of reach is a
  reason to build a relay or repeater** ([relays](radio-advice-and-relays.md#relays)). Any settlement of the faction in reach will do [A]:
  they pass it on among themselves. A faction that keeps no radio offers only the journey.

## Favours owed

**A favour is also to pay for a rescue** from a breakdown ([dispatches](faction-dispatches.md#the-price), FD9): built in Radio 0.204.0, not yet tested in game (rows 1623 and 1624).

- **Goodwill with no room is remembered** [A]. Every **12** of it (a journey's worth) is one favour; at most **3** are owed. This counts
  for help given in person, for neighbours' calls, for the regional net's messages and (since 0.166.0) for settlements' contracts. Small gifts (a chat, a check-in, a guest's call) do not count.
  Counting what does not fit, and not only goodwill at exactly 100, matters because goodwill above a faction's natural level sinks by itself: 99 is as
  common as 100, and would have earned one point and no favour.
- **A favour is a trader caravan for nothing** [O], of the kind the player picks: on a radio call, or by asking a visiting trader of a
  faction without radio (RN48). The game's other terms stand (an ally, the season, its wait between requests), and so does the chance of an ambush.
- **A favour misheard on a poor line is still owed** [A]; one ambushed on the way is spent.
- **The standing order to ask a trader in never spends one** [A]: the player chooses when. The game's comms console does not know of favours.
- **The player is told**: the letter says so when its goodwill would not all fit, a message says what was remembered or that a favour is owed, and a
  call shows how far along the next one is.

## The four questions

- **It lets** the player help with a colonist's hour where days away are too much, and gives a faction at the limit something to give back.
- **It stops** nothing.
- **It changes** how a distant town's trouble is weighed, and makes the radio's reach matter to it.
- **Who notices**: the faction (goodwill, or a caravan that comes), the colonist (skill and Social), the station's Log.

**Risk: none** [A]. The player chooses each time, so there is no setting of its own; the letters follow **Neighbours ask for help**.

**Cost** [A]: nothing until a letter or a call is opened: then a walk over the home maps' colonists, and the reach search already kept. One number a
faction is saved, and two values a waiting request.

## The other letters and windows (3 Dec 2026)

The owner: "Are there any other likewise dialog that needs rectifying too?" Every letter, choice window and goodwill reward of ours was
read; the game's own quests and other authors' were not. Four were offered, and the owner chose "All four, please" [O]:

| Where | What was wrong | What it does now |
| --- | --- | --- |
| A neighbour's letter, and a message to pass on | Tied to one colonist: greyed out while they were busy | **Whoever is best and free when the letter is read** (below) |
| Deliveries in settlements' contracts | All or nothing | [Handed over in parts](vehicle-contracts.md#a-delivery-in-parts-and-goodwill-with-no-room-3-dec-2026) |
| Goodwill for a finished contract | Lost at the goodwill limit | Counts towards a favour, as help by radio does |
| An ambush on a convoy | Fight, drive through or turn back, and no paying | [Paying to be let past](vehicle-road-work.md#ambushes-fight-drive-through-or-turn-back-em44) |

Left as they are: a trader asked to call here (free to ask), trading by radio at a town (can be put off), calls to a hostile faction (peace,
paying or daring), and small thanks, which give nothing at the limit on purpose.

**Who answers a neighbour** [A]: the one they asked for, if free; else the best of those at that home who is free, at the skill the call
needs (Medicine or Construction 6 for help, anyone who can talk for a message). The button names them, and whom they stand in for. Nobody
free is the only reason it is greyed out. The four questions are unchanged: it is the same call, taken by somebody else. **Cost**: a walk over
one home's colonists when the letter is opened.

## A fault found on the way

A colonist sent to a desk for a neighbour's call and pulled away (drafted, say) before sitting down stayed "on a call" for good, in the
save too, and could take no other: the call was ended only by the seated step. The job now ends it however it stops, and once a game hour any
accepted call nobody is on is let go, which frees those already stuck.
