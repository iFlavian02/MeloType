---

## id: semne_vocalice module: pitch_parser

# 2. Semne Vocalice (Simple, Compuse, Sprijinite, Înlănțuite)

## Simple Vocal Signs (8 — constant `Δstep`)

| Sign | Direction | `Δstep` | Interval | Accent / Style | Syllable Binding Rule |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `ison` | neutral | `0` | unison | neutral | Can take a new syllable |
| `oligon` | asc | `+1` | 2nd | unaccented | Typically consonant syllable |
| `petasti` | asc | `+1` | 2nd | **accented** | Only on consonant syllable (never receives `gorgon`) |
| `două kentime` (`două chendime`) | asc | `+1` | 2nd | soft / unaccented | **NEVER takes a new syllable**; prolongs previous vowel |
| `epistrof` (`apostrof`) | desc | `-1` | 2nd | neutral | Can take a new syllable |
| `iporoi` (`siporoi`) | desc | `-1, -1` | 2×2nd | legato | **NEVER takes a new syllable**; prolongs previous vowel |
| `elafron` | desc | `-2` | 3rd | neutral (leap) | Can take a new syllable |
| `hamili` | desc | `-4` | 5th | neutral (leap) | Can take a new syllable |

## Base Combining Signs (2 — NEVER appear alone)

| Sign | Intrinsic `Δstep` | Rule |
| :--- | :---: | :--- |
| `o kentimă` (`chendimă`) | `+2` (3rd) | Always combined with or supported on `oligon` / `petasti` |
| `ipsili` | `+4` (5th) | Always combined with or supported on `oligon` / `petasti` |

## Composition Rules (Parser Priority)

1. **Combination (`combinare`):** `support_value (+1)` **IS ADDED** to the upper sign.
   * Example: `oligon/petasti + kentimă` → `+1 + 2 = +3` (4th).
2. **Support (`sprijinire`):** `support_value` is **MUTED (`0`)**; only the upper/right sign(s) are evaluated, AND the resulting note receives an **accent**.
   * Example: `ipsili` placed to the right or middle of `oligon/petasti` → `+4` (5th, accented).
   * Supporting `ison` or any descending sign on `oligon`/`petasti` preserves the target sign's `Δstep` and adds an **accent**.
3. **Chaining (`înlănțuire` — Ionașcu):** `oligon` + `două kentime` written together do NOT add into a leap; each fires sequentially (`+1` then `+1`):
   * `oligon` below, `două kentime` above → execute `oligon`, then `două kentime`.
   * `două kentime` below, `oligon` above → execute `două kentime`, then `oligon`.

## Extended Compound Intervals (Up to 9th / Octave+)

| Direction | `Δstep` | Interval | Construction |
| :--- | :---: | :---: | :--- |
| Ascending | `+2` | 3rd | `petasti + oligon` (or `oligon + kentimă` supported) |
| Ascending | `+3` | 4th | `oligon/petasti + kentimă` (combined) |
| Ascending | `+4` | 5th | `ipsili` supported on right/middle of `oligon/petasti` |
| Ascending | `+5` | 6th | `oligon/petasti + ipsili` (left, combined) |
| Ascending | `+6` | 7th | `kentimă + ipsili` supported on `oligon/petasti` |
| Ascending | `+7` | 8th | `oligon/petasti + kentimă + ipsili` (combined) |
| Ascending | `+8` | 9th | `doi ipsili` supported on `oligon/petasti` |
| Descending | `-3` | 4th | `elafron + epistrof` |
| Descending | `-5` | 6th | `hamili + epistrof` |
| Descending | `-6` | 7th | `hamili + elafron` |
| Descending | `-7` | 8th | `hamili + elafron + epistrof` |
| Descending | `-8` | 9th | `hamili + hamili` |

*Note:* Ionașcu (p. 28) optionally defines ascending/descending compounds beyond the octave (`±8 … ±15` steps).

## Special Contextual Rule: `epistrof` + `elafron`

```text
IF token[i] == epistrof AND token[i+1] == elafron:
    IF separated_by_comma_or_whitespace_gap:
        # Independent execution
        emit(Δstep = -1, duration = 1.0)
        emit(Δstep = -2, duration = 1.0)
    ELSE:
        # Attached execution (synergetic)
        attach_epistrof_to_previous_note_with_gorgon()
        emit_elafron_as(Δstep = -1, duration = 1.0)  # Reduced from -2 to -1!
```