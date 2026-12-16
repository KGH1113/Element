# 인게임 키뷰어와 ElementNote 분리

> 상태: 작업 1–10c 끝, dev에 합치는 중 · 2026-12-15 · 브랜치 `feat/native-key-viewer`. 남은 것은 아래 "남은 것"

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
| 편집 화면 | 시안 A: 가운데 ElementNote 캔버스, 위쪽에 손·발과 키뷰어(16K ⌄), 오른쪽은 Element 편집기와 같은 속성 열. 행을 누르면 그 열 안에서 열림 |
| 게임 위 웹 레이어 | Element에서 **뺍니다**(분리하는 이유). `native/game-webview`와 ElementNote 뷰어 코드는 ElementNoteMod로 갑니다. ElementKit은 Unity 바깥에 그리는 모드를 위해 요소의 화면 위치·보임·덮개를 엽니다(`ScreenSurface`) |
| ElementNote 저장소 | 별도 저장소 `~/dev/src/ElementNote`: ElementNote 앱(`apps/element-note`, 기록째), ElementNoteMod, `native/game-webview`. 원격 저장소와 공개 릴리스는 사용자 확인 뒤 |
| 키 리미터 | Element 키뷰어의 키로. 화면에 놓인 키뷰어의 탭 키를 모아 게임 키 리미터에 넣습니다(`LimiterExcluded`, 고스트 제외) |
| 기존 ElementNote 게임 내 키뷰어 | 시안 A(`docs/plans/native-key-viewer/elementnotemod-move.html`, 문구 그대로): 업데이트 뒤 게임을 켤 때, ElementNote 키뷰어를 놓아 두었던 사람에게만 "ElementNote 키뷰어가 별도 모드로 옮겨졌어요" 창 → 같은 창에서 설치 → "얼불춤을 다시 켜면 …" + 얼불춤 끄기. 나중에 → 다음에 켤 때 다시 물음. 설정 창에는 줄을 두지 않음(사용자 결정). 놓여 있던 자리·크기는 ElementNoteMod 요소로 넘어갑니다. 모드 이름은 **ElementNoteMod**, 문구는 처음 보는 사람도 알게 |

## 정할 것 (사용자)

- ElementNoteMod 설치 파일을 받을 곳(GitHub 릴리스 또는 Element 업데이트에 한 번 실어 보내기), ElementNoteMod 라이선스(GPL-3.0).
- ElementNote 원격 저장소 만들기와 첫 공개 릴리스(바깥에 보이는 일이라 그때 묻기).

## ElementKit `ScreenSurface`

Unity UI 바깥(자기 창, 네이티브 레이어)에 그리는 모드 요소를 위해. `[Element(..., ScreenSurface = true)]`인 요소만 계산합니다(비용).

- `ElementContext.ScreenRect`: 요소가 지금 화면에서 차지하는 곳(화면 픽셀, 왼쪽 위 기준). 바뀔 때만 알림.
- `ElementContext.Shown`: 플레이어가 지금 보는지(오버레이가 켜짐, 녹화 모드·협동 숨김 아님, 요소가 켜짐, 설정 창이 덮지 않음).
- `ElementContext.Covers`: 요소 위에 그려지는 것들의 화면 사각형(순서에서 앞에 둔 Element 요소, 편집 화면의 패널·메뉴). 지금 `KeyViewerCovers`·`ViewerCoverRuns`·`NativeExclusions`가 ElementNote 뷰어에 해 주는 일을 모든 `ScreenSurface` 요소에.
- 몸체(`Body`)는 자리만 차지하는 ElementUI 뷰(크기만 있는 빈 프레임).

## 구조

규칙은 `docs/plans/data-flow-plan.md`(한 파일에 한 타입, 폴더 = 네임스페이스, 역할 접미사)를 따릅니다. 옛 ElementNote 뷰어 코드(`NativeViewer*`, `ViewerCover*`)는 같은 폴더에 남아 있다가 마지막에 지웁니다.

