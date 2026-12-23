# 자동 업데이트

게임을 켤 때 모드가 GitHub의 최신 릴리스를 확인하고, 새 버전을 받아 그
실행에서 바로 적용합니다.
**일반 → 자동 업데이트**에서 끌 수 있고, 같은 줄에 이번 실행의 결과가 표시됩니다.

## 설치된 모드 구조

```text
Mods/Element/
  Info.json                     UMM 진입점: 현재 버전의 런처
  Settings.xml                  모드 설정 (업데이트해도 그대로)
  UpdateSettings.json           자동 업데이트 설정 (없으면 켜짐)
  Attempts.dat                  맵별 시도 횟수 (업데이트해도 그대로)
  Bests.dat                     맵별 최고 진행도 (업데이트해도 그대로)
  Backups/                      프로필 가져오기·삭제 전 설정 백업 (업데이트해도 그대로)
  Runtime/state.json            Current · Previous · Trial · Failed
  Runtime/launchers/<v>/        Element.Launcher.dll
  Runtime/versions/<v>/         모드 DLL, 업데이터, 네이티브 라이브러리, 폰트
```

버전마다 폴더가 따로 있어서 실행 중인 파일을 덮어쓰지 않습니다. Windows의
파일 잠금도 생기지 않습니다.

## 게임을 켤 때

1. UMM이 `Info.json`의 런처를 불러옵니다. 런처는 `state.json`을 읽고, 지난
   실행이 남긴 문제를 고칩니다. 끝나지 않은 Trial은 실패로 기록하고, 망가진
   Current는 Previous로 되돌립니다.
2. 현재 버전 폴더의 업데이터가 `releases/latest/download/Element.latest.json`을
   받습니다(5초 제한). 더 새 버전이 있으면 그 태그의 `Element-<os>.zip`을
   받아 크기와 SHA-256을 확인하고, 그 버전 폴더만 풀어 둡니다.
3. 시작부터 20초 안에 설치가 끝나면 그 버전을 Trial로 불러옵니다. 성공하면
   Current로 올리고(이전 버전은 Previous), `Info.json`이 새 런처를 가리키게
   합니다. 다음 실행부터 새 런처가 쓰입니다.
4. 20초를 넘기면 지금 버전으로 게임을 시작하고 다운로드는 백그라운드에서
   계속합니다. 다음 실행에서 받아 둔 버전을 바로 적용합니다.
5. 새 버전의 `Main.Load`가 실패하면 그 버전을 `Failed`에 넣고 지웁니다. 실패한
   버전은 다시 받지 않으며, 게임을 다시 켜면 이전 버전이 실행됩니다.

오프라인이면 매니페스트 요청이 5초 안에 실패하고 지금 버전으로 시작합니다.
GitHub에 릴리스가 없거나 매니페스트가 없으면 업데이트할 것이 없는 것으로
봅니다. 응답이 `github.com`·`*.githubusercontent.com` 밖으로 리디렉션되면
받지 않습니다.

## 버전 사이의 약속

새 런처는 다음 실행에서야 쓰이므로, 업데이트는 항상 **이전 버전의 런처와
업데이터**가 수행합니다. 그래서 아래 계약은 바꾸지 않습니다.

- 런처 → 업데이터: `Element.Updater.EntryPoint.Resolve(ModEntry, string)`에
  JSON 요청을 넘기고 JSON 결과를 받습니다.
- 런처 → 모드: 버전 폴더 `Info.json`의 `AssemblyName`·`EntryMethod`
  (`Element.Main.Load(ModEntry)`).
- 매니페스트의 `schemaVersion: 1` 형식과 패키지 안의
  `Element/Runtime/versions/<v>/` 위치.

## 1.x에서 올 때

1.0.0~1.6.0의 업데이터는 `Element.update.json`을 읽고, 버전 폴더에 AdofaiIpc
파일(`AdofaiIpc.Contracts.dll`, `AdofaiIpc.Loader.dll`, `ipc/AdofaiIpc.Runtime.dll`,
`ipc/manifest.json`)이 없으면 설치하지 않습니다. 2.0부터는 IPC를 쓰지 않으므로
2.0.0은 1.x에서 자동으로 받아지지 않았습니다.

- **2.0.1이 다리입니다.** 2.0.1 패키지에만 1.6.0의 AdofaiIpc 파일이 들어
  있습니다. 2.0은 이 파일을 쓰지 않습니다.
- **`Element.update.json`은 늘 2.0.1입니다.** 이후 릴리스도 2.0.1의
  `Element.update.json`을 그대로 다시 올립니다. 2.0.1부터의 업데이터는
  `Element.latest.json`을 읽습니다.
