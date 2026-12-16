# 레퍼런스

## 공개 API

모든 공개 타입은 `ElementKit`에, 값은 `ElementKit.Values`에 있습니다. 폴더는 파일 정리용이고 네임스페이스는 늘지 않습니다.

```csharp
namespace ElementKit
{
    public static class Kit
    {
        public const int ApiVersion = 1;
        public static bool Attach(UnityModManager.ModEntry mod);     // 모드의 값을 붙입니다. Load 끝에서 return Kit.Attach(mod);
        public static void Detach(UnityModManager.ModEntry mod);
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ElementAttribute : Attribute
    {
        public ElementAttribute(string key, string koreanName, string englishName);
        public string Key { get; }
        public string KoreanName { get; }
        public string EnglishName { get; }
        public bool Scales { get; set; }           // 모서리 손잡이와 +/−로 요소 전체를 키움
        public bool ScreenSurface { get; set; }    // 자기 창이나 네이티브 레이어에 그리는 요소
    }

    public abstract class OverlayElement<TSettings> where TSettings : class, new()
    {
        protected abstract View Body(ElementContext<TSettings> element);
        protected virtual View Toolbar(EditorViewModel<TSettings> vm);   // 기본: 없음
        protected virtual View Editor(EditorViewModel<TSettings> vm);    // 기본: 없음 = 편집 화면 없음
    }

    public sealed class ElementContext<TSettings> : Observable
    {
        public TSettings Settings { get; }
        public bool IsPreview { get; }             // 배치 편집기나 편집 화면의 미리보기
        public bool Korean { get; }
        public Color Highlight { get; }
        public string L(string korean, string english);
        public Polled<T> Poll<T>(Func<T> read);    // Body 안에서 만듭니다
        public void Keep(float? scale = null);     // 코드에서 바꾼 설정(과 배율)을 남깁니다
        public Rect ScreenRect { get; }            // ScreenSurface만
        public bool Shown { get; }                 // ScreenSurface만
        public IReadOnlyList<Rect> Covers { get; } // ScreenSurface만
    }

    public sealed class Polled<T> : Observable
    {
        public T Value { get; }
    }

    public sealed class EditorViewModel<TSettings> : ViewModel
    {
        public TSettings Settings { get; }         // 툴바는 배치된 요소의, 편집 화면은 미리보기의 설정
        public bool Korean { get; }
        public string L(string korean, string english);
    }

    public static class EditorParts
    {
        // 툴바와 편집 화면
        public static View Bar(params View[] content);
        public static View Separator();
        public static View GrowFromButton();
        // 툴바
        public static View Grip();
        public static View EditButton();
        // 편집 화면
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
        public static Color Solid(Paint paint);    // [Pure]: 식 안에서 한 색으로
    }

    [Serializable] public sealed class Paint
    {
        public bool Highlight;                     // 플레이어의 하이라이트 색을 따라감, 불투명도만 자기 것
        public Color Color = Color.white;
        public PaintGradient Gradient;             // 색이 둘 이상이면 그라디언트
        public static Paint Solid(Color color);
        public static Paint HighlightColor(float opacity = 1);
        public bool IsGradient { get; }
        public Color ToColor(Color highlight);
        public Paint Clone();
    }

    [Serializable] public sealed class PaintGradient
    {
        public PaintKind Kind;                     // Linear, Radial, Angular, Diamond
        public List<PaintStop> Stops;              // 여덟 개까지
        public Vector2 Start, End, Across;         // 상자에 대한 비율, y는 아래로
        public PaintGradient Clone();
    }

    [Serializable] public sealed class PaintStop { public float Position; public Color Color; }

    public enum Anchor { TopLeft, Top, TopRight, Left, Center, Right, BottomLeft, Bottom, BottomRight }

    [Serializable] public struct Shortcut
    {
        public KeyCode Key;
        public KeyCode Modifier;                   // 하나까지, 없으면 None
        public Shortcut(KeyCode key, KeyCode modifier = KeyCode.None);
        public bool IsSet { get; }
        public bool Pressed { get; }               // 이 프레임에 눌렸고 정확히 그 조합키만 눌림
    }
}

namespace ElementKit.Values
{
    public sealed class ValueGroup
    {
        public ValueGroup(string koreanName, string englishName);
        public string ModId { get; }               // Kit.Attach 전에는 null
        public IReadOnlyList<Value> Values { get; }
        public NumberValue Number(string key, string koreanName, string englishName, double sample);
        public TimeValue Time(string key, string koreanName, string englishName, double sampleSeconds);
        public TextValue Text(string key, string koreanName, string englishName, string sample);
    }

    public abstract class Value : Observable
    {
        public ValueGroup Group { get; }
        public string Key { get; }
        public string FullKey { get; }             // 모드Id/키, Kit.Attach 전에는 null
        public bool HasValue { get; }
        public void Clear();
    }

    public sealed class NumberValue : Value { public void Set(double number); public double Number { get; } }
    public sealed class TimeValue : Value { public void Set(double seconds); public void Set(TimeSpan time); public double Seconds { get; } }
    public sealed class TextValue : Value { public void Set(string text); public string Text { get; } }
}
```

