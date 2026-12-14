# Overlay elements

The overlay editor (Settings → Overlay) places three kinds of elements: **Text**, **Key viewer** and **Shape**. A shape whose fill is a picture is called an **Image** (see [Image](#image)).

- **Texts and shapes** only move on the canvas; their size is set in their editor. While one is selected, the toolbar shows **Edit text** or **Edit shape** where the scale was. Double-clicking or pressing Enter opens the same editor. Scales from earlier versions stay as they were.
- **Key viewers** keep the scale and resize handles. Selecting one opens a second toolbar with hand and foot; drag it by its grip. It keeps its place for the next selection and never blocks the canvas.
- **Edit key viewer** in that toolbar, a double-click or Enter brings ElementNote in front of the game on the tab that viewer shows. If ElementNote is closed or too old to take the request, the help line under the main toolbar says what to do.

## Selecting several

- **Dragging over empty canvas** selects every element whose visible content lies fully inside the area. An element only partly inside stays out, so a large background shape isn't caught by accident.
- **Cmd/Ctrl or Shift + click** adds an element to the selection or takes it out. **Cmd/Ctrl or Shift + drag** draws the area even when it starts on an element, and adds what it covers to the selection.
- **Cmd/Ctrl + A** selects every element on the canvas. A plain click on empty canvas clears the selection.
- **Moving.** Dragging any selected element moves them all; snapping uses the outline of the whole group. Arrow keys move them all too. A click on one of them without moving selects it alone.
- **Delete and Reset** act on every selected element, as one undo step.
- **Align and distribute.** With two or more selected, the second toolbar lines them up: left, center, right, top, middle or bottom, against the box they cover together. With three or more, it also spaces them evenly across or down, keeping the outer two in place. Each press is one undo step; when there is nothing to change, such as a column already evenly spaced, the toolbar says so instead.
- While several are selected, the scale greys out and Edit text/shape, the resize handles and the key viewer toolbar step aside. Double-clicking one selects it alone and opens its editor.

## Order and groups

What is in front and what is grouped is one list: the overlay draws the saved elements in their order, the last one in front. Key viewers are elements of that list like any other.

- **Order panel.** **Order** in the toolbar opens the order panel and closes it again. It opens at the view's top right, clear of the toolbar (smaller if it must be), is carried by its head (the grip, its name and Float view) and stays where it is left, also when it is closed and opened again. It has a card per element, front-most at the top ("Front" over the list), and the game itself as the last card ("Back"). Each card shows the element as it looks, small, its name (a text is called by what it says) and under it what it is (Text, Shape, Key viewer, or the mod that adds it). A key viewer, drawn outside the game, shows as a pane with keys. The cards are as large as the toolbar's buttons.
- **Float view** is in the order panel's head: the elements stand apart in depth, in the order the cards show. While it is on, the panel steps aside and the scene has the whole view; **End Float view** in the toolbar's hint line or Esc turns it off (Cmd/Ctrl + Enter still saves and leaves).
- **Moving a card.** Dragging a card up or down shows a line where it will land, and the canvas shows the new order while it is held. Letting it go is one undo step; letting it go outside the list changes nothing.
- **Picking.** A click on a card picks its element; Shift or Cmd/Ctrl adds it. The pointer over a card outlines its elements on the canvas in the highlight color.
- **Forward and back.** Cmd/Ctrl + ] and [ move the selection past the nearest element it overlaps, so every press shows a change; with Shift, to the very front or back. When nothing it overlaps is that way, the status line says so.
- **On the canvas** a press picks the front-most element under the pointer.

### Groups

- **Making one.** With two or more selected, **Group** on the element toolbar (Cmd/Ctrl + G) makes them one group, named "Group 1", "Group 2"…. The elements gather in the order where the front-most of them was.
- **One level.** A group holds elements, not groups. Its elements always sit next to each other in the order. A group left with one element, by deleting or dragging the others out, is no group any more.
- **Picking.** A press on a grouped element picks the whole group; a second press picks the element inside. A double-click opens its editor, as for any element. A marquee takes a group once all of it is inside. The toolbar names a picked group ("Group · Combo").
- **On the order panel** a group is a card with a colored stripe, the group pictured whole and how many elements it holds. Its arrow shows its elements under it, set in beside the stripe; picking one of them on the canvas opens its group's card. A second click on a picked group's card renames it. Dragging the group's card moves the whole group; dragging an element card between a group's elements puts it in that group, and out of the group takes it out. A group's card never lands inside another group.
- **Ungrouping.** With a group picked, the element toolbar shows its name and **Ungroup** (Cmd/Ctrl + Shift + G). Its elements stay where they are, picked.
- **Together on any screen.** When a group moves, every element of it is saved against the same screen point, the one nearest the group as a whole, so the group stays together when the resolution changes. With a key viewer in it, that point is a corner or the middle, the points a key viewer can hold.
- **Lining up.** Several groups and elements line up and space out with each group as one box. A group picked alone lines up its own elements.
- **Built in.** The progress bar's three shapes and the combo with its "Perfect" title start as groups, named "Progress bar" and "Combo" in the player's language. Reset all brings back the first order and these groups.

## Values

A value is something the game knows, kept live. It behaves as one character: the caret skips it, a selection takes it whole, and one Backspace deletes it.

| Category | Values |
| --- | --- |
| Progress | Start, current |
| Judgment | X-Accuracy, Overload, Too Early, Very Early, Early Perfect, Perfect −, Pure Perfect, Perfect +, Late Perfect, Very Late, Too Late, Miss, Combo, Timing scale, Judgments (all of them counted), Last judgment |
| Time | Elapsed, total, map time, map length, Clock |
| Speed | Tile BPM, current BPM, keys per second |
| Keys | Keys held, Key |
| Storage | The edited element's own storages (see [Storage](#storage)) |
| Song | Song title, attempts, full attempts |
| System | FPS |

- **Clock.** The clock (현재 시각) is the time of day to the microsecond, counting on past midnight rather than jumping back. How long ago something happened is the clock minus a time kept in a [storage](#storage). While OrbitRender renders a video, the clock follows the video's in-game frames (the in-game FPS the render was set to), not the slower screen; FPS reads that frame rate too.
- **Keys held** (눌린 키) is a list of the keys down now, in the order they went down, as the game sees them (after the chatter blocker; the game's own input while async input is off; a rendered replay's recorded keys while it renders). In a text it shows their names, "D K". **Key** (키) is a key of your own: put in, its input method waits for a key, and the next key pressed on the keyboard is it (Shift, Enter and Backspace too; Esc closes without one). Pressing another changes it.
- **Judgments and the last judgment.** Judgments (판정 횟수) counts every judgment of this attempt, so it moves with each hit; the last judgment (방금 판정) is the judgment just made, by its name ("Pure Perfect", "Perfect −", "Miss"), for a comparison with words.
- **Units are words you type.** Values carry no units, so write `%` after progress or accuracy yourself.
- **Composite values are built from parts.** Values that combined others are gone. The old progress `0%-48%` is now start, `%-`, current and `%`. The old time `1:27~3:48` is elapsed, `~` and total.
- **Speed is the tile you are on.** Tile BPM, current BPM and KPS change together the moment you land on a tile. In custom levels from 200 BPM, a pseudo chord (keys so close together they are pressed as one) reads as one beat: current BPM is the chord's, KPS counts its keys, and both stay until the chord is played. A stream of equally short tiles keeps its first reading the same way. Tiles are grouped the way JipperResourcePack groups them.
- **Adding a value.** Under the line, both editors list the values. A sidebar on the left holds:
  - **Values** (값): one section per category, then one per mod that adds values. Each value is a one-line row with its type's mark, its name and what it reads now, as the overlay would show it (its example while the game reads nothing), as many to a line as fit. The **Colors** section holds the highlight color, a custom color, a gradient and a picture (for a fill); **Fonts** holds the default font. While Values is open, its categories unfold under it in the sidebar: pressing one glides the list there, and the one at the top of the list is lit.
  - **Functions** (함수): each a card of its own input method, small and empty, as it comes in where values go now.

  In a text, clicking a value adds it at the caret; while a field or a piece is picked, it goes there. Values are only picked, never dragged.
- **What fits.** A value or function that can't go where the dock is now stays in its place, dimmed, and can't be pressed. Each entry of the sidebar says how many of its own fit. The entry last pressed opens again while it has anything that fits; otherwise the first that has does. Where nothing can go (a shape with nothing picked) the list is clear.
- **Typed values** (a number, words, a point) aren't listed: an empty place opens its type's input method, and what it writes goes in. The keypad types a number, the keyboard words, the nine points a point. **True** and **false** are values, listed under **True or false** (참·거짓) wherever one goes. In a function's true-or-false slot that function's input method stays as it is, the slot outlined; only a function put there brings its own. A field that is true or false itself still has its two keys. A color is picked as a value (custom, highlight, gradient), then the picker edits a custom one; a font from the font list, or the default font as a value.
- **Hovering.** Pointing at a value in the text names it, including its calculation.

## Calculating

The text and shape editors are two rows with one line across between them: above it what is edited (the preview, and the fields on the right), below it how (the **line** and the values on the left, the **input method** on the right). Nothing reaches from one part into another. Clicking a field, or a value in a text, opens it on the line. With nothing open the line is clear.

- **The line.** It shows the variable that is open: its type's mark, whose it is and its name ("Whole text › Size"), its pieces as pills, and what it gives on the right. Inside a condition it shows the slot gone into, with the way to it ("Whole text › Size › Condition › Default").
- **Values and keypad.** Under the line are the values that fit; at the right of the lower row is the input method of what is picked, a large keypad for a number: 0–9, point, + − × ÷ (drawn alike, as heavy as the digits) and backspace, filling the place with nothing under it (the header's **Done** closes the editor). The keyboard types the same keys.
- **Results.** Elsewhere, numbers show their results. One worked out from a formula reads in the accent; its formula appears only in the dock.
- **Switching and finishing.** Clicking another number switches the dock to it. Done, Enter, Esc or a click on the empty dim finishes, and the dock rests again.
- **The keyboard is the open field's.** While the dock has something open (a number, a color, the font list), the keyboard types like the keypad and nothing reaches the text, so what is selected there is never typed over or deleted. Backspace takes back one step of what was put in: a digit of a number, a letter of some words, any other value whole. Only a value of the text that is open in the dock lets typing go on behind it.
- The picked piece on the line shows a small **×** that takes it out: a number takes its operator with it, an operator the number after it. A comparison or a point has none: it is swapped for another. In the shape editor it is its own undo step.
- **Enter** finishes what is open, from however deep inside it; **Esc** steps back out of a condition's slot, then closes. A click elsewhere closes too. Everything typed is already in the element as it fits, so there is nothing to apply.

- **Order.** × and ÷ come before + and −.
- **Combining values.** An operator brings the number after it, picked (× makes × 0), so a calculation is never left hanging; type over it or pick a value for it. Without an operator, a value replaces what was there.
- See [Variables](#variables) for conditions, words and colors.
- **Display.** The text shows the result as the game will: up to two decimals, or m:ss when the result is a time. Total − elapsed shows the time left. A time divided by a time is a plain number.
- **Missing data.** A result needs every value it uses. Until the game has them, the overlay shows nothing there, and the editor uses each value's example.
- **A value that shows nothing.** A value can give nothing for now (a condition whose answer is empty, words not typed yet). The game draws nothing there; the text editor keeps its place open with a hollow box, so it can still be seen and clicked. Words not typed yet are that same hollow box wherever they are drawn: on the line, on a condition's fork and strip, and in the field rows.
- **Decimals of a value.** A value with decimals (progress, X-Accuracy, BPM, KPS, timing scale) is read where it is used at as many decimals as it shows, unless chosen otherwise there. Picked, its input method is its own number written out to four decimals in the middle of a card, over the operators: solid as far as it is read, faint past that. A digit pressed is where it ends (the whole part or the point: whole), and under the pointer the number shows what it would read. That is what a condition compares and a text writes (zeros kept), and its pill says it quietly ("현재 진행도 0.0"). So "progress (one decimal) ≠ 0" holds from 0.1%. Each value is cut the way the game writes it: progress floored, X-Accuracy cut at its last digit and never 100 before it is; BPM, KPS and timing scale, which the game doesn't write, round. Saved as `{progress-current:1}`.
- **Leaving saves.** In the overlay editor and the text and shape editors, every way out saves except the Cancel button: Esc (once nothing else is open) finishes like Save or Done, and edits open when the mod is turned off are kept. In the overlay editor and the text, shape and mod element editors, Cancel with anything changed first asks whether to discard it; **Keep editing** is focused, so Enter (or Esc) keeps the edit. With nothing changed, Cancel closes at once.
- **Live while editing.** With a level playing behind the editor (autoplay, for one), the canvas, the text and shape editors' previews, their numbers and the input dock's result follow the live values. An editor redraws only when a value it shows changes.
- **Words.** The song title can't be calculated with, so number fields refuse it with a short reason.
- **Song title.** The game's level name, "artist - song", with the level's own bold, italic, colors and sizes. Parts the level hides stay hidden (a see-through artist, a dash shrunk to nothing). A name hidden entirely shows as plain text, so the overlay still says what is playing. Broken tags, such as a seven-digit color, are left out instead of shown.

## Input spaces, values and functions

Every property of an element is a **field** (칸). In the editors' columns, each field shows:
- its type's mark: # number, T words, ● color, ◐ true or false, ⊡ point, Aa font, a clock for a time, a keyboard for a key, rows for a list
- its name
- what it holds, as chips
- "= result", when that is worked out

The numbers around a shape are the same fields, as pills.

Every field the dock opens is an **input space** (입력공간): a text's value, a size, a shape's width, a color. Nothing is typed into it directly. It holds **values**, and the dock's **input method** below the line edits the one picked.

Every value has a type: **number**, **words**, **color**, **image**, **true or false**, **point** or **font**. An input space asks for one type or several (a fill takes a color or an image). It can be finished only when what it holds gives a type it asks for. Each type has one input method:

| Type | Input method |
| --- | --- |
| Number | the keypad |
| Words | a field the keyboard types into |
| Color | the color picker |
| Image | the picture list |
| True or false | in a function's slot: the function's own, the slot outlined (true and false are values); a field of its own: two keys |
| Point | the nine points |
| Font | the font list |

A **function** is a value too: put values into its slots and one new value comes out. It counts as the type it gives. Each function has an input method of its own, drawn the way that function reads best.

- **The line is made of pieces.** Each value, number or word is a piece, shown as a pill; clicking one picks it. A function is laid out: a cursive f with the mark of what it gives (f#, fT, f●) and its name, then its slots in a row. An empty slot says what it is ("최대", "이면"); clicking a slot goes into it, clicking the name picks the function. A function inside a function's slot is one pill.
  - A field that holds one value (a number holds one calculation) swaps it for the one picked.
  - A text's value holds pieces side by side, shown one after another.
  - Numbers join with + − × ÷ and ^.
- **Making values.** **Functions** lists the condition and the comparison list first. A function comes in alone, picked with its input method, its slots empty: a condition's test too (a comparison list goes in there like any value). While a value open in the text isn't whole yet (a slot it needs is empty), the preview shows its place empty; the text keeps what it had. Only settings that change nothing are set (digits: 0 decimals, no commas; tone: as it is), and a comparison list has its one empty row. Until every slot it needs is filled, the field keeps what it had, and Enter is refused with a shake, the empty slots outlined. A text needs no **Text** at its caret: typing makes words.
- **Wrapping a value.** With a game value, words or a function picked, picking a function puts the picked one into the function's first slot it fits, in its place: X-Accuracy picked, **Digits** makes digits of X-Accuracy; the function's other slots stay empty to fill. Functions with no slot for it are dimmed meanwhile.
- **Calculating with a function.** Under a function that gives a number, its input method has the keypad's ÷ × − + in a small row; one goes after the function and the keypad takes over. The keyboard's operators do the same.
- **The keypad** has a short row over its grid: **(** opens a group and goes into it (around the picked number, value or function, which stays picked inside), **)** closes it, **xʸ** raises to a power. A power comes before × and ÷, and powers go from the right: 2^3^2 is 2^9.
- **Inside a function.** Click any slot to go into it, on the line or in the function's input method. The function stays laid out on the line with that slot ringed, and its input method stays too, opened up: its own layout drawn low and in its order (a condition's question, fork and answers; a range's two bars round its value), parted under the row that holds the slot, and the slot's input method, laid out as on its own, in the room between. True or false, words, a key and the signs take only their own height. The slot is outlined there; a click on another slot of it goes straight there; the round key at its top goes back out to the function. Going in, across or back out, the function's slots move from where they stood into their new places, growing or shrinking on the way (a condition's answer tiles become its low cards), while the rest of the two layouts cross-fades (the old one clearing first); the slot's input method itself moves to its new room, growing or shrinking into another kind; the same goes for a function folding into a strip. With reduced motion the new layout is there at once.
  - A color, a gradient or a font has its tool over the whole place; a function picked inside a slot has its own input method whole. Then the function around stays on top of the input method folded into a strip of its slots with that slot lit; a click on another slot of the strip goes straight there, and its round key goes back out.
  - **Esc** steps one level back out, the function picked again.
  - **Enter** finishes the field, from however deep inside it.
- **Can't finish yet.** While an input space doesn't give its type, the element keeps what it had. Nothing is said in words:
  - **Enter** is refused with a shake.
  - The dock goes to the function that lacks something, and the slot in the way is outlined.
  - A value that can't go where it was put is refused the same way.
  - Values that can't go where the dock is now are not listed at all.
- **Keyboard.** Digits, the point, ( ) and + − × ÷ ^ go to the keypad. Backspace, the keyboard's or the keypad's, takes back one step: a digit, a letter, an operator or a value. On a comparison's sign, < > = type signs: > then = makes ≥, < then = makes ≤, and ! makes ≠.

### True or false and conditions

- **True or false** is **true**, **false**, or a **comparison list**, a function in **Functions**. On top, the list holds when **all** of its comparisons hold or when **any** one does. Under that, each row compares two values: what is compared, its sign in a round key, what it is compared with. A row can also be one true-or-false value alone. ＋ adds a row. To mix all and any, put a comparison list in a row.
- **Signs follow what is compared:**
  - numbers: < ≤ = ≠ ≥ >
  - words: = ≠ and **contains**, ignoring case and spaces at their ends
  - colors, images, true or false, points and fonts: = and ≠

  What a row compares with takes the type of what it compares. A new row compares by =.
- **A condition** is a function with three slots: on top **if** and beside it a bar with its true or false, under it the two answers side by side, **then** and **otherwise**.
  - Its answers are whatever the place takes.
  - An answer that is one color shows as that color, one number as that number, large.
  - A round mark on each way says which is which: ✓ leads to the answer for when it holds, ✕ to the other. Both ways always look the same, whatever the values are now; a folded strip marks its answers ✓ and ✕ too.
  - The otherwise also shows while what it tests has no data (before a level starts).
  - In a text's value the answers may stay empty, which shows nothing.
- **Earlier conditions.** A condition saved before functions (`if(left;sign;right;result;default)`) reads as a condition whose test is a list of that one comparison.
- Numbers the same to six decimals count as the same.

### Functions

| Function | Slots | Gives |
| --- | --- | --- |
| **Condition** (조건) | true or false, then, otherwise | what the place takes |
| **Comparisons** (비교 목록) | one or more comparisons; two keys turn all into any | true or false |
| **Map range** (범위 바꾸기) | a value, the range it moves through, the range it is brought to | a number, kept inside the new range |
| **Mix** (섞기) | an amount from 0 to 100, two or more colors evenly spaced | a color, mixed as eyes see colors (Oklab) |
| **By range** (범위에 따라) | a value, then an answer for each range with a bound between each two | what the place takes: the answer of the range the value has reached |
| **Digits** (자릿수) | a value, its decimals (0–4), how many whole digits it is padded to, commas or not; rounded, down or up | a number; written in a text with exactly those decimals, zeros in front and commas |
| **Shorten** (글자 자르기) | words, how many letters stay | words, with … after a cut |
| **Adjust color** (색 조절) | a color, a hue turn in degrees, saturation and brightness in percent | a color |
| **Remainder** (나머지) | a value, what it is divided by | a number, never negative for a positive divisor |
| **Write time** (시각 쓰기) | a time; its hours, minutes and seconds in three boxes | words: the time of day as HH:MM:SS |
| **Count** (개수) | a list, its items shown numbered | a number: how many items it holds |
| **Includes** (포함) | a list, its items shown with the ones that are the value lit; a value to look for | true or false (✓ or ✕): whether an item is that value, compared as a comparison compares |
| **Just changed** (방금 바뀜) | a value, a calculation or a comparison; a lamp lit only for a moment of change, over a strip of moments | true or false: true at the moment it changes. Offered only in a storage's conditions |
| **Pick storage** (다른 저장공간) | picked from a list like the order panel's: each element that keeps storages, its storages under it with what they hold now | what that storage holds |

- **Times.** A time is a number of seconds, so it goes into calculations and number places (the clock minus a time is how many seconds ago it was), and a number goes where a time does. A time typed by hand uses the time keypad: the number keys and a colon, "14:30:00", "1:27.5".
- **Their input methods:**
  - a range is two bars with knobs where the value stands
  - a mix is the gradient tool's color bar
  - by range shows its answers over a track with the bounds between
  - digits show their value on top and under it the number they write, place by place: a faint zero in front pads the number to it, a decimal keeps the number to it, the point writes it whole; then round, down or up, and the commas
  - shorten shows what it writes, what it drops faint
  - an adjusted color is the color, an arrow and what comes out, over three bars
  - a remainder shows a ring of the remainders it goes round
- **Decimals in a text.** Only digits choose them (and a value's own decimals saved by an earlier version). Any other result is written up to two decimals, trailing zeros dropped.
- **Missing data.** While a value a function needs has no data: a condition gives its otherwise, by range its first answer, and anything else nothing.

## Text

- Adding a text, double-clicking one, pressing Enter on a selected one or **Edit text** in the toolbar opens the editor. The game is hidden behind a black screen with a header (what is edited, Cancel, Done), and the text sits at the size the game draws it.
- **The text is its own content field.** Under each piece of the text, a thin bracket in its type's color and its type's mark: each run of letters that look the same is one **letters value** (T), each game value its own (# for a number), a function a cursive f before its type's mark (f#, fT). Nothing is drawn over the letters. The picked piece's bracket is the accent; the letters the caret types into light up as they grow. A piece across lines gets a bracket per line.
- **The caret belongs to letters.** Typing between two values starts new letters; a click on the edge two values side by side share puts the caret there. A selection stays inside one letters value (dragging, Shift + arrows, Shift + Home/End); select all takes the letters the caret is in. A click on letters picks their whole letters value, as a click on a value picks it; a click on the picked letters puts the caret there, and a quick one more takes a word. With letters selected, the dock's line names them.
- The upper row's right holds the fields in two groups. **The whole text** (or **The picked letters**, or **The picked value**, while one is selected): **Size**, **Text color**, **Opacity** and **Font**. **Element**: **Grow from**, **Move** and **Visible**. Selected letters styled on their own show as their own letters value while a field is open. See [Fonts](#fonts) and [Storage](#storage).
- Every field opens on the line, which names whose it is ("Whole text › Size", "“FPS” › Font"). Size and Opacity are typed in the input method's place; Text color opens the color picker there and Font the font list. A gradient's color bar and numbers open in the column above, under a back row naming them, with the picked color's square in the input method's place. The field again, Esc or a click elsewhere closes them.
- A color is a variable: the highlight color (only its opacity is yours), a custom color, or a condition giving colors. See [Colors](#colors).
- Sizes are what the game draws at 1080p.
- ⌘/Ctrl + Enter or Esc finishes and saves, as Done does; only Cancel leaves without saving. A text left empty is removed.
- Only texts that use a changed value are redrawn, so values that update every hit cost no more than before.

## Storage

A **storage** (저장공간) is a value an element keeps: it remembers what happened, which no game value does (the Pure Perfects in a row, the time a value last changed, the best combo).

- **Where.** Both editors have the storage panel left of the preview, as wide as the property column on the right. Its head says **Storage** (저장공간) with **+**, which lists what a storage can hold: number, text, true or false, color, time, key, list. Picking one adds a card and opens its first value in the dock. Each storage is one card:
  - **The head**: the type's mark, the name and what it holds now (as it runs while the editor is open). A press on the name makes it a field to type the new one in (Enter keeps it, Esc doesn't); a press on the mark lists the types to change to (the first value starts over from that type's, and a → that no longer fits is edged in red). Pointed at, the head shows **✕**, which takes the storage away.
  - **First** (처음): what it holds when a level starts or starts again: 0, no words, false, white, 00:00:00, a key still to press, or nothing for a list, until changed. A value or a function goes in too ("the clock").
  - **Conditions**, numbered in the order they run: **If** (만약), a true-or-false field, over **→**, the value the storage takes while it is true. Pointed at, a condition shows its ✕; its number carries it to another place. **+ Condition** (+ 조건) adds one.
- **How it runs.** At every moment (once a frame, and once after each hit and each key pressed or let go, so two hits in one frame are two moments) every condition is checked, storages and conditions top to bottom, each seeing what the ones before it did. While a condition holds, the storage takes its value. A level starting puts every storage back to its first value; that is no change.
- **Just changed.** A condition needs "the moment this happened" more than "while this is so": **Just changed** (방금 바뀜) is true only at the moment what it watches changes (a value, a calculation, a comparison). "Pure Perfects in a row": first 0; if just changed(Judgments) → if(last judgment = Pure Perfect, the storage + 1, 0).
- **Reading it.** An element's storages are listed in the values under **Storage**, like any value; another element's is picked with **Pick storage**. A text or shape using one redraws when it changes. Saved as `{@element|key}`.
- A condition with nothing in it is not kept when the editor closes. Cancel puts the element's storages back as they were.

## Colors

A text's color, a shape's fill and its border are color [variables](#variables). The dock's **Colors** category holds **Highlight color** and **Custom color**.

- **The dock opens the color.** Opening Text color, Fill or Border puts the picker (the hue standing left of the square, HEX under them; a gradient's color adds its opacity standing on the right) in the keypad's place, and the dock's line holds that color (Text color = ● #FFFFFF). Opacity is a number field of its own beside each color. A gradient's numbers still open in the dock when clicked.
- **The picker is the color's input method.** It edits the color piece picked in the dock. The color's list holds **Highlight color** (it follows the highlight color, and a note says so), **Custom color** (a color of its own, picked in the picker) and **Gradient**. A color value always goes to the open color, even while one of its numbers is typed. Colors can't go in a number, nor in a text: a press says why.
- **Conditions.** Put a **Condition** in the color and fill its slots: "X-Accuracy = 100 → ● Highlight color, otherwise ● #5AC8FA". While a condition is picked, the picker waits with a line saying to open its result or default; inside them it edits their color (‹ Color in the condition). A condition can go in a result or default for more steps. Its colors take the color's opacity, and they show over a gradient too.
- **In the game.** A color with a condition is checked only when a value it compares changes.

## Fonts

- **Default font.** **Default font** in the overlay editor's toolbar, beside the highlight color, picks the font every text uses. The first row is the built-in MapleStory font. Cancel puts the previous font back.
- **A text's own font.** **Font** in the text editor's column changes the selected characters, or the whole text when nothing is selected, like size and color. **Default font** makes them follow the overlay's default again. A pick shows on the text at once and the list stays open to try another; one undo takes back everything tried while it was open.
- **Where fonts come from.** The list has the fonts added to the mod, then the fonts installed on this PC. Installed fonts are read in the background the first time the list opens.
- **Adding a file.** **Add file** opens the system's file dialog for TTF, OTF and TTC files. The chosen files are copied into `Mods/Element/Fonts`, which updates keep, and the first one is applied. Files put in that folder by hand show up the next time the list opens; **Folder** opens it. Linux has no dialog, so the button opens the folder instead.
- **Search.** Typing part of a name narrows the list; Enter applies the first match.
- **Saved by name.** A font is saved by family and style, such as Pretendard Bold, so a layout finds the same font on another PC whether it is installed there or sits in the Fonts folder. A font this PC lacks is drawn in the default font, and the list says so with what to do.
- **Missing characters.** Characters a font lacks, such as Hangul in a Latin font, come from the built-in font. A font with no Latin letters, such as Arial Hebrew, takes them from the system's Latin font (Helvetica on macOS, Segoe UI on Windows) first, as other apps show it.
- Every font keeps the overlay's thin black outline; the shadow is the text's own (see [Shadow](#shadow)).

## Shape

Add Element → Shape asks for a square, triangle or circle, then opens the shape editor. The kind stays fixed afterwards.

The default layout has a **progress bar** made of three shapes, as JipperResourcePack draws it: a black bar centered along the top, a light gray track 2 px inside it, and a fill in the highlight color over the track whose width is current progress × 6.36, growing from its left. Select both to move them together. Deleting them keeps them deleted; Reset all brings them back. Layouts from earlier versions get the bar once.

- The shape sits in the middle at its in-game size, with **W** under it and **H** to its right. What shapes the box stays around it: W, H, the corners' roundings, and over it **Rotation**.
- **Rotation** is a number in degrees, clockwise, that takes values like any (a record that turns with the BPM). It turns what is drawn around the box's middle, fill and border together; where the element sits on the canvas stays as it is.
- Each corner of a square or triangle has an arc just outside it. Clicking the arc edits that corner's rounding and shows its value beside the arc.
- The column on the right holds the fields in three groups: **Fill** (the fill itself: a color, a gradient or a picture; opacity), **Border** (color, width, opacity) and **Element** (grow from). The colors open the picker in the keypad's place; the numbers are typed in the input dock and take values. Width, height and each corner's rounding are number fields around the shape.
- Squares whose corners were dragged in 1.1.0 keep that shape; corners can no longer be moved.
- Every number takes values. For example, width = current × 3 makes a progress bar.
- On the canvas a shape only moves, like a text. A new shape, like any new element, goes in front; the [order panel](#order-and-groups) puts it behind.
- ⌘/Ctrl + Z undoes inside the editor. Done is one undo step in the overlay editor. Cancelling a new shape removes it.

## Image

A shape's fill can be a picture: **Image** in the Colors section of the fill's values makes it one, and the picture list opens as its input method. A shape filled with a picture is called an image: the order panel and the toolbar name it by its picture's file name ("Star.png"), with Image under it and **Edit image** on the toolbar. Add Element has no row of its own for it: a picture goes in a shape's fill, the one way to make an image. Everything else a shape has still works: rounded corners (all four at half the side crop it round), a border, rotation and grow from, and a triangle or a circle can be filled with a picture as well.

- **The fill is paint.** The shape's **Fill** field holds a color, a gradient or a picture. Text colors and borders take colors only; an image isn't listed there.
- **The image's input method**, in the keypad's place, has two tabs.
  - **Image**: the folder's line, `Mods/Element/Images`, which opens the folder (files put there by hand show up the next time the list opens); an **Upload** tile, which opens the system's file dialog (PNG and JPEG), copies the files into that folder and picks the first; then the folder's pictures on a checkerboard (where they are see-through), each under its file name, the picked one ringed. Linux has no dialog, so the upload tile opens the folder. A picked picture the folder doesn't have leads the list, hollow, under its name.
  - **Style**: **Fit** is three named keys, each drawing the picked picture in the same wide frame as it **fits** (all of it shows), **fills** (it covers the box, what reaches past it cut off) or **stretches** (it takes the box's shape). Under them the image's style fields, rows like the column's, each showing what it holds:
    - **Flip across** and **Flip down** (true or false) mirror the picture; the shape and its border stay as they are.
    - **Keep the image's ratio** (true or false): set to true, the box takes the picture's ratio, its width staying, and H then follows W; typing H sets the W that gives it, and giving H a calculation of its own lets go.
    - **Tint** (a color): the picture is multiplied by it. White leaves it as it is; the highlight color turns a white silhouette into the highlight. No gradient. The fill's **Opacity** is the picture's.
    - Each is a field like any: a click opens it in the dock ("Image › Flip across"), with true and false keys or the color picker in the input method's place, and it takes values and conditions ("Combo ≥ 100 → true"). Enter or Esc comes back to the image's input method.
  - The tab stays as it was left while the editor is open.
- **Names are file names.** A picture is called by its file's name everywhere: on the line, in the field, under its tile and on the order panel.
- **Files.** Added files are copied into the Images folder, which updates keep. The same picture is kept once, whatever it is called; another picture of a name already there gets " (2)". Pictures larger than 8192 pixels on a side or 24 million pixels, or files over 32 MB, are turned away with a shake. Layouts name a picture by its file name.
- **The box stays as it is** when a picture goes in; with Fit (the default) the picture keeps its own shape inside it, and **keep the image's ratio** gives the box that shape.
- **Conditions give pictures.** Put a condition in the fill and give its answers pictures: "Combo ≥ 100 → Gold.png, otherwise Silver.png". An answer may also be a color. Every picture a layout can show is read when the layouts load, so a condition switching pictures during play only swaps one that is ready.
- **See-through parts stay see-through.** The colors of a picture's clear pixels are taken from the visible ones beside them before it is drawn, so its edges keep no dark or white fringe at any size. Key viewers behind an image leave out only the pixels the picture draws; its clear parts, and the box around a fitted picture, show the viewer.
- **Performance.** Pictures are decoded and readied away from the game's thread; the game only hands a ready picture to the GPU, one a frame. Pictures are drawn from at most 2048 pixels on their longer side.

## Gradients

A shape's fill and border and a text's color can be gradients, as in Figma: linear, radial, angular or diamond.

- **Gradient** in a color's list of values makes it a gradient; its tool (the color bar, the kinds and the numbers) opens in the column above the keypad. The first added color is a neighbor of the current one (a little further round the color wheel, a little brighter), so the gradient shows at once.
- The bar's squares are the colors. Drag one to move it; it sticks to 0, 25, 50, 75 and 100% and to the other colors (Alt lets go). The picked one shows its position above it, typed in the input dock like W and H, with a delete button beside it. Delete also removes it in the shape editor, and ←/→ move it 1% (10% with Shift). One color left is solid again.
- Four tiles drawn in the current colors pick the kind, beside flip and a quarter turn.
- Over the preview, circles are handles and squares are colors. The round start and end handles (and a width handle for radial, angular and diamond) only move the gradient. They stick to the box's edges, middle and center and line up with each other, with guides as in the layout editor; Alt lets go and Shift turns in 15° steps. Colors hang just off the line as squares pointing at where they sit; dragging one moves its color, and clicking the line adds one. The angle shows beside the line; 90° runs left to right, as in ElementNote.
- Positions, opacities and the angle take values, so a color can follow progress.
- A gradient is always of colors of its own. Made from the highlight color, it starts from that color as a custom one; picking the highlight color for a gradient makes it that one color again.
- A text's gradient spans the whole text's box, so a gradient on part of a text carries on across it. Colors are worked out at the corners of each character, which is exact for two-color linear gradients.
- Shapes read their gradient from a small texture built only when it changes, so the game's stock UI shader draws them on every platform. Earlier versions show a gradient's first color.

## Shadow

- **Shadow** (그림자) is a group in both editors' columns: color, opacity, offset (→ and ↓), thickness and blur. Each is a field like the others, so values, conditions and functions go in.
- **A text's shadow** belongs to the whole text and is drawn by the letters' distance field. Its numbers are percent of the letters' size, and it reaches about a tenth of that altogether; a fall of 10% → and ↓ is the dark half-see-through shadow texts always had, which is also what settings from earlier versions keep.
- **A shape's shadow** is drawn under its fill and border, in pixels as drawn like the border width. A new shape has none until its shadow has some opacity; a color picked for it starts at 50%. Shapes filled with an image draw no shadow, and their column hides the group.
- Texts with the same shadow share one material per font, so shadows cost nothing more while they are unchanged.

## Map time

- **Elapsed** and **total** read the song: its place in its clip. A level without a song shows its map time there instead.
- **Map time** and **map length** always read the level: from the first tile to the last, the way JipperResourcePack's map time reads it, so they differ from the song's time where the song has silence or the level ends before it.

## Move and Visible

- **Move** (이동) is one row of two number fields, **→** and **↓**, in 1080p pixels, added on top of where the element is placed. Dragging, the arrow keys and lining up still move only the place. Values and functions go in like anywhere else: a range over progress slides the element in.
- **Visible** (보이기) is a true-or-false field: while it is false the game doesn't draw the element, and the editor's canvas draws it faint so it can still be picked; its order card shows a struck-through eye. A condition works it out from values ("only while Miss is 0").

## Grow from

When a text or shape changes size (a value grows longer, a width follows progress), one point of it stays put and the rest grows away from it. **Grow from** is a field of the **point** type in either editor's column: it holds one of the nine points or **Auto**, or a condition that gives points ("past half the level, grow from the top right"). A point's input method is the nine points as keys with Auto under them, and the editor marks the point on the preview while the field is open. **Auto** uses the point nearest to where the element sits on screen: an element near the right edge grows to the left. The field is saved with the element when you press Done, and a point worked out from values follows them while the game runs, the element staying where it is.

## Key viewer

Added at once as a hand viewer. Its toolbar switches between hand and foot in the same place. It is available while ElementNote runs with **Inside ADOFAI** on (Settings → Where to show); otherwise Add Element says what to turn on.

Editor panels over a key viewer cut it out with their own rounded corners, so the viewer never covers the editor.

A key viewer takes its place in the [order](#order-and-groups) like other elements and can be in a group. It is drawn by ElementNote above the game, so an element in front of it cuts its own shape out of the viewer, in the game and in the editor: opaque elements look exactly in front, and where a see-through element covers it the game shows through instead of the viewer.

## Settings from earlier versions

- **Animate on change (settings version 12):** a value that grew when it changed keeps growing. Its element gets a storage, "… 바뀐 때", whose first value is 0:00 and which takes the clock whenever the value just changed; the value's size grows by about a third from that moment and settles back over half a second, exactly its old size once settled. One that grew only under a condition grows only while it holds. The built-in combo comes this way.
- **Before layers (settings version 11):** elements drew by kind, shapes behind other mods' elements, those behind texts, key viewers over everything. The first load puts the saved list in that order, so everything looks as before, and starts the progress bar and the combo as groups.

- **Before 1.1:** the fixed overlays are converted on the first load into texts with the same values, colors and places. A moved overlay keeps its anchor, offset and size. The combo becomes two texts, "Perfect" and the number, placed where the old combo was. Values that used to fade toward the highlight color (progress, accuracy, BPM) now use the highlight color directly. The labels in front of them ("Progress |", "Music Time |") keep following the game's language until the text is edited; editing turns them into plain words.
- **Color by value (up to 1.5.0):** a text color that followed a value becomes a color condition: from the highest stop ("the value ≥ this stop's number → its color"), each next stop in the default, down to the lowest stop's color. A color that changed smoothly between its stops now changes at each stop, and every stop takes the lowest stop's opacity.
- **1.1.0:** texts are rewritten once so they read the same. Progress, time and the judgment row become their parts, and values that lost their `%` get it back as text. The judgment row's Pure Perfect takes a fixed green instead of following the game's hit color.
