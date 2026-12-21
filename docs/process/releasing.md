# 릴리스

CI는 main으로 보내는 PR에서 버전과 셸·PowerShell 스크립트를 검사합니다. 게임 DLL을 참조하는 모드는 게임이 설치된 Mac에서 빌드합니다. 푸시 전에 `./scripts/run.sh mod-check`를 실행하세요.

## 순서

1. **dev에서 버전 올리기.**

   ```bash
   ./scripts/run.sh version 0.3.0
   ./scripts/run.sh version
   ```

   릴리스 노트를 직접 쓰려면 `docs/releases/0.3.0.md`를 추가합니다. 없으면
   GitHub이 PR 목록으로 만듭니다.

2. **dev에서 main으로 PR.** CI가 통과하면 merge합니다.

3. **게시.**

   ```bash
   git switch main && git pull --ff-only
   ./scripts/run.sh release
   ```

   - main이 origin/main과 같고 작업 트리가 깨끗한지, `vX.Y.Z` 태그와 릴리스가
     아직 없는지 확인합니다.
   - C# 테스트를 돌리고, 모드를 Release로 빌드해 `Element-macos.zip`,
     `Element-windows.zip`, `Element.latest.json`을 만듭니다. 1.x 업데이터가
     읽는 `Element.update.json`은 2.0.1 릴리스의 것을 받아 그대로 올립니다
     ([1.x에서 올 때](../features/auto-update.md#1x에서-올-때)).
   - 초안 릴리스로 올리고 크기를 확인한 뒤, 게시할지 묻습니다(`--yes`로
     생략). 게시 후 `releases/latest/download/Element.latest.json`이 새
     버전을, `Element.update.json`이 2.0.1을 가리키는지 확인합니다.

   대답하지 않고 초안으로 남겼다면 GitHub에서 확인한 뒤
   `gh release edit vX.Y.Z --draft=false --latest`로 게시합니다.

Windows에서 시험할 압축 파일은 `./scripts/run.sh windows-install`로 만듭니다.
