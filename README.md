<img src="docs/media/banner.png" alt="Element: 텍스트 편집 화면과 키뷰어, 오버레이 요소 사이로 커서가 Element 글자를 끌어 옮기는 모습" width="100%">

<p align="center">
얼불춤(A Dance of Fire and Ice) 오버레이·편의 기능 모드입니다.<br>
판정·정확도·BPM을 원하는 자리에 놓고, 키뷰어를 게임 화면 안에 띄웁니다.
</p>

## 쇼케이스

<table>
<tr>
<td width="50%" valign="top">
<video src="https://github.com/user-attachments/assets/bd995000-da71-4dc4-a5fd-3e5292c24df6" controls width="100%"></video>
<br><b>게임플레이</b> · 에디터 편의 기능, 판정 표시, 행성 꾸미기
</td>
<td width="50%" valign="top">
<video src="https://github.com/user-attachments/assets/1a4a0234-938e-403c-8387-9fdea7e19432" controls width="100%"></video>
<br><b>이펙트</b> · 프리셋 카드 한 번으로 이펙트 정리
</td>
</tr>
<tr>
<td width="50%" valign="top">
<video src="https://github.com/user-attachments/assets/a0d8aa55-0767-4038-b3a3-9e25380ce0b3" controls width="100%"></video>
<br><b>일반</b> · 설정 단축키, 움직임 줄이기
</td>
<td width="50%" valign="top">
<video src="https://github.com/user-attachments/assets/4f5fe5dd-5a8a-4a57-a0fe-0f2ce8fcd394" controls width="100%"></video>
<br><b>오버레이</b> · 요소 추가와 배치, 하이라이트 색
</td>
</tr>
</table>

## 기능

<table>
<tr>
<td width="33%" valign="top">

### 텍스트와 도형
진행도·정확도·콤보에 따라 글자와 도형의 크기·색·투명도를 바꿀 수 있습니다. 연속 XPerfect 수 같은 기록은 여러 요소가 저장공간으로 공유하고 프리셋과 함께 내보낼 수 있습니다. [자세히](docs/features/overlay-elements.md)

</td>
<td width="33%" valign="top">

