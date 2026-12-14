# ElementKit

다른 얼불춤 모드가 Element에 **값**과 **오버레이 요소**를 더하는 라이브러리입니다. 플레이어는 모드가 더한 값을 Element의 텍스트에 넣고, 모드가 그리는 요소를 Element의 요소처럼 배치하고 꾸밉니다.

ElementKit.dll은 Element가 가지고 있습니다(`Mods/Element/Runtime/versions/<버전>/`). 모드는 컴파일할 때만 참조하고 함께 배포하지 않습니다. 라이선스는 [MIT](LICENSE)입니다.

## 준비

```xml
<!-- MyMod.csproj: 컴파일 때만 참조합니다. 복사본이 모드 폴더에 들어가면 타입이 둘로 갈라집니다. -->
<Reference Include="ElementKit">
  <HintPath>(얼불춤 폴더)/Mods/Element/Runtime/versions/(Element 버전)/ElementKit.dll</HintPath>
  <Private>false</Private>
</Reference>
```

```json
// Info.json: Element가 있으면 그다음에 불러옵니다. Element가 없어도 모드는 켜집니다.
"LoadAfter": ["Element"]
```

오버레이 요소는 보이는 모습과 편집 화면을 모두 ElementUI로 쓰므로, 요소를 만들면 같은 폴더의 `ElementUI.Core.dll`도 같은 방법(`Private=false`)으로 참조합니다.

## 값 더하기

