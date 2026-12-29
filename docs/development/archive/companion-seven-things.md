# D'thorga Companion: seven things that built up (23 Dec 2026)

**Status (27 Dec 2026):** every slice with a go is built: `cg-s1` to `cg-s6`, `cg-s8` and `cg-s9` (D'thorga Companion 0.217.0 to
0.221.0, 0.225.0 and 0.226.0; phobos-modkit 1.335.0, 1.336.0, 1.340.0 and 1.341.0). `cg-s7` (editing values) is a sketch with no
go. Visual Studio's own list of screen notes (`cg-s6.4`) comes with that add-on's next version. The Linux ways of `cg-s8` follow
their documentation and have run on no Linux disk. **No card waits.** All six asked about what was built
were answered on 27 Dec 2026, each as built ([the answers](#six-more-answers-27-dec-2026)).
Rows CG1 to CG42, list `config/designs/cg.json`. This record is updated by each
session that builds a piece.

This is about **D'thorga Companion and its tool kit**: the Mod list page, the panel on the right, other authors' mod settings,
copies and packing, and Ask a session. Every piece is built in phobos-companion or phobos-modkit (one piece changes this
repository's own install script). The list lives here because Companion's other designs do (`sp`, `ho`, `dp`) [A].

Marks: **[O]** the owner's words or choice, **[C]** read from the code or measured on 23 Dec 2026, **[A]** the agent's proposal
or assumption, for the owner to revise.

## Read this first (gotchas)

- **Nothing here is run on the owner's real copies, settings or Steam by a session.** The real packing run, putting a settings
  file back and every AI edit are the owner's own press in Companion [O]. A build session tests on made-up files only.
- **Two of the owner's earlier choices are reversed here, by the owner, on 23 Dec 2026** [O]: "One zip per backup" (23 Nov 2026)
  becomes install backups kept store-once, and saves' safe copies left plain (28 Nov 2026) becomes earlier copies packed.
  [The two choices](#two-earlier-choices-reversed) gives both dates and why.
- **Look again probably loses an unsaved Workshop page text on the Publish page today** [C, read in code, not run]: `cg-s1.1`
  tests that first.
- **Today's safe-copies code cannot see a packed earlier copy** [C]: pruning, sizes and "let go" look for the plain name. So
  the readers learn both forms (`cg-s5.2`) **before** anything is packed.
- **The order is held by `after` in the list**: `cg-s1` → `cg-s3` → `cg-s2` → `cg-s5` → `cg-s4` → `cg-s6`.
  `design-progress plan` shows it, and `design-progress handoff <piece>` writes each piece's prompt.
- **Each piece sits in one repository**, so its handoff goes to a session there (design handoffs, HO10).
- **Three shared rules and eight of Companion's own change**, each in the commit that builds its piece
  ([the rules](#rules-that-change)). The shared rules change on the owner's word, given by these cards.

## What the owner asked [O]

23 Dec 2026: "This is a research and record purview for Companion. But here are some grievances I have that accumulated over time:"

1. "Should the 'Mod List' in Companion look for the Workshop ID in some areas while retaining the in-game ID in others?"
2. "For the same area above, we also need a button that takes you straight to the Workshop Page of a given mod."
3. "Same area as above again, doing a 'Look Again' does not refresh the list of mods while you are editing them."
4. "The 'Follow Along' on the right-hand side of Companion needs to be made into a scrollable list, as long as the page would've
   normally have otherwise been WITHOUT the Follow Along being there in the first place."
5. "Do you think there should be a section in Companion, just like the one in 'Mods', for our settings but instead, it concerns
   those of third-party mods?"
6. "Are there any other areas of Companion where both incremental backups and archiving/compression can further or yet be used?
   Perhaps even, stronger compression methods as well?"
7. "Lastly, I want to give the 'Ask a Session' within Companion the ability to make edits of its own where appropriate. One area
   where this would be particularly useful would be in the 'Publish' area."

Later the same day: "Would using Windows' own XPRESS16 filesystem compression be a possible, worthy, option for some areas?" And,
of the first plan: "Have you worked this plan with our other, current, designs and their handoffs in mind? Do any of the other
designs and perhaps their handoffs need to be actually changed, added towards, etc.?" The section
[worked against the other designs](#worked-against-the-other-designs) answers that.

## The answers in short

| # | Asked | Answer |
| --- | --- | --- |
| 1 | Workshop ID or in-game ID | **Both, each where the game uses it** [C]. The active list is keyed by package ID; a mod's settings file by its folder name, which is the Workshop number for a Workshop mod; Steam knows only the number. Companion joins everything by package ID today, which hides faults (F1) |
| 2 | A Workshop page button | Yes, wherever a mod is named, opening in Steam, in the browser, or copying the link [O] |
| 3 | Look again while editing | A fault, and a wider one than the Mod list: the button never reads the page in front, on any page (F3) |
| 4 | Follow along | The panel stays in view and never makes a page longer [O] |
| 5 | Other authors' settings | Yes [A], as "Settings in play", tabbed sub-pages inside the Mod list page [O] |
| 6 | Backups and packing | Yes, in six places (F6); the saves' earlier copies are the largest by far |
| 7 | Ask a session editing | Three routes, all chosen [O]: the AI proposes and the owner accepts; a note says "may change"; a note starts a session |
| + | Windows' own compression | Worth it as a second tier, for files that must stay readable in place; measured first (CG21). **Used on the caches and the newest save copies, with Linux's own way beside it** [O] (CG38, CG39) |

## What was found [C]

File and line are from the working trees of 23 Dec 2026: phobos-companion at 0.215.0 (`9eb1a9a`), phobos-modkit at 1.318.0.

### F1. One mod, several identifiers

- **The game uses three.** `ModsConfig.xml` and load rules use the package ID. A settings file is
  `Config/Mod_<folder>_<class>.xml`: `Verse.Mod.GetSettings` calls `LoadedModManager.ReadModSettings(intContent.FolderName,
  GetType().Name)` (RimWorld 1.7, read with `scripts/query-code.py`). For a Workshop mod the folder name is its Workshop number.
  Steam (subscribe, updates, the Workshop page, the safe copies' `workshop-mods` set) uses the number alone.
- **Companion's key is the package ID everywhere** (`src/lib/modlist/draft.ts`, `editor.ts:12`, `ModListBoard.svelte:103`); the
  Workshop number is an extra field, shown labelled nowhere.
- **The kit drops every second copy of a mod on purpose**: `mods_data` in `mod_list_cli.py` (about 262 to 290) has
  `if key in seen: continue`, in the order game, local, Workshop. A Workshop copy with a local twin vanishes from Edit without a
  word, and Unsubscribe is not offered for it. No check reports two copies; `twice` means a list naming one mod twice.
- **`x` and `x_steam` share a key** (`bare_id`, `games/rimworld/loading.py:45-48`). A list naming both would give Edit two rows
  with one key, which stops a Svelte page (as "Frozen page = duplicate keys" has before) [C, read, not run].
- **Two separate resolvers of the `_steam` rule**: `games/rimworld/mod_list.py:459-464` and `loading.py:59-75`.
- **The remembered-mods file keeps one entry per key** (`mod_list.py:212-233`), the last copy winning; a changed
  `REMEMBERED_FORMAT` returns `{}` (`:204-209`), so the memory would be lost.
- **The mod review's baseline is one entry per key too** (`mod_review.py:123-139`): two copies can read as a false update.
- **Project Zomboid**: one Workshop item can hold several mods; `_by_number` keeps the first (`mod_list_cli.py:852-857`).
- **No filter matches a Workshop number.** Edit's filters match name, package ID and authors (`draft.ts:231-241`). A pasted link
  is read in one place, "Add a mod from the Workshop" (`editor.ts:184-192`, `workshopNumberIn`).

### F2. The Workshop page button

- "Open in Steam" exists on some What's wrong findings (`ModListPage.svelte:349-356`), Saved lists' missing mods
  (`ModListSaved.svelte:224-234`) and Publish (`PublishPage.svelte:382-391`).
- **Two copies of one host function**: `mod_list_page.rs:418-429` and `publish_page.rs:701-706`. The address is
  `steam://url/CommunityFilePage/<number>`, through `process::open_address`.
- The host opens **only a number named in this run** (`mod_list_page.rs:423-429`); `mods()` already adds every listed mod's number
  (`:160-170`), so Edit needs no new allowance, but other pages that name a mod do.
- No view shares a mod row. Performance's Whose code is a list box: "a button cannot sit in it" (`docs/performance.md:136-142`).

### F3. Look again

- **The button and the R key are two different things.** The button runs `refresh()` (`src/App.svelte:170-180`): it reads the
  kit and Home, lets hidden kept pages go and rescans what waits. **It never reads the page in front.** R goes to the newest view
  offering `look-again`; six do (Code health, Texts, Search, and the Mod list's What's wrong, Sort and Saved lists).
- **The Edit board offers no `look-again`** (`ModListBoard.svelte:474-481`), so R there runs the hidden What's wrong check. The
  board before 0.108.0 had it; commit `478a37a` dropped it in the rebuild.
- **`refresh()` is also called by the program itself**, in six more places (`App.svelte:283, 300, 599, 679, 798, 803`).
- **Two pages re-read by accident**, because `refresh()` hands them a new `game` object inside a tracked effect:
  Game files blanks to "Reading" (`GameFilesPage.svelte:63-66`), and **Publish re-runs `loadCard()`, which removes the page editor
  and with it an unsaved Workshop page text** (`PublishPage.svelte:179-182, 804-839`) [read, not run].
- **What a press gets past today:**

  | Layer | Passed today? |
  | --- | --- |
  | The kit's manifest in memory (`kit.rs:494-531`) | No; right while the kit's files are unchanged |
  | The host's held answers (`src-tauri/src/lib.rs:163`) | Only with `fresh`, which `refresh()` never sends |
  | A reading already running (`lanes.rs:367-416`) | No, even with `fresh`: it joins the old run |
  | The kit's own kept pieces | Never; they are keyed by size and time, so they are right anyway |
  | A run begun beforehand (`ready.rs`) | Harmless: it reads its data only once asked |

- **The Edit board's `load()` already keeps unsaved edits** when the list on disk is unchanged, and sets them aside with a
  message when it changed (`startDraft`, `ModListBoard.svelte:161-173`). A mod switched on only in the draft, then removed from
  the disk, stays as a bare key and Save is refused until it is switched off.
- **The look for changes misses a new subscription**: "installed" looks at the install folder and our own mods' folders
  (`core/src/changed.rs:115-123, 182-191`). `game()` stops silently at 5,000 entries (`:51-53`), and a look may take 5 s at most.
- **Pages that say no way to read again**: Code map, Mod list, Publish, Safe copies, Save explorer, Search give no `run`; Chat,
  Explorer, Guide, Memory and Performance read nothing again by design (`readsAgain([])`).
- **Two Guide entries are wrong today**: `guide/task-edit-mod-list.md` describes the editor before 0.108.0, and
  `guide/page-modlist.md` says R reads again, which is untrue in Edit.

### F4. The panel on the right

- `aside.inspector` (`src/App.svelte:515-602`) holds Follow along, the page's source, the colour key and the tools' state.
- `.workspace` (`:924-927`) is a grid of three columns and **one automatic row**, as tall as its tallest cell. `.inspector`
  (`:929-942`) has no overflow, height or sticky rule. Follow along's history (`ThingHistory.svelte:47`, ten commits a page, each
  with its changelog text) is often the tallest thing, so it sets the page's height.
- The window scrolls, and a page's remembered scroll is the window's (`PageFrame.svelte:160-169`).
- At `max-width: 60rem` and `44rem` (`:1044-1078`) the panel sits under the page.
- Its home was the agent's choice (`docs/design-record.md:2276-2294`): "so no page's own layout moves as the editor moves". The
  growth breaks that intent.
- axe's `scrollable-region-focusable` is among the rules the tests run: a scrolling box with nothing focusable inside fails it.

### F5. Other authors' settings

- **The kit reads them already**: `rimworld-settings` (`games/rimworld/settings.py`, `settings_cli.py`) maps each `Mod_*` file to
  its mod (`split_name`, `:52-65`), flattens values (`:73-91`), snapshots and compares (`:166-198`), and lists files left by
  removed mods. **It declares no surface** (`settings_cli.py:193-195`), so Companion cannot find it.
- **The game writes only values that differ from a mod's default** (`settings.py:9-10`). Defaults and labels are in each mod's
  code, so for other authors' mods a page shows what was changed, not every setting.
- **The owner's Config folder**: 227 entries, 210 of them `Mod_*` files, 38 MB; the largest is 4.4 MB. Four are not in that
  shape (`ModSettingsFrameworkMod_Settings.xml`, `PrisonLabor_Prefs.xml`, `RimHUD/`, `VehicleRaidFramework/`).
- **HugsLib's `ModSettings.xml` is in a folder beside Config**, so the safe copies' `game-settings` set (root
  `rimworldConfigPath`, include `**`) does not hold it, and the reader only counts it (`docs/rimworld-settings.md:19`).
- **70 dated folders of earlier settings are on K: already** (9 MB): `game-settings` names no `keepEarlier`, so every earlier
  copy stays. Each is stamped with the run that **replaced** the copy, and holds only the files that changed.
- **`safe-copies restore` restores only the present copy of a set or unit** (`safe_copies.py:1031-1076`): no single file, no
  earlier copy, no undo, no check that the game is closed.
- **The Mod list's four views are not tabs**: they are toggle buttons in local state (`ModListPage.svelte:199-224`); there is no
  `modlist` row in `src/lib/shell/tabs.ts`.
- **Names in use**: the Settings page, "Settings to look at" (Mods), plugin settings, and Search's "Mod settings" (ours only).

### F6. Copies and packing

- **What packs today**: zstd level 3 (`packed.py:27, 61, 169`); gzip 6 for the assembly archive; zip deflate 6 for install
  backups; zlib 1 for cached pieces. **No long window, no dictionary, no multi-threading, no hard links, no differences.**
- **Measured on parts of a save** (single thread, in memory, the game running; whole files will differ):

  | Test | Result |
  | --- | --- |
  | 48 MB of a save, zstd 3 | 21 times smaller |
  | The same, level 3 with a long window | 24 times |
  | The same, level 10 with a long window | 28 times |
  | 16 MB of a save, level 19 | 33 times, against 20 at level 3 |
  | A save as its difference from one about 4 hours older | 48 MB to 0.25 MB |
  | `Assembly-CSharp.dll`, 15.7 MB | gzip 5.86 MB, zstd 3 5.79, zstd 19 4.69, as a difference from the last version 3.93 |

- **Sizes** (K: has 84 GB free of 466, D: 18 of 932, C: 124 of 1,862; all NTFS on NVMe):

  | Thing | How kept today | Size |
  | --- | --- | --- |
  | Safe copies of RimWorld saves | Each changed file copied whole, plain; 5 earlier | **8.7 GB + 27.8 GB earlier** (11 GB on 28 Nov) |
  | Safe copies of other games' saves | The same | Zomboid 975 MB in 102,893 files, Kenshi 700 MB, Ostranauts 195 MB |
  | The safe copies' own records | Plain JSON | 158 MB; 24 MB at zstd 3 |
  | Install backups | One full zip each, 28 of them | 1,041 MB |
  | Workshop upload candidates | A full copy per upload | 576 MB |
  | Performance recordings | Traces at zstd 3, indexes plain | 876 MB: traces 666, indexes 194 |
  | Game runs | Plain; the standard save held twice | 5.7 GB |
  | Save indexes, code indexes | Rebuilt on demand | 2.75 GB, 1.4 GB |
  | Companion's records | Store-once, zstd 3 | 172 MB; 24 older folder copies (about 155 MB) still wait for `records pack --apply` |

- **A packed earlier copy is invisible to today's code**: `prune_earlier` (`safe_copies.py:771-795`) and `_earlier_of` (`:894`)
  look for the exact plain name, so `keepEarlier` would never let a packed copy go; `status`, `let-go` and sizes miss it too.
- **`packed.pack` removes the plain file with no flush to disk** (`packed.py:98-115`), and returns early when only the packed
  file exists, so "harder" needs a function of its own. A cut pack leaves `<file>.<pid>.partial`, which nothing sweeps.
- **What reads the copies as they are** [C]:
  - Workshop mods back on one press, and Home's note after a power cut, read the **present plain copies** named in `state.json`
    (`workshop_look.py:77-211`). Packing earlier copies is safe; packing present ones would break it.
  - `_same`, `verify` and `restore` read the plain present copy (`safe_copies.py:717`). Earlier copies have no hash in `state.json`.
  - Install backups are read inside the zip by "peeks", keyed by the zip's size and time; "Install only what's committed" uses the
    same backups folder through a junction; `config/cleanup.json` here matches `.zip` with `keepNewest: 1`.
  - `upload` without `--candidate` takes the newest **folder** under `staging/<mod>` (`steam/publish/upload.py:108`); Steam must be
    handed a real plain folder; receipts keep the candidate's path and hash.
  - Clean up offers recordings after 14 days by the **folder's** time (`cleanup.py:143-168`): writing inside it restarts that clock.
  - A long pack holding the safe copies' lock makes the daily run refuse, because it waits 0 s. `power-cut` does not look at K:.
- **Two stated rules lived only in an agent's memory**: "for a kept-forever file use `packed.pack` or its `Store`, never a new
  codec", and the owner's choice of 28 Nov 2026 to leave saves plain.

### F7. Ask a session

- **What it does**: `AskSession.svelte` finds the nearest `[data-ask]` part; the window gathers a picture of the part, its text
  (`innerText`, cut at 8,000 characters), the page's address and the owner's words; `save_screen_note` writes
  `screen-notes/<id>/` and copies one line to the clipboard; a session reads it with the kit's `screen-notes`.
- **Ask the AI**, in the same window, gets three read-only tools and answers in words: "Never give the model a tool that writes,
  runs code or goes online. Its answer is shown as text, never acted on" (Companion's `AGENTS.md:260`).
- **On Publish**: one button, beside Prepare and Upload. The part sent is the whole mod view with only the open tab. **The page's
  source is probably not sent**: `innerText` leaves out a text box's typed value. Unsaved edits are not flagged.
- **`page --write` refuses a text with a problem, but never compares it with the text the editor began from**
  (`steam/publish/editor.py:49-58`), so a save can overwrite another session's change. `page --check --stdin` is already wired
  (`publish_page.rs:485`, 64 KB at most).
- **Companion can already start an agent**: the Chat page (ACP), with a line-by-line card and **Make this change** for every write,
  commands sorted Refused / Ask / Automatic, its switch off until turned on. No real agent had been started as of 23 Nov 2026.
- **A screen note's fields are fixed** (`screen_notes.py:104-121`): an unknown field is dropped.

## The owner's choices (23 Dec 2026, by card) [O]

Each card as put, the chosen option first. Where the owner wrote their own answer, it is quoted.

**The Follow along panel makes a page longer today. How should it be bounded?**

- **Chosen: stays in view.** Never taller than the page would be without it, and never taller than the window; it stays on
  screen while the page scrolls, with its own scroll bar.
- As tall as the page: exactly as tall as the page without it; on a very long page it scrolls away with the page.
- Only its history scrolls: the panel stays in view, and only the list of commits inside it scrolls.

**A section for the settings of other authors' mods: which parts?** (several may be chosen)

- **Chosen: show values.** Each mod's saved settings, found by Workshop number or folder, with a filter; files left by removed mods.
- **Chosen: what changed, and when.** Compares the dated copies on K:.
- **Chosen: put a file back.** One mod's whole settings file from a dated copy, on a press and a yes, the game closed, the
  present file backed up first, with an undo.
- Edit values: change single values in Companion. **The owner: "Document the possibility of Editing Values at the very least
  as an experimental feature for the future."** It is `cg-s7`, a sketch with no go.

**Ask a session making edits of its own: which of these?** (several may be chosen) **All three chosen.**

- **The AI proposes, I accept**: a new text, checked by the kit, shown as a difference; "Use this text" puts it in the editor
  unsaved; the AI never writes a file.
- **The note says "may change"**: a tick in the window; the session that reads the note edits without asking first, and its
  answer on Home says what it changed. One line of the shared rules changes.
- **Companion starts a session**: no pasting.

**Safe copies of RimWorld saves have grown from about 11 GB to 36.5 GB. Pack the earlier copies?**

- **Chosen: pack each alone.** Each earlier copy packed by itself with a stronger setting, checked byte for byte before the plain
  one goes; the newest stays plain; a power cut or one bad file can never spoil another.
- Pack as differences: smallest by far, but an earlier copy then needs the copies after it.
- Leave them plain: the choice of 28 Nov 2026 stands.

**The Workshop page button: where should it open?**

- **The owner: "All of them, where appropriate."**
- Offered: the Steam client plus Copy link; the Steam client only; the web browser.

**Where should the section for other authors' settings live?**

- **The owner: "I have a better idea for 'Settings in Play' instead of it being an entire, dedicated page on the left-hand side.
  We create tabbed pages within the Mod List page as kind'a sub-pages."**
- Offered: a new view on the Mod list page; a tab on the Mods page; a page of its own called Settings in play.

**Beyond the saves' copies, which other places should be packed or kept store-once?** (several) **All four chosen.**

- **Old recordings, harder**: recordings older than 14 days packed again at the strongest setting, at night, one thread, never
  while a game runs.
- **Install backups once**: each file kept once however many backups hold it; restoring goes through Companion or the kit.
- **Upload copies once**: each file kept once across uploads.
- **Other games' saves too**, and the safe copies' own records.

**Which may be built now, each as a new session?** and **does "work as far as you can without me" also give the larger three
their go?**

- **The owner: "I'm heading to bed soon so I'd like you to work at things as far as you can go without me, but as a new session,
  of course, that's not research oriented."** Then: **"Everything, in order"**: all six slices, each in its own session, one after
  another; the real packing run and every AI edit still the owner's own press.
- Offered: the small three and plan the rest; also the parts that only read.

**How should a note start a session?** (it meets the answer of 20 Dec 2026 to card `ho-ide-start-session`)

- **Chosen: Claude Code's own panel first**: filled in, not sent; the Chat page route built second.
- Chat page only. Both at once.

**May a press of Look again go online?**

- **Chosen: only where its switch is on**: it does what that page's own R key does today.
- Never online.

**Old recordings are packed at 14 days, and Clean up offers to delete them at 14 days. Which should happen?**

- **Chosen: pack, and still offer.** Packing never resets the 14-day clock.
- Pack, and offer at 60 days. Leave recordings as they are.

**Should Settings in play also show our own mods' saved settings?**

- **The owner: "Offer filters, maybe?"** Read as [A]: one list of every mod, with filters for ours and other authors'.
- Offered: all mods together; other authors' only; move "Settings to look at" there.

**Where should Windows' own file compression (XPRESS16K or LZX) be used, once slice `cg-s5.7` has measured it?** (answered in
Companion, the same evening)

- **Chosen: caches and the newest save copies.** The caches our tools rebuild and read (save indexes 2.75 GB, code indexes
  1.4 GB, decompiled code, game runs 5.7 GB) and the newest plain save copies (8.7 GB), packed again at night when a file was
  rewritten. **The owner added: "We'll need to find an alternative for Linux which I know has its own solutions though it tends
  to be dependent on the filesystem of choice."** That is CG39.
- Only the rebuilt caches: nothing that is a safe copy is touched.
- Those, and the Workshop mods' copy (about 12 GB), with the stronger LZX.
- Nowhere: keep the measurements and use only the packing already chosen.
- The agent leaned to the chosen one. The card asked to be answered after the figures; it was answered before them, so CG38
  keeps the figures' say [A].

**May AI programs ask the tool kit for your mods' saved settings?** (answered in Companion, the same evening)

- **Chosen: offered, with marked values hidden.** An AI program may ask for it and sees every value except those marked as a key
  or password.
- Not offered to AI programs: the reports server leaves it out. **The agent leaned to this one; the owner chose otherwise.**
- Offered as counts only: which mods have saved settings and how many, never a value.

### Two earlier choices reversed

| Earlier choice | Where it was written | Now [O] | Why it changed [C] |
| --- | --- | --- | --- |
| 23 Nov 2026, "One zip per backup", over plain folders and "a store keeping each file once" | phobos-modkit `docs/installs.md:172` | Install backups kept store-once, with an "export as a zip" | 27 backups were 855 MB then; 28 are 1,041 MB now, most of each the same files |
| 28 Nov 2026, saves' safe copies left plain: "I'm alright in regards to the compressed safe copies" | Only an agent's memory note | Earlier copies packed, each alone; the newest plain | 11 GB then, 36.5 GB now |

## The design

### `cg-s1`. Look again reads the page

- **CG1. One route.** The button and the R key are one action: read the page in front again, then what the button reads today.
  A page's own `look-again` override goes, or calls the same function. The person's press is told apart from the program's own
  six calls of `refresh()`, which stay as they are [A].
- **CG2. A forced reading.** A press sends `fresh`; the host skips its held answer and **does not join a reading begun before the
  press** (a way of its own into `lanes`). The old answer may show meanwhile, with the bar; buttons that change something stay
  locked until the fresh one lands. The kit-wide fresh switch is **not** used: code guards alone took about 18 s. The Workshop
  pages cache and the mod databases stay as they are, and the page says so. A forced reading is timed with the page openings.
- **CG3. Every page says how it is read again**: page rule 4's `run` takes "fresh". Code map, Mod list, Publish, Safe copies,
  Save explorer and Search each gain one. Chat, Explorer, Guide, Memory and Performance read nothing again and say so in a line;
  Explorer never takes a snapshot on Look again. A plugin's page is never run by it. The page-rules test refuses a page with
  neither, so a new page (the submarine's "Works in stages", `sub-yd-s8`) is held to it.
- **CG4. A page keeps what it holds.** Publish's editor never reloads while its text is unsaved; Game files does not blank. The
  Edit board re-reads through `mod_list_mods`, keeps unsaved edits, the selection and the scroll; a mod that left the disk and
  was on only in the draft leaves the draft, with a line saying so; a list changed on disk sets the draft aside, as today. This
  amends "A page holding something unsaved is told, not read again" (Companion's `docs/design-record.md:2463`), which stays true
  for the quiet check on coming back to a page.
- **CG5. The look for changes sees a new subscription**: a new part, "workshop", read from Steam's own list file for the game
  (`appworkshop_<app>.acf`) and item folder times, not a count of the folder. It is a part of its own, so widening "installed"
  does not drop other held answers on every Steam update. "Read again now" is offered even with unsaved edits.
- **CG6. Going online** [O]: Look again asks Steam or fetches lists only where that page's own switch is already on.

### `cg-s3`. The panel stays in view

- **CG7.** In the three-column layout the panel adds nothing to the row's height, stays in view while the page scrolls, is never
  taller than the window, and scrolls by itself. In the two narrow layouts it sits under the page as today.
- **CG8.** The scrolling box has a name and can take the keyboard's focus; it works at 200 % text; the page's remembered scroll
  and a screen note's picture ("scrolled parts included") are unchanged. Joined statements' "About this" will sit at this
  panel's top: it stays reachable without scrolling the panel [A].
  - **Save a picture must still show the whole panel** (told by the session that fixed 0.215.1's picture fault, 23 Dec
    2026; not checked by this record): `capture()` opens every scrolling box out by setting `overflow: visible` and
    `max-height: none`, which would **not** undo a fixed height or a sticky or absolute placing. So the panel is bounded in a
    way that picture-taking opens out, or `capture()` learns to undo it, and a test holds it.
  - **The panel's width needs nothing here**: the window wraps its buttons correctly; only pictures of it were wrong, and
    that is fixed in `capture.ts` for 0.215.1 (the same session's finding).

### `cg-s2`. One mod, its copies and its IDs

- **CG9. A mod and its copies (kit).** `mod-list mods` keeps one row per mod and adds `copies`: each with its source, folder and
  Workshop number, and which one the game loads. Sort moves and saved lists' rows carry the number. A Zomboid item holding
  several mods names them all. The search index takes Workshop numbers.
- **CG10. A "two copies" finding**, a new kind (not `twice`): it names both folders and which the game loads. Where the list
  itself names the copy, it is a plain line, never a fault: a local and a Workshop copy of our own mods will be usual [A].
- **CG11. One place for the `_steam` rule**, with a code guard; the remembered-mods file gains fields **without** a format
  change; the mod review's baseline keeps each copy.
- **CG12. A mod's links, as data.** The kit gives each mod its links (its Workshop page; its own web address from its About
  file). One host function opens them, and each page that names a mod adds its numbers to the known set. One Svelte part shows
  them: **Steam, browser, Copy link** [O]. A mod with no Workshop page keeps the button greyed, with its reason. In a list box
  the links sit in the chosen mod's details.
- **CG13. Both IDs shown with labels**, each with Copy, in the mod in focus. Filters and Go to anything match a Workshop number
  or a pasted link, through the one reader of links there is (`workshopNumberIn`). A mod's key in an address gains its copy.

### `cg-s5`. Copies and packing

- **CG14. Packing made safe first.** `packed.pack` flushes the packed file to disk, reads it back byte for byte, and only then
  removes the plain one. Leftover `.partial` files are swept. A re-pack at a stronger setting is a function of its own. Free room
  is checked first, and a missing drive is refused in words. The window stays at 27 or below, so every reader there is still
  opens the file, as the plain `zstd` program does.
- **CG15. The rules written down**, in the kit's docs: no new codec (`packed.py` and its `Store`); the two reversed choices with
  their dates; what stays plain and why.
- **CG16. Safe copies read both forms** everywhere (pruning, sizes, status, let-go, verify, restore), and keep a hash of each
  earlier copy at packing. A set says whether its earlier copies are packed; saves' sets do, for every game. The newest copy of
  every file stays plain. A plain note in the folder says how to unpack a copy by hand. The copies' own records are packed.
- **CG17. When it runs.** Inside the daily safe-copies run, after the copying, in small batches, one thread at low priority,
  never while a game runs and never on battery; so no second scheduled task. **The first run on the owner's real copies is their
  press**, after a preview of what would be packed and how much room it frees. `power-cut` looks at the safe copies too.
- **CG18. Old recordings, harder** [O]: at 14 days a recording's traces are packed again at the strongest setting and its indexes
  packed; the folder's time is put back, so Clean up's 14-day clock is not reset, and Clean up still offers it at its new size.
- **CG19. Install backups store-once** [O]: each file kept once; a backup is a list of them. Going back, comparing, the changelog
  and the peeks read from the store, the peeks under a new key. "Export as a zip" gives a backup back as one file. The zips there
  are converted only on the owner's press, each checked first. In this repository `config/cleanup.json`, `scripts/deploy.py`
  and `docs/development/mod-installs.md` change with it (`cg-s5.5`).
- **CG20. Upload copies store-once** [O]: the newest candidate of a mod stays a real plain folder, since Steam must be handed
  one; older ones go into a store **outside** `staging/<mod>`, so none is ever taken for a candidate. "Send again" rebuilds the
  folder from the store, and its receipt's hash must still match.
- **CG21. Windows' own file compression** (the agent's answer to the owner's question [A]): **worth it as a second tier, for
  files that must stay readable in place; never instead of packing.** `compact /c /exe:xpress16k` (or `lzx`) shrinks a file while
  every program still reads it as before.
  - Good for: the newest plain save copies (8.7 GB), the Workshop mods' mirror (about 12 GB), and caches our tools rebuild and
    read (save indexes, code indexes, decompiled code in 50,366 files, game runs).
  - Weak beside zstd: it packs in 16 KB pieces and cannot see a save's long repeats. Expect 2 to 6 times, **unmeasured**.
  - What bites: any write to a file silently unpacks it; new files in a folder are not packed by themselves; packed files gain
    nothing; a copy to another disk is full size; Windows only (elsewhere the page says to use the file system's own); not for
    D:, which a sync client rewrites; never on a game's or a Workshop folder.
  - `cg-s5.7` **measures it on copies in a scratch folder and reports**; using it is `cg-s8` (CG38, CG39), on the owner's card
    answer.
  - **Measured, 24 Dec 2026** (`cg-s5.7`), on copies in a scratch folder [C]. One run, with other work going on, so times are rough;
    each read back whole in 0.1 to 0.4 s, from memory rather than the disk:

    | What was copied | Files | MB | `xpress16k`: MB on disk, times smaller, seconds | `lzx`: the same |
    | --- | --- | --- | --- | --- |
    | Newest copy of a save | 1 | 346.9 | 63.6, 5.5, 1.8 | 46.0, 7.5, 9.2 |
    | Save indexes | 2 | 208.0 | 57.3, 3.6, 0.4 | 38.9, 5.3, 5.5 |
    | Code indexes | 4 | 271.6 | 80.4, 3.4, 1.0 | 64.1, 4.2, 5.1 |
    | A game run's save | 1 | 368.1 | 68.8, 5.4, 3.4 | 49.5, 7.4, 11.4 |
    | Decompiled code | 495 | 2.2 | 1.1, 2.0, 5.4 | 1.0, 2.2, 5.4 |
    | Copies of Workshop mods | 499 | 33.8 | 17.4, 1.9, 11.7 | 15.1, 2.2, 11.8 |

  - **What it says for `cg-s8`** [A]: good for the plain save copies and the indexes, with `xpress16k`, whose speed matters more than
    `lzx`'s last quarter. Many small files gain only half and take long: 500 took 5 to 12 seconds, so 50,366 decompiled files would
    take many minutes for a small gain, and are better left. **The owner agreed** [O, card `cg-small-files`, 27 Dec 2026]: only the big files.
- **CG22. Companion's part**: the pin; Safe copies and Clean up show packed and plain sizes; the Mods page's backups read from
  the store; `README.md:72` and the release audit corrected to Python 3.14; `docs/later.md:145` ("Saves backup") closed.

### `cg-s4`. Settings in play

- **CG23. The Mod list's views become real tabs** (a row in `tabs.ts`, at most nine), so Settings in play can be one of them with
  sub-tabs inside. Old addresses with `view=` keep working.
- **CG24. The kit reads for a page**: `rimworld-settings` declares a surface; gives one mod's answer by folder or Workshop number;
  reads HugsLib's `ModSettings.xml`; names the four files not in the `Mod_*` shape instead of dropping them. A watch on
  `LoadedModManager.GetSettingsFilename` in the update check tells us the day the game changes the file's name. The reader is
  RimWorld's; a game with none is told "not for this game yet" in words. What another game needs: a `user_settings` reader in
  `games/<game>/` giving files, their mod and their values.
- **CG25. What changed, and when**: the kit rebuilds each date from the dated copies and compares two dates, per mod. The page
  says its limits: a date is when a copy was **replaced**, and a change made and undone between two daily runs is never seen.
- **CG26. HugsLib's folder joins the safe copies** as a **new** set with its own root; the old set is not renamed, or its copies
  would be orphaned. `safe-copies plan` first, and the owner is told the set and its size (shared `rules/safe-copies.md`).
- **CG27. Secrets.** Settings can hold keys and passwords. A value whose name looks like one is hidden until pressed, never part
  of what Ask a session or Ask the AI sends, and never in a screen note's picture. The settings report is offered to AI
  programs with those values hidden [O] (card `cg-settings-to-ai`); that is `cg-s9` (CG40 to CG42), built in
  phobos-modkit 1.341.0 behind a flag of its own.
- **CG28. One file put back (kit)**: from a dated copy, as a preview first, then `--apply`; refused while the game runs; the file
  it replaces is kept and can be put back in turn; agents never apply it.
- **CG29. The tab.** Sub-tabs **Values**, **What changed**, **Left behind** [A]. One list of every mod with filters: ours, other
  authors', changed lately [O: "Offer filters, maybe?"]. Our mods also show defaults and labels, which only our code can give;
  "Settings to look at" stays on the Mods page, with a link each way. A mod picked in Edit opens its settings. A mod re-uploaded
  under a new number shows its old file under Left behind, with the likely new owner named.
- **CG30. Put a file back (Companion)**: on a press and a yes naming the mod, the file and both dates; the game closed.
- **CG31. Editing values (`cg-s7`, a sketch with no go)** [O: documented as a possible experimental feature]. What it would need: the game
  closed; a backup and undo as CG28; only values the file already holds, kept in their type; a switch of its own, off; a plain
  warning that another author's mod may not accept a value. Not built until the owner says so.

### `cg-s6`. Ask a session changes things

- **CG32. The page write refuses a text changed since** (kit): `page` gives a fingerprint of the text it read, and `page --write`
  takes it back and refuses when the file has changed, as `mod-list write` and `batch-run --expect` do.
- **CG33. The window sends what is being edited**: where a page declares an editor, Ask a session and Ask the AI send its source
  and say whether it is unsaved. Nothing is proposed from a page or an answer that was cut short. `docs/privacy.md` says so.
- **CG34. The AI proposes, the owner accepts** [O]: on Publish's page text first. The answer comes back as a whole new text; the
  kit checks it (`page --check`); the window shows it line by line against the present text; **Use this text** puts it in the
  editor **unsaved**, with the person's own text kept to go back to. The AI still has no tool that writes. Any page with an
  editor can declare itself the same way; Publish's card list is next [A].
- **CG35. The note says "may change"** [O]: a tick in the window, offered only where a page names the files it covers. The note
  carries the mark and those files; `screen-notes list`, `show` and `brief` say so. A session that reads such a note may change
  those files without raising it first, takes a claim on the note, and says in its answer what it changed and in which version.
  Outside those files it raises the note as before. The shared rule's new line is the agent's wording, for the owner to revise.
- **CG36. A note opened in Claude Code's own panel** [O]: filled in, not sent, as handoffs are (card `ho-ide-start-session`,
  20 Dec 2026); Copy where the editor cannot. So "the handoff never starts a session by itself" still holds.
- **CG37. The Chat page route**, built after CG36: Ask a session opens Chat in that repository with the note filled in; each
  change waits for a yes on its card. Its own setting, off. **It is not a sandbox**, and the page says so.

### `cg-s8`. Files kept small in place

The owner's card answer (23 Dec 2026): "Caches and the newest save copies", and that Linux needs its own way. Built after
`cg-s5` (whose piece 7 measures) and `cg-s6`.

- **CG38. Where it is used** [O]: the caches our tools rebuild and read (save indexes, code indexes, decompiled code, game
  runs) and the newest plain save copies. Each place is a row of data: its folder, and whether it is a cache or a copy.
  - **The figures keep their say** [A]: `cg-s5.7` measures first. A place that shrinks by less than a quarter is left out, and
    the record says which and by how much.
  - **Never**: a game's own folder, a Workshop folder, a synced drive (D:), or a file a program has open for writing.
  - **Packed again at night**, inside the daily safe-copies run (so no second scheduled task), only what was rewritten since,
    in small batches, never while a game runs.
  - **Nothing is lost if it fails**: a file the file system could not shrink reads as before. The tool reports what it did
    and how much room it took back, measured, never guessed.
  - **The room a place takes is read from the disk**, not from the files' lengths, so Safe copies and Clean up show both.
- **As built (kit 1.341.0)** [A]: only files over 1 MB; each file is judged by itself, and one that would keep more than three quarters
  of its size is left plain; the first run is the owner's press in Companion, and the daily run then spends at most ten minutes. The
  tools ask Windows directly, by the same call `compact` makes, and refuse a file open for writing. Decompiled code is left out (card
  `cg-small-files`).
- **CG39. Linux: by file system** [O asked; the ways below are A, from each project's own documentation, read on 23 Dec 2026].
  **Not run on any Linux disk**: this PC is Windows, so the build checks it on made-up files and a first real run is whoever
  next has one. The tool finds a place's file system with `findmnt -no FSTYPE -T PATH`
  ([util-linux's manual](https://man7.org/linux/man-pages/man8/findmnt.8.html)) and looks it up in a table kept as data:

  | File system | What the tool does [A] | What its documentation says | Source |
  | --- | --- | --- | --- |
  | **btrfs** | Marks the place's folder: `btrfs property set PATH compression zstd`. New and rewritten files are then kept small, **and stay so after later writes**, which Windows' way does not. Files already there are left alone | The property needs only write permission and passes to new files; files already there are untouched. Rewriting them (`btrfs filesystem defragment -r -czstd`) breaks what snapshots and copies share and can use **more** room, so it is never done unasked. No strength can be chosen by property | [btrfs: Compression](https://btrfs.readthedocs.io/en/latest/Compression.html), [btrfs-property](https://btrfs.readthedocs.io/en/latest/btrfs-property.html), [btrfs-filesystem](https://btrfs.readthedocs.io/en/latest/btrfs-filesystem.html) |
  | **bcachefs** | Marks the folder: `bcachefs set-file-option --compression=zstd PATH`. Whether an ordinary user may is **unconfirmed** | The option is kept on the folder and inherited; the file system rewrites what is there in the background. It left the main kernel in 6.18 (news reports only, unconfirmed) | [bcachefs: Compression](https://bcachefs.org/Compression/) |
  | **ZFS** | **Nothing**, and says why: it is set for a whole dataset, by its administrator (`zfs set compression=zstd pool/dataset`) | A dataset property; "affects only newly-written data" | [OpenZFS: zfsprops](https://openzfs.github.io/openzfs-docs/man/master/7/zfsprops.7.html) |
  | **F2FS** | Nothing, and says why | Needs a feature chosen when the disk was formatted, suits only files written once, and does not show the room saved | [The kernel's F2FS page](https://docs.kernel.org/filesystems/f2fs.html) |
  | **ext4, XFS** | Nothing, and says so: there the answer is packing (CG14 to CG20) | ext4 does not honour the `c` attribute; XFS has none (**unconfirmed** from its own documentation) | [chattr's manual](https://man7.org/linux/man-pages/man1/chattr.1.html) |
  | **NTFS read from Linux** | Nothing | Only new files in a marked folder (ntfs-3g) or empty files (ntfs3) are ever packed | [The kernel's ntfs3 page](https://docs.kernel.org/filesystems/ntfs3.html), [ntfs-3g's manual](https://man.archlinux.org/man/ntfs-3g.8.en) |

  - **What bites on btrfs**: an ordinary user cannot read how much one file saved (`compsize` needs root, by
    [its own README](https://github.com/kilobyte/compsize)). So there the page says "kept small by the file system" and gives
    the disk's free room before and after, never a figure it cannot read. A file whose first blocks do not shrink is marked
    by btrfs as not worth packing, and stays so.
  - **Fitting our places** [A]: the caches are rebuilt and the newest save copies replaced often, so on btrfs they become
    small by themselves within days of the folder being marked, with no nightly pass and nothing rewritten for it.
  - **macOS**: not pursued. Apple's own manual says `ditto --hfsCompression` is "only intended" for installing and backing up
    system files ([ditto's manual](https://keith.github.io/xcode-man-pages/ditto.1.html)).
  - **What a next file system needs**: one row in the table (how to mark a folder, whether files already there change, how
    the room is read), and no code.

### `cg-s9`. The settings report, offered to AI programs

The owner's card answer (23 Dec 2026): "Offered, with marked values hidden". Built after `cg-s4` and `cg-s8`.

- **CG40. Offered through the reports server (kit)**: the settings report becomes one of the reports `mcp serve` offers, so an
  AI program, and Companion's own Ask the AI, can ask which mods have saved settings and what they hold. A marked value is
  **never sent**: the answer says "hidden" in its place and counts them. Showing a hidden value is a person's press on
  Companion's page only; the server has no option for it, as it has none for the home folder.
- **CG41. For an AI, marking fails closed** [A]: a value that should have been hidden and was not cannot be taken back once
  sent, which was the agent's reason for leaning the other way. So on this route a value is **shown only when it is plainly
  harmless**: true or false, a number, or one short plain word (a Def name, a choice from a list). Any other text is hidden
  whatever its name: a long text, a web address, a path, an e-mail address, a long run of letters and digits. A name that looks
  like a key, token, secret or password hides even a short value. On Companion's own page the name rule alone hides (CG27),
  since the person is reading their own file.
- **CG42. A switch, and plain words about it** [A]: the server offers the report only when started with its own flag, as it
  goes online only with `--online`; `mcp setup` and Companion's AI page write the line with it when the person's switch is on.
  **The switch starts off** (the tool is public, and the shared rule gives a riskier behaviour its own setting); the build
  session tells the owner its label and where it is, so they can turn it on. Companion's `docs/privacy.md` and the kit's
  `docs/mcp.md` say what is offered, what is hidden, and that nothing hidden leaves the computer.

## The four questions, and the risk of each new behaviour

| Behaviour | Lets the person | Stops them | Changes how they work | Who else notices | Risk [A] |
| --- | --- | --- | --- | --- | --- |
| Look again reads the page | Trust one button on every page | Nothing | No more leaving a page and coming back to refresh it | Kept pages, the timing on About | Low |
| A mod's copies, IDs and links | See which copy the game loads; reach a mod's page from anywhere | Nothing | A number or a link finds a mod | Search, mod review, joined statements | Low |
| Settings in play, reading | See what they changed in any mod, and when | Nothing | A setting reset by an update is found by date | Safe copies (a new set), Search | Low |
| Put a file back | Undo a lost or reset settings file | Doing it while the game runs | Settings become something that can be gone back on | Safe copies; the game at its next start | **Moderate**: one file is replaced; the old one is kept and the step can be undone |
| Earlier copies packed | Keep the same copies in far less room | Opening an earlier copy without unpacking it | Nothing day to day | Clean up, Safe copies, power-cut | **Moderate**: a plain file is removed, only after its packed twin reads back the same; the owner's card is the choice |
| Install backups and upload copies store-once | Keep more backups in less room | Opening a backup zip by hand (export gives one) | Going back runs through Companion or the kit | Mods page, Clean up, Publish | Moderate, for the same reason |
| The AI proposes a text | Take a rewording in one press | Nothing; nothing saves itself | Less typing in Publish | The page's own check | Low |
| A note may change files | Hand a small fix over without a round trip | Nothing | A note can be an order, not only a question | Claims, Home's answers, git | **Moderate**: files change in a repository; git can undo it; the tick is the choice each time |
| A note starts a session | Skip the pasting | Nothing | Sessions start from the page they are about | Claims, the handoff queue | Claude Code's panel: low (the person sends it). **Chat: high**, so its setting starts off |
| Files kept small in place (CG38, CG39) | Keep caches and the newest save copies in less room, still readable by every program | Nothing | Nothing day to day | Clean up's sizes, the nightly run | Low: the file system does it and the files read as before; it is lost, never harmful, when a file is rewritten |
| The settings report offered to AI programs (CG40 to CG42) | Ask an AI program what a mod is set to | Nothing | Settings questions need no pasting | The reports server, Ask the AI, privacy | **Moderate**: a value sent cannot be taken back, so the AI's route shows only plainly harmless values, and its switch starts off |

No new setting is added to a game's mod by this record. Companion gains settings when the pieces are built; each build session
tells the owner each one, its default and where it is.

## The screens, held to the seven lines

| Screen | 1 Parts named | 2 A key, not colour alone | 3 Figures whole, with unit | 4 Steps show their answer | 5 One name | 6 Keys shown | 7 Empty says what next |
| --- | --- | --- | --- | --- | --- | --- | --- |
| The panel on the right (CG7) | Its sections keep their headings | The colour key stays | No new figure | No steps | "Follow along" | Its own scroll by keyboard | As today |
| A mod's links and IDs (CG12, CG13) | "Workshop page", "Package ID", "Workshop number" | The greyed button says why in words | No figure | No steps | "Workshop number", never "Steam ID" or "item ID" | Copy and open have keys | "This mod is not from the Workshop" |
| Settings in play (CG29) | Values, What changed, Left behind | A changed value has a mark and a word | Dates with their day and time; sizes with units | Put a file back: preview, then the one-line result | "Settings in play" here; "Settings to look at" for our updates; "Settings" for the program's own | Filter and tab keys | "No mod has saved settings yet" and why |
| A proposed text (CG34) | "Now", "Proposed" | Added and removed lines carry + and − | Lines changed, as a count | Use this text says the text is unsaved | "Proposed text" | Use and Don't use | "The AI proposed no change" |
| Packing's preview (CG17) | What would be packed, what stays plain | n/a | Sizes before and after, in GB or MB | The last line says the room freed | "Packed", "plain" | The press and its yes | "Nothing is old enough to pack" |

## Worked against the other designs

| Design or record | Relation | What changes, and where |
| --- | --- | --- |
| **`sp`, Companion's speed** ([record](../tools-and-code/companion-speed.md)) | `cg-s1` extends SP5 and obeys SP18; `sp-s6` (no go) shares `lib.rs`, `lanes.rs` and `FollowAlong.svelte` | `sp-s6` is `after` `cg-s1` and `cg-s3` in `config/designs/sp.json`; a line at SP5, SP18 and SP29 points here |
| **`ho`, design handoffs** ([record](design-handoffs.md)) | "The handoff never starts a session by itself"; card `ho-ide-start-session` | **Not reopened**: a note takes the same route (CG36). A line there says so. HO10 hands each `cg` piece to its repository |
| **`dp`, design progress** ([record](design-progress.md)) | DP6, DP7 | Each open card names its piece. A build session readies this repository's commit marking a piece built before a changelog names it |
| **`sp-s9` and `sp-s10`** (sketches there) | "Reopen where you were" would keep the Edit board's and Publish's unsaved work on disk; "Quiet while playing" needs the same "a game is running" look as CG17 | None now. Whoever firms them reads CG4 and CG17 first, so the rule lives once |
| **`ta`, accepting tests** | `ta-s5` (no go) shares Companion's `docs/test-list.md` | None. Companion's rows are looks and take no claims; rows from 22 are claimed at build |
| **`sub-yd-s8`** (a Companion page; built 28 Dec 2026) | Its page must say how Look again reads it | None in its list: the page-rules test holds it (CG3) |
| **Joined statements** (Companion `docs/joined-statements.md`) | W4, "One mod goes by four names"; its slice 5; "About this" at the panel's top; its Shift+I is taken by Plans | `cg-s2` owns a mod's copies, IDs and links, and joined statements uses them. Pointers at build |
| **Mod installs** ([record](mod-installs.md)), `config/cleanup.json`, `scripts/deploy.py` | Written for one zip per backup | `cg-s5.5`, in this repository |
| **Companion's docs** | `cross-links.md`, `search.md`, `performance.md`, `privacy.md`, `online.md:37`, `later.md:79, 144, 145, 160`, `architecture.md:208, 504`, the release audit, nine Guide entries | At build. **Word budgets are tight** (privacy 191 words left, cross-links 270): tighten the page first |
| **Stale, found on the way** | Two saved handoffs (14 and 15 Dec) are built yet still listed on Home; the Publish layout brief is partly overtaken; `design-record.md:1911` and `later.md:160` call the speed round unbuilt | Moved to `docs/history` or corrected in `cg-s6.2` and `cg-s5.8` |
| **Open on the same page** | `handoff-2026-12-08-batch-stall.md`, item F (Stop for a running batch) | Untouched; `cg-s6.3` leaves room for it |

### Rules that change

Each in the commit that builds its piece. The shared rules follow phobos-modkit's `rules/README.md` (a middle version, a
changelog entry, then the pins); their wording is the agent's, for the owner to revise.

| Rule | Where | Change | Piece |
| --- | --- | --- | --- |
| "Raise each note it lists with the owner before other work" | shared `every-session.md`; Companion `AGENTS.md:45` | Unless the note carries the owner's "may change" mark, and then only for the files it names | `cg-s6.4` |
| "Never delete anything but earlier copies beyond the number a set keeps" | kit `AGENTS.md:52`; `docs/safe-copies.md` | A plain earlier copy may go once its packed twin reads back the same | `cg-s5.2` |
| "The one game folder they write: a game's Steam Workshop folder" | kit `AGENTS.md:54` | And one settings file put back, on the owner's press | `cg-s4.3` |
| The answer is "never acted on"; "the window never adds words" | Companion `AGENTS.md:260, 248` | A proposed text may go into an editor, unsaved, on a press, after the kit's check; an editor's source and unsaved state are sent | `cg-s6.2`, `.3` |
| Mods page "the one place the program changes a game's files"; restore "never a newer one" | Companion `AGENTS.md:84, 408, 425` | Settings in play's Put a file back is named beside them | `cg-s4.5` |
| Open in Steam "only a Workshop page a check named in this run" | Companion `AGENTS.md:118` | Any mod a page named in this run; the browser too | `cg-s2.2` |
| One scheduled task "and no other" | Companion `AGENTS.md:451` | Unchanged: packing runs inside that task | `cg-s5.2` |
| Page rule 4 | Companion `AGENTS.md:583` | `run` takes "fresh"; Look again calls it | `cg-s1.1` |

## Thought through ahead [A]

- **Power cuts and full disks**: a pack writes, flushes, checks, then removes; a cut leaves one whole file. Room is checked first.
- **In five years**: a packed copy opens with the plain `zstd` program, and a note in the folder says how. A store-once backup can
  be exported as a zip. Nothing here needs Companion to get a file back.
- **A stranger**: no Steam, a shop other than Steam, a laptop on battery, another language, 200 % text. A mod's links are data,
  so a mod with only its own web address still gets a button; with none, a greyed one with its reason.
- **The game changes**: the watch in CG24. **A mod is re-uploaded under a new number**: CG29's Left behind.
- **Text on a page aimed at an AI**: another author's description can hold orders for a model. A proposal can only become unsaved
  editor text, and the kit's check and the person's eyes stand between it and a save.
- **Two sessions, one note**: a claim on the note (CG35).
- **Speed slipping back**: a forced reading is timed and ranked on About with the openings (CG2).
- **Other operating systems**: only CG21 is Windows' own. Linux has its own way by file system (CG39), kept as a table of
  data; where a file system has none, the page says so and packing still does its work.
- **A value sent to an AI cannot be taken back** (CG41): so that route shows only plainly harmless values, and its switch
  starts off.
- **Steam**: no route here ends in an upload, a subscribe, an unsubscribe or a public page.

## What was built differently [A]

- **Settings in play and the packing pages swapped places**: Companion 0.220.0 is `cg-s4`, 0.221.0 is `cg-s5.8`. Nothing else moved.
- **The settings page reads a summary, then one mod at a time**: every value at once was 28 MB.
- **Our own mods' defaults come from this repository**, through `settingsDefaults` in `config/installs.json`.
- **Clean up says what a packed backup holds beside what removing it frees**, and lets go of the files only it held.
- **The kit knows where HugsLib's settings are by a setting of its own**, `rimworldHugsLibPath`, which defaults to the folder beside
  the Config folder.

## The slices

In full in `config/designs/cg.json`. Order by `after`: `cg-s1`, `cg-s3`, `cg-s2`, `cg-s5`, `cg-s4`, `cg-s6`, `cg-s8`, `cg-s9`.

| Slice | Pieces | Built in |
| --- | --- | --- |
| `cg-s1` Look again reads the page | `.1` CG1 to CG4, CG6; `.2` the Edit board and CG5 | phobos-companion |
| `cg-s3` The panel stays in view | one piece, CG7 and CG8 | phobos-companion |
| `cg-s2` One mod, its copies and IDs | `.1` CG9 to CG11 (kit); `.2` CG12, CG13 | phobos-modkit, then phobos-companion |
| `cg-s5` Copies and packing | `.1` CG14, CG15; `.2` CG16, CG17; `.3` CG18; `.4` CG19 (kit); `.5` CG19 (this repository); `.6` CG20; `.7` CG21, measuring; `.8` CG22 | phobos-modkit, phobos-rimworld, phobos-companion |
| `cg-s4` Settings in play | `.1` CG23; `.2` CG24 to CG27; `.3` CG28; `.4` CG29; `.5` CG30 | both |
| `cg-s6` Ask a session changes things | `.1` CG32 and the note's mark (kit); `.2` CG33; `.3` CG34; `.4` the shared rule and the editor add-ons listing such notes (kit); `.5` the tick and Claude Code's panel; `.6` CG37 | both |
| `cg-s7` Editing values | a sketch, no go: CG31 | not built |
| `cg-s8` Files kept small in place | `.1` CG38, CG39 (kit); `.2` the sizes and the line saying how (Companion) | phobos-modkit, then phobos-companion |
| `cg-s9` The settings report, offered to AI programs | `.1` CG40, CG41 and the flag (kit); `.2` CG42, the switch and the privacy page | phobos-modkit, then phobos-companion |

### For the session that builds a slice [A]

Each slice is built in a session of its own, started from the kit's handoff (from `external/phobos-modkit/python` in this
repository: `python -m phobos_modkit design-progress handoff cg-sN --root ../../..`). Every such session keeps to these:

1. **Follow the handoff whole**: what to read, what to claim, and which repository each piece is built in.
2. **Keep the order.** If `design-progress list --root ../../..` does not show the slice before yours built, stop and say so.
3. **Read this record's rows for your slice**, the risk table, "Rules that change" and "Thought through ahead".
4. **Never pack, move, delete or put back the owner's real copies, saves or settings files.** Test on made-up files only; a real
   run is the owner's own press in Companion. No route ends in a Steam subscribe, an upload or a public page.
5. **A new safe-copies set is planned only**, and its size told to the owner before any first run (`cg-s4.2`, HugsLib's folder).
6. **A value that looks like a key or a password is never sent to an AI**, and a started session is described as what it is:
   not a sandbox.
7. **A shared rule's new wording goes through phobos-modkit's `rules/README.md`**, written by the agent for the owner to revise.
8. **"PC heavy run"**: take the claim when it is free, for one gate or one build only, and release it at once. Never run a gate
   or a heavy build while another session holds it.
9. **Finish**: the gate, a commit of named paths, a push, the slice marked built in `config/designs/cg.json` as the handoff
   says, any GitHub release its repository's release document asks for, and your claims released. A question for the owner
   becomes a card in `config/decisions.json` with your lean; carry on with what does not depend on it.

## Six more answers (27 Dec 2026)

The first three were asked in phobos-companion on 24 Dec 2026, the last three here on 27 Dec. Each was answered as the agent leaned [O], and each
keeps what is built, so none changes any code. The chosen option first.

| Card | Chosen | Not chosen |
| --- | --- | --- |
| `cg-small-files`: which files `cg-s8` keeps small | **Only the big files**: save copies and the indexes | The small ones too, some 50,000 decompiled files |
| `cg-left-behind`: settings files of mods no longer here | **Only list them**, as built in `cg-s4` | Put one away, on a press and a yes; a group in Clean up |
| `cg-settings-next-game`: the next game for Settings in play | **None for now** | Project Zomboid; Ostranauts; Kenshi |
| `cg-next-editor`: which text the AI may write whole next, after the Workshop page | **None for now**: see how it is on the Workshop page first | A mod's picture cards; a changelog entry (needs an editor first) |
| `cg-small-strength`: how hard `cg-s8` squeezes large files | **The quick way**, as built | The hard way; hard for saves and quick for indexes |
| `cg-may-change-tell`: does a session say so before changing files a note allows | **Only afterwards**, as the shared rule says | One line before, without waiting; ask first after all |

## The cards still open

**None.** The two cards this record put (`cg-windows-compression`, `cg-settings-to-ai`) were answered in Companion on
23 Dec 2026 and are written up under "The owner's choices", with every option offered; they are gone from
`config/decisions.json`.

A card that names a piece holds its whole slice [C, seen in `design-progress plan`], which is why `cg-s8` and `cg-s9` are slices
of their own. **The agent read each answer as the go for its slice** [A], beside "Everything, in order" the same day; the owner
can take either back before its session starts, as they are the last two in the order.