### 끌어서 배치
드래그로 이동하고, 글자와 도형의 크기는 편집 화면에서 정합니다. 크기가 바뀔 때 고정할 점도 고릅니다. 여러 요소를 한 번에 골라 옮기고 정렬하며, 정렬선과 간격 맞춤, 실행 취소·다시 실행을 지원하고, 해상도가 바뀌어도 배치가 유지됩니다. **순서** 패널에서 카드를 끌어 무엇이 앞에 보일지 정하고, 요소를 묶음으로 묶어 함께 다룹니다. 얼불춤의 Alpha Build·판정선과 에디터의 Otto·No Fail·난이도 버튼도 옮기거나 숨깁니다. [자세히](docs/features/overlay-elements.md#order-and-groups)

</td>
<td width="33%" valign="top">

### [게임 내 키뷰어](docs/features/key-viewer.md)
키와 그래프를 배치하고 키를 눌러 색과 노트 흐름을 확인합니다. DM Note와 ElementNote의 JSON 파일에서 키뷰어를 가져올 수 있습니다.

</td>
</tr>
<tr>
<td valign="top">

### 이펙트 제거
23가지 이펙트를 하나씩 켜고 끌 필요 없이 프리셋 카드 한 번으로 바꿉니다. **모두 제거** · **필터 제거** · **타일만 남기기**를 그대로 쓰거나 원하는 조합을 저장하세요. 프리셋마다 단축키를 지정하면 플레이 중이 아닐 때 바로 바꾸고, 한 번 더 누르면 끕니다. 원본 레벨은 바뀌지 않습니다.

</td>
<td colspan="2" valign="top">

### 게임플레이
- **행성 꾸미기**: 불·얼음·바람 행성의 공·꼬리·고리 색과 불투명도를 바꿉니다.
- **에디터 편의 기능**: 선택 구간의 각도·박자·타일 수·시간 표시, 정밀 회전, 타일을 뒤집거나 돌릴 때 이벤트 좌표 함께 맞추기.
- **판정 표시**: 빠름·느림·놓침·과부하 등 보고 싶지 않은 판정 문구와, 타일에 남는 X·해골 표시를 골라 숨깁니다. 경쟁 모드에서는 얼불춤의 판정 텍스트 숨기기와 함께 바뀝니다.
- **판정 제한**: 허용할 판정을 고르고, 다른 판정이 나오면 실패하거나 바로 재시작합니다. [자세히](docs/features/judgment-limit.md)
- **채터 블로커**: 스위치가 튀어 한 번 누른 키가 두 번 입력되는 것을 막습니다. 기본으로 켜져 있습니다.

</td>
</tr>
</table>

그 밖에 [프로필](docs/features/profiles.md)(오버레이·이펙트·게임플레이·키뷰어 묶음을 바꿔 쓰고 파일로 내보내기·가져오기), [자동 업데이트](docs/features/auto-update.md)(게임을 켤 때 새 버전 적용), 녹화 모드(게임 HUD와 오버레이 한 번에 숨기기), [OrbitRender 렌더](docs/features/orbitrender.md)(리플레이 영상에 오버레이와 키뷰어 포함), [TUFReplay 기록](docs/features/tufreplay.md)(리플레이와 영상에 그 플레이의 시도 횟수와 키 카운트), [다른 모드의 요소](ElementKit/README.md)(ElementKit을 쓰는 모드가 더한 값과 오버레이 요소도 Element에서 배치·편집), macOS 트랙패드 제스처, [Element 키뷰어의 키만 입력받기](docs/features/key-viewer.md#키-리미터), 하이라이트 색 변경, 움직임 줄이기, 얼불춤의 언어를 따르는 한국어·영어 UI를 지원합니다.

ElementChat을 따로 설치하면 채널 주소 한 번으로 YouTube 실시간 채팅을 띄우고 TUFReplay에서 다시 볼 수 있습니다.

## 시작하기

**필요한 것:** A Dance of Fire and Ice · [UnityModManager](https://github.com/newman55/unity-mod-manager) 0.27 이상 · Harmony

[최신 릴리스](https://github.com/KGH1113/Element/releases/latest)에서 `Element-macos.zip` 또는 `Element-windows.zip`을 받아, 압축을 푼 `Element` 폴더를 얼불춤의 `Mods` 폴더에 넣습니다. 이후 버전은 게임을 켤 때 자동으로 설치됩니다.

소스에서 빌드하려면 게임이 설치된 PC에서:

```bash
git clone https://github.com/KGH1113/Element.git
cd Element

cp .env.example .env        # ADOFAI_DIR 등 내 PC에 맞게 수정
./scripts/run.sh build      # 모드 빌드 후 Mods/Element에 설치
```

게임에서 **왼쪽 <kbd>Ctrl</kbd> + <kbd>F9</kbd>** (macOS는 <kbd>⌃</kbd> + <kbd>F9</kbd>)을 누르면 설정 화면이 열립니다.

**오버레이 → 요소 추가 → 키뷰어**로 추가한 뒤 키뷰어를 더블클릭해 편집합니다.

## 단축키

| 동작 | Windows | macOS |
| --- | --- | --- |
| 설정 화면 열기·닫기 | <kbd>왼쪽 Ctrl</kbd> + <kbd>F9</kbd> | <kbd>왼쪽 ⌃</kbd> + <kbd>F9</kbd> |
| 요소 선택 | <kbd>Tab</kbd> / <kbd>Shift</kbd> + <kbd>Tab</kbd> | 동일 |
| 여러 요소 선택 | 빈 곳 드래그, <kbd>Ctrl</kbd> 또는 <kbd>Shift</kbd> + 클릭·드래그 | 빈 곳 드래그, <kbd>⌘</kbd> 또는 <kbd>Shift</kbd> + 클릭·드래그 |
| 전체 선택 | <kbd>Ctrl</kbd> + <kbd>A</kbd> | <kbd>⌘</kbd> + <kbd>A</kbd> |
| 1px / 10px 이동 | <kbd>←↑↓→</kbd> / <kbd>Shift</kbd> + <kbd>←↑↓→</kbd> | 동일 |
| 크기 조절 | <kbd>+</kbd> / <kbd>-</kbd> | 동일 |
| 저장하고 나가기 | <kbd>Ctrl</kbd> + <kbd>Enter</kbd> 또는 <kbd>Esc</kbd> (취소 버튼만 저장하지 않음) | <kbd>⌘</kbd> + <kbd>Enter</kbd> 또는 <kbd>Esc</kbd> |
| 요소 삭제 | <kbd>Ctrl</kbd> + <kbd>Delete</kbd> | <kbd>⌘</kbd> + <kbd>Delete</kbd> |
| 텍스트 편집 | 텍스트 더블클릭 또는 <kbd>Enter</kbd> | 동일 |
| 실행 취소 / 다시 실행 | <kbd>Ctrl</kbd> + <kbd>Z</kbd> / <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>Z</kbd> | <kbd>⌘</kbd> + <kbd>Z</kbd> / <kbd>⌘</kbd> + <kbd>Shift</kbd> + <kbd>Z</kbd> |
| 묶기 / 풀기 | <kbd>Ctrl</kbd> + <kbd>G</kbd> / <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>G</kbd> | <kbd>⌘</kbd> + <kbd>G</kbd> / <kbd>⌘</kbd> + <kbd>Shift</kbd> + <kbd>G</kbd> |
| 앞으로 / 뒤로 (맨 앞·맨 뒤는 <kbd>Shift</kbd>) | <kbd>Ctrl</kbd> + <kbd>]</kbd> / <kbd>Ctrl</kbd> + <kbd>[</kbd> | <kbd>⌘</kbd> + <kbd>]</kbd> / <kbd>⌘</kbd> + <kbd>[</kbd> |
| 자동 맞춤 잠시 끄기 | <kbd>Alt</kbd> 누르는 동안 | <kbd>⌥</kbd> 누르는 동안 |
| 정밀 회전 (에디터) | <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>,</kbd> <kbd>.</kbd> | <kbd>⌘</kbd> + <kbd>⌥</kbd> + <kbd>,</kbd> <kbd>.</kbd> |

플레이 중에는 리듬 입력과 겹치지 않도록 이동·크기 조절 키에 <kbd>Ctrl</kbd>(macOS는 <kbd>⌘</kbd>)을 함께 누릅니다.

## 구조

```mermaid
flowchart TB
    subgraph game["A Dance of Fire and Ice"]
        tr["TUFReplay"]
        mod["Element"]
        view["게임 내 키뷰어"]
    end
    tr -->|리플레이·렌더 ReplayApi| mod
    mod -->|오버레이| view

    classDef accent fill:#ba712b,stroke:#ba712b,color:#fff
    class mod accent
```

## 플랫폼

| 플랫폼 | 게임 내 키뷰어 |
| --- | --- |
| macOS 11 이상 | 지원 |
| Windows 10 이상 | 지원 |
| Linux | 미지원 |

데스크톱 앱의 키뷰어를 게임 안에서도 쓰려면 별도 모드 [ElementNoteMod](https://github.com/KGH1113/ElementNote/releases/latest)를 설치하세요.

## 라이선스

| 범위 | 라이선스 |
| --- | --- |
| 저장소 루트 (아래 예외 제외) | source-available proprietary. 개인·비상업적 공식 빌드 사용과 공식 저장소 기여 준비만 허용. [`LICENSE.md`](LICENSE.md) |
| 서드파티 코드·폰트·자산 | 각 고유 조건. [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) |

기여는 [`CONTRIBUTING.md`](CONTRIBUTING.md)와 [`CONTRIBUTOR_AGREEMENT.md`](CONTRIBUTOR_AGREEMENT.md)를 먼저 읽어 주세요.
