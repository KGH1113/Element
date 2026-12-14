# 인게임 키뷰어와 ElementNote 분리

> 상태: 계획, 기반 작업 시작 · 2026-12-14 · 브랜치 `feat/native-key-viewer`

## 목표

1. **Element의 인게임 키뷰어:** Overlay → Add Element → 키뷰어는 ElementNote가 아니라 Element가 Unity(UGUI)로 직접 그리는 키뷰어를 추가합니다. "키뷰어 편집"은 오버레이 요소 편집 화면 같은 화면을 열고, ElementNote의 편집 경험을 최대한 가져옵니다.
2. **ElementNote + ElementNoteMod:** ElementNote 앱은 따로 배포하고, ElementNoteMod(UMM 모드)가 앱을 함께 싣고 다닙니다(지금 Element가 하는 방식). ElementNoteMod는 ElementKit으로 Element 오버레이 편집 화면에서 배치·배율·손/발 고르기를 합니다.

## 정한 것

| 항목 | 결정 |
| --- | --- |
| 키뷰어를 그리는 곳 | Element 오버레이 캔버스("Element Overlay") 안. 그래서 녹화 모드·협동 숨김, OrbitRender·TUFReplay 영상 렌더를 그대로 따릅니다 |
| 키뷰어 목록 | ElementNote의 탭처럼 Element 전체에 하나: `ElementSettings.KeyViewers.Tabs`. 오버레이 요소는 보여 줄 탭(`TabId`)만 가집니다. 프로필을 따라 바뀝니다 |
| 첫 실행 | ElementNote와 같은 탭: 손 16K/12K/10K/8K/4K, 발 0K–8K(`apps/element-note/src-tauri/initial_key_viewers.json`) |
| 크기 | 다른 오버레이 요소처럼 배율 손잡이(`SizedInEditor=false`), 1080p 기준 단위 |
| 누른 횟수 | 탭·키마다. 자주 바뀌므로 Settings.xml이 아니라 따로 저장합니다 |

## 정할 것 (사용자)

- 편집 화면 시안 A/B/C.
- 게임 위 웹 레이어(`native/game-webview`): Element에 남겨 ElementKit 부품(`WebView`)으로 열지, ElementNoteMod로 옮길지.
- ElementNoteMod의 자리: 이 저장소(`apps/element-note` 옆)인지 별도 저장소인지.
- 키 리미터: Element 키뷰어 키로 할지, ElementNoteMod(ElementNote 프로필)가 할지.
- 기존 사용자의 ElementNote 게임 내 키뷰어(`native-hand`/`native-foot`): 새 Unity 키뷰어로 바꿀지(ElementNote 배치를 가져와서).

## 구조

규칙은 `docs/plans/data-flow-plan.md`(한 파일에 한 타입, 폴더 = 네임스페이스, 역할 접미사)를 따릅니다. 옛 ElementNote 뷰어 코드(`NativeViewer*`, `ViewerCover*`)는 같은 폴더에 남아 있다가 마지막에 지웁니다.

| 층 | 폴더 | 들어갈 것 |
| --- | --- | --- |
| Configuration | `Configuration/KeyViewer/` | 저장되는 모델(아래). `[Serializable][CopiedInPlace]`, 공개 필드, `Clone`/`SameAs` |
| Domain | `Domain/KeyViewer/` | 누름 상태, 레이닝(노트) 계산, 횟수, KPS 통계, 첫 실행 탭, ElementNote 가져오기 변환. Unity 호출 없음, 테스트 가능 |
| Application | `Application/Input/` | 키 이벤트(시각 포함)를 여러 소비자에게 나눠 주는 펌프 |
| Infrastructure | `Infrastructure/Game/Input/` | SkyHook·Unity 입력, 리플레이 키 |
| Presentation | `Presentation/Overlay/KeyViewer/` | 그리기(메시 그래픽), 오버레이 요소(`OverlayElementTarget`), 캔버스 종류 |
| Presentation | `Presentation/OverlayEditor/KeyViewerEditor/` | 키뷰어 편집 화면 |

## 데이터 모델 (`Configuration/KeyViewer`)

ElementNote `apps/element-note/src/types/key/keys.ts`(`baseKeyPositionSchema`, 230–372행)와 `noteSettings.ts`의 이름과 기본값을 따릅니다. 색은 `UnityEngine.Color`, 퍼센트(0–100)는 그대로 둡니다.

