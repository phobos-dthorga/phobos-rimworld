# Hand-off: working boats, slice 2a, starting with her name (10 Dec 2026)

**Status (10 Dec 2026):** done as far as passage: WB58, WB59, WB48 and WB49, and WB18 are built (Framework 0.590.0 to 0.600.0). **The rest of slice 2a is [its own hand-off](working-boats-2a-rest-handoff.md).** What follows is the hand-off as it was written. Slice 1 is built and pushed (Framework 0.583.0 to 0.589.0,
Vehicles 0.154.0; [the slice 1 hand-off](working-boats-handoff.md), done). The design is [working-boats.md](../boats-and-submarines/working-boats.md); this page says
what to do next, in what order, and what to know first.

From the phobos-rimworld session that finished slice 1. **The owner asked for it** (10 Dec 2026): "start Slice 2a with her name, but as a handoff
for another session, to make the most effective use of my tokens". So read only what each task names, and use the tools before reading code.

## Read this first (gotchas)

- **Work in a K: worktree, not the D: checkout**: other sessions keep uncommitted work in D:. The last one used `K:/phobos-rimworld/worktrees/boats`
  (detached; `git fetch` and `git checkout --detach origin/main` first, then `git submodule update`; push with `git push origin HEAD:main`).
- **Take claims before choosing a version or a test row, and check upstream again just before committing.** Other sessions raise D'thorga
  Framework too, and one took rows 2216 to 2218 without a claim while the last session worked, so its row had to move to 2219. After a rebase,
  look for a doubled row in `docs/development/in-game-test-pass.md` and a doubled key in `config/test-evidence.json`.
- **A gate failure in another session's area after a rebase** (the last one: `JointFieldDef` in the radio's Defs) was a stale built assembly:
  `dotnet build src/<Project>` and run the gate again before reading anything.
- **`scripts/query-code.py` has Vehicle Framework's source** (corpus `VehicleFramework-src`) **but not the game's**: a vanilla type such as
  `TimeoutComp` or `Pawn` is not found there. Lean on the build to confirm a vanilla member exists.
- **Python through a Bash heredoc, or `python -`, is refused** by the owner's guard: write scripts into the scratchpad and run them with `</dev/null`.
- **Never label anything untested.** The owner installs everything in the Companion: end with what is pushed and its version, never an offer to install.
- **The owner's decisions are in the record**: WB58 and WB59 on 10 Dec 2026 ("absolutely!", "yes!"), and true tides left out ("I don't think
  we'd gain that much from it").

## The tasks, in order

Each is its own commit, with its changelog entries, test rows, seen-in-play notes (`src/AGENTS.md`) and its record row marked built. Read
`src/PhobosFramework.Vehicles/AGENTS.md`, `external/phobos-modkit/rules/designs.md` and `assets/AGENTS.md` (task 1 draws on a picture) before
starting.

### 1. WB58, her name and port of registry

The row is in [working-boats.md, "Her name, and the harbour's book"](../boats-and-submarines/working-boats.md#her-name-and-the-harbours-book-wb58-wb59). Each of the
colony's boats carries her name and home port on her stern: "Audeamus, out of Amber Eyrie".

- **The name is Vehicle Framework's own**: `VehiclePawn.Rename()` (VehiclePawn_Rendering.cs) already lets the player name a vehicle. Read how it
  stores the name before adding anything; add only the **port of registry**, saved on the boat (a comp or a world component keyed by the vehicle).
- **The port** is the colony she was registered at: set when she is first named, or the first time she is seen at a home; **Register here**
  at another home's harbour board changes it (a button, greyed with its reason away from a home). Another side's boat reads her faction's
  home, as `FrameworkCards.HomeOf` (src/PhobosFramework/Identity/) finds a person's.
- **The lettering is drawn by code, never generated**, over her picture and never replacing it (the owner's rules: words on art are laid on by
  script; our marks go over other authors' art). Find how our code already draws over a vehicle (`CompPhobosNodeLooks`, `GraphicOverlay`) and
  where text is painted to a texture (the Identity tab's `CardPictures` paints a card once and keeps it). Paint each boat's lettering once into
  a small texture, kept until she is renamed or re-registered; never draw text each frame. Its place on the stern per facing is a figure on
  her Def or a default; **the Trawler and the Dinghy are other authors' art**, so look at where their sterns are before choosing.
- **Noticed by**: the harbour board's line for her and the mooring post's "moored here" say her name and port. Callers greeting her (WB48)
  come later.
- **Risk: none**, so no setting. If the lettering would clash with someone's art, a setting to hide it is fine; say so to the owner.

### 2. WB59, the harbourmaster's ledger

A record of the harbour's days, from what really happened. **Build it on the logbook we have**: `PhobosLogEntryDef` and its entries in
`src/PhobosFramework/Persistence/Logbook.cs` (its words in XML; names kept as written at the time). New entry kinds for what slice 1 already
does: moored and sailed (from `Moorings`), left on a far shore and watched (`BoatsAshore`), cargo taken aboard and delivered (`Contracts`,
SeaCargo), a gale warned of (`HarbourBoard`). Each entry with her name and port (task 1), the date and the sea that day (`TileSea.Now`). Shown
as a page on the harbour board and among the colony's Ledger pages. **Moored and sailed must not flood it**: one entry when she comes in
and one when she leaves, never per look.

### 3. WB48 and WB49, ships that call, then the rest of slice 2a

Rows in [Part eleven](../boats-and-submarines/working-boats.md#part-eleven-ships-that-call-ships-taken-and-ransoms-wb48-to-wb57). A coastal friend's boat sails in from
the map's edge to a free berth that holds her (`Moorings`, `MooringRule`; the basin and way out from `Waterways` say whether she can get in),
ties up, trades from her hold (WB49: heavier goods first), and leaves (WB51). The first callers come in the Trawler, so no new art. Read the
rows' four questions and their risk grade before designing; the ledger (task 2) gains "called" and "traded".

After these, slice 2a's other rows in the order of [the slices table](../boats-and-submarines/working-boats.md#an-order-of-slices-agents-default): WB18, WB4 (the first
seven finds), WB5, WB9, WB12, WB24. The harbour board's "who is out and when due", the late-boat letter and the mast's cone and ball come with
boats at sea.

## After slice 2a

Slice 2b, the sea's danger (WB8, WB10, WB11, WB40 to WB43), arrives whole and on from the start, by the owner's choice. When WB40 is designed,
**ask by card what "a timber pile's lines part" means** (the agent's lean: she comes loose and drifts or goes aground, as in WB10, never sunk
at her mooring). The large workboat (slice 3) needs her two measurements first.
