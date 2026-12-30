---

id: byzwrite_kb_index domain: psaltic_music_theory notation: chrysanthine_neobyzantine sources:

* "Pr. lect. dr. Stelian Ionașcu, Teoria muzicii psaltice, Ed. Sophia, București, 2006"
* "N. Lungu, Gr. Costea, I. Croitoru, Gramatica muzicii psaltice (studiu comparativ cu notația liniară), Ed. Partener, Galați, 2007" purpose: "Structured knowledge base for AI agents (parser, layout engine, playback/MIDI synthesizer, transposition & validation in ByzWrite)"

---

# ByzWrite Knowledge Base — Index & Architecture

## Core Mental Model for AI Agents

Byzantine (psaltic) notation is **diastematic (relative intervalic)**, NOT staff-based (absolute pitch):

* Every vocal neume encodes a relative step delta `Δstep ∈ ℤ` from the *current pitch cursor* `p`.
* A chant MUST initialize state from a **mode (`glas`/`eh`)** and a **starting martyria (`mărturie`)**.
* Pitch progression ignores the starting step when naming the neume's *action* (`lucrare`), but includes the starting step when naming the *musical interval* (e.g., `ipsili` has `Δstep = +4`, which produces a **5th** interval `1→5`).

## Module Map

| File | Responsibility | Primary Consumers |
| :--- | :--- | :--- |
| `01_semiografie_si_principii.md` | Scale degrees, paralaghie, notation stages, general invariants | Tokenizer, Docs Agent |
| `02_semne_vocalice.md` | All simple/compound/chained neumes, `Δstep`, accent, syllable rules | Parser, Layout, Syllabifier |
| `03_semne_timporale_si_ritm.md` | Durations, subdivisions, rests, tempo symbols (`T`), `stavros` | Rhythm Engine, Audio Synth |
| `04_ornamente_consonante.md` | The 5 expressive ornaments (`varia`, `omalon`, `antichenoma`, `psifiston`, `eteron`) | Playback Engine, Group-Chant Mode |
| `05_ftorale_si_marturii.md` | Accidentals (`diez`/`ifes`), 20 ftorales, martyria anatomy, scope/lifetime | Modal State Machine, Validator |
| `06_sisteme_genuri_scari.md` | Systems, genera, octave divisions (68/22/72/12), cadence taxonomy | Tuning Engine, Pitch-to-Hz |
| `07_glasuri_1_8.md` | Complete spec for Modes I–VIII (base, genus, variants, cadences, ison) | Mode Validator, Auto-Ison, Transposer |
| `08_ison_si_modulatie.md` | Drone (`ison`) placement rules & modulation taxonomy | Auto-Ison Agent, Analysis Agent |