값은 `static readonly` 필드에 두고, `Load`에서 `Kit.Attach`를 한 번 부릅니다(Element 없이도 켜지게 하려면 [아래](#element-없이도-켜지게)처럼). 값이 바뀔 때마다 `Set`합니다. 같은 값이면 아무 일도 하지 않으므로 매 프레임 불러도 됩니다.

```csharp
using ElementKit;
using ElementKit.Values;

public static class MyValues
{
    public static readonly ValueGroup Group = new("내 모드", "My mod");   // 값들의 제목
    public static readonly NumberValue Streak = Group.Number("streak", "연속", "Streak", sample: 12);
    public static readonly TextValue Hand = Group.Text("hand", "지금 손", "Hand", sample: "왼손");
}

public static bool Load(UnityModManager.ModEntry mod)
{
    new Harmony(mod.Info.Id).PatchAll();
    return Kit.Attach(mod);
}

// 게임을 읽는 곳에서
MyValues.Streak.Set(streak);
```

키(`"streak"`)는 텍스트에 저장되므로 공개한 뒤에는 바꾸지 않습니다.

편집기의 값 목록에는 모드가 UMM에 보이는 이름으로 한 줄 들어가고, `ValueGroup`은 그 안에서 값들의 제목이 됩니다. 그룹을 여러 개 만들어도 목록의 줄은 하나입니다.

## 오버레이 요소와 편집 화면 더하기

`OverlayElement<TSettings>`를 상속하고 `[Element]`를 붙이면 Element가 찾아서 **Add Element → 기타**에 넣습니다. 부를 것은 없습니다. 설정 클래스는 Element가 레이아웃·프로필과 함께 저장합니다. 게임 화면에 보이는 모습은 `Body`, 편집 화면은 `Editor`이고 둘 다 ElementUI로 씁니다.

```csharp
using ElementKit;
using static ElementUI.UI;
using static ElementKit.EditorParts;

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
    protected override View Body(ElementContext<StreakSettings> e) =>
        VStack(spacing: 6,
            Text(() => e.IsPreview && !MyValues.Streak.HasValue ? "12" : MyValues.Streak.Number.ToString())
                .Font(() => Font.Custom(e.Settings.Font, 25)),
            Capsule().Fill(() => e.Settings.Fill).Frame(width: () => e.Settings.Width, height: () => 12));

    protected override View Editor(EditorViewModel<StreakSettings> vm) =>
        VStack(spacing: 12,
            ColorPicker(vm.L("색", "Color"), Bind(() => vm.Settings.Fill)),
            FontPicker(vm.L("폰트", "Font"), Bind(() => vm.Settings.Font)),
            Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 80, 960, step: 1));
}
```

편집 화면의 취소·완료, 실행 취소, 미리보기, 기준점은 Element가 맡습니다.

### 보이는 모습(`Body`)

`Body`는 한 번 만들어지고, 그 안의 식이 읽는 것이 바뀔 때마다 그 부분만 다시 그려집니다. 요소의 크기는 `Body`가 차지하는 크기입니다.

| 읽는 것 | 쓰는 법 |
| --- | --- |
| 요소의 설정 | `e.Settings.Width`. 실행 취소·취소·프로필 전환에도 따라갑니다 |
| 편집기 안인지, 언어, 하이라이트 색 | `e.IsPreview`(보여 줄 것이 없으면 예시를 그립니다), `e.Korean`, `e.L("이름", "Name")`, `e.Highlight` |
| 모드의 값 | `MyValues.Streak.Number`, `TextValue.Text`, `TimeValue.Seconds`, `HasValue`. 다른 스레드에서 `Set`해도 다음 프레임에 따라갑니다 |
| 모드의 평범한 상태 | `Polled<int> combo = e.Poll(() => MyMod.Combo);`를 `Body` 안에서 만들고 `combo.Value`를 읽습니다. 요소가 보이는 동안 한 프레임에 한 번 읽고, 값이 달라질 때만 다시 그립니다 |
| 직접 만든 객체 | ElementUI의 `Observable`을 상속하고 바꾼 뒤 `Changed()`를 부릅니다(메인 스레드) |

- **글자:** 오버레이 폰트(플레이어가 고른 기본 폰트)로 그려집니다. `FontPicker`로 고른 폰트는 `.Font(() => Font.Custom(e.Settings.Font, 25))`, 빈 이름은 기본 폰트입니다. 기본 크기는 Element 텍스트와 같은 25입니다.
- **칠하기:** `Paint`(하이라이트 색·단색·그라디언트)는 `Capsule().Fill(() => e.Settings.Fill)`, 글자에는 `.Foreground(() => e.Settings.Color)`. 식 안에서 한 색이 필요하면 `Painting.Solid(paint)`.
- **ElementUI만:** Element 안에서 그려지는 것은 ElementUI 뷰와 Element가 주는 부품뿐입니다. `Configure`나 직접 만든 네이티브 뷰는 아무것도 그리지 않고 오류(UI031)로 요소가 멈춥니다. 필요한 그리기가 없으면 ElementUI에 더할 일입니다.
- 식에서는 바뀌는 static을 바로 읽을 수 없고(UI002), `[ElementUI.Pure]`가 아닌 메서드를 부를 수 없습니다(UI007). 모드 상태는 `Poll`이나 값으로 읽습니다.

### 편집 화면

`Editor`에서 컨트롤을 `vm.Settings`의 필드에 `Bind`로 잇고, Element의 색·폰트·기준점·단축키 선택기는 `EditorParts`에서 가져옵니다. 화면은 Element 텍스트 편집기처럼 미리보기 오른쪽 속성 열에 놓이고, 컨트롤은 그 열의 행으로 그려집니다(`Card`는 제목 아래 행 묶음, 슬라이더는 짧은 막대가 있는 행, 옆에 다 들어가지 않는 `Picker`와 `MultiPicker`는 눌러서 목록을 여는 행). 길면 스크롤됩니다. `Tabs`, `Button`, `Text`, `Divider` 같은 ElementUI 뷰도 그대로 씁니다. `Editor`를 쓰지 않은 요소는 편집 화면에 미리보기와 기준점만 있습니다.

실행 취소는 설정을 새 객체로 되돌리므로, 설정은 늘 `vm.Settings`로 읽습니다. 버튼처럼 여러 설정을 한 번에 바꾸는 것도 한 번의 실행 취소입니다.

### 요소 툴바(`Toolbar`)

요소를 하나만 선택했을 때 자주 쓰는 설정을 바로 바꿀 수 있습니다. `Editor`처럼 `vm.Settings`에 잇습니다. 고르거나 누르면 바로 반영되고, 버튼 하나가 여러 설정을 바꿔도 한 번에 실행 취소됩니다.

```csharp
protected override View Toolbar(EditorViewModel<ViewerSettings> vm) =>
    HStack(8,
        Picker("", new[] { vm.L("손", "Hand"), vm.L("발", "Foot") }, Bind(() => vm.Settings.Limb)),
        Button(vm.L("초기화", "Reset"), () => vm.Settings.Limb = 0));
```

`Picker`는 선택지가 나란히 놓입니다. `EditorParts`는 편집 화면에서만 씁니다. `Toolbar`를 쓰지 않으면 요소 툴바가 뜨지 않습니다.

### 배율(`Scales`)

`[Element("hand", "손 키뷰어", "Hand viewer", Scales = true)]`로 두면 모서리 손잡이와 +/−로 요소 전체를 키우거나 줄입니다. 편집 화면의 미리보기에도 배율이 반영됩니다. 기본값은 `false`로, 크기는 편집 화면에서 정합니다.

### 게임 화면 위에 따로 그리기(`ScreenSurface`)

자기 창이나 네이티브 레이어에 그리는 요소는 `[Element("layer", "레이어", "Layer", ScreenSurface = true, Scales = true)]`로 두고, `Body`에는 자리를 잡을 투명한 뷰를 놓습니다. 메인 스레드에서 다음 세 값을 읽습니다. 바뀐 값만 식에 알려 줍니다.

| 값 | 뜻 |
| --- | --- |
| `e.ScreenRect` | 화면 왼쪽 위에서 잰 요소의 위치와 크기(픽셀). 편집기에서 끌거나 배율을 바꿔도 따라갑니다 |
| `e.Shown` | 레이어를 보여 줄지. 오버레이나 요소가 꺼지거나 설정 창이 열리면 꺼지고, 배치 편집기에서는 켜집니다 |
| `e.Covers` | 앞에 놓인 요소와 편집기 패널을 위해 비워 둘 사각형 목록. 같은 화면 좌표이고, 내용이 같으면 같은 목록입니다 |

`Poll`에서 바뀔 때만 내 레이어에 알려 주는 예입니다. 마지막으로 가려질 때도 한 번 읽습니다.

```csharp
protected override View Body(ElementContext<object> e)
{
    Rect last = default;
    bool shown = false;
    IReadOnlyList<Rect> covers = e.Covers;
    e.Poll(() =>
    {
        if (shown != e.Shown || !last.Equals(e.ScreenRect) || covers != e.Covers)
        {
            shown = e.Shown;
            last = e.ScreenRect;
            covers = e.Covers;
            MyLayer.Place(last, shown, covers);
        }
        return shown;
    });
    return Rectangle().Fill(Color.clear).Frame(width: 320, height: 120);
}
```

### 코드에서 바꾼 설정과 배율 남기기(`Keep`)

설정은 보통 편집 화면에서 플레이어가 바꿉니다. 모드가 코드에서 바꿔야 할 때(예: 예전 버전의 값을 새 방식으로 다시 계산)는 `e.Settings`의 필드를 바꾼 뒤 `e.Keep()`을 부릅니다. `e.Keep(scale: 1.4f)`처럼 배율을 주면 요소의 배율(1 = 원래 크기)도 바꿉니다. 플레이어가 바꾼 것처럼 레이아웃과 함께 저장되지만 실행 취소 단계는 아닙니다. Element는 그 프레임의 `Poll`이 끝난 뒤 반영하고, 편집기가 요소를 보여 주는 동안에는 편집기가 닫힐 때까지 기다립니다. 메인 스레드에서 부르고, 미리보기에서는 아무 일도 하지 않습니다. `Kit.ApiLevel` 4부터 있습니다.

```csharp
e.Poll(() =>
{
    if (e.Settings.LegacyScale > 0 && MyLayer.ContentKnown)
    {
        float scale = e.Settings.LegacyScale * MyLayer.DesktopUnit;
        e.Settings.LegacyScale = 0;
        e.Keep(scale);
    }
    return 0;
});
```

## Element 없이도 켜지게

- 요소 클래스는 Element만 만듭니다. 모드의 나머지 코드가 요소 클래스를 건드리지 않으면 Element가 없어도 그대로 켜집니다. 요소가 모드 상태를 읽어 가게 하세요(`e.Poll`).
- 값(`Kit.Attach`, `Set`)은 ElementKit을 직접 부릅니다. ElementKit 타입을 쓰는 메서드는 Element가 없으면 실행되기 전에 실패하므로, 이런 호출은 따로 메서드에 두고 Element가 있을 때만 부릅니다.

```csharp
private static bool _element;

public static bool Load(UnityModManager.ModEntry mod)
{
    try
    {
        AttachToElement(mod);
        _element = true;
    }
    catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException)
    {
        mod.Logger.Log("Element가 없어서 값을 보여 줄 곳이 없습니다.");
    }
    return true;
}

[MethodImpl(MethodImplOptions.NoInlining)]
private static void AttachToElement(UnityModManager.ModEntry mod) => Kit.Attach(mod);

// Set도 같은 방법으로: if (_element) SetStreak(streak);
[MethodImpl(MethodImplOptions.NoInlining)]
private static void SetStreak(int streak) => MyValues.Streak.Set(streak);
```

## 폴더

폴더는 파일 정리용이고 네임스페이스는 늘지 않습니다. 모든 공개 타입은 `ElementKit`, 값은 `ElementKit.Values`에 있습니다.

| 폴더 | 들어 있는 것 |
| --- | --- |
| `Kit.cs` | `Kit.Attach`, `Kit.ApiLevel` |
| `Values/` | `ValueGroup`, `NumberValue`, `TimeValue`, `TextValue` |
| `Elements/` | `OverlayElement`, `ElementContext`, `Polled`, `ElementAttribute`, `Anchor` |
| `Editing/` | `EditorViewModel`, `EditorParts` |
| `Painting/` | `Paint`과 그라디언트, `Painting`(`Fill`, `Foreground`, `Solid`) |
| `Input/` | `Shortcut` |
| `Hosting/` | Element만 쓰는 내부 코드 |

`ElementContext`, `EditorViewModel`, `EditorParts`, `Painting`의 부품은 Element가 구현해서 건네줍니다. 모드는 쓰기만 하고 상속할 수 없습니다.
