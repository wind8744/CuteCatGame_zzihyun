---
name: ios-sim-check
description: CatGames 게임을 iOS 시뮬레이터 빌드로 만들어 직접 둘러보고 뒷정리까지 한다. 마일스톤 병합 전 확인, 화면이 바뀐 단계의 실제 화면 확인에 쓴다.
---

# iOS 시뮬레이터로 둘러보기

사용자는 실제 아이폰이 없다. 기기 확인은 이것으로 한다.

명령의 `<Game>` 은 게임 폴더다: `CatVillage`, `CatMakja`, `CatGolf`, `CatPool`.

1. **시뮬레이터 패널을 먼저 연다.** iOS 시뮬레이터 도구의 `attach` 를 부른다 (빌드하는 동안 사용자가 볼 수 있게).
2. **디스크를 본다.** 빌드 하나가 DerivedData 로 약 4 GB 를 쓴다. 여유가 5 GB 아래면 사용자에게 묻는다 (CLAUDE.md §10).
3. **Xcode 프로젝트를 뽑는다.** `CatGames > Build iOS (Simulator)` (`CatGames.<Game>.Editor.IosBuild.BuildSimulator`). 열린 에디터가 있으면 `unity command` 로, 없으면 배치 모드 `-executeMethod` 로 부른다. 이 메뉴가 활성 플랫폼을 iOS 로 바꿨다가 되돌린다. iOS 로 바꾼 뒤 빌드해야 Addressables(현지화 표, 글꼴)가 실린다 (실측).
4. **빌드한다.**
   ```bash
   xcodebuild -project Games/<Game>/Builds/iOS-Simulator/Unity-iPhone.xcodeproj -scheme Unity-iPhone -sdk iphonesimulator -configuration Debug -derivedDataPath "$TMPDIR/catgames-dd-<Game>" CODE_SIGNING_ALLOWED=NO build > "$TMPDIR/xcodebuild-<Game>.log" 2>&1; tail -5 "$TMPDIR/xcodebuild-<Game>.log"
   ```
5. **설치하고 둘러본다.** 시뮬레이터 도구의 `launch` 로 `.app` 을 띄운다. 그 마일스톤의 완료 기준과 "사람이 확인할 것"을 차례로 해 보고 캡처를 남긴다. 첫 화면에 `No translation found` 가 없는지, 노치와 둥근 모서리에 UI 가 걸리지 않는지 함께 본다.
6. **뒷정리를 한다.**
   - 빌드가 바꾼 URP 설정 두 파일을 되돌린다 (`git status` 로 확인하고 `git checkout -- <파일>`). CatGolf 는 빌드가 스스로 되돌린다.
   - `Games/<Game>/Builds/iOS-Simulator` 와 `$TMPDIR/catgames-dd-<Game>` 를 지운다.
   - 시뮬레이터에서 앱을 지운다.
7. 본 것과 캡처, 고친 것을 마일스톤 문서의 진행 기록에 적는다.

## 키보드 시험용 맥 빌드 (시뮬레이터는 키보드를 받지 않는다)

- `CatGames > Build macOS (Key test)` (`MacKeyTestBuild.BuildKeyTest`) 가 `Games/CatVillage/Builds/macOS-KeyTest/Cat Village KeyTest.app` 을 만든다. 번들 id `com.catgames.catvillage.keytest` 라서 저장은 `~/Library/Application Support/com.catgames.catvillage.keytest/` 로 가고 실제 저장과 겹치지 않는다 (실측). 번들 id·제품 이름을 바꾸지 않은 맥 빌드는 켜지 않는다.
- 뒷정리는 위 6 과 같다: URP 설정 두 파일을 `git checkout`. 켰다면 앞뒤로 실제 저장 폴더의 수정 시각을 견준다.
- 앱은 앞에 있을 때만 돈다 (크림색 빈 화면이면 눌러 앞으로). `CatLog` 는 `CATGAMES_DEV_BUILD=1` 로 뽑은 개발 빌드에서만 `~/Library/Logs/CatGames/Cat Village KeyTest/Player.log` 에 남는다.
