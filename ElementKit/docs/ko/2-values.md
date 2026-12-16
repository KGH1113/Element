# 2. 값 더하기

값은 플레이어가 Element의 텍스트와 계산에 넣는 모드의 숫자, 시간, 글자입니다. 모드는 값이 바뀔 때 `Set`만 부릅니다.

```csharp
using ElementKit;
using ElementKit.Values;

public static class MyValues
{
    public static readonly ValueGroup Group = new("내 모드", "My mod");   // 값 목록의 제목
    public static readonly NumberValue Streak = Group.Number("streak", "연속", "Streak", sample: 12);
    public static readonly TimeValue Since = Group.Time("since", "마지막 실수 뒤", "Since miss", sampleSeconds: 75);
    public static readonly TextValue Hand = Group.Text("hand", "지금 손", "Hand", sample: "왼손");
}

public static bool Load(UnityModManager.ModEntry mod)
{
    new Harmony(mod.Info.Id).PatchAll();
    return Kit.Attach(mod);   // Element 없이도 켜지게 하려면 1단계처럼
}

// 게임을 읽는 곳에서
MyValues.Streak.Set(streak);
```

## 그룹과 값

- 그룹과 값은 `static readonly` 필드에 둡니다. `Kit.Attach`가 모드의 어셈블리에서 찾습니다.
- 편집기의 값 목록에는 모드가 UMM에 보이는 이름으로 한 줄 들어가고, `ValueGroup`은 그 안에서 값들의 제목이 됩니다. 그룹을 여러 개 만들어도 목록의 줄은 하나입니다.
- 이름은 한국어와 영어 둘 다, 짧게 씁니다. 단위는 빼고 씁니다. 플레이어가 `%`나 `키`를 직접 붙입니다.
- `sample`은 모드가 아직 값을 주지 않았을 때 편집기가 보여 주는 예시입니다. 비울 수 없습니다.

| 종류 | 만들기 | 주기 | 읽기 |
| --- | --- | --- | --- |
| 숫자 | `Group.Number(key, 이름, Name, sample)` | `Set(double)` | `Number` |
| 시간 (m:ss로 보이고 초로 계산) | `Group.Time(key, 이름, Name, sampleSeconds)` | `Set(double 초)`, `Set(TimeSpan)` | `Seconds` |
| 글자 (계산은 못 함) | `Group.Text(key, 이름, Name, sample)` | `Set(string)` | `Text` |

## 키

키(`"streak"`)는 플레이어의 텍스트에 `모드Id/키`로 저장됩니다.

- 공개한 뒤에는 바꾸지 마세요. 텍스트가 키로 값을 찾습니다.
- 소문자로 시작하고, 소문자, 숫자, `-`로 48자까지 씁니다. 예: `"left-keys"`.
- 한 모드 안에서 겹치지 않아야 합니다.

규칙에 맞지 않는 값은 빠지고, 이유가 모드 로그에 남습니다([레퍼런스](reference.md#로그-메시지)).

## Set과 Clear

- 같은 값으로 `Set`하면 아무 일도 하지 않습니다. 매 프레임, 매 판정마다 불러도 됩니다.
- 어느 스레드에서나, `Kit.Attach` 전에도, Element가 꺼져 있어도 부를 수 있습니다. Element는 다음 프레임에 마지막 값을 보여 줍니다.
- `Clear()`는 값을 비웁니다. 레벨이 끝났을 때처럼 보여 줄 것이 없을 때 씁니다. 빈 값은 텍스트에서 아무것도 보이지 않습니다. NaN, 무한대, null을 `Set`해도 비워집니다.
- `HasValue`는 값이 있는지 알려 줍니다.

## 다시 불러오기

UMM에서 모드를 다시 불러오면 `Kit.Attach`가 다시 붙어서 예전 것을 바꿉니다. `Kit.Attach`는 모드의 `OnUnload`에 `Kit.Detach`를 걸어 두므로, UMM의 다시 불러오기 버튼도 켜집니다. 값을 쓰던 텍스트는 그대로 남고, 다시 붙을 때까지 비어 보입니다.

## 요소에서 읽기

모드의 요소는 값을 그대로 읽습니다. 값이 바뀐 다음 프레임에 따라갑니다.

```csharp
Text(() => MyValues.Hand.Text ?? "")
```

다음: [3. 오버레이 요소](3-elements.md)
