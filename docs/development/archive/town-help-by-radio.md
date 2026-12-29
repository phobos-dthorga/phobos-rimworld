# The radio at a friendly town: trade, cargo and help (3 Dec 2026)

**Status (17 Dec 2026):** TH1 (the supply run's faults), TH2 (the radio button), TH3 (moving cargo) and TH4 (the other help) are all built
(Framework 0.404.0, Radio 0.140.0; test rows 1009 to 1018). Since Framework 0.738.0 and Radio 0.504.0 they work at any trading place, a
travelling merchants' guild as well as a town (test row 2638; `aircraft-destinations.md`).

The owner, 3 Dec 2026:

1. "despite having vehicles at Barracuda's Stream that have driven there over a wireless signal, there is no option to trade available, at
   all, anywhere, despite a marginal signal on one end and a clean signal on the other. This should be rectified somehow".
2. "There should be an option available from the world view screen too that allows for the interchangeable trading of cargo between
   vehicles, with the assumption that friendly pawns at said colony are helping with said transfer of cargo via requests over radio link of
   some kind."
3. "I had to send the truck back three times because despite the option being set for it to wait up to a day after arriving, it still
   decided to go back to the home colony immediately after arriving at Barracuda's Stream."

It builds on [trading by radio](autonomous-vehicles.md#step-11-trading-by-radio-designed-1-dec-2026) (step 11).

**Marks:** **[O]** the owner's word or card. **[code]** read in code. **[save]** read in their save and autosaves, read-only. **[A]** an
agent's choice or figure, for the owner to revise.

## The owner's cards (3 Dec 2026)

The chosen option first; the others kept, so a later change of mind starts from the same list.

| Question | Chosen [O] | The other options |
| --- | --- | --- |
| What the townsfolk's help with cargo costs | **Time by weight, no fee**: free for any faction not hostile; about a game hour per 1,000 kg, at least a quarter hour; the vehicles must stay until it is done | Time and a little silver (neutral factions pay by weight, allies free); at once and free |
| What else townsfolk may do (several could be picked) | **All four**: jump-start a flat battery; refuel from your own cargo or tanker; pump between your tankers; repairs with parts aboard | None left out |
| The trade wait on a supply run | **A longer wait, then go on**: a trade stop waits one game day by default, then drives off as before | Wait until you trade or send it on; as it was (one hour, with the new button to call again) |
| Where the radio button is | **Any vehicle convoy at a friendly town**, crewless or not, on a run or sent by hand. With people aboard the game's own Trade button stays too; the radio adds a better negotiator at home, and the help | Crewless convoys only |

## What had gone wrong [save] [code]

- **The first time**, the truck's stop was still on the default wait of one game hour: the autosave after it left holds no chosen wait.
- **Each time it was sent back by hand**, its run was still running and its target was home. Arriving at Barracuda's Stream, it did not stand
  on its target, so it was taken as stopped short of it and driven on at once, though it stood on one of its own stops.
- **A wait changed during a stay** did not change that stay.
- **The tanker** stood at the same town with its battery at 0.7%: a vehicle with nobody aboard ran its battery flat at a halt, and its radio
  with it, so it held for a radio link it could never get back. The message spoke of reach, never of the battery.
- **Trading by radio existed only inside a run's stop.** A vehicle sent by hand, held or stopped had no way to ask for it, anywhere.

## TH1: the supply run's faults (built)

- **A truck sent back to any of its stops has arrived there**: it stays that stop's wait and does its work. Told from a truck still on the
  tile it is leaving (`RoundRule.ArrivedAtAnother`).
- **A trade stop waits a game day by default** [O], a new stop or one newly set to trade; a stop already saved keeps its wait. An aircraft
  round's town stop the same [A].
- **A changed wait counts for the stay it is in**, from now, and its trade by radio is held as long.
- **A convoy with nobody aboard keeps itself ready at a halt**: it runs its engine while its battery is below a quarter, until it is above a
  half, by the route loops' own rule (the owner's card of 25 Nov 2026); and for up to two game hours [A] when its route waits on something
  running the engine may mend, such as leaked-down air brakes. The player's own **Run engines** switch is left alone.
- **A held truck says its battery is flat** when that is why nobody hears it.

## TH2: the radio button (built)

**On any vehicle convoy of the player's standing still at a town that is not hostile** [O]:

- **Call the town** asks for a colonist on the radio, exactly as a run's trade stop does: the best negotiator whose radio reaches the town's
  radio or the convoy's. The button then says who is on their way, or why nobody can come. On the line, it opens the trade window.
- **A trade a run asked for is the same line**: the button opens that one, so a missed letter loses nothing.
- **The line is held a game day** [A], and let go a game hour after the last thing done over it [A], so a colonist is not kept at the desk.
- **One colonist serves every convoy at that town** [A]: a second convoy there joins the line already open.
- **Tanks**: bulk orders and bulk sales use the same line, for any tanker of the convoy.
- **End the call** lets the colonist go at once [A]. A run's own trade is ended by the run.
- **Bought goods** fill the vehicle with the most room first, then the others, each by its own room [A].
- **At a town with nothing to trade** the line is still held when the player called [A]: its people may help.

## TH3: the townsfolk move cargo (built)

**Ask the townsfolk**, a second button on the convoy, opens the list of what they can be asked for, and of the work in hand, which can be stopped.

- **Between any of the player's vehicles standing at that town** [O], of one convoy or several, towed trailers too. A depot of the player's on
  the town's tile (a trade's overflow) can be emptied into a vehicle [A].
