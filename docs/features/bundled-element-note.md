# 모드에 포함된 ElementNote

모드 릴리스 패키지는 OS별로 나뉘고, 각 패키지에 그 OS용 ElementNote가 들어
있습니다. 게임을 한 번 켜면 앱이 PC에 설치되어 macOS는 Launchpad·Spotlight,
Windows는 시작 메뉴에서 게임 없이도 열 수 있습니다. **일반 → ElementNote 자동
열기/닫기**(기본값 켜짐)를 켜 두면 게임을 켤 때 앱이 열리고, 게임을 끄면 앱도
닫힙니다.

| 패키지 | 들어 있는 것 |
|---|---|
| `Element-macos.zip` | 모드 DLL, macOS 네이티브 라이브러리, `Mac` 폰트, `ElementNote/macos/ElementNote.app.zip` |
| `Element-windows.zip` | 모드 DLL, `ElementGameWebView.dll`(스모크 테스트 통과본), `Windows` 폰트, `ElementNote/windows/` |

모두 버전 폴더 `Runtime/versions/<버전>/` 안에 있습니다([자동 업데이트](auto-update.md)).
모드가 업데이트되면 새 버전 폴더의 앱이 다음에 게임을 켤 때(앱이 닫혀 있으면)
설치됩니다.

## 게임을 켤 때

`ElementNoteAppLauncher`가 게임 스레드 밖에서 다음을 처리합니다. 자동 열기/닫기를
꺼도 1·2·3은 게임을 켤 때마다 한 번 합니다.

1. 이미 실행 중이면 아무것도 하지 않습니다. 실행 중인 앱은 바꿔 끼울 수 없어서,
   업데이트는 앱이 닫힌 채로 게임을 켤 때 적용됩니다. macOS는
   `pgrep -x element-note`, Windows는 `element-note` 프로세스 이름으로 확인합니다.
2. 실행 중인 버전 폴더의 앱을 고정된 위치에 설치합니다. 모드 빌드가 바뀌었거나
   설치된 앱이 없을 때만 다시 복사하며(`.stamp`의 크기·수정 시각 비교), 새 폴더를
   다 만든 뒤 바꿔 끼웁니다. stamp와 임시 폴더는 앱 폴더가 아닌
   `io.github.kgh1113.element` 데이터 폴더에 둡니다.
   - macOS: `~/Applications/ElementNote.app`. Launchpad·Spotlight에 나옵니다.
     `ditto -x -k --noqtn`으로 풀어서 실행 권한과 서명이 유지됩니다. 1.0.0이
     설치한 `~/Library/Application Support/io.github.kgh1113.element/ElementNote.app`은
     새 위치에 설치한 뒤 지웁니다.
   - Windows: `%LOCALAPPDATA%\io.github.kgh1113.element\ElementNote`.
     방화벽 규칙이 경로를 기억하므로 위치는 1.0.0 그대로입니다.
3. Windows는 시작 메뉴에 `ElementNote` 바로 가기가 없으면 만듭니다
   (`%APPDATA%\Microsoft\Windows\Start Menu\Programs\ElementNote.lnk`). 한글 등
   비ASCII 사용자 폴더가 깨지지 않도록 WScript.Shell 대신 IShellLinkW로 쓰며,
   잠깐 뜨는 PowerShell 프로세스에서 처리합니다. 실패하면 경고만 남기고 앱은
   그대로 엽니다. 지운 바로 가기는 다음에 게임을 켤 때 다시 생깁니다.
4. 자동 열기/닫기가 켜져 있으면 `--launched-by-game`으로 실행합니다. macOS는
   `open -g`라 게임이 앞에 남습니다. Windows Release는 관리자 권한을 요구하므로
   ShellExecute로 실행하고 UAC 확인 창이 뜹니다. 거절하면 경고만 남기고 넘어갑니다.

모드 폴더에서 바로 실행하지 않는 이유: Windows는 실행 중인 exe가 잠겨 모드
업데이트를 막고, macOS는 일반 zip 해제에서 실행 권한이 빠집니다. 위치가
고정되어 있어 앱 설정도 그대로 유지됩니다. macOS 앱은 번들 ID만 확인하는
서명이라, 위치가 바뀌어도 손쉬운 사용·입력 모니터링 권한이 이어집니다.

시작 메뉴·Launchpad에서 연 앱은 사용자가 직접 연 앱이라 창이 바로 열리고,
게임을 꺼도 닫히지 않습니다.

## 앱 쪽 동작

`--launched-by-game`으로 실행된 앱은:

- Windows는 설정 창을 작업 표시줄에 최소화한 채, 게임의 포커스를 가져가지 않고
  시작합니다. 작업 표시줄 버튼을 누르면 창이 열리고, 트레이 아이콘은 만들지
  않습니다. macOS는 창 없이 메뉴 막대 아이콘으로 시작하며, Dock 아이콘을 눌러도
  설정 창이 열립니다. 저장된 창 상태는 바꾸지 않습니다.
- 게임이 다시 실행을 요청해도(단일 인스턴스) 창을 띄우지 않습니다. 시작
  메뉴·Launchpad에서 다시 열면 창이 열립니다.
- 게임 연결이 한 번 된 뒤 5초 넘게 끊기면 스스로 종료합니다. 게임 재시작이나
  모드 재로드는 그 안에 다시 연결됩니다.