- 그래서 1.x는 2.0.1로, 2.0.1은 다음 실행에서 최신 버전으로 넘어갑니다.
  2.0.0을 직접 설치한 경우도 2.0.1을 거칩니다.
- 다리 버전과 파일 체크섬은 `scripts/lib/update-bridge.sh`에 있습니다.

모드는 버전 폴더(`Main.RuntimePath`)에서 폰트와 네이티브 라이브러리를 읽습니다. 설정은 모드 루트(`Main.Path`)에 둡니다.

## 다른 모드와 함께 쓰는 소스

런처와 업데이터의 소스에서 Element만의 것은 `Element.Updater/Shared/ModIdentity.cs`
하나입니다(이름, 릴리스 주소, 매니페스트, 예전 파일). ElementKit으로 만든 모드는
`Element.Launcher/Launcher.projitems`와 `Element.Updater/Updater.projitems`를 가져오고 자기
`ModIdentity.cs`를 넣으면 같은 방식으로 업데이트됩니다. ElementNoteMod가 이렇게 합니다.

그런 모드에만 쓰이는 규칙이 업데이터에 두 가지 있습니다. 매니페스트의 `elementKit`이
실행 중인 Element의 ElementKit보다 높은 릴리스는 받지 않고 기다립니다. Element가 방금
GitHub에 닿지 못했으면 다시 묻지 않습니다.

ElementNote 저장소의 `./scripts/run.sh update-check`는 이 런처와 업데이터를 진짜
UnityModManager로 여러 번 켜 봅니다. 게임 없이 업데이트, 롤백, 끊긴 네트워크를 확인합니다.

## ElementNoteMod 1.0.0 올리기

ElementNoteMod 1.0.0은 업데이터 없이 나와서 스스로는 새 버전을 받지 못합니다. Element가
게임을 켤 때 이런 설치를 찾으면(`Info.json`이 런처를 가리키지 않음) 업데이터가 있는 최신
릴리스를 백그라운드에서 받습니다. 새 버전을 `Mods/ElementNoteMod/Runtime`에 넣고
`Info.json`을 마지막에 바꾸므로, 실행 중인 1.0.0과 플레이어의 `Settings.xml`,
`Profiles/`는 건드리지 않습니다. 다음 실행부터 새 버전이 켜지고 그 뒤로는 스스로
업데이트합니다.

플레이어에게는 알리지 않고 UMM 로그에 한 줄만 남깁니다. 실패하면 다음 실행에서 다시
합니다. Element의 자동 업데이트를 껐거나 개발 빌드면 하지 않습니다. 코드는
`Application/ElementNoteMod/ElementNoteModUpgrade.cs`이고, 1.0.0을 쓰는 사람이 없어지면
지웁니다.

## 개발 빌드

`./scripts/run.sh build`/`install`, `windows-install`로 설치한 버전에는
`.development` 표시가 붙어 스스로 업데이트하지 않습니다. 설치할 때마다
`Runtime/state.json`을 새로 쓰고 다른 버전 폴더는 지웁니다.

업데이터를 직접 시험하려면:

1. `ELEMENT_INSTALL_UPDATABLE=1 ./scripts/run.sh build`로 표시 없이 설치합니다.
2. 버전을 올려 패키지를 만들고(`./scripts/run.sh version 0.2.1`,
   `ELEMENT_PACKAGE_PLATFORMS=macos ./scripts/run.sh package`),
   버전을 되돌립니다.
3. GitHub과 같은 경로로 로컬 서버를 엽니다:
   `<root>/releases/latest/download/Element.latest.json`,
   `<root>/releases/download/v0.2.1/Element-macos.zip`.
4. 설치된 모드의 `UpdateSettings.json`에 `"Source": "http://127.0.0.1:<port>/releases/"`를
   넣고 게임을 켭니다. 루프백 HTTP 주소만 받아들입니다.
5. 끝나면 `UpdateSettings.json`을 지우고 `./scripts/run.sh install`로 되돌립니다.

## 한계

- 프리릴리스(`0.3.0-beta.1`)는 GitHub의 latest가 아니므로 자동으로 받지 않습니다.
- Linux용 패키지는 없어서 Linux에서는 확인하지 않습니다.
- 무결성은 같은 릴리스의 SHA-256으로 확인합니다. 별도 서명은 없습니다.
- 새 버전의 런처는 Trial에서 시험되지 않고 다음 실행부터 쓰입니다. 런처 자체가
  시작하지 못하는 릴리스는 롤백할 수 없어 다시 설치해야 하므로, 런처
  (`Element.Launcher`)를 바꾼 릴리스는 위의 로컬 서버 방법으로 게임에서
  두 번 실행해 확인한 뒤 게시합니다.
