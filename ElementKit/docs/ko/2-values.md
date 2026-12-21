# 2. 값 더하기

값은 플레이어가 Element의 텍스트와 계산에 넣는 모드의 숫자, 시간, 글자입니다. 모드는 static 필드에 `[Value]`를 붙이고, 값이 바뀔 때 대입만 합니다.

```csharp
using ElementKit;

[ValueGroup("내 모드", "My mod")]          // 값 목록의 제목
public static class MyValues
{
    [Value("streak", "연속", "Streak", Sample = 12)]
    public static double Streak = double.NaN;      // NaN이면 비어 있음

    [Value("since", "마지막 실수 뒤", "Since miss", Sample = 75)]
    public static TimeSpan? Since;                  // null이면 비어 있음

    [Value("hand", "지금 손", "Hand", Sample = "왼손")]
    public static string Hand;                      // null이면 비어 있음
}

// 게임을 읽는 곳에서
MyValues.Streak = streak;
```

## 그룹과 값

- `[ValueGroup(한국어, 영어)]`를 붙인 static 클래스 하나가 값 목록의 제목 하나입니다. 그 안의 `[Value]` 필드가 값입니다. 필드를 쓴 순서대로 보입니다.
- 편집기의 값 목록에는 모드가 UMM에 보이는 이름으로 한 줄 들어가고, 그룹은 그 안에서 값들의 제목이 됩니다. 그룹을 여러 개 만들어도 목록의 줄은 하나입니다.
- 이름은 한국어와 영어 둘 다 짧게 씁니다. 단위는 빼고 씁니다. 플레이어가 `%`나 `키`를 직접 붙입니다.
- `Sample`은 모드가 아직 값을 주지 않았을 때 편집기가 보여 주는 예시입니다. 비울 수 없습니다.

필드의 타입이 값의 종류입니다.

| 필드 타입 | 종류 | 비어 있음 | `Sample` |
| --- | --- | --- | --- |
| `double`, `float`, `int`, `long` | 숫자 | `double.NaN` (`double`, `float`) | 숫자 |
| `TimeSpan?` | 시간: m:ss로 보이고 초로 계산 | `null` | 초 |
| `string` | 글자: 보이기만 하고 계산은 못 함 | `null` | 글자 |

`int`와 `long`은 비울 수 없으니, 비워야 하는 값은 `double`로 씁니다.

## 키

키(`"streak"`)는 플레이어의 텍스트에 `모드Id/키`로 저장됩니다.

- 공개한 뒤에는 바꾸지 마세요. 텍스트가 키로 값을 찾습니다.
- 소문자로 시작하고, 소문자, 숫자, `-`로 48자까지 씁니다. 예: `"left-keys"`.
- 한 모드 안에서 겹치지 않아야 합니다.

규칙에 맞지 않는 값은 빠지고, 이유가 모드 로그에 남습니다([레퍼런스](reference.md#로그-메시지)).

## 대입

- 어느 스레드에서나 대입해도 됩니다. Element는 메인 스레드에서 한 프레임에 한 번 필드를 읽고, 바뀐 것만 텍스트에 반영합니다.
- 같은 값을 다시 대입해도 아무 일도 없습니다. 매 프레임, 매 판정마다 대입해도 됩니다.
- 보여 줄 것이 없으면(레벨 밖, 판 시작 전) 비웁니다: `NaN`, `null`. 빈 값은 텍스트에서 아무것도 보이지 않습니다.
- 여러 값을 한꺼번에 바꿔도 Element가 같은 프레임에 읽는다는 보장은 없습니다. 값 하나하나가 따로 맞으면 됩니다.

## 모드를 끄고 다시 불러오기

모드가 UMM에서 꺼지면 그 값은 목록에서 빠지고 텍스트에서 아무것도 보이지 않습니다. 다시 켜면 마지막 값으로 돌아옵니다. UMM에서 모드를 다시 불러오면 Element가 새 필드를 찾고, 값을 쓰던 텍스트는 그대로 남습니다.

## 요소에서 읽기

모드의 요소는 필드를 `Poll`로 읽습니다. 바뀐 다음 프레임에 따라갑니다.

```csharp
Polled<double> streak = e.Poll(() => MyValues.Streak);
Text(() => double.IsNaN(streak.Value) ? "" : streak.Value.ToString())
```

다음: [3. 오버레이 요소](3-elements.md)
