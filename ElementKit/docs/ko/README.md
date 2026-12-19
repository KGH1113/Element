# ElementKit

[English](../en/README.md)

`ElementKit`은 다른 얼불춤 모드가 Element에 값과 오버레이 요소를 더하는 라이브러리입니다.

- **값.** 모드가 계산한 숫자, 시간, 글자를 플레이어가 Element의 텍스트에 넣습니다. 모드는 static 필드에 `[Value]`를 붙이고 대입만 합니다.
- **오버레이 요소.** 모드가 그린 요소를 플레이어가 Element의 요소처럼 추가하고, 옮기고, 맞추고, 키웁니다. 레이아웃, 실행 취소, 프로필 저장은 Element가 맡습니다.
- **툴바와 편집 화면.** 요소를 선택했을 때 뜨는 툴바와 요소 편집 화면은 모드가 원하는 대로 배치합니다. Element는 바, 요소 편집 버튼, 기준점, 미리보기, 속성 열 같은 부품을 주고, 취소·완료·되돌리기 같은 편집 동작을 지킵니다.

보이는 것은 모두 [ElementUI](https://github.com/KGH1113/ElementUI)로 씁니다. `ApiVersion`은 3입니다. 게임에 적용된 프로필과 설정은 [`Kit.Current`와 `Kit.Watch`](reference.md#현재-설정-읽기와-구독)로 읽고 구독합니다.

## 순서대로 읽기

1. [준비](1-setup.md): ElementKit을 참조합니다. Element가 없어도 모드는 그대로 켜집니다.
2. [값 더하기](2-values.md): `[ValueGroup]`과 `[Value]`, 키 규칙.
3. [오버레이 요소](3-elements.md): 설정 클래스, 보이는 모습(`Body`), 요소가 읽는 것.
4. [툴바](4-toolbar.md): 요소를 선택했을 때 뜨는 바를 직접 배치합니다.
5. [편집 화면](5-editing-screen.md): 요소 편집 화면 전체를 직접 배치합니다.
6. [게임 화면 위에 따로 그리기](6-screen-surface.md): 자기 창이나 네이티브 레이어를 쓰는 요소, 코드에서 바꾼 설정 남기기.

[레퍼런스](reference.md)에 모든 공개 멤버, 부품을 쓸 수 있는 곳, 로그 메시지, 버전별 변경 사항이 있습니다.
