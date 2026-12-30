---

## id: sisteme_genuri_scari module: tuning_and_theory

# 6. Sisteme, Genuri, Scări & Cadențe

## Modal Systems (`peri sistematon`)

| System | Intervals / Notes | Structure |
| :--- | :--- | :--- |
| **Difonie** | 2 intervals / 3 notes | Chained tricords sharing a common note |
| **Trifonie** | 3 intervals / 4 notes | Chained tetrachords (bases: `Ke`, `Zo`, `Di`) |
| **Roata (Tetrafonie)** | 4 intervals / 5 notes | Chained pentachords / 5ths (bases: `Di, Pa, Ke, Vu`) |
| **Diapason (Octavă)** | 7 intervals / 8 notes | Complete octave (2 tetrachords + connecting tone `Ga–Di`) |
| **Disdiapason** | 14 intervals / 15 notes | Double octave from low `Di` (`Sol`) to high `Di'` (`Sol'`) |

*Tetrachord invariant:* outer pitches are **fixed** (*estotes*), inner pitches are **mobile** (*metaboles*).

## Octave Division Systems (for `tuning_engine`)

| System | Total Units | Diatonic (`T_lg, T_sm, ST`) | Mode II Chromatic (`Ni→Ni'`) | Mode VI Chromatic (`Ni→Ni'`) | Enharmonic (`Ni→Ni'`) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Chrysanthos / Macarie** | `68` | `12, 9, 7` | `7–14–7–12–7–14–7` | `7–18–3–12–7–18–3` | `12–13–3–12–12–13–3` |
| **Anton Pann** | `22` | `4, 3, 2` | `2–5–2–4–2–5–2` | `2–6–1–4–2–6–1` | `4–4–1–4–4–4–1` |
| **1881 Commission / Konstantinou** | `72` | `12, 10, 8` | `8–16–6–12–8–16–6` | `6–18–6–12–6–18–6` | `12–12–6–12–12–12–6` |
| **12-TET (Lungu–Costea–Croitoru)** | `12` | `1, 1, 0.5` | `0.5–1.5–0.5–1–0.5–1.5–0.5` | `0.5–1.5–0.5–1–0.5–1.5–0.5` | `1–1–0.5–1–1–1–0.5` |

## Cadence Taxonomy (Combined)

| Type | Typical Degree | Text Punctuation | Notes |
| :--- | :--- | :--- | :--- |
| **Semicadență** *(Lungu)* | Degree V | `,` | Rest on dominant (useful for harmonization) |
| **Imperfectă** | Degree III (or other `≠ I, V`) | `,` or `;` | Mid-phrase pause; requires continuation |
| **Perfectă** | Degree I | `;` or `.` | Complete phrase ending inside the chant |
| **Finală** | Degree I | `.` | End of chant (section end may add a **coda**) |

*Exception:* **Recitativ** and **Papadic** chants do not enforce strict cadence-degree rules; martyria in papadic chants serve primarily as orientation checkpoints.