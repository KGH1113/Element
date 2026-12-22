# 3. 오버레이 요소

`OverlayElement<TSettings>`를 상속하고 `[Element]`를 붙이면 Element가 찾아서 **요소 추가 → 기타**에 넣습니다. 부를 것은 없습니다. 플레이어는 Element의 요소처럼 추가하고, 옮기고, 맞추고, 지웁니다.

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

요소가 쓸 수 있는 것은 세 가지입니다.

| 메서드 | 무엇 | 없으면 |
| --- | --- | --- |
| `Body` | 게임 화면에 보이는 모습 | 반드시 씁니다 |
| `Toolbar` | 요소를 선택했을 때 뜨는 바 ([4단계](4-toolbar.md)) | 편집 화면이 있으면 Element가 `Bar(Grip(), EditButton())`를 띄웁니다. 없으면 바도 없습니다 |
| `Editor` | 요소 편집 화면 ([5단계](5-editing-screen.md)) | 편집 화면이 없습니다. 요소 편집 버튼이 그려지지 않고, 더블클릭과 Enter도 아무 일도 하지 않습니다 |

## `[Element]`

```csharp
[Element("streak-bar", "연속 막대", "Streak bar", Scales = true, ScreenSurface = false)]
```

- **키**(`"streak-bar"`)는 레이아웃에 `모드Id/키`로 저장됩니다. 공개한 뒤에는 바꾸지 마세요. 소문자로 시작하고 소문자, 숫자, `-`로 씁니다.
- **이름**은 한국어와 영어 둘 다 씁니다. 요소 추가 메뉴와 순서 패널에 보입니다.
- **`Scales`**를 켜면 모서리 손잡이와 +/−로 요소 전체를 키우거나 줄입니다. 끄면(기본) 크기는 설정으로 정하고, 메인 툴바의 배율은 쓸 수 없게 보입니다.
- **`ScreenSurface`**는 자기 창이나 네이티브 레이어에 그리는 요소만 켭니다([6단계](6-screen-surface.md)).
- `[Element]`는 모드를 빌드할 때의 ElementKit 버전을 스스로 기록합니다. Element보다 새 버전이면 그 요소는 내놓지 않습니다([1단계](1-setup.md#버전)).
- Element는 매개변수 없는 생성자로 요소를 만듭니다. 배치된 요소마다 하나, 편집 화면의 미리보기에 하나 더 만듭니다. 생성자는 가볍게 두세요.

## 설정 클래스

`TSettings`는 플레이어가 바꾸는 것입니다. Element가 요소마다 레이아웃과 함께 저장하므로 옮기기, 실행 취소, 프로필, 같은 요소 여러 개가 그대로 됩니다.

- Unity의 `JsonUtility`가 저장하는 `[Serializable]` 클래스이고, public 필드를 씁니다: 숫자, `bool`, `string`, `Color`, `Vector2`, `Paint`, `Anchor`, `Shortcut`, 리스트, 중첩 `[Serializable]` 클래스.
- 필드 초기값이 기본값입니다. 나중 버전에서 더한 필드는 저장된 요소에서 기본값으로 시작합니다.
- 바꿀 것이 없는 요소는 `OverlayElement<object>`로 씁니다.
- 실행 취소와 취소는 설정을 새 객체로 되돌립니다. 설정 객체를 붙잡아 두지 말고 늘 `e.Settings`, `vm.Settings`로 읽으세요.

## 보이는 모습(`Body`)

`Body`는 한 번 만들어지고, 식이 읽는 것이 바뀔 때마다 그 부분만 다시 그려집니다. 요소의 크기는 `Body`가 차지하는 크기입니다. Element는 요소를 새로 그릴 때(배치될 때, 모드가 돌아올 때, 오버레이 폰트나 하이라이트 색이 바뀔 때) `Body`를 다시 부르므로, 뷰는 `Body` 안에서 만들고 호출 사이에 아무것도 남기지 마세요.

| 읽는 것 | 쓰는 법 |
| --- | --- |
| 요소의 설정 | `e.Settings.Width`. 실행 취소, 취소, 프로필 전환에도 따라갑니다 |
| 편집기 안인지 | `e.IsPreview`. 배치 편집기나 편집 화면의 미리보기에서 true입니다. 보여 줄 것이 없을 때는 예시를 그려서 플레이어가 레벨 밖에서도 배치하고 꾸밀 수 있게 합니다 |
| 언어 | `e.Korean`, `e.L("이름", "Name")` |
| 하이라이트 색 | `e.Highlight` |
| 모드의 상태와 값 | `Polled<int> combo = e.Poll(() => MyMod.Combo);`를 `Body` 안에서 만들고 `combo.Value`를 읽습니다. 요소가 보이는 동안 한 프레임에 한 번 읽고, 답이 달라질 때만 다시 그립니다. `[Value]` 필드도 이렇게 읽습니다 |
| 직접 만든 객체 | ElementUI의 `Observable`을 상속하고, 바꾼 뒤 메인 스레드에서 `Changed()`를 부릅니다 |

`Poll`의 답은 싸게 비교되는 것으로 하세요. 숫자, 문자열, 버전 번호 같은 것입니다. 매 프레임 새 리스트를 돌려주면 매 프레임 바뀐 것으로 칩니다.

## 칠하기와 글자

- **`Paint`**는 Element의 요소가 쓰는 색입니다. 하이라이트 색(플레이어가 고른 색을 따라감), 단색, 그라디언트 중 하나입니다. 도형에는 `Capsule().Fill(() => e.Settings.Fill)`, 글자에는 `.Foreground(() => e.Settings.Fill)`로 칠합니다(`using ElementKit;`의 `Painting`). 식 안에서 한 색이 필요하면 `Painting.Solid(paint)`.
- 글자와 외곽선처럼 한 색만 그리는 곳에는 `EditorParts.ColorPicker("이름 색", Bind(() => vm.Settings.NameColor), gradient: false)`를 씁니다. 하이라이트 색과 직접 고른 색, 불투명도를 사용할 수 있습니다. 도형을 채울 때는 기본 선택기에서 그라데이션도 만들 수 있습니다.
- **글자 외곽선**은 하나의 `Text`에 `.TextOutline(() => e.Settings.Edge, () => 5f)`로 넣습니다. `Edge`는 `Paint`이고 두께는 글자 크기의 0~5%입니다. 0이면 기본 글자로 돌아갑니다.
- **글자**는 오버레이 폰트(플레이어가 고른 기본 폰트)로 그려지고, 기본 크기는 Element 텍스트와 같은 25입니다. `FontPicker`로 고른 폰트는 `.Font(() => Font.Custom(e.Settings.Font, 25))`로 씁니다. 빈 이름은 기본 폰트입니다.

## ElementUI만

Element 안에서 그려지는 것은 ElementUI 뷰와 Element가 주는 부품(`Painting`, `EditorParts`)뿐입니다. 어떻게 그릴지는 Element가 정합니다.

- `Configure`나 직접 만든 네이티브 뷰는 아무것도 그리지 않고, 오류(UI031)로 그 요소가 멈춥니다. 필요한 그리기가 없으면 ElementUI에 더할 일입니다.
- 식에서는 바뀌는 static을 바로 읽을 수 없고(UI002), `[ElementUI.Pure]`가 아닌 메서드를 부를 수 없습니다(UI007). 모드 상태는 `Poll`이나 값으로 읽습니다.
- `Body`, `Toolbar`, `Editor`는 요소 클래스 안에 바로 써도 됩니다. 길어지면 정적 클래스로 빼도 됩니다.

## 실패

모드 코드가 예외를 던지면 그 요소만 멈추고 나머지 오버레이는 그대로 돕니다. 더 새 Element에 맞춰 빌드된 요소는 자리를 그대로 가진 채 "Element를 업데이트하면 보여요"를 보여 줍니다. 로그에는 요소와 하던 일이 한 번씩 남습니다([레퍼런스](reference.md#로그-메시지)). 모드가 없거나 꺼지면 요소는 자리, 크기, 설정을 그대로 가진 채 게임에서는 숨고, 편집기에서는 필요한 모드를 적은 상자로 보입니다. 모드를 다시 켜면 그대로 돌아옵니다.

다음: [4. 툴바](4-toolbar.md)
