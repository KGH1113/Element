# Value cards

The user asked on 2026-12-02 to combine three ideas from `value-picker-concepts-8f1d.html`:
1. the value area split by where a value comes from
2. cards instead of pills
3. seeing at a glance what goes where

The problem to solve: a pill such as "범위 바꾸기" doesn't say what pressing it will give. Cards alone show too little at once and scroll too long.

The user then said on 2026-12-02:
- Don't build this around shapes. The type marks (# T ● ◐ …) stay as they are.
- "직접 만들기" is misleading: it reads like a place where new values are made and saved.

Mock: `value-cards-2-7a41.html` in the F chat's scratch folder. The earlier block mock `value-cards-blocks-3d9e.html` is replaced.

## Tabs

The value area has three tabs: 게임 값 · 고정 값 · 함수.
- 고정 값 (proposed name, to decide) holds what is written or picked in place: a number, words, a color, 참, 거짓, a point, a font. It pairs with 게임 값, which changes by itself.
- The comparison list (모두 맞을 때 · 하나라도 맞을 때) moves to 함수, because it computes a value.
- Each tab shows how many of its values fit the input space that is picked now. A tab with none is dimmed and can't be pressed.
- The tab that opens is the last one used. The first time, it is the first tab with anything that fits.

Other names considered for 고정 값: 직접 입력 (the line between it and the other tabs blurs, since every value is put in by the player), 숫자·글자·색 (the tab is named after the picked space's type).

## Game values

- Compact cards, four to a row, grouped by category.
- Each card shows the type mark, the name, and what the value reads now. While no level runs, the card shows the value's example.
- Mods' values come after the built-in ones, under the mod's name.

## Fixed values

- One small card per thing that can be written or picked: 숫자, 글자, 커스텀 색, 참, 거짓, 기준점, 글꼴.
- Pressing a card puts that value in and opens its input method, as now.

## Functions

- One row per function: the function mark (f#, fT, f●), the name, its input spaces as small boxes with a type mark and the slot name ("값", "최소", "최대"), and "→" with the type it gives at the row's end.
- Condition, steps and pick give the place's type, so their row shows the place's mark.
- Hovering a row shows that function's input method, faint, in the input method's place. Pressing puts it in.

## The line

- The line holds the variable the innermost function the dock is in sits in (`FormulaEditing.LineStep`). That function is laid out: its mark and name (a click picks it), then its slots, each a click away. An empty slot is a box with its type mark and slot name.
- Going into a slot keeps the function laid out on the line with that slot ringed; the input method is the slot's. So a function in the field never folds.
- A function inside a laid-out function's slot is one pill. Going into one of its slots lays it out on the line in turn, and the function around it folds over the input method as a strip (`Around`, the nearest folding function at or before the line's variable).
- The strip's back leaves the folded function (`LeaveFolded`); Esc still steps one level out (`Leave`); a click on the strip hops into another slot of the folded function (`Hop`).
- Operators (+ − × ÷ ^) stand between numbers as now.
- Not drawn dashed: the empty slot keeps the existing thin outline (ElementUI has no dashed stroke).

## Input methods

Unchanged: keypad, keyboard, color picker, picture list, nine points, font list, and each function's own (the comparison list is the list function's). True or false is its two keys.

## Performance

- A card reads its value only when that value changes, through the dock's existing redraw by changed values.
- The hover preview builds the input method once per hover.
- Nothing runs per frame.

## Build order

1. Tabs with counts, game value cards, fixed value cards, function rows.
2. Hover preview of functions.
3. The line: dashed empty boxes, a click on a box picks it, folding nested functions.
4. ui-check frames and the tidy audit, the feature doc, install.

## Decided

On 2026-12-02 the user said "한번 구현해봐 그럼" without picking; I built my recommendations:
1. Second tab: **고정 값** (Fixed values).
2. Values that don't fit: hidden, as before.
3. Hover preview of functions: yes, at .42 opacity, not pressable.
4. Nesting on the line: every function inside a laid-out function's slot is folded into one pill.

Also changed with it:
- An empty true-or-false shows the true/false keys (pressing one puts it in). The comparison list's start button is gone: the list comes from the Functions tab (one way per action).
- `make-list` is a Function-category value.

Built on feat/functions after b97e3cd7; not installed until the user tries it.

## Round two (2026-12-02, after trying the tabs)

The user found the cards too sparse, the function rows long and empty, the fixed values too few for a tab of their own, and asked for a sidebar. Mocks: `value-sidebar-5b2c.html`, `function-idea-7c3e.html` (with GPT's six ideas compared).

Decided:
- **Sidebar** instead of tabs: Game values and Functions with counts; under Game values its categories, a press scrolls there, the one at the top of the list is lit.
- **Game values** are one-line rows (mark, name, what it reads now), two to five to a line.
- **Fixed values** are not listed: an empty place opens its type's input method, which writes the value (`FormulaEditing.PutWhereEmpty`). The color picker already makes gradients; a fill's picker offers **Fill with an image**.
- **Functions** are cards of their own input method, scaled down, filled with the example each comes in with (`OverlayFunctions.Example`); a function put in comes filled the same way. The hover preview went.
- **Fewer functions**: clamp (map already keeps to its ends), smallest/largest and absolute (rare; a condition does them), repeat words (shapes and element repetition do it better) and pick (by range does it) went. Round, floor, ceil and write number became **Digits** (자릿수): value, decimals, whole digits, commas; it gives a number, written in texts with its padding and commas. Steps is called **By range** (범위에 따라).
- **Taller lower row**: every input method has 356 units instead of 302.

The concepts stay: a function is a value with its own input method, and a card is that input method, small.

## Round three (2026-12-02, after trying round two)

The user's notes, all built on feat/functions:
- The sidebar: Values' categories unfold between Values and Functions (fading in, Functions sliding along); a category press eases the list there (ease in and out, .36 s).
- Larger type in the value list (rows 32 tall, 14-point names and readings).
- What doesn't fit stays, dimmed and not pressable, instead of hidden.
- Colors are values again (custom, highlight, gradient, and a picture for fills) — the user preferred them to the picker's buttons, which went (pick a color, gradient, image, make gradient). Fonts follow: the default font is a value; the font list keeps the fonts themselves.
- A click on words picks their whole value; the next click puts the caret.
- A function picked while a game value, words or a function is picked takes it into its first slot it fits; functions without one are dimmed meanwhile. A typed number or color is replaced by the example as before (my choice: a field opens with its own piece picked, so wrapping those would surprise).
- Functions in the text are marked f# / fT under it.
- The value's own decimals view went: digits do it. Digits' input method: the value on top, the number pressed place by place (zeros in front pad, decimals keep), round/down/up as a segmented choice, commas as a value's place.
- The editors' field column scrolls with a fading edge, and texts and shapes gain 이동 →/↓ and 보이기 fields (built on feat/fields from the E session's plan).
