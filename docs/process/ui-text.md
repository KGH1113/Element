# 화면에 쓰는 말

Element의 모든 한국어·영어 문구는 이 표의 말을 써요. 게임에 있는 것은 게임의 말을 쓰고, 표의 `Element` 열이 화면에 적는 그대로예요. 영어 문장 가운데에 오는 일반 낱말은 소문자로 써요. 판정 이름과 게임 설정·이벤트 이름은 표의 대소문자 그대로예요.

## 게임의 말

키는 게임의 현지화 키예요(`RDStrings` 표). `—`는 게임 표에 없는 말이에요.

### 판정

| English | 게임의 한국어 | Element (ko / en) | 키 |
| --- | --- | --- | --- |
| Too Early | 너무 빠름 | 너무 빠름 / Too Early | `HitMargin.DetailedResult.TooEarly` |
| Very Early | 빠름! | 빠름! / Very Early | `HitMargin.DetailedResult.VeryEarly` |
| Early Perfect | 빠름 | 빠름 / Early Perfect | `HitMargin.DetailedResult.EarlyPerfect` |
| Perfect − | -정확 | -정확 / Perfect − | `HitMargin.DetailedResult.PerfectMinus` |
| XPerfect (pure perfect 하나) | 절대정확 | 절대정확 / XPerfect | `HitMargin.DetailedResult.XPerfect` |
| Perfect | 정확 | 정확 / Perfect | `HitMargin.DetailedResult.Perfect` |
| Perfect + | 정확+ | 정확+ / Perfect + | `HitMargin.DetailedResult.PerfectPlus` |
| Late Perfect | 느림 | 느림 / Late Perfect | `HitMargin.DetailedResult.LatePerfect` |
| Very Late | 느림! | 느림! / Very Late | `HitMargin.DetailedResult.VeryLate` |
| Too Late | 너무 느림 | 너무 느림 / Too Late | `HitMargin.DetailedResult.TooLate` |
| Miss | 놓침 | 놓침 / Miss | `HitMargin.DetailedResult.FailMiss` |
| Overload | 과부하 | 과부하 / Overload | `HitMargin.DetailedResult.FailOverload` |
| Auto | 자동 | 자동 / Auto | `editor.auto` |
| Pure Perfect (한 판 전체) | 완벽한 플레이 | 완벽한 플레이 / Pure Perfect | `status.allPurePerfect` |
| Judgment | 판정 | 판정 / judgment | `editor.Hide` |
| Hit Error Meter | 입력 계기판 | 판정선 / Hit Error Meter (플레이어가 부르는 말) | `pauseMenu.settings.hitErrorMeterSize` |
| X-Accuracy | 절대정확도 | 절대정확도 / X-Accuracy | `status.results.xAccuracy` |
| Accuracy | 정확도 | 정확도 / accuracy | `status.results.accuracy` |
| Combo | 콤보 (도전 과제 이름에만) | 콤보 / combo | `XH-3.title` |

`빠름!`·`느림!`의 `!`는 이름의 일부예요. 빼면 `빠름`(Early Perfect)과 구분되지 않아요. 게임 플레이 중 팝업의 `빠름!!`·`느림!!`은 Too Early·Too Late인데, 설정과 값 이름에는 결과 화면의 `너무 빠름`·`너무 느림`을 써요.

### 설정과 플레이

