# 3. Overlay elements

Derive from `OverlayElement<TSettings>` and mark it with `[Element]`, and Element finds it and puts it in **Add Element → More**. There is nothing to call. Players add, move, align and delete it like Element's own elements.

```csharp
using System;
using ElementKit;
using ElementUI;
using static ElementKit.EditorParts;
using static ElementUI.UI;

[Serializable]
public sealed class StreakSettings
{
    public Paint Fill = Paint.HighlightColor();
    public float Width = 320;
    public string Font = "";
}

[Element("streak-bar", "연속 막대", "Streak bar")]
public sealed class StreakBar : OverlayElement<StreakSettings>
{
    protected override View Body(ElementContext<StreakSettings> e)
    {
        Polled<double> streak = e.Poll(() => MyValues.Streak);
        return VStack(spacing: 6,
            Text(() => double.IsNaN(streak.Value) ? (e.IsPreview ? "12" : "") : streak.Value.ToString())
                .Font(() => Font.Custom(e.Settings.Font, 25)),
            Capsule().Fill(() => e.Settings.Fill).Frame(width: () => e.Settings.Width, height: () => 12));
    }

    protected override View Editor(EditorViewModel<StreakSettings> vm) =>
        StandardEditor(
            ColorPicker(vm.L("색", "Color"), Bind(() => vm.Settings.Fill)),
            FontPicker(vm.L("폰트", "Font"), Bind(() => vm.Settings.Font)),
            Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 80, 960, step: 1));
}
```

An element can write three things.

| Method | What | Without it |
| --- | --- | --- |
| `Body` | What shows on the game screen | Must be written |
| `Toolbar` | The bar that shows when the element is selected ([step 4](4-toolbar.md)) | With an editing screen, Element shows `Bar(Grip(), EditButton())`. Without one, there is no bar either |
| `Editor` | The element's editing screen ([step 5](5-editing-screen.md)) | No editing screen. The Edit element button isn't drawn, and a double-click or Enter does nothing |

## `[Element]`

```csharp
[Element("streak-bar", "연속 막대", "Streak bar", Scales = true, ScreenSurface = false)]
```

- The **key** (`"streak-bar"`) is saved in layouts as `ModId/key`. Don't change it once it's public. Start with a lowercase letter and use lowercase letters, digits and `-`.
- Write the **name** in both Korean and English. It shows in the Add Element menu and the order panel.
- With **`Scales`** on, corner handles and +/− make the whole element bigger or smaller. With it off (the default), the size comes from settings, and the main toolbar's scale shows as disabled.
- Turn on **`ScreenSurface`** only for an element that draws in its own window or a native layer ([step 6](6-screen-surface.md)).
- `[Element]` records the ElementKit version your mod was built with on its own. If it's newer than Element's, Element doesn't offer the element ([step 1](1-setup.md#version)).
- Element makes elements with the constructor that takes no parameters: one per placed element, and one more for the editing screen's preview. Keep the constructor light.

## The settings class

`TSettings` is what players change. Element saves it per element with the layout, so moving, undo, profiles and several copies of the same element just work.

- It is a `[Serializable]` class that Unity's `JsonUtility` saves, with public fields: numbers, `bool`, `string`, `Color`, `Vector2`, `Paint`, `Anchor`, `Shortcut`, lists, nested `[Serializable]` classes.
- Field initializers are the defaults. A field added in a later version starts at its default in saved elements.
- Write an element with nothing to change as `OverlayElement<object>`.
- Undo and Cancel put the settings back as a new object. Don't hold on to the settings object; always read it through `e.Settings` or `vm.Settings`.

## What players see (`Body`)

`Body` is built once, and whenever what an expression reads changes, only that part is drawn again. The element's size is the size `Body` takes up. Element calls `Body` again when it draws the element anew (when it is placed, when its mod comes back, when the overlay font or the highlight color changes), so make the views inside `Body` and keep nothing between calls.

| To read | How |
| --- | --- |
| The element's settings | `e.Settings.Width`. Follows undo, Cancel and profile switches too |
| Whether it's in an editor | `e.IsPreview`. True in the layout editor and in the editing screen's preview. When there is nothing to show, draw a sample so players can place and style the element outside a level too |
| Language | `e.Korean`, `e.L("이름", "Name")` |
| Highlight color | `e.Highlight` |
| Your mod's state and values | Make `Polled<int> combo = e.Poll(() => MyMod.Combo);` inside `Body` and read `combo.Value`. Element reads it once a frame while the element shows, and draws again only when the answer changes. Read `[Value]` fields this way too |
| Objects of your own | Derive from ElementUI's `Observable`, and call `Changed()` on the main thread after changing one |

Make a `Poll`'s answer something cheap to compare, such as a number, a string or a version number. A new list returned every frame counts as a change every frame.

## Paint and text

- **`Paint`** is the color Element's elements use: the highlight color (it follows the color the player picked), a solid color or a gradient. Paint shapes with `Capsule().Fill(() => e.Settings.Fill)` and text with `.Foreground(() => e.Settings.Fill)` (`Painting`, from `using ElementKit;`). For one color inside an expression, use `Painting.Solid(paint)`.
- For text or outlines that draw a single color, use `EditorParts.ColorPicker("Name color", Bind(() => vm.Settings.NameColor), gradient: false)`. Players keep the highlight, custom color and opacity controls. For shape fills, the default picker also lets them create gradients.
- **Text edges** are available on a single `Text` with `.TextOutline(() => e.Settings.Edge, () => 5f)`. Use a `Paint` for `Edge` and a width from 0 to 5 percent of the glyph size. Zero restores the normal text.
- **Text** is drawn in the overlay font (the default font the player picked), at a default size of 25, the same as Element's texts. Use a font picked with `FontPicker` through `.Font(() => Font.Custom(e.Settings.Font, 25))`. An empty name is the default font.

## ElementUI only

Inside Element, only ElementUI views and the parts Element gives (`Painting`, `EditorParts`) are drawn. Element decides how they are drawn.

- `Configure` and native views of your own draw nothing, and the error (UI031) stops that element. If a kind of drawing you need is missing, it is something to add to ElementUI.
- An expression can't read a static that changes directly (UI002), and can't call a method that isn't `[ElementUI.Pure]` (UI007). Read your mod's state with `Poll` or values.
- You can write `Body`, `Toolbar` and `Editor` right in the element class. When they get long, you can move them into a static class.

## Failures

When your mod's code throws, only that element stops, and the rest of the overlay keeps running. An element built for a newer Element keeps its place and shows "Update Element to see this element." The log gets the element and what it was doing, once each ([Reference](reference.md#log-messages)). When your mod is missing or turned off, the element keeps its place, size and settings: it hides in the game, and shows in the editor as a box that names the mod it needs. Turn the mod back on and it comes back as it was.

Next: [4. Toolbar](4-toolbar.md)