앱은 게임이 모드를 불러오는 중에 연결되므로, 게임이 키 프로필에 5초 안에
답하지 못하면 같은 프로필을 5초마다 다시 보냅니다(모드는 같은 revision을
duplicate로 확인).

설정 **보여 줄 곳**의 **얼불춤 안**은 기본으로 켜져 있어, 처음 실행할 때부터 게임 내
키뷰어가 나옵니다. OBS 방송 화면을 켤 필요는 없습니다. 게임 내 키뷰어만 쓸 때 앱은 이
PC 안(127.0.0.1)에서만 키뷰어 페이지를 내주므로 Windows 방화벽이 묻지 않습니다.

**OBS 방송 화면**을 켜면 같은 네트워크의 다른 PC에서도 볼 수 있게 열립니다. Windows에서
앱 위치가 새로 바뀐 뒤 처음 켤 때 Windows 방화벽이 네트워크 접근을 묻습니다. 같은 PC의
OBS만 쓴다면 취소해도 되고, 다른 PC의 OBS에서 볼 때만 허용이 필요합니다. 이전 버전에서
쓰던 설정은 그대로 이어받으므로, 예전 기본값대로 OBS가 켜져 있던 설치는 끌 때까지 켜진
채로 남습니다.

사용자가 직접 연 앱은 게임을 꺼도 닫히지 않습니다. 옵션을 꺼도 이미 게임이 연
앱은 게임과 함께 닫힙니다.

## 패키징

```bash
./scripts/run.sh windows-webview-check   # Windows 게임 내 키뷰어 DLL (데스크톱 스모크 테스트)
./scripts/run.sh dmnote-windows-build    # Windows PC에서 ElementNote 포터블 빌드 (입력 조작 없음)
./scripts/run.sh package                 # macOS에서 실행, macOS 앱은 직접 빌드
```

- `package`는 macOS에서만 실행합니다. macOS 앱은 지금 앱 소스(커밋하지 않은
  변경 포함)로 만든 빌드가 있으면 재사용하고, 없으면
  `npm run desktop:build:mac`으로 빌드합니다.
- Windows 앱은 `dmnote-windows-build`가 커밋된 `apps/element-note`,
  `package.json`, `package-lock.json`만 `git archive`로 보내 Windows PC에서
  `npm run desktop:build:windows`로 빌드합니다. 커밋하지 않은 앱 변경이 있으면
  거부합니다. ASIO 오디오 백엔드가 bindgen을 쓰므로 그 PC에 LLVM이 필요합니다
  (`winget install LLVM.LLVM` 한 번, 또는 `LIBCLANG_PATH`). Node 22는 없으면
  빌드 캐시에 받아 씁니다.
- 릴리스(`./scripts/run.sh release`)는 두 OS 앱 모두 main의 CD 빌드를
  씁니다([릴리스](../process/releasing.md)).
- CD는 Windows 포터블 zip을 `element-note-windows-portable` 아티팩트로
  올립니다. 로컬 `package`에서 이를 쓰려면 `ELEMENT_DMNOTE_WINDOWS_ZIP`,
  앱 없이 패키징하려면 `ELEMENT_SKIP_DMNOTE=1`을 지정합니다.
- `ELEMENT_PACKAGE_PLATFORMS=macos`처럼 OS를 지정하면 그 OS의
  패키지만 만듭니다(테스트용).
- 로컬 `install`/`build`는 macOS 앱도 함께 설치합니다. 앱 소스가 바뀐 뒤 처음
  설치할 때만 다시 빌드합니다(몇 분). 앱이 바뀌지 않았으면 모드 폴더의 zip도
  그대로 두어, 게임이 앱을 다시 설치하지 않습니다.
- `windows-install`은 Windows PC에 접속하지 않고
  `build/Element-windows-install.zip`을 만듭니다. 커밋된 앱 소스로
  CD가 만든 Windows 앱(main merge나 `gh workflow run cd.yml --ref dev`)을
  `gh`로 받아 넣습니다. 그런 빌드가 아직 없으면 앱 없이 만들고, 그 PC의
  `Install.ps1`이 이미 있던 앱을 유지합니다. Windows 게임 내 키뷰어도 이
  Mac에 현재 소스의 빌드가 없으면 CD에서 받습니다.
- `ELEMENT_SKIP_DMNOTE=1`이면 `install`과 `windows-install`도 앱을
  새로 넣지 않습니다.

Windows 앱은 Fixed WebView2 런타임을 넣지 않고 시스템의 Evergreen 런타임을
씁니다. 게임 내 키뷰어도 같은 런타임을 사용합니다. 런타임이 없으면 앱은 창을
만들기 전에 설치를 묻는 메시지 상자를 띄우고 종료합니다. **예**를 누르면 브라우저가
Microsoft의 설치 파일을 받습니다. 게임이 연 경우에도 상자가 게임 뒤에 숨지 않도록
맨 앞에 띄웁니다. 문구는 앱에 저장된 언어를 따르고, 처음 실행이면 Windows 표시
언어를 따릅니다(한국어·영어).

## 라이선스

ElementNote는 GPL-3.0-only입니다. 모드 패키지에는 별개 프로그램으로 함께 들어
있으며, 앱 안에 라이선스와 고지 파일이 있습니다(macOS는 `Contents/Resources`,
Windows는 `ElementNote/windows/`). 소스는 이 저장소의 `apps/element-note`입니다.
