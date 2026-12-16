# 5. Editing screen

When a player presses the Edit element button or double-clicks the element, its editing screen opens. The whole screen is your mod's. The view `Editor` returns fills the screen over a dark backdrop, and Element's parts are drawn where your mod put them. However it is laid out, Element keeps how editing works.

## Element's own layout

`StandardEditor` is the same screen as Element's text and shape editors: the header along the top (what is edited, Cancel, Done), Grow from over the preview, and the property column on the right, which holds what you pass.

```csharp
protected override View Editor(EditorViewModel<StreakSettings> vm) =>
    StandardEditor(
        ColorPicker(vm.L("색", "Color"), Bind(() => vm.Settings.Fill)),
        FontPicker(vm.L("폰트", "Font"), Bind(() => vm.Settings.Font)),
        Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 80, 960, step: 1));
```

## Your own layout

Put the parts wherever you want. The view your mod returns gets the size of the whole screen and is centered when it is smaller. The size is in units scaled to the window, usually at least 1120 wide and 760 tall. Your mod sets the margins too.

```csharp
protected override View Editor(EditorViewModel<StreakSettings> vm) =>
    VStack(spacing: 16,
        HStack(spacing: 12, Title(), Spacer(), UndoButton(), RedoButton(), CancelButton(), DoneButton()),
        HStack(spacing: 24,
            Preview(),                                  // takes all the room left
            VStack(spacing: 12,
                    ColorPicker(vm.L("색", "Color"), Bind(() => vm.Settings.Fill)),
                    Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 80, 960, step: 1),
                    GrowFromButton())
                .Frame(width: 320)))
    .Padding(new Insets(24, 32, 32, 32));
```

## Editing screen parts

| Part | What |
| --- | --- |
| `StandardEditor(...)` | A whole screen in Element's own layout. What you pass goes in the property column |
| `Header()` | One row with what is edited, notices, Cancel and Done. It takes all the width it gets |
| `Title()` | What is edited: "Edit Streak bar" |
| `CancelButton()` | Leaves without saving. If anything changed, it asks first |
| `DoneButton()` | Saves and leaves |
| `UndoButton()`, `RedoButton()` | Undo and Redo. They show as disabled when there is nothing to undo or redo |
| `Preview()` | The element as players will see it. One per screen |
| `Inspector(...)` | Element's property column and what's in it |
| `GrowFromButton()` | Grow from. Pressing it opens the nine points below it, and the picked point is saved on Done |
| `Bar(...)`, `Separator()` | The look of Element's bar, the vertical line |
| `ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField` | Element's pickers |
| `vm.Preview(s => …)` | A preview drawn with a changed copy of the settings. You can have several (up to eight) |

`Grip()` and `EditButton()` are toolbar parts, so they can't be used on the editing screen.

## Preview

- A second instance of the element draws `Body`. It follows each change to the settings, and `e.IsPreview` is true.
- It draws at its in-game size (scale included), and shrinks to fit when that is bigger than the room it gets. It sits in the middle of that room.
- It takes all the room it gets. Give it a size with `.Frame(...)`, or put it in the room a stack has left.
- When a tool wider than the property column (gradients, the font list) spreads over the preview, the preview slides aside, out of the tool's way.
- While Grow from's nine points are open, the preview marks the point.

## Previews with other settings

`vm.Preview(adjust)` draws a copy of the current settings changed by `adjust`. Use it to let players pick a preset by how it looks.

```csharp
HStack(spacing: 8,
    Button(vm.Preview(s => { s.Style = 0; s.Rounded = true; }).Frame(width: 160, height: 80),
           () => { vm.Settings.Style = 0; vm.Settings.Rounded = true; }),
    Button(vm.Preview(s => { s.Style = 1; s.Rounded = false; }).Frame(width: 160, height: 80),
           () => { vm.Settings.Style = 1; vm.Settings.Rounded = false; }))
```

- They follow each change. Change the size or color and every preview changes with it; only what `adjust` sets differs.
- Each shrinks to fit the room it gets and is drawn in the middle. Give it a size with `.Frame(...)`.
- Each makes one more instance of the element. Up to eight per screen.

## Your mod's state and notices

- `vm.Poll(...)` follows your mod's state on the editing screen too. Element reads it once a frame while the screen shows.
- `vm.Notice(message)` shows in the header for a few seconds, and at the top center of the screen when the screen has no `Header()`.

## Property column

Controls you put in `Inspector(...)` are drawn as rows, like the property column of Element's text editor.

- A `Card` becomes a heading over a group of rows; a toggle, slider or stepper becomes one row; a `Picker` or `MultiPicker` whose options don't fit side by side becomes a row that opens a list when pressed. `Tabs`, `Button`, `Text`, `TextField` and `Divider` work as they are too.
- Pickers and lists open in the column in place of the rows; the Back row at the top or Esc goes back.
- When the rows are taller than the column, it scrolls. The column is as wide as Element's column and takes all the height it gets.
- You can have several columns. A picker opens in the column it is in.

## Pickers outside the column

`ColorPicker`, `FontPicker`, `AnchorPicker` and `ShortcutField` can go anywhere. In a column they become its rows; outside one they are drawn as the same rows, and pressing one opens its tool in a popover right beside it. A click outside or Esc closes it. They work in toolbars too ([step 4](4-toolbar.md)).

ElementUI controls outside the column are drawn in the default look of Element's editors.

## What Element keeps

Whatever the layout, the editing screen works like this.

- A dark backdrop fades in, and the game shows faintly behind it.
- **Esc** first closes what is open (a popover, a list, a tool in the column, the nine points), and with nothing open it acts as Done. **⌘/Ctrl+Enter** acts as Done too. Players can always leave, even without a Cancel button.
- **⌘/Ctrl+Z** undoes, and **⌘/Ctrl+Shift+Z** or **⌘/Ctrl+Y** redoes. One change to a control is one step, and so are one slider drag and a run of typing in one field. A button that changes several settings is still one step.
- Changes show on the preview at once and are saved on Done. If anything changed, Cancel first asks whether to throw it away.
- Cancel on an element just added takes it away as if it was never added.
- While typing in a field, keys belong to the field, and Esc only ends the typing.
- Without `Header()` on the screen, notices show briefly at the top center of the screen.

## Failures

- When `Editor` throws or stops while drawing the screen, Element shows `StandardEditor()` with an empty property column instead of your mod's screen, and says in the header what stopped. Players can still finish with Done or Cancel.
- When the preview or saving the settings stops, only that stops, and the screen goes on. Each is logged once.

## Elements without an editing screen

Without `Editor`, there is no editing screen. `EditButton()` on the toolbar draws nothing, and a double-click or Enter does nothing. Picked from the Add Element menu, the element is placed right away, without the editing screen. Grow from is changed with `GrowFromButton()` on the toolbar.

Next: [6. Draw separately over the game screen](6-screen-surface.md)