- **One window**: pick two vehicles; each one's cargo is listed with the game's own count controls, and goods move **both ways in one
  order**. It shows each vehicle's load against what it carries, and the time. A vehicle is never loaded past its own capacity.
- **Time by weight, no fee** [O]: a game hour per 1,000 kg, at least a quarter hour. The goods change vehicles when it is done.
- **The vehicles must stay** [O]: a supply run waits for it by itself; a convoy ordered away ends the work, nothing moved, and the player is
  told so.
- **One piece of work at a time on a vehicle** [A]. Splitting or joining convoys at the town does not disturb it.

## TH4: the other help (built)

Asked for in the same menu, each with its time, each refused with its reason:

- **Jump-start a flat battery**: the town's own leads and charger, so no donor, kit or booster pack is needed. A quarter hour [A].
- **Refuel** from fuel the player has there: cargo of any of the vehicles at the town, then their tanks, towed or not. It takes as long as
  refuelling from cargo on the road does.
- **Pump between tankers**: one fluid from one tank to another that holds it, or is empty and may hold it, as much as fits. Pumping is quicker
  than carrying [A]: a game hour per 10,000 kg, at least a quarter hour.
- **Repairs**: the first waiting repair its supplies are aboard for, done by the town's mechanic at Construction 10 [A]. Work needing the
  tuning rig stays for home. A game hour [A]. A rough fix in the field is done only when nothing better is waiting [A]. The logbook names the
  town's mechanic; a fitting or grade the player has ordered, with its goods aboard, counts as a repair.

**Who asks for it**: the colonist on the line; or, with people aboard one of the convoys there who can talk, they ask at the gate and no radio
is needed [A].

## The four questions

- **What it lets the player do**: trade with a crewless vehicle that was simply driven to a town; sort cargo, fuel, batteries and repairs
  there without sending anyone.
- **What it stops them doing**: nothing they could do before. A vehicle being worked on must stay.
- **How it changes the way they play**: friendly towns become service stops on a crewless network, and their goodwill is worth keeping.
- **What outside notices**: the town's people do the work, and the station's logbook records the call. **No goodwill changes** [A, a choice
  stated]: the owner chose no fee.

## Risk, and its setting

**Low [A]**: nothing is lost; the work can be ended by driving off. No setting of its own. The radio's **Colonists trade by radio for crewless
vehicles** still governs the call itself.

## Other factions' vehicles

**Nothing [A, a choice stated]**: the help is asked for by the player for the player's vehicles. A raider's vehicle has nobody to ask, and a
captured one is the player's and is served like any other.

## Its cost

- **Nothing while no convoy stands at a town.** The buttons are worked out only for a selected convoy.
- **A call** is step 11's duty: a look every 250 ticks, its reach kept a game hour.
- **Work in hand**: one look every 250 ticks at a short saved list; nothing with the list empty.
- **A crewless convoy at a halt**: a few fields of each vehicle every 250 ticks.

## Where the code goes

**A faction that flies out to you, rather than a convoy that talks to a town it stands in**, is [dispatches](faction-dispatches.md) (4 Dec 2026).

| Piece | Where |
| --- | --- |
| The trade ask's settable end and its idle time | D'thorga Framework core (`Trade/RemoteTrader.cs`) |
| The figures (times, weights) | `TownHelpRule`, game-free and tested, in the vehicles' rules |
| The call, the help, the saved work, the buttons, the window | D'thorga Framework (vehicles): `TownCalls`, `TownHelp`, `TownWorks`, `Dialog_PhobosTownCargo` |
| The shared line, the calling | Radio Framework (`RadioDuties`) |

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X46: help asked for from a device in the field.
