# Reference

## Public API

Every public type is in `ElementKit`, and values are in `ElementKit.Values`. Folders only organize the files; they add no namespaces.

```csharp
namespace ElementKit
{
    public static class Kit
    {
        public const int ApiVersion = 1;
        public static bool Attach(UnityModManager.ModEntry mod);     // attaches your mod's values; at the end of Load: return Kit.Attach(mod);
        public static void Detach(UnityModManager.ModEntry mod);
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ElementAttribute : Attribute
    {
        public ElementAttribute(string key, string koreanName, string englishName);
        public string Key { get; }
        public string KoreanName { get; }
        public string EnglishName { get; }
        public bool Scales { get; set; }           // corner handles and +/− scale the whole element
        public bool ScreenSurface { get; set; }    // draws in its own window or a native layer
    }

    public abstract class OverlayElement<TSettings> where TSettings : class, new()
    {
        protected abstract View Body(ElementContext<TSettings> element);
        protected virtual View Toolbar(EditorViewModel<TSettings> vm);   // default: none
        protected virtual View Editor(EditorViewModel<TSettings> vm);    // default: none = no editing screen
    }

    public sealed class ElementContext<TSettings> : Observable
    {
        public TSettings Settings { get; }
        public bool IsPreview { get; }             // the layout editor or the editing screen's preview
        public bool Korean { get; }
        public Color Highlight { get; }
        public string L(string korean, string english);
        public Polled<T> Poll<T>(Func<T> read);    // make it in Body
        public void Keep(float? scale = null);     // keeps settings (and the scale) changed in code
        public Rect ScreenRect { get; }            // ScreenSurface only
        public bool Shown { get; }                 // ScreenSurface only
        public IReadOnlyList<Rect> Covers { get; } // ScreenSurface only
    }

    public sealed class Polled<T> : Observable
    {
        public T Value { get; }
    }

    public sealed class EditorViewModel<TSettings> : ViewModel
    {
        public TSettings Settings { get; }         // toolbar: the placed element's settings; editing screen: the preview's
        public bool Korean { get; }
        public string L(string korean, string english);
    }

    public static class EditorParts
    {
        // Toolbar and editing screen
        public static View Bar(params View[] content);
        public static View Separator();
        public static View GrowFromButton();
        // Toolbar
        public static View Grip();
        public static View EditButton();
        // Editing screen
        public static View StandardEditor(params View[] rows);
        public static View Header();
        public static View Title();
        public static View CancelButton();
        public static View DoneButton();
        public static View UndoButton();
        public static View RedoButton();
        public static View Preview();
        public static View Inspector(params View[] rows);
        public static View ColorPicker(string label, Binding<Color> color, bool opacity = true);
        public static View ColorPicker(string label, Binding<Paint> paint);
        public static View FontPicker(string label, Binding<string> font);
        public static View AnchorPicker(string label, Binding<Anchor> anchor);
        public static View ShortcutField(string label, Binding<Shortcut> shortcut);
    }

    public static class Painting
    {
        public static View Fill(this Shape shape, Expression<Func<Paint>> paint);
        public static View Foreground(this View view, Expression<Func<Paint>> paint);
        public static Color Solid(Paint paint);    // [Pure]: as one color, in an expression
    }

    [Serializable] public sealed class Paint
    {
        public bool Highlight;                     // follows the player's highlight color; only the opacity is its own
        public Color Color = Color.white;
        public PaintGradient Gradient;             // a gradient when it has two or more colors
        public static Paint Solid(Color color);
        public static Paint HighlightColor(float opacity = 1);
        public bool IsGradient { get; }
        public Color ToColor(Color highlight);
        public Paint Clone();
    }

    [Serializable] public sealed class PaintGradient
    {
        public PaintKind Kind;                     // Linear, Radial, Angular, Diamond
        public List<PaintStop> Stops;              // up to eight
        public Vector2 Start, End, Across;         // fractions of the box, y down
        public PaintGradient Clone();
    }

    [Serializable] public sealed class PaintStop { public float Position; public Color Color; }

    public enum Anchor { TopLeft, Top, TopRight, Left, Center, Right, BottomLeft, Bottom, BottomRight }

    [Serializable] public struct Shortcut
    {
        public KeyCode Key;
        public KeyCode Modifier;                   // at most one; None without one
        public Shortcut(KeyCode key, KeyCode modifier = KeyCode.None);
        public bool IsSet { get; }
        public bool Pressed { get; }               // went down this frame with exactly that modifier held
    }
}

namespace ElementKit.Values
{
    public sealed class ValueGroup
    {
        public ValueGroup(string koreanName, string englishName);
        public string ModId { get; }               // null before Kit.Attach
        public IReadOnlyList<Value> Values { get; }
        public NumberValue Number(string key, string koreanName, string englishName, double sample);
        public TimeValue Time(string key, string koreanName, string englishName, double sampleSeconds);
        public TextValue Text(string key, string koreanName, string englishName, string sample);
    }

    public abstract class Value : Observable
    {
        public ValueGroup Group { get; }
        public string Key { get; }
        public string FullKey { get; }             // ModId/key; null before Kit.Attach
        public bool HasValue { get; }
        public void Clear();
    }

    public sealed class NumberValue : Value { public void Set(double number); public double Number { get; } }
    public sealed class TimeValue : Value { public void Set(double seconds); public void Set(TimeSpan time); public double Seconds { get; } }
    public sealed class TextValue : Value { public void Set(string text); public string Text { get; } }
}
```

