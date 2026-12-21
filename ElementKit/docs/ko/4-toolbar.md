# 4. 툴바

플레이어가 배치 편집기에서 요소를 하나만 선택하면, 메인 툴바 위에 그 요소의 툴바가 뜹니다. 툴바에 무엇을 어떻게 놓을지는 모드가 정합니다. Element는 모드가 돌려준 뷰만 그립니다. 바의 모양, 손잡이, 요소 편집 버튼, 기준점은 부품으로 받아서 원하는 자리에 놓습니다.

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

## 툴바의 부품

| 부품 | 무엇 |
| --- | --- |
| `Bar(...)` | Element 툴바의 배경, 둥근 모서리, 여백. 안의 것들은 8 간격으로 한 줄에 놓입니다. 빼면 컨트롤이 캔버스 위에 그대로 뜹니다 |
| `Grip()` | 바를 잡고 끄는 점 여섯 개. 바는 컨트롤이 아닌 곳 어디서나 끌리고, 손잡이는 그렇다고 보여 줍니다 |
| `Separator()` | 컨트롤 묶음 사이의 짧은 세로줄 |
| `EditButton()` | Element의 요소 편집 버튼. `Editor`를 열고, 더블클릭과 Enter도 같은 일을 합니다. 편집 화면이 없는 요소에서는 아무것도 그리지 않고 자리도 차지하지 않습니다 |
| `GrowFromButton()` | 기준점. 요소의 크기가 바뀔 때 제자리에 있는 점을 이름으로 보여 주고, 누르면 바 위에 아홉 점이 열립니다 |
| `ColorPicker`, `FontPicker`, `AnchorPicker`, `ShortcutField` | Element의 선택기. 툴바에서는 바와 같은 높이의 작은 버튼(색 점, 폰트 이름…)이고, 누르면 바 위 팝오버에 도구가 열립니다 |

편집 화면이 있는 요소는 툴바에 `EditButton()`을 두세요. 요소 편집 버튼은 메인 툴바에는 없고 요소의 툴바에만 있습니다. `Toolbar`를 쓰지 않은 요소는 편집 화면이 있으면 `Bar(Grip(), EditButton())`를, 없으면 아무 바도 받지 않습니다.

## 컨트롤

ElementUI 컨트롤을 그대로 씁니다. `vm.Settings`에 `Bind`로 잇습니다.

- 고르거나 누르면 배치된 요소에 바로 반영되고, 레이아웃의 실행 취소 한 단계가 됩니다. 버튼 하나가 여러 설정을 바꿔도 한 단계입니다. 슬라이더는 끌기를 마칠 때 한 단계입니다.
- 툴바 안의 컨트롤은 Element 툴바 모양을 따릅니다. `Picker`는 선택지가 높이 40으로 나란히 놓입니다. 다른 모양이 필요하면 안쪽에 `.ControlStyle(...)`을 주세요. 안쪽 것이 이깁니다.
- `.Hint("...")`는 포인터가 올라가 있는 동안 편집기의 상태 줄에 보입니다. 바뀌는 글을 보이려면 `.Hint(() => ...)`.
- 선택기의 도구에서 고르거나 끄는 것도 레이아웃의 실행 취소 한 단계입니다. 같은 선택기를 다시 누르거나 Esc, 바깥을 누르면 닫힙니다.
- 편집 화면의 부품(`Preview`, `Inspector`, `Header` 등, `vm.Preview`)은 툴바에서 쓸 수 없습니다. 쓰면 어디에 둘지 알려 주는 메시지와 함께 요소가 멈춥니다.

## 모드 상태 따라가기와 알리기

```csharp
protected override View Toolbar(EditorViewModel<ViewerSettings> vm)
{
    Polled<string> problem = vm.Poll(() => MyApp.Problem);          // 한 프레임에 한 번 읽기
    return Bar(
        Grip(),
        Button(vm.L("앱에서 열기", "Open in app"), () =>
        {
            if (!MyApp.Open())
                vm.Notice(vm.L("앱이 열리면 보여요.", "It shows when the app opens."));
        }).Hint(() => problem.Value),
        EditButton());
}
```

- `vm.Poll(...)`은 `e.Poll`과 같습니다. 툴바가 보이는 동안 한 프레임에 한 번 읽고, 답이 달라질 때만 읽는 곳을 다시 그립니다.
- `vm.Notice(message)`는 편집기의 상태 줄에 몇 초 보입니다. `warning: true`면 경고 색입니다. 무슨 일이 있었고 무엇을 하면 되는지 몇 마디로 씁니다.

## Element가 맡는 것

- 바의 자리: 처음에는 메인 툴바 위 가운데에 놓이고, 플레이어가 끌어 옮기면 그 자리에 남습니다. 열린 패널을 비켜 섭니다.
- 다른 요소를 고르거나, 편집 화면이 열리거나, 끌고 있는 동안에는 바가 닫히거나 숨습니다.
- 기준점의 아홉 점은 바 위에 열리고, 한 점을 고르는 것이 레이아웃의 실행 취소 한 단계입니다. Esc나 바깥을 누르면 닫힙니다.

다음: [5. 편집 화면](5-editing-screen.md)
