---

## id: semne_timporale_si_ritm module: rhythm_engine

# 3. Semne Timporale, Pauze & Tact (Tempo)

## Duration Modifiers (Augmentation)

| Sign | Delta Beats | Total Duration (on base `1.0`) | Articulation |
| :--- | :---: | :---: | :--- |
| `clasmă` | `+1.0` | `2.0` | **Accented** prolongation |
| `apli` (`.`) | `+1.0` | `2.0` | Light/unaccented prolongation (Lungu) |
| `dipli` (`..`) | `+2.0` | `3.0` | Prolongation |
| `tripli` (`...`) | `+3.0` | `4.0` | Prolongation |
| `tetrapli` (`....`) | `+4.0` | `5.0` (used for 4-beat rest) | Prolongation |

## Special Temporal Rules

* **`petasti` + `clasmă`:** Duration = `2.0` beats; during beat 1, perform an accented upper-neighbor **undulation** (`p → p+1 → p`) without pronouncing a new syllable, then hold `p` on beat 2.
* **`clasmă` + `gorgon`:** Hold beat 1 and beat 2; sing the note marked with `gorgon` on the **upbeat** (`ridicare`) of beat 2.

## Subdivision Modifiers (Diminution)

| Sign | Affected Notes | Total Window | Duration per Note | Placement Rule |
| :--- | :---: | :---: | :---: | :--- |
| `gorgon` | 2 (`prev`, `curr`) | `1.0` beat | `0.5, 0.5` | Placed on the 2nd note (upbeat). **Forbidden on `petasti`.** |
| `digorgon` | 3 (`prev`, `curr`, `next`) | `1.0` beat | `1/3, 1/3, 1/3` (triplet) | Placed on the middle note |
| `trigorgon` | 4 (`prev`, `curr`, `next1`, `next2`) | `1.0` beat | `0.25 × 4` (16ths) | Placed on the 2nd note |
| `argon` | `oligon` + prev `două kentime` | `2.0` beats on `oligon` + `gorgon` on `kentime` | — | Only above `oligon` with `două kentime` underneath |
| `diargon` | `oligon` + prev `două kentime` | `3.0` beats on `oligon` + `gorgon` on `kentime` | — | Same formula as `argon` |

### Contextual `gorgon` Targets

* **`gorgon` on `oligon` with `două kentime`:** applies to the `două kentime`, grouping them into `1.0` beat with the preceding note.
* **`gorgon` on `iporoi`:** pulls the **first** descending note of `iporoi` into `1.0` beat with the preceding note.

## Rests (`varia` + `apli` family)

| Pattern | Rest Duration | Western Equivalent |
| :--- | :---: | :--- |
| `varia + apli` | `1.0` beat | Quarter rest |
| `varia + dipli` | `2.0` beats | Half rest |
| `varia + tripli` | `3.0` beats | Dotted half rest |
| `varia + tetrapli` | `4.0` beats | Whole rest |
| `vocal + varia + apli + gorgon` | `0.5` beat | Eighth rest |
| `vocal + varia + digorgon` variant | `0.25` beat | Sixteenth rest |

## Breath Mark

* **`stavros` (`+`):** short breath/cesura after a note with duration `≤ 1.0` beat.

## The 4 Tempos (`Tact`)

| Tact Name | Graphic Marker | Western Equivalent | Usage |
| :--- | :--- | :--- | :--- |
| **Recitativ** | `T` + `digorgon` | *Parlando* (free) | Litanies, ecphoneses, Epistle, Gospel, stichs |
| **Irmologic** | `T` + `gorgon` | *Moderato* (standard) / *Allegretto* (`grabnic`, Lungu) | Troparia, antiphons, katavasias, doxologies |
| **Stihiraric** | `T` + `argon` | *Andante / Larghetto* | Stichera, dogmatika, praises, doxastika (`slave`) |
| **Papadic** | `T` + `diargon` | *Adagio / Largo* | Cherubika, communion hymns (*chinonice*) |