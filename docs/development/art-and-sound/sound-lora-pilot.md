# Sound LoRA pilot: teaching Stable Audio 3 Small SFX one family (20 Dec 2026)

**Status (30 Dec 2026):** the first training is in use; the second has run but is not judged. **Built:** a private sound model for
two aircraft; five of the C-27J's sounds were made with it. The second training finished, and its comparison was made. By the
rotor check it did worse than the first for both aircraft. **Waits on:** the owner's ear, and the result written down here.

## Read this first (gotchas)

- **Nobody has said whether a LoRA trained on the base model works on the distilled one.** Stability's docs don't say, and
  their [issue #128](https://github.com/Stability-AI/stable-audio-3/issues/128), which asks exactly this, has had no reply since
  4 Dec 2026. So **the pilot trains on the base model and tries the LoRA on both**. That comparison is the pilot's first finding.
- **ComfyUI is not known to load these LoRAs.** No issue, node or note was found. Stability's own `stable-audio` command loads them
  (`--lora-ckpt-path`, `--lora-strength`). So the pilot generates with Stability's tool, and ComfyUI stays the route for every
  sound made without a LoRA.
- **The owner installs it** (shared rule): a clone of Stability's repository with `uv sync --extra lora`. This makes a virtual
  environment inside the clone's folder and installs nothing system-wide. Even so, agents don't install it. The suggested place is
  `C:\AI\stable-audio-3`, beside ComfyUI and ai-toolkit.
- **The LoRA stays private, as house-v2 does.** The licence counts a "low-rank adaptation" as a Derivative Work, so sharing it
  would bring the licence's notice duties. Sounds made with it are ours, like any output.
- **What decides the pilot is measured, not only heard.** The family chosen has a known blade-pass rate, so
  `sound_review.py`'s comb check scores every try against the real aircraft.

## What it lets us do

| Question | Answer |
| --- | --- |
| What it lets the owner do | Generate a real machine's missing sounds (a start, a flyover, a ramp) that keep its true character, where no recording of that moment exists |
| What it stops | A family that no prompt fixes. The C-27J's generated flyovers turned at 77 to 80 Hz against the real 102 Hz (26 Nov 2026, [sound catalogue](sound-catalogue.md)) |
| How it changes the work | One more engine for a request (`lora` on a sound request), tried only on families where the plain model fails |

## The four checks

### 1. Base or distilled

| Fact | Source |
| --- | --- |
| `stable-audio-3-small-sfx` is a finetune of `small-sfx-base`, made by "adversarial post-training to both accelerate inference and improve generation quality" (8 steps, `pingpong` sampler) | [Model card](https://huggingface.co/stabilityai/stable-audio-3-small-sfx) |
| The base checkpoints are meant for fine-tuning; for direct generation the card points to the post-trained model | Third-party mirror of the base card ([cocktailpeanut](https://huggingface.co/cocktailpeanut/stable-audio-3-small-sfx-base)); the official card did not open |
| The training docs say a LoRA can "adapt any model", but every example trains `medium-base` | [lora.md](https://github.com/Stability-AI/stable-audio-3/blob/main/docs/workflows/lora.md) |
| Whether a base-trained LoRA carries over to the post-trained model | **Not stated** ([#128](https://github.com/Stability-AI/stable-audio-3/issues/128), unanswered) |
| Whether `--model small-sfx-base` is accepted | **Not confirmed**: the script reads its choices from a list the page doesn't print. The local clone answers it |

**Agent's inference:** the two share one architecture and the same starting weights, so the LoRA will very likely *load* on
the distilled model. Whether it keeps its effect after the adversarial post-training is unknown. On ours, the distilled
model beat full steps in the pilot of 10 Nov 2026 (no clipping, against 4 of 8, and 7 times faster), and the owner made it the
default. So switching to the base model for good would cost us something real. The pilot settles it with three arms:

| Arm | Model | LoRA |
| --- | --- | --- |
| A, today | `sa3-sfx` (distilled, 8 steps) | none |
| B | `sa3-sfx` (distilled, 8 steps) | the pilot LoRA |
| C | `sa3-sfx-base` (50 steps) | the pilot LoRA |

Arm A against arm C shows whether the LoRA teaches the family at all. Arm B shows whether the default model keeps that gain. A
fourth arm, the base model with no LoRA, separates the LoRA's effect from the base model's own. It is cheap and is included.

### 2. Graphics card memory and the install

| Fact | Source |
| --- | --- |
| Training memory: small model about 2.5 GB, or about 2 GB with `--base_precision bf16 --adapter_type lora-xs`; medium about 6.5 GB | [lora.md](https://github.com/Stability-AI/stable-audio-3/blob/main/docs/workflows/lora.md) |
| Generation memory: small 1.7 to 2.4 GB (measured on an H200) | [README](https://github.com/Stability-AI/stable-audio-3) |
| Training runs in `bf16-mixed`; the frozen base is cast to bf16, the LoRA kept in fp32 | `scripts/train_lora.py` |
| Install: `uv sync --extra lora`; it pins `torch==2.7.1` with CUDA 12.6 by default (cu118 and cu128 offered) | README |
| Windows: the curl bootstrap needs Git Bash or WSL. CUDA training on Windows is **not stated** either way | README |

**Agent's reading:** the 12 GB RTX 4070 Ti has room to spare. The stated figures are probably for batch 1 on short clips, and
clips of 10 to 30 s may need more, but even several times 2.5 GB fits. **The real risk is Windows**, not memory. If training
fails natively, WSL is the fallback, and installing WSL is again the owner's to do.

**The install route, for the owner** (card `sl-install`):

1. `git clone https://github.com/Stability-AI/stable-audio-3 C:\AI\stable-audio-3`
2. In that folder: `uv sync --extra lora`. This needs [uv](https://docs.astral.sh/uv/) (Astral, MIT or Apache 2.0). If uv isn't
   installed: `winget install astral-sh.uv`.
3. Accept the licence on Stability's Hugging Face page if the weights are fetched from there. Our ComfyUI copies
   (`stable_audio_3_small_sfx_base.safetensors`, `stable_audio_3_small_sfx.safetensors`) are Comfy-Org's all-in-one repacks. Whether
   Stability's tools read them is unknown.

Then an agent records the path as a new key, `stableAudioPath`, in `.local/install-settings.json` (the owner's file, so with their
yes), and checks the clone with no GPU work: the `--model` list, the Python version, the LICENSE file and the sample rate.

### 3. The licence

The Stability AI Community License Agreement, [last updated 5 July 2024](https://stability.ai/community-license-agreement), read
again on 20 Dec 2026. This is our reading, not legal advice.

- **A LoRA is a Derivative Work:** the definition names "'fine tune' and 'low-rank adaptation' models derived from a Model or a
  Model's output".
- **Sharing one triggers Section IV(a):** give a copy of the agreement, a Notice file ("This Stability AI Model is licensed under the
  Stability AI Community License."), "Powered by Stability AI" shown prominently, and a statement that we modified it. **So the LoRA
  is never shared**, never committed, and never put on an art branch (`archive_branch.py` already refuses model files). It lives
  in `C:\AI\lora-experiments\sound-*`, as house-v2 does.
- **Outputs stay ours**, and outputs are not Derivative Works, so sounds made with the LoRA ship like any others.
- **Section IV(b):** no output may "create or improve any foundational generative AI model". A small private LoRA for game sounds
  isn't a foundational model, and the clause excepts the Models and Derivative Works themselves. So training it on our own picked
  outputs is allowed. The owner chose real recordings only (card `sl-own-picks`): our picks mostly teach the model what it already makes.
- **Gemma:** the model card says it contains components under the Gemma Terms of Use (the T5Gemma text encoder), with use
  restrictions in their Section 3.2. These cover harmful uses. A game-sound LoRA trained without touching the encoder raises
  nothing there.
- **A free mod is a Non-Commercial Purpose**, and the free licence covers revenue under US$1M (Section III).

### 4. The training set

**What the script wants:** a folder of clips (`.wav`, `.flac`, `.mp3` or `.ogg`), each beside a `.txt` caption with the same name. It
refuses a clip without one. The docs ask for "at minimum ~20–50 clips". The sample rate comes from the model. Its defaults are
rank 16, learning rate 1e-4, batch 1, 10,000 steps, and a checkpoint every 500.

**Where the clips come from** (the sources rule, `assets/AGENTS.md`):

| Source | Licence | Use |
| --- | --- | --- |
| DVIDS recordings already fetched and hashed: the Osprey's six videos (`assets/phobos-sounds/recordings/osprey.json`) and the C-27J's (`c27j.json`), kept as FLAC under `K:\phobos-rimworld\art\recordings\` | Public domain (US federal work), credited | **The core.** Many more cuts than shipped: `recordings.py cut` can make 30 to 60 clips of 10 to 20 s |
| Further DVIDS aircraft videos of the same family, through `recordings.py fetch` | Public domain | To reach about 50 clips, and to vary the microphone and distance |
| Freesound CC0 recordings, downloaded by the owner (`recordings.py import`) | CC0 | Optional. **CC BY may ship as a sound but stays out of training**: no credit can follow a sound into a LoRA's weights. This is an agent default |
| Our picked sounds in `assets/phobos-sounds/picks.json` (137) | Our outputs | Card `sl-own-picks`. They mostly teach the model what it already makes |

**Never in the set:** the game's sounds, other mods' sounds, anything non-commercial, no-derivatives or behind a subscription, and
any clip where a voice is heard (DVIDS air-show footage was filmed beside crowds; every clip is listened to or checked first).

**Captions** follow the prompt style the model already reads (source, material, space, how it changes, "Length: N seconds"), plus
one trigger word, `dthorgaprop`, so the LoRA's effect is asked for, not always on. This is an agent default, like house-v2's
`phobosdthorga`. Each caption names the moment (idle on deck, take-off power, passing overhead) and the distance, because the
comb shifts with Doppler.

**The set's manifest** sits beside the clips: each clip's source, cut times, SHA-256, licence and credit. A sound made with the
LoRA names the LoRA and its manifest in its record. A shipped sound then carries the credits of the recordings that taught it,
which is more than the licence asks: an agent default, for honesty.

## The pilot family

**The owner's choice (card `sl-family`): two-engine military aircraft with a measured blade-pass rate, the C-27J and the Osprey**:

- **The model does them badly, and we can measure how badly.** The C-27J's generated flyovers turned at 77 to 80 Hz against the
  real 102 Hz. A generic helicopter has no 20.55 Hz Osprey comb. `sound_review.py`'s comb check already flags "no comb" and "the
  wrong comb", calibrated on these very recordings.
- **The recordings already exist**, fetched and hashed, so the set costs no new research.
- **The gain is real:** both aircraft have moments with no recording (the Osprey's start, ramp and door; the C-27J's in-flight
  angles), which today are generated.

Other candidates the card offered: a particular engine (the Thane tractors, whose T400 had no open recording and was built from mixed
stretches), or one of our own house designs, which must stay generated (the sources rule). The house designs have no real sound to
match, so success there is judged by ear alone.

## How the pilot runs

```mermaid
flowchart LR
    M[Set manifest] --> C[recordings.py cut, clips + captions]
    C --> T[train_lora.py on small-sfx-base, overnight]
    T --> L[LoRA checkpoints, private]
    L --> G[Four arms, same prompts and seeds]
    G --> R[sound_review.py: comb, flags]
    R --> P[Listening page, owner's ears]
```

1. **Build the set** (no GPU): cuts, captions and a manifest written by a new `recordings.py dataset MANIFEST` command, with a test on
   synthetic clips. The set goes in `C:\AI\lora-experiments\sound-aircraft-v1\` (the `loraWorkPath`).
2. **Train overnight, on the owner's go, with RimWorld closed**: rank 16 and the script's defaults, but stopped at 3,000 steps. At
   batch 1 on 50 clips that is about 60 passes, ample for a style LoRA (authored). Checkpoints at 1,000, 2,000 and 3,000. No time is
   estimated: the first run measures it, and `--stop-at` ends it.
3. **Generate the four arms**: eight prompts (the shipped Osprey and C-27J moments, plus the two with no recording: the Osprey's start
   and the C-27J's flyover), three seeds each, at LoRA strength 0.8 and 1.0, for the 3,000-step checkpoint. That is 4 arms × 8 × 3
   sounds, plus the strength sweep, about 130 sounds. The distilled arms take seconds each.
4. **Score:** the comb check's pass rate and spacing error per arm, plus the usual flags (clip, whine, seam). Arm A's figures are
   the baseline.
5. **The owner listens** to the best of each arm, blind, on the listening page.

**The pilot works** (agent's bar, for the owner to revise) if the LoRA arms pass the comb check at least twice as often as arm A
and stay within the same flag rate, and the owner prefers them by ear. If only arm C works, a new card asks whether this family
moves to the base model.

**What the tools need:** `generate-art.py` refuses a LoRA on a sound engine today (it says the sound engines take no LoRA). The
pilot adds a `stable-audio-lora` engine that drives Stability's `stable-audio` command from the clone (path from
`stableAudioPath`), writes the same FLAC and record layout, and runs under `art-run.py`'s stop time, game check and records. This
is game-free and belongs in the kit's art tooling. If ComfyUI later loads these LoRAs, the engine switches to it and the card's
answer stays.

## Prepared (20 Dec 2026)

**Blocker: the owner signs in to Hugging Face once.** The base model's own config fetches its text encoder (T5Gemma,
`t5gemma-b-b-ul2`) from the distilled model's repository, `stabilityai/stable-audio-3-small-sfx`, which is gated (it answers 401
without an account). So even training on the base model needs the owner to:
1. Accept the licence on https://huggingface.co/stabilityai/stable-audio-3-small-sfx (the Community License and the Gemma terms).
2. Sign in on this PC: `C:\AI\stable-audio-3\.venv\Scripts\hf.exe auth login` (or `huggingface-cli login`), with a read token.
   Agents never handle the token.
The base model itself (`small-sfx-base`) and its audio encoder are open, and were fetched to the K: cache.

| Piece | What was done | Where |
| --- | --- | --- |
| Stability's tools | Cloned at commit `4007b6f` (code: MIT); `uv sync --extra lora`. **The project gives CUDA PyTorch only on Linux**, so `torch` and `torchaudio` 2.7.1 were put in again from PyTorch's cu126 index, and `matplotlib` and `wandb` added (the training script imports them; the `lora` extra leaves them out). A later `uv sync` undoes this: run `uv pip install --python .venv/Scripts/python.exe torch==2.7.1 torchaudio==2.7.1 --index-url https://download.pytorch.org/whl/cu126` again after one | `C:\AI\stable-audio-3` (1.4 GB before CUDA) |
| Answers from the clone | `--model` takes `small-music-base`, `small-sfx-base`, `medium-base`; sample rate 44,100 Hz; Python 3.10; Stability's tools do not read Comfy-Org's repacks (they fetch from Stability's own repositories) | |
| Weights | `HF_HOME` on K: (new setting `hfHomePath`) | `K:\phobos-rimworld\hf-home` |
| Training set | `recordings.py dataset` (new): 31 of the 42 Osprey and C-27J cuts; 11 refused (4 clipped, 7 whose notes say to listen for voices). The C-27J's 130803 clips get the shipped S153's 9.5 kHz notch. Captions are agent defaults by role | `assets/phobos-sounds/lora/sound-aircraft-v1.json`; clips in `C:\AI\lora-experiments\sound-aircraft-v1\dataset` |
| Trainer | `art-run.py train` reads a Stable Audio training file (`train.json`) as well as ai-toolkit's configs, under the same stop time, game check, disk floor and report (new setting `stableAudioPath`) | `C:\AI\lora-experiments\sound-aircraft-v1\train.json` |
| Night plan | Night 40: the training alone, 3,000 steps, checkpoints at 1,000, 2,000 and 3,000 | `.local/art/night-40.json` |

The comparison was built on 21 Dec 2026 as `scripts/art/sound_lora.py`, from `assets/phobos-sounds/lora/compare-aircraft-v1.json`. The
LoRA is copied by the existing `lora-trainings` set in `config/safe-copies.json`, to K: only.

## Results (21 Dec 2026)

**A LoRA trained on the base model does work on the distilled one**, the question Stability's docs leave open: it loads, and it had as much
effect there as on the base model. So nothing has to move off `sa3-sfx`'s model.

**Training:** 3,000 steps in 42 minutes at about 1.5 steps a second, sample sounds included. The card held 6.8 GB with the desktop's own
programs (about 3 to 4 GB of it theirs). The loss moved little and noisily (0.39 at the start, 0.32 to 0.41 near the end), so it says little
either way.

**The comparison:** 144 sounds: eight subjects, three seeds, six arms, the same prompts and seeds in each. The trigger word stood in front only where
the LoRA was on. "Right rate" is `sound_review.py`'s comb check, on the five subjects with a known beat.

| Model | LoRA | Right rate: C-27J | Right rate: Osprey | Right rate: all | Sounds with another flag |
| --- | --- | --- | --- | --- | --- |
| Distilled | none | 2 of 9 | 0 of 6 | 2 of 15 | 8 of 24 |
| Distilled | 0.8 | 6 of 9 | 1 of 6 | 7 of 15 | 4 of 24 |
| **Distilled** | **1.0** | **8 of 9** | **1 of 6** | **9 of 15** | **6 of 24** |
| Base | none | 1 of 9 | 1 of 6 | 2 of 15 | 21 of 24 |
| Base | 0.8 | 6 of 9 | 0 of 6 | 6 of 15 | 10 of 24 |
| Base | 1.0 | 6 of 9 | 2 of 6 | 8 of 15 | 12 of 24 |

**What it does not show:**
- **The check is not an ear.** It reads the beat, not whether it sounds like an aircraft. The owner listened on 23 Dec 2026 and chose to use it.
- **It is a small sample** (three seeds a subject), and the prompts are about the very aircraft it was trained on. It says nothing of other machines.
- **Whether it echoes its training clips was not checked.** They are public domain, so that is a question of quality, not of rights.
- **The Osprey failed on both models**: its beat stayed weak or at the wrong rate. Of its cuts only four outdoor idles and one close hover were left to
  learn from, once the clipped and voice-risk ones were refused, and a 20 Hz beat may simply be hard for this model (agent's guess).
- **The LoRA makes loud sounds louder.** Four of 24 distilled sounds at 1.0 clip, against none without it, all of them engine starts and shutdowns.
  Stability's tool cuts at full volume itself (`clamp(-1, 1)` in `model.py`), so those are damaged before they are saved. The export refuses a clip.

**The listening page** is private, beside the LoRA: `C:\AI\lora-experiments\sound-aircraft-v1\comparison-1\sound-review.html`. Each folder is
named by its subject and arm, such as `c27j-flyover--distilled-lora10`.

## What comes next (23 Dec 2026)

The owner's answer to card `sl-next`: **"Use it, and train again with more Osprey"**.

**1. Using it on the C-27J.** **Done, Vehicles 0.175.1.** The comparison's own tries at strength 1.0 on the distilled model were offered on the Picks page, so nothing new had to be
made: the flyover (S155's generated half), take-off power (S154) and the engine start (S157). Only tries the export would accept were offered (agent's
rule). **The owner picked** all three flyovers, the one take-off power try (1) and start try 3. Its idle, landing, taxi and cabin are real recordings and stay. Each sound's record names the LoRA and credits the recordings that taught it.

**2. More Osprey recordings.** The first set had 17 Osprey cuts from six videos, and only four outdoor idles and one close hover were left once the clipped and
voice-risk cuts were refused. These DVIDS pages were read on 23 Dec 2026: each says PUBLIC DOMAIN. **Nothing was downloaded or heard**, so whether a video
has natural sound, music or voices is unknown.

| Video | Title | Length | Hoped for (from the title only) |
| --- | --- | --- | --- |
| [736106](https://www.dvidshub.net/video/736106) | CV-22 Osprey Take Offs at Emerald Warrior 20-1 | 2:05 | Take-off |
| [645606](https://www.dvidshub.net/video/645606) | RSTAC Osprey Takeoff | 2:28 | Take-off |
| [900861](https://www.dvidshub.net/video/900861) | MV-22B Osprey helicopter takes flight | 2:22 | Take-off |
| [774886](https://www.dvidshub.net/video/774886) | First Navy Osprey Landing, Take-off, Refueling on Aircraft Carrier | 2:58 | Landing, take-off |
| [903486](https://www.dvidshub.net/video/903486) | MV-22B Ospreys Landing on USS New York | 1:39 | Landing |
| [945551](https://www.dvidshub.net/video/945551) | MV-22 Osprey lands on flight deck of USS Wasp | 0:47 | Landing |
| [1011671](https://www.dvidshub.net/video/1011671) | LCF-24: MV-22B Osprey DLQ aboard Fort Lauderdale (B-Roll) | 12:28 | Repeated landings and take-offs; the longest |
| [780144](https://www.dvidshub.net/video/780144) | CV-22 Osprey Hoist Training B-Roll Package | 3:04 | A long hover |
| [403034](https://www.dvidshub.net/video/403034) | MV-22 Osprey Drop Off | 5:19 | Landing, idle, take-off |
| [874817](https://www.dvidshub.net/video/874817) | B-Roll: Marine Medium Tiltrotor Squadron 163 Loads MV-22B Ospreys | 4:14 | Idle on the ground |
| [884125](https://www.dvidshub.net/video/884125) | U.S. Marines fly MV-22B Ospreys to New York (B-Roll) | 4:57 | Take-off, landing, perhaps a start |
| [618054](https://www.dvidshub.net/video/618054) | Osprey B-Roll | 5:19 | Unknown |
| [846222](https://www.dvidshub.net/video/846222) | U.S. Marine Corps MV-22B Osprey Cockpit Footage | 5:07 | Cabin; voices likely |

**3. The second training** (`sound-aircraft-v2`), in this order:

1. `recordings.py fetch` the videos into `osprey.json`, look at a frame every 10 seconds, and cut only stretches with turning rotors. This is processor
   work, so it waits until the PC is quiet.
2. Keep the cuts that pass the comb check, do not clip and hold no voice or music. Aim for at least 20 more outdoor Osprey cuts, so the Osprey outweighs the
   C-27J (agent's figure).
3. Train as before: rank 16, 3,000 steps (42 minutes last time), on the graphics card, overnight, on the owner's go with RimWorld closed.
4. Run the same comparison with the same prompts and seeds. **It works if the Osprey rises well above 1 of 6 and the C-27J keeps about 8 of 9** (agent's bar).

**Prepared on 24 Dec 2026.** It was queued for that night, but the PC lost power at 17:54, before the training's turn, so **it never ran**. **Queued again for
the night of 27 Dec 2026** (the owner's word: "yes, queue the Osprey and C-27J sound training for tonight"), alone, with the comparison after it. The result is
not known yet. All 85 clips were checked against their recorded hashes after the power cut.

| Piece | What was done |
| --- | --- |
| Videos | All 13 fetched and hashed (`assets/phobos-sounds/recordings/osprey-2.json`, a set of its own so the shipped cuts stay as they are). **Nine were used.** Left out: 645606 (no sound at all), 780144 (nearly silent), 874817 (no rotor beat), 774886 (an edited news piece whose sound may be music) |
| Cuts | 61 of 8 seconds, chosen by the rotor beat and a sheet of frames. **All 61 pass the comb check.** Seven carrier-deck idles were left out for a loud whine beside the aircraft |
| Set | `assets/phobos-sounds/lora/sound-aircraft-v2.json`: 85 clips, 67 Osprey and 18 C-27J (v1: 31 in all) |
| Rotor speeds | The real aircraft turns slower in low idle (17 Hz) and in cruise (16.6 Hz) than in a hover (20.5 Hz), so those five cuts have captions of their own |
| Training | Rank 16 as before, but **6,000 steps, not 3,000** (agent's choice): with 85 clips, 3,000 would show each one about 35 times against 97 in v1. A checkpoint every 1,000 |
| Comparison | `assets/phobos-sounds/lora/compare-aircraft-v2.json`: the same prompts and seeds on the distilled model alone, with no LoRA, at 0.8 and at 1.0 |

**What is not known:** nobody has listened to the new cuts, so a voice or a deck announcement may be in one. The scan looked for the rise and fall of
speech, which is a hint and not a voice detector.

If the Osprey still fails, the likely cause is the model's hold on a 20 Hz beat, not the number of clips, and its real recordings stay.

## The owner's answers (20 Dec 2026)

| Card | Answer |
| --- | --- |
| `sl-model` | Train on base, test on both: the four arms |
| `sl-family` | The C-27J and the Osprey |
| `sl-install` | Clone to `C:\AI\stable-audio-3`, then `uv sync --extra lora`; WSL only if native training fails |
| `sl-own-picks` | Real recordings only (DVIDS public domain and CC0; CC BY stays out of training) |
| `sl-runner` | Stability's `stable-audio` command now, with ComfyUI's LoRA loader tried alongside |

## Who chose what

| Choice | By |
| --- | --- |
| Try a LoRA for the sound model; keep it private like house-v2; GPU only overnight on the owner's go with the game closed | Owner, 20 Dec 2026 |
| Train on the base model and test on both; the four arms | Owner, 20 Dec 2026 (card `sl-model`); the comb check as the judge is an agent choice |
| The aircraft family | Owner, 20 Dec 2026 (card `sl-family`) |
| The install place and route | Owner, 20 Dec 2026 (card `sl-install`) |
| Real recordings only | Owner, 20 Dec 2026 (card `sl-own-picks`) |
| Stability's tool now, ComfyUI tried alongside | Owner, 20 Dec 2026 (card `sl-runner`) |
| CC BY kept out of training; the trigger word; 3,000 steps; strengths 0.8 and 1.0; the success bar; credits on LoRA-made sounds | Agent defaults |

## Open questions (answered from the clone, with no GPU)

1. Does `--model` accept `small-sfx-base`?
2. Do Stability's tools read Comfy-Org's repacked checkpoints, or must the weights be fetched again (about 2.3 GB, to K:)?
3. The Python version, the LICENSE file (the code shows as MIT on GitHub), and the sample rate.
4. Does a base-trained LoRA load on `small-sfx` without key errors? (The first overnight run answers this.)
5. [Issue #129](https://github.com/Stability-AI/stable-audio-3/issues/129) reports a background hum from 8-step Medium "even at
   lora_strength=0". Watch arm B's whine flag for it.

## Sources

- Stability AI: [stable-audio-3 repository](https://github.com/Stability-AI/stable-audio-3), its
  [LoRA workflow](https://github.com/Stability-AI/stable-audio-3/blob/main/docs/workflows/lora.md) and `scripts/train_lora.py`;
  issues [#110](https://github.com/Stability-AI/stable-audio-3/issues/110), [#128](https://github.com/Stability-AI/stable-audio-3/issues/128),
  [#129](https://github.com/Stability-AI/stable-audio-3/issues/129); the
  [Small SFX model card](https://huggingface.co/stabilityai/stable-audio-3-small-sfx); the
  [Community License Agreement](https://stability.ai/community-license-agreement).
- Comfy-Org: [stable-audio-3 packaging](https://huggingface.co/Comfy-Org/stable-audio-3).
- Google: Gemma Terms of Use, as the model card names them (not read in full).
- DVIDS: [copyright and use](https://www.dvidshub.net/about/copyright); the sources and credits are in
  `assets/phobos-sounds/recordings/osprey.json` and `c27j.json`.
- Our own: [sound generation](sound-generation.md) (the comb check and the distilled model's results), [sound catalogue](sound-catalogue.md)
  (the C-27J's measured flyovers), [art pipeline](art-pipeline.md#style-training) (house-v2).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (21 Dec 2026):** trained and compared; five C-27J sounds made with it ship (Vehicles 0.175.1). On the default (distilled) model the LoRA took sounds that turn
at the real aircraft's rate from 2 of 15 to 9 of 15, nearly all of it on the C-27J; the Osprey barely moved
([results](#results-21-dec-2026)). **The owner listened and chose on 23 Dec 2026: use it, and train again with more Osprey**
([what comes next](#what-comes-next-23-dec-2026)).
