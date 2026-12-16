# 4. Toolbar

When a player selects just one element in the layout editor, that element's toolbar shows above the main toolbar. Your mod decides what goes on the toolbar and how. Element draws only the view your mod returns. The bar's look, the grip, the Edit element button and Grow from come as parts that you put wherever you want.

```csharp
using static ElementKit.EditorParts;
using static ElementUI.UI;

protected override View Toolbar(EditorViewModel<ViewerSettings> vm) =>
    Bar(
        Grip(),
        Picker("", new[] { vm.L("손", "Hand"), vm.L("발", "Foot") }, Bind(() => vm.Settings.Limb)),
        Button(vm.L("키뷰어 편집", "Edit key viewer"), OpenInApp),
        Separator(),
        GrowFromButton());
```

## Toolbar parts

| Part | What |
| --- | --- |
| `Bar(...)` | The background, rounded corners and padding of Element's toolbar. What's inside sits in one row, 8 apart. Without it, the controls float on the canvas as they are |
| `Grip()` | Six dots to grab and drag the bar by. The bar drags from anywhere that isn't a control; the grip shows that |
| `Separator()` | A short vertical line between groups of controls |
| `EditButton()` | Element's Edit element button. It opens `Editor`, and a double-click and Enter do the same. On an element without an editing screen it draws nothing and takes no room |
| `GrowFromButton()` | Grow from. It shows the name of the point that stays put when the element changes size, and pressing it opens the nine points above the bar |

Put `EditButton()` on the toolbar of an element with an editing screen. The Edit element button isn't on the main toolbar, only on the element's toolbar. An element that doesn't write `Toolbar` gets `Bar(Grip(), EditButton())` when it has an editing screen, and no bar when it doesn't.

## Controls

Use ElementUI controls as they are. Connect them to `vm.Settings` with `Bind`.

- A pick or a press shows on the placed element at once and is one layout undo step. A button that changes several settings is still one step. A slider is one step when the drag ends.
- Controls in the toolbar follow the look of Element's toolbar. A `Picker` puts its options side by side, 40 high. For another look, give `.ControlStyle(...)` further in; the inner one wins.
- `.Hint("...")` shows in the editor's status line while the pointer is over the control. For text that changes, use `.Hint(() => ...)`.
- The color, font, nine-point and shortcut pickers (`ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField`) and the editing screen's parts can't be used in a toolbar. If you use them, the element stops with a message that says where they go.

## What Element handles

- Where the bar stands: at first it sits centered above the main toolbar, and when a player drags it somewhere it stays there. It steps out of the way of open panels.
- The bar closes or hides when another element is picked, when the editing screen opens, and while something is dragged.
- Grow from's nine points open above the bar, and picking one is one layout undo step. Esc or a click outside closes them.

Next: [5. Editing screen](5-editing-screen.md)
