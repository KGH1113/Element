# Reference

## Public API

Applied settings live in `ElementKit.Settings`, values in `ElementKit.Values` and the rest of the public API in `ElementKit`.

```csharp
namespace ElementKit
{
    public static class Kit
    {
        public const int ApiVersion = 4;
        public static CurrentElement Current { get; }
        public static IDisposable Watch<T>(Func<CurrentElement, T> part, Action<T, T> changed);
    }

    public sealed class CurrentElement
    {
        public CurrentProfile Profile { get; }
        public Settings.ElementSettings Settings { get; }
        public KeyLimiterState KeyLimiter { get; }
    }

    public sealed class CurrentProfile
    {
        public string Id { get; }
        public string Name { get; }
    }

    public readonly struct KeyLimiterState
    {
        public bool Active { get; }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ValueGroupAttribute : Attribute         // static class: one heading in the value list
    {
        public ValueGroupAttribute(string koreanName, string englishName, int builtWith = Kit.ApiVersion);
        public string KoreanName { get; }
        public string EnglishName { get; }
        public int BuiltWith { get; }              // recorded at build time
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ValueAttribute : Attribute              // static field: double, float, int, long, string, TimeSpan?
    {
        public ValueAttribute(string key, string koreanName, string englishName);
        public string Key { get; }
        public string KoreanName { get; }
        public string EnglishName { get; }
        public object Sample { get; set; }         // a number (seconds for a time) or text
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ElementAttribute : Attribute
    {
        public ElementAttribute(string key, string koreanName, string englishName, int builtWith = Kit.ApiVersion);
        public string Key { get; }
        public string KoreanName { get; }
        public string EnglishName { get; }
        public bool Scales { get; set; }           // corner handles and +/− scale the whole element
        public bool ScreenSurface { get; set; }    // draws in its own window or a native layer
        public int BuiltWith { get; }              // recorded at build time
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
        public void OnScreenChanged(Action<ScreenPlace> changed);   // ScreenSurface only, in Body
        public void Keep(float? scale = null);     // keeps settings (and the scale) changed in code
        public Rect ScreenRect { get; }            // ScreenSurface only
        public bool Shown { get; }                 // ScreenSurface only
        public IReadOnlyList<Rect> Covers { get; } // ScreenSurface only
    }

    public readonly struct ScreenPlace
    {
        public Rect Rect { get; }
        public bool Shown { get; }
        public IReadOnlyList<Rect> Covers { get; }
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
        public Polled<T> Poll<T>(Func<T> read);    // once a frame while the toolbar or editing screen shows
        public void Notice(string message, bool warning = false);   // toolbar: the status line; editing screen: the header
        public View Preview(Action<TSettings> adjust);              // editing screen only, up to eight
    }

    public static class EditorParts
    {
        // Toolbar and editing screen
        public static View Bar(params View[] content);
        public static View Separator();
        public static View GrowFromButton();
        public static View ColorPicker(string label, Binding<Color> color, bool opacity = true);
        public static View ColorPicker(string label, Binding<Paint> paint);
        public static View ColorPicker(string label, Binding<Paint> paint, bool gradient);
        public static View FontPicker(string label, Binding<string> font);
        public static View AnchorPicker(string label, Binding<Anchor> anchor);
        public static View ShortcutField(string label, Binding<Shortcut> shortcut);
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
    }

    public static class Painting
    {
        public static View Fill(this Shape shape, Expression<Func<Paint>> paint);
        public static View Foreground(this View view, Expression<Func<Paint>> paint);
        public static View TextOutline(this View view, Expression<Func<Paint>> color, Expression<Func<float>> width);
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
| `ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField` | Yes (a small button, a popover above the bar) | Yes (rows in a column, a popover beside it outside one) |
| `Grip`, `EditButton` | Yes | |
| `StandardEditor`, `Header`, `Title`, `CancelButton`, `DoneButton`, `UndoButton`, `RedoButton`, `Preview`, `Inspector`, `vm.Preview` | | Yes |
| `vm.Poll`, `vm.Notice` | Yes | Yes |

Used anywhere else, a part throws `InvalidOperationException`: the element stops, and the log says where the part goes. Calling a part outside `Toolbar` or `Editor` (in `Body`, for example) throws the same exception.

## Storage

- Settings are saved per element in the layout with `JsonUtility.ToJson` (`Mods/Element/Settings.xml`, profile files). Loading writes them over fresh defaults with `JsonUtility.FromJsonOverwrite`.
- Layouts remember elements as `ModId/key`. Without the mod, the place, size, Grow from and settings stay.
- Values aren't saved. Texts save only `ModId/key`, and read the value again when Element finds the mod's fields.

## Log messages

Messages from ElementKit start with `[ElementKit]`, and messages about a stopped element start with the mod id. Messages are written in English.

```text
[ElementKit] The mod id "my mod" can't name values. Start it with a letter and use letters, digits, '.', '_' and '-'; nothing was added.
[ElementKit] A value group needs a Korean and an English heading, such as [ValueGroup("내 모드", "My mod")]. Its values were skipped.
[ElementKit] The value key "Left Keys" can't be saved in texts. Start it with a lowercase letter and use lowercase letters, digits and dashes, such as "left-keys". The value was skipped.
[ElementKit] Two values use the key "streak". Give each value its own key; the second one was skipped.
[ElementKit] The value "streak" needs a short Korean and English name, such as "왼손 키" and "Left keys". The value was skipped.
[ElementKit] The value "streak" needs an example so the editor can show it before your mod has one: [Value(…, Sample = 12)]. The value was skipped.
[ElementKit] MyMod.MyValues.Ready is Boolean, which a value can't be. Use double, float, int or long for a number, string for words, or TimeSpan? for a length of time. The value was skipped.
[ElementKit] MyMod.Loose.Streak has [Value] but its class has no [ValueGroup("이름", "Name")], so players can't see it. Mark the class.
[ElementKit] MyMod.MyValues stopped while making its values (NullReferenceException: …). Its values were skipped; the rest of the mod still shows.
[ElementKit] MyMod.MyValues was built with ElementKit 2, and this Element has 1. Its values show once Element is updated.
[ElementKit] The element MyMod.StreakBar was built with ElementKit 2, and this Element has 1. It shows once Element is updated.
[ElementKit] MyMod.StreakBar is an OverlayElement without [Element("key", "이름", "Name")], so players can't add it. Mark it to offer it.
[ElementKit] The element MyMod.StreakBar has the key "Streak Bar", which layouts can't keep. Use lowercase letters, digits and dashes, starting with a letter, such as "hand-bars". It was left out.
[ElementKit] Two elements of MyMod use the key "bar". Give each its own key; MyMod.OtherBar was left out.
[ElementKit] The element MyMod.StreakBar needs a short Korean and English name, such as "진행 막대" and "Progress bars". It was left out.
[ElementKit] The element MyMod.StreakBar needs a constructor that takes nothing; Element makes one per placed element. It was left out.
[MyMod] Its "Streak bar" element stopped while opening its toolbar (InvalidOperationException: EditorParts.Preview() belongs on the editing screen: use it inside OverlayElement<T>.Editor, not in a toolbar.). Element paused it; the rest of the overlay keeps going.
[MyMod] Its "Streak bar" element stopped while laying out its editing screen in its editing screen (InvalidOperationException: EditorParts.EditButton() belongs in a toolbar: use it inside OverlayElement<T>.Toolbar, not on the editing screen.). Element paused it; the rest of the overlay keeps going.
[MyMod] Its "Streak bar" element stopped while reading its mod for its toolbar (NullReferenceException: …). Element paused it; the rest of the overlay keeps going.
```

## Reading and watching applied settings

Read `Kit.Current` (ApiVersion 2) for the settings in effect in the game. It is `null` before Element starts and after it stops. `Profile.Id` and `Profile.Name` identify the current profile. `Settings` includes the active profile and shared preferences such as General, highlight color, `Tweaks` (an alias for `Gameplay`), `Effects`, `OverlayLayouts`, `KeyViewers` and `AutomaticUpdates`. It omits inactive profiles.

A snapshot never changes, so you can keep it and its read-only lists. Element publishes a new one after applied changes: profile switches, settings and committed layouts. Uncommitted layout edits and cancelled changes stay private to the editor. Whatever did not change is the same object in the next snapshot.

`Kit.Watch` (ApiVersion 3) follows one part. It calls you at once with what the part is now, then each time it becomes something else, on the game thread, with the value before and after. When Element stops, `after` is the default and `Kit.Current` is `null`. Dispose what it returns when your mod stops.

```csharp
using System;
using ElementKit;

