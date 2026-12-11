# ElementNote 키 미리 넣기

다른 프로그램이 ElementNote의 손 키뷰어 키를 정해 두는 방법입니다. ADOFAI Mod Manager의
처음 설정은 Element를 설치한 직후, ElementNote가 한 번도 실행되지 않았을 때 이 방법으로
플레이어가 고른 키를 넘깁니다.

## 동작 방식

ElementNote 데이터 폴더에 `pending-keys.json`을 둡니다.

- macOS: `~/Library/Application Support/io.github.kgh1113.elementnote/`
- Windows: `%APPDATA%\io.github.kgh1113.elementnote\`

```json
{ "tab": "hand-10k", "keys": ["TAB", "1", "2", "E", "P", "EQUALS", "BACKSPACE", "BACKSLASH",
  "SPACE", "21"], "foot": "foot-0k" }
```

ElementNote는 다음에 시작할 때 그 탭의 키를 이 목록으로 바꾸고, 그 탭을 손 키뷰어로
보여 줍니다. `foot`이 있으면 그 탭을 발 키뷰어로 보여 줍니다(키는 그대로). 그런 다음
저장하고 파일을 지웁니다. 처음 실행이면 기본 키뷰어(손 16K, 발 4K)를 만든 다음에
적용하므로 폰트와 배치는 처음 설치 그대로입니다.

- `tab`은 손 키뷰어 탭이어야 합니다. 처음 설치에는 `hand-4k`, `hand-8k`, `hand-10k`,
  `hand-12k`, `hand-16k`가 있습니다.
- `keys`의 개수는 그 탭의 키 개수와 같아야 하고, 순서는 탭의 키 위치 순서입니다.
- 키 이름은 ElementNote가 쓰는 이름입니다(`apps/element-note/src/renderer/utils/core/KeyMaps.ts`의
  `globalKey`). 예: `E`, `EQUALS`, `LEFT CTRL`, 오른쪽 Alt는 `21`, 오른쪽 Ctrl은 `25`.
- `foot`은 선택 사항이고 발 키뷰어 탭이어야 합니다(`foot-0k`~`foot-8k`).
- 손 키와 발 탭은 따로 확인합니다. 맞지 않는 쪽만 로그에 남기고 건너뛰며, 파일은 다음
  시작을 막지 않도록 지웁니다.
- ElementNote가 켜져 있는 동안 쓴 파일은 다음 시작 때 적용됩니다.

구현: `apps/element-note/src-tauri/src/state/pending_keys.rs`.
