---

## id: semiografie_si_principii module: core

# 1. Semiografie & Principii Fundamentale

## Paralaghie (Canonical Degree Scale)

| Index | Psaltic Name | Greek Initial | Western Equivalent (C Major reference) | Default Interval to Next (12-TET) |
| :---: | :---: | :---: | :---: | :---: |
| 0 | `Ni` | `Ν` | `Do` (`C`) | `1` (T) |
| 1 | `Pa` | `Π` | `Re` (`D`) | `1` (T) |
| 2 | `Vu` | `Β` | `Mi` (`E`) | `1/2` (ST) |
| 3 | `Ga` | `Γ` | `Fa` (`F`) | `1` (T) |
| 4 | `Di` | `Δ` | `Sol` (`G`) | `1` (T) |
| 5 | `Ke` | `Κ` | `La` (`A`) | `1` (T) |
| 6 | `Zo` | `Ζ` | `Si` (`B`) | `1/2` (ST) |
| 7 | `Ni'` | `Ν'` | `Do'` (`C'`) | — |

## Historical Notation Periods

* **Paleo-Byzantine:**
  * *Ecphonetic* (5th–12th c.): red prosodic signs for solemn Scripture reading (approximate pitch).
  * *Linear / Paleobyzantine* (9th–14th c.): *esphigmenian*, *chartres*, *andreatic*, *Coislin* (first appearance of `ison`).
* **Medio-Byzantine:**
  * *Hagiopolitan / Round* (12th–15th c.): precise intervalic neumes, introduction of `mărturii`, `ison`, `oligon`, `oxia`.
  * *Koukouzelian* (15th–18th c.): 15 vocal signs + 35–45 red cheironomic (expressive) signs.
* **Neo-Byzantine / Chrysanthine** (1814–present):
  * Reformers: Chrysanthos of Madytos, Chourmouzios Chartophylax, Gregory the Protopsaltes.
  * Key changes: introduces `Ni–Pa–Vu–Ga–Di–Ke–Zo–Ni'` solfege, reduces vocal signs to 10 and expressive ornaments to 5, codifies the 4 tempos (`tact`) and 8 mode scales.

## Sign Taxonomy (Reconciled)

* **Ionașcu (2006):** 5 categories (`vocalice`, `timporale`, `consonante`, `ftorale`, `mărturii`).
* **Lungu–Costea–Croitoru (2007):** 4 core categories (`vocale`, `timporale`, `consonante`, `ftorale`); treats `mărturii` and `accidenți` (`diez`/`ifes`) as separate structural sections.

## Fundamental Parsing Invariants

1. `next_pitch = current_pitch + Δstep` (mod 7 with octave tracking).
2. `interval_name = abs(Δstep) + 1` (`0=unison`, `1=2nd`, `2=3rd`, `3=4th`, `4=5th`, `5=6th`, `6=7th`, `7=8th`, `8=9th`).
3. **Default duration** of any vocal sign without temporal modifiers = `1.0` beat (`o bătaie`).
4. **Beat anatomy:** downward motion (`lăsare`) + upward motion (`ridicare`).