static IDisposable _priority, _profile;

static void Start()
{
    _priority = Kit.Watch(e => e.Settings.KeyViewerOnlyInput, (_, on) => PauseMyLimiter(on));
    _profile = Kit.Watch(e => e.Profile.Id, (before, after) => SwapMyData(before, after));
}

static void Stop()
{
    _priority.Dispose();
    _profile.Dispose();
}
```

Pick a section or a list to hear any change inside it, such as `e => e.Settings.Effects` or `e => e.Settings.OverlayLayouts`, or `e => e` for every change. A number, word or switch counts as changed when its value differs; a section or list when Element made a new one.

Use `KeyViewerOnlyInput` to decide when to pause another limiter. Element has priority whenever the option is on. If no keys resolve, the game uses its own settings and `KeyLimiter.Active` is false.

## ApiVersion 1

ElementKit counts from `Kit.ApiVersion` 1. The earlier `Kit.ApiLevel` is gone. When you move a mod from that time, these are the changes.

- **Values**: `Kit.Attach`, `ValueGroup`, `NumberValue`, `TimeValue`, `TextValue`, `Set` and `Clear` are gone. Assign to `[Value]` fields in a `[ValueGroup]` class. Delete the code that wrapped them so the mod turns on without Element (the NoInlining methods).
- **Toolbar**: Element no longer adds the grip, the background or the Edit element button. The old look is `Bar(Grip(), …your controls…, Separator(), EditButton())`. Pickers work in toolbars too.
- **Editing screen**: the view `Editor` returns is the whole screen. Wrap a screen that, as before, only filled the property column in `StandardEditor(…old content…)`.
- **Elements without an editing screen**: without `Editor`, there is no editing screen. Move Grow from to `GrowFromButton()` on the toolbar.
- **Edit element button**: elements whose size comes from settings also have it on the element's toolbar, not on the main toolbar.
- **Version check**: `[Element]` and `[ValueGroup]` record the version at build time, and Element checks it. Delete code where your mod read the running version by reflection.
- **ScreenSurface**: change code that compared `ScreenRect`, `Shown` and `Covers` itself in a `Poll` to `e.OnScreenChanged`.
