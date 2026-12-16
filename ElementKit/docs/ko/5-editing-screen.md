# 5. 편집 화면

플레이어가 요소 편집 버튼을 누르거나 요소를 더블클릭하면 요소 편집 화면이 열립니다. 이 화면 전체가 모드의 것입니다. `Editor`가 돌려준 뷰가 어두운 배경 위 화면을 채우고, Element의 부품은 모드가 놓은 자리에 그려집니다. 배치가 어떻든 편집하는 방법은 Element가 지킵니다.

## Element의 배치 그대로

`StandardEditor`는 Element의 텍스트·도형 편집기와 같은 화면입니다. 위에 머리말(무엇을 편집하는지, 취소, 완료), 미리보기 위에 기준점, 오른쪽에 속성 열이 놓이고, 넘긴 것들이 그 속성 열에 들어갑니다.

```csharp
protected override View Editor(EditorViewModel<StreakSettings> vm) =>
    StandardEditor(
        ColorPicker(vm.L("색", "Color"), Bind(() => vm.Settings.Fill)),
        FontPicker(vm.L("폰트", "Font"), Bind(() => vm.Settings.Font)),
        Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 80, 960, step: 1));
```

## 직접 배치하기

부품을 원하는 자리에 놓으면 됩니다. 모드가 돌려준 뷰가 화면 전체 크기를 받고, 그보다 작으면 가운데에 놓입니다. 크기는 창에 맞춘 단위로 보통 가로 1120, 세로 760 이상입니다. 여백도 모드가 정합니다.

```csharp
protected override View Editor(EditorViewModel<StreakSettings> vm) =>
    VStack(spacing: 16,
        HStack(spacing: 12, Title(), Spacer(), UndoButton(), RedoButton(), CancelButton(), DoneButton()),
        HStack(spacing: 24,
            Preview(),                                  // 남는 자리를 모두 씁니다
            VStack(spacing: 12,
                    ColorPicker(vm.L("색", "Color"), Bind(() => vm.Settings.Fill)),
                    Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 80, 960, step: 1),
                    GrowFromButton())
                .Frame(width: 320)))
    .Padding(new Insets(24, 32, 32, 32));
```

## 편집 화면의 부품

| 부품 | 무엇 |
| --- | --- |
| `StandardEditor(...)` | Element의 배치 그대로인 화면 한 장. 넘긴 것들은 속성 열에 들어갑니다 |
| `Header()` | 무엇을 편집하는지, 알림, 취소, 완료가 있는 한 줄. 받은 너비를 다 씁니다 |
| `Title()` | 무엇을 편집하는지: "연속 막대 편집" |
| `CancelButton()` | 저장하지 않고 나갑니다. 바뀐 것이 있으면 먼저 묻습니다 |
| `DoneButton()` | 저장하고 나갑니다 |
| `UndoButton()`, `RedoButton()` | 되돌리기, 다시 하기. 할 것이 없으면 누를 수 없게 보입니다 |
| `Preview()` | 플레이어가 보게 될 요소. 화면에 하나만 둡니다 |
| `Inspector(...)` | Element의 속성 열과 그 안의 것들 |
| `GrowFromButton()` | 기준점. 누르면 아래에 아홉 점이 열리고, 고른 점은 완료할 때 저장됩니다 |
| `Bar(...)`, `Separator()` | Element 바의 모양, 세로줄 |
| `ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField` | Element의 선택기 |
| `vm.Preview(s => …)` | 설정을 바꾼 복사본으로 그린 미리보기. 여러 개 둘 수 있습니다(여덟 개까지) |

`Grip()`과 `EditButton()`은 툴바의 부품이라 편집 화면에서는 쓸 수 없습니다.

## 미리보기

- 요소의 두 번째 인스턴스가 `Body`를 그립니다. 설정을 바꾸는 대로 따라가고, `e.IsPreview`는 true입니다.
- 게임에서의 크기(배율 포함)로 그리고, 받은 자리보다 크면 맞게 줄입니다. 자리 가운데에 놓입니다.
- 받은 자리를 모두 씁니다. `.Frame(...)`으로 크기를 주거나 스택의 남는 자리에 두세요.
- 속성 열보다 넓은 도구(그라디언트, 폰트 목록)가 미리보기 위로 펼쳐지면, 그 도구를 비켜 옆으로 미끄러집니다.
- 기준점의 아홉 점이 열려 있는 동안 미리보기에 그 점이 표시됩니다.

## 다른 설정으로 그린 미리보기

`vm.Preview(adjust)`는 지금 설정의 복사본을 `adjust`로 바꿔서 그립니다. 프리셋을 모습으로 고르게 하는 데 씁니다.

