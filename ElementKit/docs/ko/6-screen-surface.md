# 6. 게임 화면 위에 따로 그리기

대부분의 요소는 `Body`만으로 충분합니다. 자기 창이나 네이티브 레이어(웹 뷰, 영상)에 그리는 요소는 Element가 그 요소의 자리를 알려 줘야 합니다.

## `ScreenSurface`

```csharp
[Element("layer", "레이어", "Layer", ScreenSurface = true, Scales = true)]
```

`Body`에는 자리를 잡을 투명한 뷰를 놓고, `e.OnScreenChanged`로 자리가 바뀔 때마다 내 레이어를 옮깁니다.

```csharp
protected override View Body(ElementContext<object> e)
{
    e.OnScreenChanged(screen => MyLayer.Place(screen.Rect, screen.Shown, screen.Covers));
    return Rectangle().Fill(Color.clear).Frame(width: 320, height: 120);
}
```

| `ScreenPlace` | 뜻 |
| --- | --- |
| `Rect` | 화면 왼쪽 위에서 잰 요소의 위치와 크기(픽셀, 배율 포함). 편집기에서 끌거나 배율을 바꾸는 동안에도 따라갑니다 |
| `Shown` | 레이어를 보여 줄지. 오버레이나 요소가 꺼지거나 설정 창이 열리면 false, 배치 편집기에서는 true입니다. 편집 화면의 미리보기에서는 늘 false입니다 |
| `Covers` | 앞에 놓인 요소와 편집기 패널을 위해 비워 둘 사각형 목록. 같은 화면 좌표이고, 숨어 있을 때는 비어 있습니다 |

- 셋 중 무엇이든 바뀔 때만, 메인 스레드에서 불립니다. 처음 놓일 때 한 번, 마지막으로 숨을 때도 한 번 불립니다.
- 이미 배치된 요소는 게임을 켜면 플레이하기 전에 `Shown`이 false인 채로 먼저 불립니다. 불러오는 데 시간이 걸리는 레이어는 이때 준비해 두면 플레이가 시작되는 순간 바로 보입니다.
- `Poll`처럼 `Body` 안에서 겁니다. 새 `Body`가 만들어지면 예전 것은 사라집니다.
- 같은 값은 `e.ScreenRect`, `e.Shown`, `e.Covers`로도 읽을 수 있습니다.

## 코드에서 바꾼 설정 남기기(`Keep`)

설정은 보통 플레이어가 툴바나 편집 화면에서 바꿉니다. 모드가 코드에서 바꿔야 할 때(예: 예전 버전의 값을 새 방식으로 다시 계산)는 `e.Settings`의 필드를 바꾼 뒤 `e.Keep()`을 부릅니다.

```csharp
e.Poll(() =>
{
    if (e.Settings.LegacyScale > 0 && MyLayer.ContentKnown)
    {
        float scale = e.Settings.LegacyScale * MyLayer.DesktopUnit;
        e.Settings.LegacyScale = 0;
        e.Keep(scale);   // 배율(1 = 원래 크기)도 함께
    }
    return 0;
});
```

- 플레이어가 바꾼 것처럼 레이아웃과 함께 저장되지만, 실행 취소 단계는 아닙니다.
- Element는 그 프레임의 `Poll`이 끝난 뒤 반영합니다. 편집기가 요소를 보여 주는 동안에는 편집기가 닫힐 때까지 기다립니다.
- 메인 스레드에서 부릅니다. 미리보기에서는 아무 일도 하지 않습니다.

다음: [레퍼런스](reference.md)