| English | Element (ko / en) | 키 |
| --- | --- | --- |
| Competitive Mode | 경쟁 모드 / Competitive Mode | `pauseMenu.settings.enableCompetitiveMode` |
| Hide Judgment Text | 판정 텍스트 숨기기 / Hide Judgment Text | `pauseMenu.settings.hideHitMargin` |
| Limit Judgments | 얼불춤의 판정 제한 / ADOFAI's Limit Judgments (Element의 판정 제한과 이름이 같음) | `pauseMenu.settings.hitMarginLimit` |
| Restart | 재시작 / restart | `pauseMenu.restart` |
| Fail | 실패 / fail (`죽음` 아님) | `editor.KillPlayer.failMessage` |
| No Fail | 실패 방지 모드 / No Fail | `cls.noFailMode` |
| Difficulty | 난이도 / difficulty | `editor.difficulty` |
| Lenient / Normal / Strict | 느슨 / 보통 / 엄격 | `enum.Difficulty.*` |
| Autoplay | 자동 플레이 / Autoplay | `status.autoplay` |
| Otto | Otto / Otto | — |
| Practice (Mode) | 연습 (모드) / practice (mode) | `pauseMenu.practice`, `status.practiceMode` |
| Checkpoint | 체크포인트 / checkpoint | `editor.Checkpoint` |
| Attempts | 시도 횟수 / attempts | `levelSelect.worldStatsIncomplete` |
| Progress | 진행도 / progress | — |
| Speed Trial | 배속 도전 / Speed Trial | `levelSelect.SpeedTrial` |
| Key Limiter | 키 제한 / key limiter | `cls.unlockKeyLimiter` |
| Async Input | 비동기 입력 / Asynchronous Input | `pauseMenu.settings.useAsynchronousInput` |
| Hold | 홀드 / hold | `editor.Hold` |
| Level | 레벨 / level (‘맵’ 아님) | `editor.noEventItems` |

### 행성

| English | Element (ko / en) | 키 |
| --- | --- | --- |
| Planet | 행성 / planet (`공`은 행성의 한 부분, 공·꼬리·고리를 나눌 때만 / ball) | `enum.ObjectDecorationType.Planet` |
| Fire / Ice / Wind | 불 / 얼음 / 바람 (행성) | `enum.TargetPlanet.*` |
| Ring | 고리 / ring | — |
| Tail | 꼬리 / tail (‘trail’ 아님) | `editor.AddObject.planetTailColor` |
| Orbit | 공전 / orbit | `editor.SetPlanetRotation` |
| Ease, easing | 가감속 / easing (‘이징’ 아님) | `editor.ease` |

### 레벨 에디터

| English | Element (ko / en) | 키 |
| --- | --- | --- |
| Level editor | 레벨 에디터 / level editor | `scnEditor.title` |
| Tile, floor | 타일 / tile | `enum.ObjectDecorationType.Floor` |
| Track | 타일 / track (이벤트 이름을 그대로 부를 때만 `길`) | `editor.TrackSettings` |
| Angle / Beat / BPM | 각도 / 박자 / BPM | `editor.AddObject.trackAngle`, `enum.RepeatType.Beat`, `editor.unit.bpm` |
| Move Camera | 카메라 이동 / Move Camera | `editor.MoveCamera` |
| Flash | 플래시 / Flash | `editor.Flash` |
| Shake Screen | 화면 흔들기 / Shake Screen | `editor.ShakeScreen` |
| Set Filter | 필터 설정 / Set Filter | `editor.SetFilter` |
| Set Filter Advanced | 고급 필터 설정 / Set Filter Advanced | `editor.SetFilterAdvanced` |
| Bloom | 블룸 / Bloom | `editor.Bloom` |
| Hall of Mirrors | 거울의 방 / Hall of Mirrors | `editor.HallOfMirrors` |
| Tile Screen | 화면 바둑판식 배열 / Tile Screen | `editor.ScreenTile` |
| Scroll Screen | 화면 스크롤 / Scroll Screen | `editor.ScreenScroll` |
| Set Background | 배경 설정 / Set Background | `editor.CustomBackground` |
| Video background | 비디오 배경 / video background | `editor.bgVideo` |
| Add Decoration | 장식 추가 / add decoration | `editor.AddDecoration` |
| Decoration | 장식 / decoration | `editor.decorations` |
| Move Decorations | 장식 이동 / Move Decorations | `editor.MoveDecorations` |
| Set Track Animation | 길 애니메이션 설정 / Set Track Animation | `editor.AnimateTrack` |
| Move Track | 길 이동 / Move Track | `editor.MoveTrack` |
| Position Track | 길 위치 / Position Track | `editor.PositionTrack` |
| Set Track Color | 길 색상 설정 / Set Track Color | `editor.ColorTrack` |
| Recolor Track | 길 색상 재설정 / Recolor Track | `editor.RecolorTrack` |
| Repeat Events | 이벤트 반복 / Repeat Events | `editor.RepeatEvents` |
| Set Frame Rate | 초당 프레임 설정 / Set Frame Rate | `editor.SetFrameRate` |
| Set Planet Orbit | 행성 공전 설정 / Set Planet Orbit | `editor.SetPlanetRotation` |
| Scale Planets | 행성 크기 조절 / Scale Planets | `editor.ScalePlanets` |
| Planet radius | 행성 반경 / planet radius | `editor.ScaleRadius` |
| Set Hitsound | 히트사운드 설정 / Set Hitsound | `editor.SetHitsound` |
| Play Sound | 사운드 재생 / Play Sound | `editor.PlaySound` |
| Set Hold Sound | 홀드 소리 설정 / Set Hold Sound | `editor.SetHoldSound` |
| Hide Judgment | 판정 숨기기 / Hide Judgment | `editor.Hide` |
| Hide Tile Icons | 타일 아이콘 숨기기 / Hide Tile Icons | `editor.Hide.hideTileIcon` |
| Particle | 파티클 / particle | `editor.particle` |
| Hitbox | 히트박스 / hitbox | `editor.AddDecoration.hitbox` |

