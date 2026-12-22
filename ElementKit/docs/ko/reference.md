# 레퍼런스

## 공개 API

현재 설정을 나타내는 타입은 `ElementKit.Settings`, 값 타입은 `ElementKit.Values`, 나머지는 `ElementKit`에 있습니다.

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
    public sealed class ValueGroupAttribute : Attribute         // static 클래스: 값 목록의 제목 하나
    {
        public ValueGroupAttribute(string koreanName, string englishName, int builtWith = Kit.ApiVersion);
        public string KoreanName { get; }
        public string EnglishName { get; }
        public int BuiltWith { get; }              // 빌드할 때 기록됨
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ValueAttribute : Attribute              // static 필드: double·float·int·long, string, TimeSpan?
    {
        public ValueAttribute(string key, string koreanName, string englishName);
        public string Key { get; }
        public string KoreanName { get; }
        public string EnglishName { get; }
        public object Sample { get; set; }         // 숫자(시간은 초) 또는 글자
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ElementAttribute : Attribute
    {
        public ElementAttribute(string key, string koreanName, string englishName, int builtWith = Kit.ApiVersion);
        public string Key { get; }
        public string KoreanName { get; }
        public string EnglishName { get; }
        public bool Scales { get; set; }           // 모서리 손잡이와 +/−로 요소 전체를 키움
        public bool ScreenSurface { get; set; }    // 자기 창이나 네이티브 레이어에 그리는 요소
        public int BuiltWith { get; }              // 빌드할 때 기록됨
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
        public void OnScreenChanged(Action<ScreenPlace> changed);   // ScreenSurface만, Body 안에서
        public void Keep(float? scale = null);     // 코드에서 바꾼 설정(과 배율)을 남깁니다
        public Rect ScreenRect { get; }            // ScreenSurface만
        public bool Shown { get; }                 // ScreenSurface만
        public IReadOnlyList<Rect> Covers { get; } // ScreenSurface만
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
        public TSettings Settings { get; }         // 툴바는 배치된 요소의, 편집 화면은 미리보기의 설정
        public bool Korean { get; }
        public string L(string korean, string english);
        public Polled<T> Poll<T>(Func<T> read);    // 툴바·편집 화면이 보이는 동안 한 프레임에 한 번
        public void Notice(string message, bool warning = false);   // 툴바: 상태 줄, 편집 화면: 머리말
        public View Preview(Action<TSettings> adjust);              // 편집 화면만, 여덟 개까지
    }

    public static class EditorParts
    {
        // 툴바와 편집 화면
        public static View Bar(params View[] content);
        public static View Separator();
        public static View GrowFromButton();
        public static View ColorPicker(string label, Binding<Color> color, bool opacity = true);
        public static View ColorPicker(string label, Binding<Paint> paint);
        public static View ColorPicker(string label, Binding<Paint> paint, bool gradient);
        public static View FontPicker(string label, Binding<string> font);
        public static View AnchorPicker(string label, Binding<Anchor> anchor);
        public static View ShortcutField(string label, Binding<Shortcut> shortcut);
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
    }

    public static class Painting
    {
        public static View Fill(this Shape shape, Expression<Func<Paint>> paint);
        public static View Foreground(this View view, Expression<Func<Paint>> paint);
        public static View TextOutline(this View view, Expression<Func<Paint>> color, Expression<Func<float>> width);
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
| `ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField` | ○ (작은 버튼, 바 위 팝오버) | ○ (열 안에서는 열의 행, 밖에서는 옆 팝오버) |
| `Grip`, `EditButton` | ○ | |
| `StandardEditor`, `Header`, `Title`, `CancelButton`, `DoneButton`, `UndoButton`, `RedoButton`, `Preview`, `Inspector`, `vm.Preview` | | ○ |
| `vm.Poll`, `vm.Notice` | ○ | ○ |

다른 곳에서 쓰면 `InvalidOperationException`이 나고, 요소가 멈추며 로그에 어디에 둘지 남습니다. `Toolbar`나 `Editor` 밖(예: `Body`)에서 부품을 부르면 같은 예외가 납니다.

## 저장 방식

- 설정은 `JsonUtility.ToJson`으로 요소마다 레이아웃에 저장됩니다(`Mods/Element/Settings.xml`, 프로필 파일). 불러올 때는 새 기본값 위에 `JsonUtility.FromJsonOverwrite`로 덮습니다.
- 레이아웃은 요소를 `모드Id/키`로 기억합니다. 모드가 없어도 자리, 크기, 기준점, 설정이 남습니다.
- 값은 저장되지 않습니다. 텍스트는 `모드Id/키`만 저장하고, Element가 모드의 필드를 찾으면 값을 다시 읽습니다.

## 로그 메시지

ElementKit이 남기는 메시지는 `[ElementKit]`로, 요소가 멈춘 메시지는 모드 id로 시작합니다. 메시지는 영어로 남습니다.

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

## 현재 설정 읽기와 구독

`Kit.Current`(ApiVersion 2)로 게임에 적용한 설정을 읽습니다. Element가 준비되기 전과 종료된 뒤에는 `null`입니다. `Profile.Id`와 `Profile.Name`은 현재 프로필을 가리킵니다. `Settings`에는 프로필과 공용 설정이 함께 들어갑니다. 일반, 하이라이트 색, `Tweaks`(`Gameplay`와 같은 값), `Effects`, `OverlayLayouts`, `KeyViewers`, `AutomaticUpdates` 등입니다. 선택하지 않은 프로필의 내용은 포함하지 않습니다.

한 번 읽은 값과 목록은 바뀌지 않으므로 그대로 들고 있어도 됩니다. 프로필 전환, 설정 변경, 오버레이 저장 뒤에 Element가 새 값을 내보냅니다. 편집 중인 오버레이와 취소한 변경은 내보내지 않습니다. 바뀌지 않은 부분은 다음 값에서도 같은 객체입니다.

`Kit.Watch`(ApiVersion 3)로 원하는 부분만 구독합니다. 구독하면 지금 값으로 바로 한 번 불리고, 그 뒤로는 그 부분이 바뀔 때마다 게임 스레드에서 이전 값과 새 값을 받습니다. Element가 종료될 때는 새 값이 기본값이고 `Kit.Current`는 `null`입니다. 모드가 꺼질 때 돌려받은 값을 `Dispose`하세요.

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

`e => e.Settings.Effects`, `e => e.Settings.OverlayLayouts`처럼 묶음이나 목록을 고르면 그 안의 무엇이 바뀌어도 불립니다. `e => e`는 모든 변경입니다. 숫자, 글자, 켜고 끄기는 값이 다를 때, 묶음과 목록은 Element가 새로 만들었을 때 바뀐 것으로 봅니다.

`KeyViewerOnlyInput`이 켜져 있으면 Element가 우선합니다. 사용할 키가 하나도 없으면 얼불춤 설정을 사용하므로 `KeyLimiter.Active`는 거짓입니다. 다른 리미터를 중지할 때는 첫 번째 값을 보세요.

## ApiVersion 1

ElementKit은 `Kit.ApiVersion` 1부터 셉니다. 그 전의 `Kit.ApiLevel`은 없어졌습니다. 그 무렵의 모드를 옮길 때 바뀐 점은 다음과 같습니다.

- **값**: `Kit.Attach`, `ValueGroup`, `NumberValue`, `TimeValue`, `TextValue`, `Set`, `Clear`가 없어졌습니다. `[ValueGroup]` 클래스의 `[Value]` 필드에 대입합니다. Element 없이 켜지게 감싸던 코드(NoInlining 메서드)는 지웁니다.
- **툴바**: Element가 더 이상 손잡이, 배경, 요소 편집 버튼을 붙이지 않습니다. 예전 모양은 `Bar(Grip(), …내 컨트롤…, Separator(), EditButton())`입니다. 선택기도 툴바에서 씁니다.
- **편집 화면**: `Editor`가 돌려준 뷰가 화면 전체입니다. 예전처럼 속성 열에만 넣던 화면은 `StandardEditor(…예전 내용…)`로 감쌉니다.
- **편집 화면이 없는 요소**: `Editor`를 쓰지 않으면 편집 화면이 없습니다. 기준점은 툴바의 `GrowFromButton()`으로 옮깁니다.
- **요소 편집 버튼**: 크기가 설정으로 정해지는 요소도 메인 툴바가 아니라 요소의 툴바에 있습니다.
- **버전 확인**: `[Element]`와 `[ValueGroup]`이 빌드할 때의 버전을 기록하고 Element가 확인합니다. 모드가 실행 중인 버전을 리플렉션으로 읽던 코드는 지웁니다.
- **ScreenSurface**: `Poll`에서 `ScreenRect`, `Shown`, `Covers`를 직접 비교하던 코드는 `e.OnScreenChanged`로 바꿉니다.
