---
paths:
  - "**/Tests/**"
---

# 테스트 (CLAUDE.md §7 의 세부)

실행 방법은 `run-tests` 스킬에 있다.

- **무엇을 테스트하나**
  - 패키지는 `Tests/` 를 반드시 갖는다. 순수 로직은 EditMode, MonoBehaviour 는 PlayMode 로 한다.
  - 게임은 순수 로직과 실제 씬(`Boot`/`Title`/`Game`)을 불러온 PlayMode 로 본다.
- **이름과 asmdef**
  - 테스트 이름은 `<대상>_<조건>_<기대>` 다.
  - asmdef 는 `UnityEngine.TestRunner`·`UnityEditor.TestRunner` 를 참조하고, `nunit.framework.dll` 을 precompiled 로 넣고, `UNITY_INCLUDE_TESTS` 제약을 건다. 본보기는 `core` 의 Tests 다.
- **격리** (본보기: CatVillage `SceneTestBase`)
  - 실제 `persistentDataPath` 와 `PlayerPrefs` 를 건드리지 않는다. 세이브를 쓰는 씬은 열기 전에 임시 폴더의 `SaveSystem` 을 `Services` 에 올린다.
  - 테스트가 끝나면 `timeScale`, 가상 입력 기기, 씬 오브젝트를 되돌린다.
  - 언어는 `en` 으로 고정하고, 기기 언어는 가짜로 끼운다.
- **입력** (실측. 본보기: `SceneTestBase.Controls` 의 스틱·동작 버튼 도우미, `TwoThumbControlsTests`, `HudTouchTests`)
  - `InputTestFixture` 는 쓰지 않는다. 이 버전에서 오류가 난다.
  - 기기는 `InputSystem.AddDevice` 로 더하고 `QueueStateEvent` 로 상태를 넣는다. 두 손가락은 `touchId` 를 달리 준다.
- **할당 검사** (`Is.Not.AllocatingGCMemory()`): 델리게이트를 한 번 미리 부른 뒤에 단언한다. 첫 호출에만 생기는 할당이 섞인다 (실측).
- **배치 모드**
  - 초당 수천 프레임으로 돌고 포커스·일시정지 콜백이 없다. 그래서 프레임 수가 아니라 조건이나 실제 시간으로 기다리고, 수명주기 동작은 공개 메서드를 직접 불러 본다.
  - 정확한 시각을 단언할 때는 `timeScale = 0` 으로 둔다. 다만 그동안 `CatMover` 는 도착하지 않으니, 걸어서 일어나는 일은 시간을 흘려 본다.
  - 화면을 그리는 테스트는 `-nographics` 를 빼고 돌린다.
- 캡처 테스트(`*CaptureTests`)는 `CATVILLAGE_CAPTURE_DIR` 를 주면 그 폴더에 화면을 남긴다. 리뷰어와 사람이 보는 캡처는 이것으로 만든다.