### TUFReplay 용어집과 다른 곳

| English | TUFReplay | Element | 이유 |
| --- | --- | --- | --- |
| No Fail Mode | 무적모드 | 실패 방지 모드 | 게임이 화면에 적는 말 |
| Very / Early Perfect | 빠름 / 약간빠름 | 빠름! / 빠름 | 게임이 플레이 중에 적는 말 |
| Late Perfect / Very | 약간느림 / 느림 | 느림 / 느림! | 위와 같음 |
| Too Early / Too Late | 매우빠름 / 매우느림 | 너무 빠름 / 너무 느림 | 게임 결과 화면의 말 |
| Judgment Difficulty | 판정 난이도 | 난이도 | 게임 설정 이름 |

## Element의 말

| 한국어 | English | 뜻, 쓰지 않는 말 |
| --- | --- | --- |
| 오버레이 | overlay | 게임 위에 놓는 화면 전체 |
| 요소 | element | 오버레이의 하나. overlay·layer·레이어라고 하지 않아요 |
| 키뷰어 | key viewer | `viewer`만 쓰지 않아요 |
| 레이닝 | notes | 눌린 키에서 막대가 흐르는 기능 |
| 노트 | note | 레이닝의 막대 하나 |
| 고스트 키 | ghost key | |
| 저장공간 | storage | 컴퓨터의 것은 `디스크 공간` / disk space |
| 값 | value | |
| 함수 | function | 수식·formula라고 하지 않아요 |
| 조건 | condition | rule 아님 |
| 프리셋 | preset | |
| 이펙트 | effect | 맵의 이펙트. `효과` 아님 |
| 프로필 | profile | |
| 폰트 | font | `글꼴` 아님 |
| 이미지 | image | picture·그림 아님 |
| 도형 | shape | |
| 텍스트 | text | 요소와 값의 종류. words 아님. `글자`는 낱글자를 고를 때만(letters) |
| 색 | color | `색상`은 게임 이벤트 이름에만 |
| 하이라이트 색 | highlight color | |
| 그라데이션 | gradient | `그라디언트` 아님 |
| 불투명도 | opacity | 투명도 아님 |
| 모서리 둥글기 | corner rounding | `꼭짓점 둥글기`, corner radius 아님 |
| 테두리 | border | 도형·상자의 선. stroke 아님 |
| 외곽선 | outline | 글자를 두른 선 |
| 그림자 | shadow | |
| 빛 | glow | |
| 순서 | order | 앞 / 뒤 = front / back |
| 묶음 · 묶기 · 풀기 | group · Group · Ungroup | |
| 띄워 보기 | Float view | |
| 자동 맞춤 | snapping | 선에 달라붙는 것 |
| 정렬 | align | 여러 요소 줄 맞추기. `맞춤` 아님 |
| 기준점 | Grow from | 크기가 바뀔 때 고정되는 점. anchor 아님 |
| 단축키 | shortcut | hotkey 아님 |
| 보조 키 | modifier key | |
| 채터 블로커 · 채터 | chatter blocker · chatter | |
| 녹화 모드 | Record mode | |
| 게임플레이 | tweaks | 설정의 게임플레이 구역 |
| 에디터 편의 기능 | editor tweaks | |
| 판정 표시 | judgment visuals | |
| 너무 빠름 표시 | too early mark | 타일 판정 밖에서 누른 자리에 남는 X. 너무 늦거나 키를 많이 눌러도 같은 X예요 |
| 데스 표시 | death mark | 실패 방지 모드가 살린 자리에 뜨는 해골 |
| 판정 제한 | judgment limit | 허용 / 제한 = Allowed / Limited |
| 바로 재시작 | Restart | 판정 제한에서 키를 누르지 않고 재시작하는 것 |
| 입력 무시 | Ignore | 판정 제한에서 눌렀지만 안 누른 것으로 치는 것 |
| 초기화 | reset | 처음 상태로 |
| 기본값 | default | |
| 실행 취소 · 다시 실행 | Undo · Redo | |
| 완료 · 취소 · 저장 · 닫기 | Done · Cancel · Save · Close | |
| 가져오기 · 내보내기 | Import · Export | |
| 복제 · 복사 | Duplicate · Copy | 하나 더 만들기 · 클립보드 |
| 삭제 | Delete | 없어져요. `지우기` 아님 |
| 빼기 | Remove | 목록에서만 빠져요 |
| 제거 | remove | 이펙트 제거에만 |
| 비우기 | Clear | 내용만 없애기 |
| 켜기 · 끄기 / 켜짐 · 꺼짐 | Turn on · Turn off / On · Off | |
| 보이기 · 숨기기 / 표시 · 숨김 | Show · Hide / Shown · Hidden | 버튼 / 상태 |
| 모드 | mod | |
| 컴퓨터 | computer | `PC` 아님. Mac도 포함해요 |

