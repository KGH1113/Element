# 6. Draw separately over the game screen

`Body` is enough for most elements. An element that draws in its own window or a native layer (a web view, a video) needs Element to tell it where the element is.

## `ScreenSurface`

```csharp
[Element("layer", "레이어", "Layer", ScreenSurface = true, Scales = true)]
```

Put a transparent view in `Body` to hold the place, and with `e.OnScreenChanged` move your layer each time its place changes.

```csharp
protected override View Body(ElementContext<object> e)
{
    e.OnScreenChanged(screen => MyLayer.Place(screen.Rect, screen.Shown, screen.Covers));
    return Rectangle().Fill(Color.clear).Frame(width: 320, height: 120);
}
```

| `ScreenPlace` | Meaning |
| --- | --- |
| `Rect` | The element's position and size, measured from the top left of the screen (pixels, scale included). It keeps up while the element is dragged or scaled in the editor |
| `Shown` | Whether to show your layer. False when the overlay or the element is turned off or the settings window opens; true in the layout editor. Always false in the editing screen's preview |
| `Covers` | The list of rectangles to leave empty for elements in front and editor panels. Same screen coordinates; empty while the element is hidden |

- It is called only when one of the three changes, on the main thread. It is also called once when the element is first placed, and once when it is finally hidden.
- For an element placed earlier, the first call comes when the game starts, before any play, with `Shown` false. A layer that takes time to load can get ready then, so it shows the moment a play starts.
- Hook it inside `Body`, like `Poll`. When a new `Body` is made, the old one goes away.
- You can also read the same values through `e.ScreenRect`, `e.Shown` and `e.Covers`.

## Keeping settings changed in code (`Keep`)

Players usually change settings on the toolbar or the editing screen. When your mod has to change them in code (for example, working out an older version's value again the new way), change the fields of `e.Settings`, then call `e.Keep()`.

```csharp
e.Poll(() =>
{
    if (e.Settings.LegacyScale > 0 && MyLayer.ContentKnown)
    {
        float scale = e.Settings.LegacyScale * MyLayer.DesktopUnit;
        e.Settings.LegacyScale = 0;
        e.Keep(scale);   // the scale too (1 = natural size)
    }
    return 0;
});
```

- It is saved with the layout as if the player had changed it, but it isn't an undo step.
- Element takes it after that frame's `Poll`s are done. While an editor shows the element, it waits until the editor closes.
- Call it on the main thread. In a preview it does nothing.

Next: [Reference](reference.md)
