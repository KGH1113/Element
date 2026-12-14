# Functions, true or false, and conditions

> **2026-12-02:** clamp, min/max, abs, numtext, rep and pick were removed; round/floor/ceil and numtext became **Digits** (자릿수, `round(value;decimals;whole;commas)`), and steps is shown as **By range** (범위에 따라). See docs/plans/value-cards-plan.md, "Round two".

Decided with the user on 2026-12-01 (F session). The approved mock-ups are
`function-ims-6c1f.html` and `three-concepts-9d2a.html` in the F chat's scratch folder.

## Concepts the player learns

1. An **input space** (입력공간) is filled with values. Don't call it "variable" in the UI or to the user.
2. A value has a **type**: number, text, color, image, true or false, point (기준점), font (글꼴).
   - An input space asks for one type or several. A fill takes a color or an image.
3. **One type, one input method**: keypad, keyboard, color picker, picture list, comparison list, nine points, font list.
4. A **function** is a value, not a type. You put values of the types it asks for into it, and one new value comes out.
   - A function value counts as the type it gives.
   - Condition, steps and pick give the type of the place they sit in.
   - Each function has an input method of its own.

The text element's content (letters and values side by side) is an overlay-editor feature, not a concept.

## Functions

The icon is a cursive f followed by the mark of the type it gives: f#, fT, f●.
The ones that follow the place wear the mark of the place they sit in.

| Key | Name | Slots | Gives |
| --- | --- | --- | --- |
| `map` | 범위 바꾸기 | value, from a, from b, to c, to d | number, kept inside c~d |
| `clamp` | 범위 제한 | value, lowest, highest | number |
| `min` / `max` | 최소 · 최대 | two or more numbers | number |
| `round` / `floor` / `ceil` | 반올림 · 버림 · 올림 | value, decimals (0–4) | number, written in text with that many decimals (zeros kept) |
| `abs` | 절댓값 | value | number |
| `mod` | 나머지 | value, divisor | number, never negative for a positive divisor |
| `mix` | 섞기 | amount (0–100), two or more colors (evenly spaced) | color, mixed in Oklab |
| `tone` | 색 조절 | color, hue turn (°), saturation %, brightness % | color |
| `numtext` | 숫자 쓰기 | number, digits (pads with zeros), thousands comma (true or false) | text |
| `cut` | 글자 자르기 | text, most letters | text, "…" after a cut |
| `rep` | 여러 번 쓰기 | text, times (0–200) | text |
| `if` | 조건 | true or false, then, otherwise | the place's type |
| `steps` | 구간 | value, answer, bound, answer, bound, answer… | the place's type |
| `pick` | 골라 쓰기 | number (from 0; past the last means the last), answers… | the place's type |
| `all` / `any` | 비교 목록 | rows (true or false) | true or false |
| `cmp` | one comparison row | left, sign, right (follows left's type) | true or false |

- **Comparison signs:**
  - numbers: < ≤ = ≠ ≥ >
  - text: = ≠ 포함 (`~`); text compares ignoring case and leading/trailing spaces
  - color, image, true or false, point, font: = ≠
- **Saving:** `name(a;b;…)`. A comparison saves as infix (`{combo}>=100`), or as `cmp(a;sign;b)` when its sign is not one picked sign.
- **Reading old conditions:** a condition saved as `if(left;sign;right;result;default)` reads as `if(all(left sign right);result;default)`.
- **Decimals in text:** only the value pill's digits card and round, floor and ceil choose them. Other results are written up to two decimals with trailing zeros dropped.
- **Missing data:** a condition gives its otherwise, steps and pick give their first answer, and anything else gives no result (as now).
- **Keypad:** ( ) and ^ go in a short row above the grid.
  - `(` opens a group, `)` closes it.
  - `^` binds before × ÷ and works right to left.
  - The value list no longer lists 묶음 (group).
- **Value list:**
  - A **함수** section lists only what fits the place.
  - 직접 만들기 has 참, 거짓 and 비교 목록 in true-or-false places.
  - 비교 기호 is no longer listed: the sign is edited inside a comparison.

## Hooks for the other sessions

- **D:** every function definition has room for an interval rule (unknown by default) and a clock flag. Evaluation passes a context with the time now and per-piece state.
- **B+C:** a function slot can declare "empty means keep".
- **E:** true-or-false fields stay `FormulaSlot(key, OverlayValueType.Bool, …)`.

## Build order

1. **Domain:** function piece, registry, syntax, types, evaluation, comparisons, `^`, reading old conditions, font type; tests.
2. **Editor:** f marks, function section, line pills, slot entry and the folded strip for every function, one input method per function, comparison list, keypad row.
3. **Overlay:**
   - colors from functions (text, fill, border, tint)
   - text functions in texts
   - fonts from values
4. ui-check frames against the mock, docs, README bullet, install.