## 문장 쓰는 법

| 규칙 | 좋은 예 | 나쁜 예 |
| --- | --- | --- |
| 한국어는 해요체 | 저장하지 못했어요. 모드 폴더의 쓰기 권한을 확인해 주세요. | 새 버전을 확인하지 못했습니다. |
| `해 주세요`, `눌러 주세요`는 띄어 씀 | 다른 키를 눌러 주세요. | 다른 키를 눌러주세요. |
| 버튼·제목·라벨·탭·상태·한 줄 알림은 마침표 없음 | 이미 맞춰져 있어요 | 이미 한 묶음이에요. (한 줄 알림) |
| 설명과 온전한 문장 메시지는 마침표 | Counts a bouncing key press only once. | 처음 설정으로 시작해요 (설명) |
| 버튼은 일어나는 일. 버튼과 열리는 창의 제목은 같은 말 | 가져오기 / Import | 선택하여 적용 |
| 오류는 ‘무슨 일 + 할 수 있는 일’. 탓·사과·어려운 말 없음 | 인터넷이 끊겨 있어요. 연결되면 바로 이어서 받아요. | This JSON is incomplete or invalid. |
| 영어는 sentence case | Key viewer settings | Average KPS Graph |
| 영어는 짧고 자연스럽게, 축약형. 부탁할 게 없으면 Please 없음 | Couldn't open the file. | Please restart ADOFAI (알림 제목) |
| 영어 개수는 단수·복수 | 1 element / 3 elements | 3 element(s) |
| 그 언어의 말로 | 키 제한 | 키 리미터 |
| 영어는 옮기지 말고 새로 씀 | It goes on as soon as you're connected | Space evenly across · 3 or more |
| 게임 이름은 한국어에서 얼불춤, 영어에서 ADOFAI | 얼불춤 다시 켜기 / Restart ADOFAI | ADOFAI를 다시 켜 주세요 |
| 이름은 ‘ ’ / “ ” | ‘연습’ 프로필을 만들었어요. / Made “Practice”. | '연습' 프로필을 만들었어요. |
| 한 줄의 두 사실은 ` · ` | 요소 3개 · 프리셋 2개 | 요소 3개, 프리셋 2개 |
| 문장은 통째로, 값 자리만 비움. 조각 이어 붙이기 금지 | `$"{name} 모드가 꺼져 있어요"` | `ko + "어요."` |

- 제품 이름은 그대로: Element, ElementNote, ElementNoteMod, TUFReplay, DM Note, GitHub, MapleStory(한국어는 메이플스토리).
- 키 이름은 영어 그대로 써요: Esc, Cmd/Ctrl, Shift. `왼쪽 Alt` / `Left Alt`.
- 오류 문구 원칙: [Toss, 좋은 에러 메시지를 만드는 6가지 원칙](https://toss.tech/article/21021)