| 층 | 폴더 | 들어갈 것 |
| --- | --- | --- |
| Configuration | `Configuration/KeyViewer/` | 저장되는 모델(아래). `[Serializable][CopiedInPlace]`, 공개 필드, `Clone`/`SameAs` |
| Domain | `Domain/KeyViewer/` | 누름 상태, 레이닝(노트) 계산, 횟수, KPS 통계, 첫 실행 탭. Unity 호출 없음, 테스트 가능 |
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
| 2 | 데이터 모델, 첫 실행 탭, 저장 왕복 테스트 | 없음 |
| 3 | ElementKit 툴바(요소 툴바에 모드 뷰)와 모드 요소 배율 | 없음 |
| 4 | 레이닝·횟수·KPS 계산(Domain) | 2 |
| 5 | 그리기(키·횟수·고스트·통계·노트 메시) | 2 |
| 6 | 오버레이 요소·Add Element·요소 툴바(키뷰어 고르기, 키뷰어 편집)·키 리미터·누른 횟수 저장 | 1, 4, 5 |
| 7a | 편집 화면 뼈대: 틀·위쪽 줄(손·발, 키뷰어 갤러리: 새로·이름·초기화·지우기)·속성 열 자리·실행 취소·취소/완료 | 2 |
| 7b | 편집 화면 캔버스: 선택·여러 개·끌기·크기·격자/안내선·확대·키보드·복사·붙여넣기 | 5, 7a |
| 8 | 편집 화면 속성 열 페이지(입력·위치·모양과 색·글자·레이닝·횟수·고스트·통계·키뷰어 전체) | 2 |
| 9a | ElementKit `ScreenSurface`(Element 쪽) | 3 |
| 9b | ElementNote 저장소 만들기(앱 기록째·`native/game-webview`), ElementNoteMod 뼈대, 앱 싣기·실행·IPC 이름공간 | 없음 |
| 9c | ElementNoteMod 뷰어 요소(웹 레이어를 `ScreenSurface` 자리에, 툴바 손·발·키뷰어 편집, 배율) | 9a, 9b |
| 9d | ElementNoteMod 패키지·자동 업데이트 | 9b |
| 10a | Element의 "ElementNoteMod로 옮겨졌어요" 안내와 설치 | 시안, 9d |
| 10b | Element에서 ElementNote 코드·웹 레이어 걷어 내기 | 6, 9c, 10a |

## 남은 것 (2026-12-15)

- ElementNoteMod는 [ElementNote](https://github.com/KGH1113/ElementNote)의 GitHub 릴리스에서 받습니다(GPL-3.0). v1.6.0을 2026-12-16에 게시했고, Element의 다운로드 코드로 받아 설치되는 것까지 확인했습니다. ElementNoteMod는 빌드할 때 쓴 ElementKit `ApiVersion`보다 오래된 Element 옆에서는 꺼져 있습니다. 2026-12-17에 ElementKit이 `ApiVersion` 1(툴바와 편집 화면을 모드가 배치)로 바뀌어 v1.6.0은 새 Element 옆에서도 꺼지므로, 남은 것은 ElementNote 다음 버전과 그다음 Element 릴리스입니다(dev의 버전이 아직 1.6.0).
- 9d: ElementNoteMod 패키지·자동 업데이트·Windows 빌드·CI(ElementNote 저장소).
- 편집 화면 다듬기: 여러 키를 골랐을 때 값이 다르다는 표시, 통계의 레이닝·횟수 페이지, 고스트의 누른 횟수, 트랙패드 핀치, ElementNote의 우클릭 메뉴·정렬·묶음.
- 업데이트로 받는 사용자: 예전 Element가 모드 폴더 맨 위에 복사해 둔 `ipc/`, `AdofaiIpc.*.dll`과 버전 폴더의 ElementNote 파일을 새 버전이 처음 켤 때 지우기(ElementNoteMod가 자기 폴더에 IPC를 싣고 다님). 로컬 설치는 `stage_mod`가 버전 폴더를 통째로 다시 씀(2026-12-15).
- 실제 게임에서 확인: 키 입력 시각, 노트, 키 리미터, 렌더 영상, ElementNoteMod 뷰어·덮개·포커스.
