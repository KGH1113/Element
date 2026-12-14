# 입력 필터링: 키 리미터, 채터 블로커, 고스트 키


## 키 리미터: 얼불춤 기본 키 리미터 사용

오버레이에 놓인 키뷰어의 탭에서 입력할 수 있는 키를 모읍니다.
키 리미터에서 제외한 키와 고스트 키는 넣지 않습니다.
키가 하나도 없으면 게임에서 직접 고른 키를 사용합니다.

`KeyLimiterService`가 배치와 탭 설정을 반영하고 `GameKeyLimiter`가
달라진 키 목록을 게임에 적용합니다. 적용 중에는 일시정지 설정에 **Element 키**가 표시됩니다.

## 채터 블로커 (Tweaks > Chatter blocker)

KeyboardChatterBlocker 0.1.3의 동작을 그대로 따른다. 라이선스가 없어 코드는 가져오지 않고 같은 규칙으로 새로 구현했다.

- 기본값: 켜짐, 임계값 100ms(원본 기본값). 범위는 10~500ms. 설정 버전 8 이전의 기본값 20ms(뗀 시각 기준이던 값)는 한 번만 100ms로 옮기고, 직접 고른 값은 그대로 둔다.
- 규칙: 같은 키의 **마지막으로 받은 누름**부터 이번 누름까지가 임계값 이하(`<=`)면 버린다. 버린 누름은 기준 시각을 옮기지 않는다. 뗌은 거르지 않는다(원본과 같음). 그래서 같은 키를 임계값보다 빠르게 연타하면 입력이 빠진다.
- 막지 않을 키: 원본의 Ignored Keys. KeyCode 목록 하나로 저장하고, 비동기 입력용 SkyHook 코드는 `KeyNames.Resolve`로 만든다. 원본처럼 비동기·Unity 목록을 따로 두지 않는다. 마우스 버튼은 넣을 수 없다.
- 시각: 원본처럼 입력을 처리하는 순간의 벽시계 밀리초(`DateTime.UtcNow`)를 쓴다.
- 비동기 입력: `SkyHookManager.HookCallback` 접두 패치. 누름만 보고 Escape는 통과시킨다(원본의 `Key == 27`은 Windows 전용이라 macOS에서는 X가 통과하므로 `KeyLabel.Escape`로 판정). 키별 시각은 고정 배열에 둔다. 할당·잠금·로그·Unity 호출이 없고 예외는 네이티브로 나가지 않는다.
- Unity 입력: 원본처럼 `scrPlayer.CountValidKeysPressed` 후처리. 이번 프레임 누름(`RDInput.GetMainPressKeys`) 중 KeyCode 누름을 거르고, 버린 수만큼 결과에서 뺀다. 원본은 결과를 다시 세면서 게임패드·터치 입력을 빠뜨리지만 여기서는 그대로 둔다. 게임이 한 프레임에 여러 번 묻기 때문에 원본은 5ms 안의 재질문을 받아 주는데, 같은 규칙을 두고 프레임마다 한 번만 판정한다. 메뉴 입력은 원본처럼 거르지 않는다. 코옵은 플레이어별 수를 나눌 수 없어 거르지 않는다.
- 결과가 0이면(설정 창이 입력을 막는 중 등) 판정하지 않아 기준 시각이 움직이지 않는다.
- KeyboardChatterBlocker가 함께 로드되면 설정 화면에 경고를 띄운다.

## 고스트 키

같은 자리에 두 번째 키를 연결합니다. 누른 횟수는 원래 키와 따로 셉니다.

## 설정 화면과 TUFReplay

설정 화면은 열려 있는 동안 게임 키 입력을 막는다(`UIInteractionState.BlocksAsyncKeyboard`, `SettingsInputPatches`). TUFReplay는 게임이 아니라 OS에서 키를 직접 읽으므로, 그것만으로는 설정 화면에서 누른 키가 TUFReplay 녹화에 들어가고 재생 중인 리플레이가 설정 창에 키를 입력한다.

- `TufReplayInputPause`가 TUFReplay의 공개 API `TUFReplay.NativeInputPause`를 리플렉션으로 찾아, `BlocksAsyncKeyboard`가 켜져 있는 동안 `Request("Element.Settings")`, 꺼지면 `Release`를 부른다. 그동안 TUFReplay는 UMM 창이 열려 있을 때처럼 녹화도 리플레이 입력도 멈추고, 해제 0.2초 뒤 다시 시작한다.
- 기준은 게임이 키를 못 받는지다. 오버레이 편집기는 플레이 중에도 키를 게임에 넘기므로 텍스트를 입력할 때만 멈춘다. 게임이 판정한 키를 TUFReplay가 놓치면 리플레이가 실제 플레이와 달라진다.
- `SettingsUiRuntime.Tick` 끝에서 매 프레임 상태를 맞춘다. 바뀌지 않으면 bool 비교 한 번이고, 어셈블리 탐색은 키보드를 가져갈 때만 한다. 모드를 끄면 요청을 해제한다.
- TUFReplay가 없으면 아무것도 하지 않는다. API가 없는 이전 TUFReplay가 로드되어 있으면 경고를 한 번 남기고 그대로 동작한다.