- `KeyViewerSettings`: `Tabs`(List), `Notes`(전체 레이닝), `Padding`(30).
- `KeyViewerTab`: `Id`, `Name`(최대 10자), `Limb`(손/발), `Keys`, `Stats`, `OwnNotes` + `Notes`(이 탭만의 레이닝).
- `KeyViewerKey`: `Binding`(ElementNote 키 이름, 예 `LEFT CTRL`), `DisplayText`, `X`, `Y`, `Width`, `Height`(60), `Rotation`, `LimiterExcluded`, `Style`, `Note`, `Counter`, `Ghost`.
- `KeyViewerKeyStyle`: 평소/누를 때 `Background`·`Border`·`Text` 색(없으면 ElementNote 대체 색), `BorderWidth`(3), `Radius`(10), `Font`, `FontSize`, 굵게·기울임·밑줄·취소선, `IdleImage`/`ActiveImage` + 맞춤, `IdleTransparent`/`ActiveTransparent`.
- `KeyViewerNoteStyle`: `Enabled`, `Color`(+그라디언트 위/아래), `Opacity`(+위/아래), `Width`(0이면 키 너비), `Alignment`, `Radius`(2), `BorderWidth`, `BorderColor`, `BorderOpacity`, `BorderSide`, `Glow`(켬, 크기 20, 불투명도 70, 색), `AutoYCorrection`(켬), `OffsetX`/`OffsetY`.
- `KeyViewerCounterStyle`: `Enabled`, `Placement`(안/밖), `Side`(위/아래/왼/오), `Arrangement`(가운데/양끝), `Gap`(6), 평소/누를 때 `Fill`·`Stroke`, `FontSize`(16), `Font`, 움직임(켬, 배율 1.1, 300ms, 곡선).
- `KeyViewerGhost`: `Enabled`, `Binding`, 자기 `Style`/`Note`/`Counter`. 위치와 크기는 주인 키를 따르고 키 리미터에 들어가지 않습니다.
- `KeyViewerStat`: `Kind`(KPS/평균/최대/합계), 위치·크기, `Label`, `Style`, `Counter`.
- `KeyViewerNoteSettings`: `Speed`(450), `TrackHeight`(300), `Reverse`, `FadeTop`(50)/`FadeBottom`(0), 거꾸로일 때 0/50, 짧은 노트(`ShortNoteThresholdMs` 50, `ShortNoteMinLength` 30), `KeyDisplayDelayMs`.
- 오버레이 요소: `OverlayLayoutSettings.KeyViewer` = `OverlayKeyViewerSettings { TabId }`, TemplateId `key-viewer`.

## 키 입력

- 비동기 입력이 켜져 있으면 `SkyHookManagerPatches`의 기존 탭(`OverlayKeyFeed.OnHook`)에 `ev.GetTimeInTicks()`를 더해 넘깁니다. 꺼져 있으면 Unity `Input`을 프레임 시각으로.
- 지금은 소비자가 하나(`KeyValues`)라 두 번째가 `TryTake`하면 이벤트를 뺏습니다. 펌프 하나가 여러 소비자에게 나눠 줍니다.
- 오버레이가 숨어 있는 동안 링이 차서 떼기를 잃지 않게, 다시 보일 때 다시 맞춥니다. 게임 창에 포커스가 없을 때의 키는 버립니다.
- 리플레이 렌더(`ReplayRenderProvider.OnReplayKey`)의 `ticks`를 버리지 않고 함께 넘깁니다.
- 편집 화면 미리보기는 키보드를 편집기가 잡고 있으므로 Unity 입력으로 읽습니다(`Parts/Dock/KeyCapture.cs`처럼).

## 그리기

- 오버레이 캔버스 안, 요소 아래에 자식 Canvas 하나: 매 프레임 바뀌는 노트가 다른 요소의 메시를 다시 만들지 않게.
- 키 상자·테두리·이미지는 키마다 그래픽, 노트는 **보기 하나에 그래픽 하나**(쿼드를 한 메시에). ElementNote처럼 노트 2048개 한도, 살아 있는 노트가 없으면 갱신 없음.
- 조용한 프레임은 할당 0(`PerformanceTests` 방식으로 검사).

## 작업과 워커

워커는 `feat/native-key-viewer`에서 갈라진 자기 워크트리에서 일하고, 끝나면 내가 이 브랜치로 합칩니다. 끝난 작업은 `./scripts/run.sh mod-check`(필요하면 `ui-check`)가 통과해야 합니다.

| # | 작업 | 기다리는 것 |
| --- | --- | --- |
| 1 | 키 입력 펌프(시각, 여러 소비자, 다시 맞추기, 포커스, 리플레이 ticks) | 없음 |
| 2 | 데이터 모델, 첫 실행 탭, ElementNote 가져오기(store.json·프리셋), 저장 왕복 테스트 | 없음 |
| 3 | ElementKit 툴바(요소 툴바에 모드 뷰)와 모드 요소 배율 | 없음 |
| 4 | 레이닝·횟수·KPS 계산(Domain) | 2 |
| 5 | 그리기(키·횟수·고스트·통계·노트 메시) | 2 |
| 6 | 오버레이 요소·Add Element·요소 툴바(탭 고르기, 키뷰어 편집)·옛 요소 바꾸기 | 1, 4, 5, 결정 |
| 7 | 편집 화면(캔버스: 선택·끌기·크기·격자·실행 취소) | 5, 시안 |
| 8 | 편집 화면(속성 열: 입력·모양과 색·글자·레이닝·횟수·고스트) | 5, 시안 |
| 9 | ElementNoteMod(앱 싣기·실행·IPC·ElementKit 요소·패키지·업데이트) | 3, 결정 |
| 10 | Element에서 ElementNote 코드 걷어 내기 | 6, 9 |
