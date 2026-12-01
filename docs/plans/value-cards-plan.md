# Value cards and blocks

The user asked on 2026-12-02 to combine three ideas from `value-picker-concepts-8f1d.html`:
1. the value area split by where a value comes from
2. cards instead of pills
3. blocks whose shape is their type

The problem to solve: a pill such as "범위 바꾸기" doesn't say what pressing it will give. Cards alone show too little at once and scroll too long.

Mock: `value-cards-blocks-3d9e.html` in the F chat's scratch folder.

## Shapes

Every type has one block shape, and every input space is a hole of that shape. A value goes into a hole only when the shapes match; this is concept 2 made visible. Colors stay the type marks' colors.

| Type | Block | Hole |
| --- | --- | --- |
| Number | capsule | dashed capsule |
| Words | small-radius rectangle | dashed rectangle |
| True or false | hexagon | filled hexagon |
| Color | rounded left, square right, with the swatch inside | same outline, dashed |
| Image | rectangle with a folded corner | same, filled |
| Point | pointed both ends | same, filled |
| Font | rounded rectangle, "Aa" | dashed |

A function is a block in the shape of what it gives, with holes for its slots inside it. Condition, steps and pick take the place's shape.

The same shapes are drawn everywhere:
- the type marks in the editor's columns
- the cards
- the line
- the slots of function input methods
- the folded strip

## The value area

- **Three tabs on top:** 게임 값 · 직접 만들기 · 함수.
  - Each tab shows how many of its values fit the hole that is picked now.
  - A tab with none is dimmed and can't be pressed.
- **Which tab opens:** the last one used. The first time, it is the first tab with anything that fits.
- **Game values:** compact cards, four to a row, grouped by category.
  - Each card shows the type's shape mark, the name, and what the value reads now. While no level runs, the card shows the value's example.
  - Mods' values come after the built-in ones, under the mod's name.
- **Make:** the blocks themselves, dashed with a "+" (숫자 +, 글자 +, 참, 거짓, 비교 목록 +, 커스텀 색 + …).
- **Functions:** one row per function.
  - The row draws the function's block with its holes, labelled by slot ("값", "최소", "최대").
  - The shape of what it gives sits at the row's end.
  - Hovering a row shows that function's input method, faint, in the input method's place. Pressing puts it in.
- **What doesn't fit** is not listed, as now.

## The line

- Pieces are blocks.
- A function shows the blocks put in its holes. An empty hole is drawn as a hole.
- Clicking a hole picks that slot straight away, and the tabs and cards follow its shape.
- A function inside a function is folded on the line into one block ("범위 제한 …"). Clicking it goes in.
- Operators (+ − × ÷ ^) stand between number blocks as now.

## Input methods

The input methods stay as they are: keypad, keyboard, color picker, picture list, comparison list, nine points, font list, and each function's own. A function's empty slot is drawn as a hole of its shape.

## Performance

- A card reads its value only when that value changes, through the dock's existing redraw by changed values.
- The hover preview builds the input method once per hover.
- Nothing runs per frame.

## Build order

1. Shape drawing: blocks and holes for every type, used by the type marks first.
2. The value area: tabs with counts, game value cards, make blocks, function rows, hover preview.
3. The line as blocks: holes, folding nested functions, a click on a hole picks it.
4. Holes in function input methods and on the strip.
5. ui-check frames and the tidy audit, the feature doc, install.

## To decide

1. **Shapes:** the table above (color, image, point and font are mine).
2. **Block fills:** the type's soft color fill as in the mock, or dark blocks with only an outline in the type's color.
3. **Values that don't fit:** hidden as now, or shown dimmed so the player sees that the shape doesn't fit.
4. **Hover preview of functions:** yes or no.
5. **Nesting on the line:** fold every nested function to one block, or show one level inside and fold below that.