## What an element writes and what players get

| `Toolbar` | `Editor` | The element's toolbar | Edit element |
| --- | --- | --- | --- |
| No | No | None | None. Double-click and Enter do nothing either. Placed right away when added |
| No | Yes | Element's `Bar(Grip(), EditButton())` | Yes. The editing screen opens right away when added |
| Yes | No | Your mod's toolbar. `EditButton()` isn't drawn | None |
| Yes | Yes | Your mod's toolbar. Put `EditButton()` on it | Yes |

The Edit element button isn't on the main toolbar. For an element with `Scales` off, the main toolbar's scale shows as disabled.

## Where parts work

| Part | Toolbar | Editing screen |
| --- | --- | --- |
| `Bar`, `Separator`, `GrowFromButton` | Yes | Yes |
| `Grip`, `EditButton` | Yes | |
| `StandardEditor`, `Header`, `Title`, `CancelButton`, `DoneButton`, `UndoButton`, `RedoButton`, `Preview`, `Inspector` | | Yes |
| `ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField` | | Yes (rows in a column, a popover outside one) |

Used anywhere else, a part throws `InvalidOperationException`: the element stops, and the log says where the part goes. Calling a part outside `Toolbar` or `Editor` (in `Body`, for example) throws the same exception.

## Storage

- Settings are saved per element in the layout with `JsonUtility.ToJson` (`Mods/Element/Settings.xml`, profile files). Loading writes them over fresh defaults with `JsonUtility.FromJsonOverwrite`.
- Layouts remember elements as `ModId/key`. Without the mod, the place, size, Grow from and settings stay.
- Values aren't saved. Texts save only `ModId/key`, and get the value again when the mod attaches.

## Log messages

Messages from ElementKit start with `[ElementKit]`, and messages about a stopped element start with the mod id. Messages are written in English.

```text
[ElementKit] The mod id "my mod" can't name values. Start it with a letter and use letters, digits, '.', '_' and '-'; nothing was added.
[ElementKit] A value group needs a Korean and an English heading, such as new ValueGroup("내 모드", "My mod"). Its values were skipped.
[ElementKit] The value key "Left Keys" can't be saved in texts. Start it with a lowercase letter and use lowercase letters, digits and dashes, such as "left-keys". The value was skipped.
[ElementKit] Two values use the key "streak". Give each value its own key; the second one was skipped.
[ElementKit] The value "streak" needs a short Korean and English name, such as "왼손 키" and "Left keys". The value was skipped.
[ElementKit] The value "streak" needs an example so the editor can show it before your mod sets it. The value was skipped.
[ElementKit] MyMod.MyValues stopped while making its values (NullReferenceException: …). Its values were skipped; the rest of the mod still attached.
[ElementKit] MyMod.StreakBar is an OverlayElement without [Element("key", "이름", "Name")], so players can't add it. Mark it to offer it.
[ElementKit] The element MyMod.StreakBar has the key "Streak Bar", which layouts can't keep. Use lowercase letters, digits and dashes, starting with a letter, such as "hand-bars". It was left out.
[ElementKit] Two elements of MyMod use the key "bar". Give each its own key; MyMod.OtherBar was left out.
[ElementKit] The element MyMod.StreakBar needs a short Korean and English name, such as "진행 막대" and "Progress bars". It was left out.
[ElementKit] The element MyMod.StreakBar needs a constructor that takes nothing; Element makes one per placed element. It was left out.
[MyMod] Its "Streak bar" element stopped while opening its toolbar (InvalidOperationException: EditorParts.Preview() belongs on the editing screen: use it inside OverlayElement<T>.Editor, not in a toolbar.). Element paused it; the rest of the overlay keeps going.
[MyMod] Its "Streak bar" element stopped while laying out its editing screen in its editing screen (InvalidOperationException: EditorParts.EditButton() belongs in a toolbar: use it inside OverlayElement<T>.Toolbar, not on the editing screen.). Element paused it; the rest of the overlay keeps going.
```

## ApiVersion 1

ElementKit counts from `Kit.ApiVersion` 1. The earlier `Kit.ApiLevel` is gone. When you move a mod from that time, these are the changes.

- **Toolbar**: Element no longer adds the grip, the background or the Edit element button. The old look is `Bar(Grip(), …your controls…, Separator(), EditButton())`.
- **Editing screen**: the view `Editor` returns is the whole screen. Wrap a screen that, as before, only filled the property column in `StandardEditor(…old content…)`.
- **Elements without an editing screen**: without `Editor`, there is no editing screen. Before, an empty screen with only the preview and Grow from opened. Move Grow from to `GrowFromButton()` on the toolbar.
- **Edit element button**: elements whose size comes from settings also have it on the element's toolbar, not on the main toolbar.
- **Version check**: read the running Element's version from `ApiVersion` by reflection instead of `ApiLevel` ([step 1](1-setup.md#version)).