```csharp
HStack(spacing: 8,
    Button(vm.Preview(s => { s.Style = 0; s.Rounded = true; }).Frame(width: 160, height: 80),
           () => { vm.Settings.Style = 0; vm.Settings.Rounded = true; }),
    Button(vm.Preview(s => { s.Style = 1; s.Rounded = false; }).Frame(width: 160, height: 80),
           () => { vm.Settings.Style = 1; vm.Settings.Rounded = false; }))
```

- 바꾸는 대로 따라갑니다. 크기나 색을 바꾸면 모든 미리보기가 같이 바뀌고, `adjust`가 정한 것만 다릅니다.
- 받은 자리에 맞게 줄여서 가운데에 그립니다. `.Frame(...)`으로 크기를 주세요.
- 요소의 인스턴스가 하나씩 더 생깁니다. 한 화면에 여덟 개까지입니다.

## 모드 상태와 알림

- `vm.Poll(...)`로 편집 화면에서도 모드 상태를 따라갑니다. 화면이 보이는 동안 한 프레임에 한 번 읽습니다.
- `vm.Notice(message)`는 머리말에 몇 초 보이고, 화면에 `Header()`가 없으면 화면 위 가운데에 보입니다.

## 속성 열

`Inspector(...)`에 넣은 컨트롤은 Element 텍스트 편집기의 속성 열처럼 행으로 그려집니다.

- `Card`는 행 묶음 위의 제목, 토글과 슬라이더와 스테퍼는 한 행, 옆에 다 들어가지 않는 `Picker`와 `MultiPicker`는 눌러서 목록을 여는 행이 됩니다. `Tabs`, `Button`, `Text`, `TextField`, `Divider`도 그대로 씁니다.
- 선택기와 목록은 열 안에서 행들 자리에 열리고, 위의 돌아가기 행이나 Esc로 돌아옵니다.
- 행이 열보다 길면 스크롤됩니다. 열은 Element 열의 너비이고, 받은 높이를 다 씁니다.
- 열을 여러 개 둬도 됩니다. 선택기는 자기가 있는 열에서 열립니다.

## 열 밖의 선택기

`ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField`는 어디에 둬도 됩니다. 열 안에서는 열의 행이 되고, 열 밖에서는 같은 행 모양으로 그려지고 누르면 바로 옆 팝오버에 도구가 열립니다. 바깥을 누르거나 Esc를 누르면 닫힙니다. 툴바에서도 씁니다([4단계](4-toolbar.md)).

열 밖의 ElementUI 컨트롤은 Element 편집기의 기본 모양으로 그려집니다.

## Element가 지키는 것

배치와 상관없이 편집 화면은 이렇게 동작합니다.

- 어두운 배경이 서서히 깔리고, 게임은 그 뒤에 흐리게 보입니다.
- **Esc**는 열린 것(팝오버, 목록, 열의 도구, 아홉 점)을 먼저 닫고, 열린 것이 없으면 완료합니다. **⌘/Ctrl+Enter**도 완료합니다. 취소 버튼을 두지 않아도 플레이어는 언제나 나갈 수 있습니다.
- **⌘/Ctrl+Z**로 되돌리고, **⌘/Ctrl+Shift+Z**나 **⌘/Ctrl+Y**로 다시 합니다. 컨트롤을 한 번 바꾸는 것이 한 단계이고, 슬라이더 끌기 한 번, 한 칸에 이어 치는 글자도 한 단계입니다. 버튼 하나가 여러 설정을 바꿔도 한 단계입니다.
- 바뀐 것은 미리보기에 바로 보이고, 완료할 때 저장됩니다. 취소는 바뀐 것이 있으면 버릴지 먼저 묻습니다.
- 방금 추가한 요소에서 취소하면 그 요소는 없던 것이 됩니다.
- 입력칸에 치는 동안 키는 입력칸의 것이고, Esc는 치기만 끝냅니다.
- `Header()`가 화면에 없으면 알림은 화면 위 가운데에 잠시 보입니다.

## 실패

- `Editor`가 예외를 던지거나 화면을 그리다 멈추면, Element는 모드의 화면 대신 `StandardEditor()`를 빈 속성 열과 함께 띄우고 머리말에 무엇이 멈췄는지 알립니다. 플레이어는 그대로 완료하거나 취소할 수 있습니다.
- 미리보기나 설정 저장에서 멈추면 그 일만 멈추고 화면은 계속됩니다. 로그에는 한 번씩 남습니다.

## 편집 화면이 없는 요소

`Editor`를 쓰지 않으면 편집 화면이 없습니다. 툴바의 `EditButton()`은 아무것도 그리지 않고, 더블클릭과 Enter도 아무 일도 하지 않습니다. 요소 추가 메뉴에서 고르면 편집 화면을 거치지 않고 바로 놓입니다. 기준점은 툴바의 `GrowFromButton()`으로 바꿉니다.

다음: [6. 게임 화면 위에 따로 그리기](6-screen-surface.md)
