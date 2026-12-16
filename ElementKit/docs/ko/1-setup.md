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

## 부를 것이 없습니다

값(`[ValueGroup]`, `[Value]`)과 요소(`[Element]`)는 Element가 모드를 불러올 때 스스로 찾습니다. `Load`에서 부를 것이 없고, UMM에서 모드를 다시 불러오면 Element가 다시 찾습니다.

Element가 없어도 모드는 그대로 켜집니다. 규칙은 하나입니다: **모드의 나머지 코드가 요소 클래스를 건드리지 않게 합니다.** 요소 클래스는 Element만 만들고, 요소가 모드의 상태를 읽어 갑니다([3단계](3-elements.md)의 `e.Poll`). 값은 평범한 static 필드라서 Element가 없어도 대입하는 데 아무 문제가 없습니다.

## 버전

`Kit.ApiVersion`은 1입니다. 기능이 더해질 때만 올라가고 내려가지 않습니다.

`[Element]`와 `[ValueGroup]`은 모드를 빌드할 때의 `ApiVersion`을 스스로 기록합니다. 모드가 Element보다 새 ElementKit으로 빌드됐으면, Element는 그 요소와 값을 내놓지 않습니다. 대신 로그에 남기고, 배치된 요소 자리에 "Element를 업데이트하면 보여요"를 보여 줍니다. 모드가 따로 확인할 것은 없습니다.

다음: [2. 값 더하기](2-values.md)
