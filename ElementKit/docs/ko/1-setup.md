# 1. 준비

ElementKit.dll과 ElementUI.Core.dll은 Element가 가지고 있습니다(`Mods/Element/Runtime/versions/<버전>/`). 모드는 컴파일할 때만 참조하고, 함께 배포하지 않습니다. 복사본이 모드 폴더에 들어가면 타입이 둘로 갈라져서 Element가 모드의 요소를 찾지 못합니다.

## 참조

```xml
<!-- MyMod.csproj -->
<ItemGroup>
  <Reference Include="ElementKit">
    <HintPath>(얼불춤 폴더)/Mods/Element/Runtime/versions/(Element 버전)/ElementKit.dll</HintPath>
    <Private>false</Private>
  </Reference>
  <!-- 요소를 그린다면 -->
  <Reference Include="ElementUI.Core">
    <HintPath>(같은 폴더)/ElementUI.Core.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
```

```json
// Info.json: Element가 있으면 그다음에 불러옵니다. Element가 없어도 모드는 켜집니다.
"LoadAfter": ["Element"]
```

ElementUI 분석기(`ElementUI.Analyzers.dll`)도 넣으면, 화면이 따라가지 못하는 코드를 빌드할 때 알려 줍니다(UI001…).

## Element 없이도 켜지게

ElementKit 타입을 쓰는 메서드는 Element가 없으면 실행되기 전에 실패합니다. 그래서 규칙은 두 가지입니다.

- **요소 클래스는 Element만 만듭니다.** 모드의 나머지 코드가 요소 클래스를 건드리지 않으면 Element가 없어도 그대로 켜집니다. 요소가 모드의 상태를 읽어 가게 하세요([3단계](3-elements.md)의 `e.Poll`).
- **값은 모드가 직접 부릅니다.** `Kit.Attach`와 `Set`은 ElementKit을 부르므로, 그런 호출은 따로 메서드에 두고 Element가 있을 때만 부릅니다.

```csharp
// ElementKit을 부르는 곳은 여기뿐입니다.
internal static class ElementLink
{
    private static bool _present;

    public static void Attach(UnityModManager.ModEntry mod)
    {
        try
        {
            AttachValues(mod);
            _present = true;
        }
        catch (Exception e) when (e is FileNotFoundException or FileLoadException or TypeLoadException)
        {
            mod.Logger.Log("Element가 없어서 값을 보여 줄 곳이 없습니다.");
        }
    }

    public static void ShowStreak(int streak)
    {
        if (_present)
            SetStreak(streak);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AttachValues(UnityModManager.ModEntry mod) => Kit.Attach(mod);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SetStreak(int streak) => MyValues.Streak.Set(streak);
}
```

## 버전

`Kit.ApiVersion`은 1입니다. 기능이 더해질 때만 올라가고 내려가지 않습니다.

상수는 모드에 컴파일되어 들어가므로, 실행 중인 Element의 버전은 리플렉션으로 읽습니다. 지원하는 가장 오래된 Element보다 새 기능을 쓸 때만 필요합니다.

```csharp
// Element가 불러온 ElementKit에서 읽습니다. 0이면 Element가 없거나 ApiVersion 이전의 Element입니다.
static int RunningApiVersion()
{
    foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        if (assembly.GetName().Name == "ElementKit")
            return assembly.GetType("ElementKit.Kit")?.GetField("ApiVersion")?.GetRawConstantValue() as int? ?? 0;
    return 0;
}
```

다음: [2. 값 더하기](2-values.md)