## 요소가 쓰는 것과 플레이어가 받는 것

| `Toolbar` | `Editor` | 요소의 툴바 | 요소 편집 |
| --- | --- | --- | --- |
| 없음 | 없음 | 없음 | 없음. 더블클릭, Enter도 아무 일 없음. 추가하면 바로 놓임 |
| 없음 | 있음 | Element가 `Bar(Grip(), EditButton())` | 있음. 추가하면 편집 화면이 바로 열림 |
| 있음 | 없음 | 모드의 툴바. `EditButton()`은 그려지지 않음 | 없음 |
| 있음 | 있음 | 모드의 툴바. `EditButton()`을 두세요 | 있음 |

요소 편집 버튼은 메인 툴바에는 없습니다. `Scales`가 꺼진 요소는 메인 툴바의 배율을 쓸 수 없게 보입니다.

## 부품을 쓸 수 있는 곳

| 부품 | 툴바 | 편집 화면 |
| --- | --- | --- |
| `Bar`, `Separator`, `GrowFromButton` | ○ | ○ |
| `Grip`, `EditButton` | ○ | |
| `StandardEditor`, `Header`, `Title`, `CancelButton`, `DoneButton`, `UndoButton`, `RedoButton`, `Preview`, `Inspector` | | ○ |
| `ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField` | | ○ (열 안에서는 열의 행, 밖에서는 팝오버) |

다른 곳에서 쓰면 `InvalidOperationException`이 나고, 요소가 멈추며 로그에 어디에 둘지 남습니다. `Toolbar`나 `Editor` 밖(예: `Body`)에서 부품을 부르면 같은 예외가 납니다.

## 저장 방식

- 설정은 `JsonUtility.ToJson`으로 요소마다 레이아웃에 저장됩니다(`Mods/Element/Settings.xml`, 프로필 파일). 불러올 때는 새 기본값 위에 `JsonUtility.FromJsonOverwrite`로 덮습니다.
- 레이아웃은 요소를 `모드Id/키`로 기억합니다. 모드가 없어도 자리, 크기, 기준점, 설정이 남습니다.
- 값은 저장되지 않습니다. 텍스트는 `모드Id/키`만 저장하고, 모드가 붙을 때 값을 다시 받습니다.

## 로그 메시지

ElementKit이 남기는 메시지는 `[ElementKit]`로, 요소가 멈춘 메시지는 모드 id로 시작합니다. 메시지는 영어로 남습니다.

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

ElementKit은 `Kit.ApiVersion` 1부터 셉니다. 그 전의 `Kit.ApiLevel`은 없어졌습니다. 그 무렵의 모드를 옮길 때 바뀐 점은 다음과 같습니다.

- **툴바**: Element가 더 이상 손잡이, 배경, 요소 편집 버튼을 붙이지 않습니다. 예전 모양은 `Bar(Grip(), …내 컨트롤…, Separator(), EditButton())`입니다.
- **편집 화면**: `Editor`가 돌려준 뷰가 화면 전체입니다. 예전처럼 속성 열에만 넣던 화면은 `StandardEditor(…예전 내용…)`로 감쌉니다.
- **편집 화면이 없는 요소**: `Editor`를 쓰지 않으면 편집 화면이 없습니다. 예전에는 미리보기와 기준점만 있는 빈 화면이 열렸습니다. 기준점은 툴바의 `GrowFromButton()`으로 옮깁니다.
- **요소 편집 버튼**: 크기가 설정으로 정해지는 요소도 메인 툴바가 아니라 요소의 툴바에 있습니다.
- **버전 확인**: 실행 중인 Element의 버전은 `ApiLevel` 대신 `ApiVersion`을 리플렉션으로 읽습니다([1단계](1-setup.md#버전)).
