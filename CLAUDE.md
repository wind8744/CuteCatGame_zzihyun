# Cat Games 모노레포

귀여운 고양이가 나오는 **장르가 서로 다른 모바일 게임**을 여러 개 만드는 Unity 저장소다. 이 문서는 매 작업에 통째로 읽히므로 짧게 유지한다. 규칙을 하나 더할 때는 낡은 규칙을 하나 빼는지 본다. 자세한 근거는 `Docs/adr/` 와 게임 문서(`Docs/<Game>.md`)에 둔다.

## 1. 핵심 원칙

1. **게임 1개 = Unity 프로젝트 1개** (`Games/<CatName>/`). 게임끼리 씬을 섞지 않는다.
2. **공통 코드는 로컬 UPM 패키지** (`Shared/com.catgames.*`). 복사하지 않는다. 두 게임이 같은 코드를 쓰게 되면 패키지로 올린다.
3. **고양이는 공통 자산.** `CatDefinition`, 스킨, 애니메이션 규격은 `com.catgames.cats` 에서만 관리한다.
4. **데이터는 ScriptableObject, 로직은 C#, 배치는 Prefab.** 밸런스 숫자를 코드에 박지 않는다.
5. **모바일 우선.** 구형 iPhone 기준으로 GC 할당, 드로우콜, 텍스처 메모리를 의식한다.

## 2. 구조

```
Cat/
├── UNITY_VERSION            # 모든 프로젝트가 쓰는 Unity 버전 (한 줄)
├── Shared/com.catgames.{core,cats,ui,services}/   # Runtime/ Editor/ Tests/ Documentation~/ + package.json, CHANGELOG.md
├── Games/<CatName>/         # 게임별 Unity 프로젝트 (지금은 CatVillage)
├── Art/                     # 원본 작업 파일 (.psd, .aseprite). Unity 가 읽지 않음
└── Docs/                    # 게임 기획서, art-style-guide.md, cat-roster.md, adr/
```

- 패키지 의존은 한 방향: `services → core`, `cats → core`, `ui → core`, `ui → cats`. `core` 는 아무것도 참조하지 않고, 패키지는 게임을 참조하지 않는다.
- 게임 안: 고유 에셋은 전부 `Assets/_Project/` 아래 (`Art/`, `Audio/`, `Data/`, `Localization/`, `Prefabs/`, `Scenes/`, `Scripts/{Runtime,Editor,Tests}/`, `Settings/`). Unity 가 정한 `TextMesh Pro/`, `AddressableAssetsData/` 는 옮기지 않는다. 외부 에셋은 `ThirdParty/` 에 두고 고치지 않는다 (상속·래핑). `Resources/` 는 쓰지 않는다 (동적 로딩은 Addressables).
- 씬은 `Boot`(0번) → `Title` → `Game`.
- `.gitignore` 는 루트에 하나만 둔다.

**공통 패키지 현황.** 아래에 없는 API 는 아직 없다. 필요하면 패키지에 구현하고 테스트를 붙인 뒤 이 줄을 고친다.
- `core`: `Services` 로케이터, `SceneFlow`, `EventBus`, `ISaveable`/`SaveSystem`, `CatLog`. 예정: 풀링, 오디오.
- `cats`: `CatDefinition` (코드 이름, 표기, 털·무늬 색, 성격 태그. 에셋 `Runtime/Roster/SO_Cat_<Name>`). 예정: 표정·음성·스킨·눈 색, `CatFace`, 표준 애니메이터.
- `ui`, `services`: 전부 예정.

## 3. 기술 스택

- Unity 는 `UNITY_VERSION` 의 버전 (6000.6.3f1, LTS 아닌 Supported 릴리스). 올릴 때는 전 프로젝트를 함께 올린다.
- 주요 구성:
  - 렌더링: URP 2D.
  - 입력: Input System. 레거시 `Input.*` 는 쓰지 않는다.
  - UI: UGUI + TextMeshPro.
  - 동적 로딩: Addressables. 지금은 현지화 표와 글꼴만 쓴다.
  - 현지화: Unity Localization (§5.5).
  - 비동기: `async`/`Awaitable`.
  - 테스트: Unity Test Framework.
  - 저장: JSON 을 `core/Save` 로.
- 에디터 제어: `com.unity.pipeline` (`unity command`). 열린 에디터에서 컴파일, 테스트, C# 실행, 스크린샷을 한다.
- 타깃: **iOS 15+ 먼저**, Android(API 24+)는 나중에. 세로가 기본이고 가로 게임은 게임 문서에 적는다. 플랫폼 전용 코드는 인터페이스 뒤에 둔다.
- 프로젝트 설정: Force Text 직렬화, Visible Meta Files. Enter Play Mode 는 기본값(Reload Scene only)을 유지한다.

## 4. 이름

- C#:
  - 네임스페이스 `CatGames.<Package>` / `CatGames.<Game>.<Area>`. asmdef 이름은 네임스페이스 루트와 같다.
  - 타입·메서드·프로퍼티는 PascalCase, 인터페이스는 `I` 를 붙인다.
  - private 필드 `_camelCase`, static 필드 `s_camelCase`, 상수 PascalCase.
  - 비동기 메서드는 `Async` 를, 이벤트 핸들러는 `On<대상><동작>` 을 붙인다.
  - public 필드는 쓰지 않는다. 파일 하나에 public 타입 하나.
- 에셋은 `<접두어>_<PascalCase>` 이고 띄어쓰기와 한글은 쓰지 않는다:

  | 종류 | 접두어 | 종류 | 접두어 |
  |---|---|---|---|
  | 프리팹 | `P_` | 셰이더 | `SH_` |
  | UI 프리팹 | `UI_` | 배경음 | `BGM_` |
  | 스프라이트 | `SPR_<대상>_<상태>` | 효과음 | `SFX_<대상>_<사건>` |
  | 아틀라스 | `ATL_` | ScriptableObject | `SO_<타입>_<이름>` |
  | 애니메이션 클립 | `ANIM_` | 타일 | `TILE_` |
  | 애니메이터 | `AC_` | 글꼴 | `FNT_` (TMP 글꼴은 `FNT_<Name>_SDF`) |
  | 머티리얼 | `MAT_` | 입력 액션 | `IA_` |

  씬은 접두어 없이 `Boot` 처럼 쓰고, 폴더는 PascalCase 로 쓴다.
- Localization·Addressables 가 스스로 붙이는 이름은 그대로 둔다. 우리가 정하는 것은 둘이다:
  - 표 컬렉션 이름 (`GameText`).
  - Locale 에셋 이름 (`Locale_ko`). Addressables 그룹 이름에 들어가므로 바꾸지 않는다.
- 고양이 이름은 `Docs/cat-roster.md` 에 등록된 것만 쓴다. 새 고양이는 먼저 등록한다.

## 5. C# 규칙

### 5.1 MonoBehaviour

본보기는 `Games/CatVillage/.../Runtime/Gameplay/PlayerController.cs` 다.

- **멤버 순서와 선언**
  - 순서: 상수 → `[SerializeField] private` → private 필드 → 프로퍼티·이벤트 → Unity 메시지 → public → private.
  - 상속하지 않는 클래스는 `sealed` 로 선언한다.
  - 의존 컴포넌트는 `[RequireComponent]` 로 밝힌다.
- **Unity 메시지와 이벤트**
  - Unity 메시지는 `private` 으로 두고, 쓰는 것만 선언한다.
  - 자기 참조는 `Awake`, 남의 참조는 `Start` 에서 잡는다.
  - 구독과 해제는 `OnEnable`/`OnDisable` 에서 쌍으로 한다.
- **`Update` 계열에서 하지 않는 것**
  - `GetComponent`·`Find*`·`Camera.main` 을 부르지 않는다. 미리 캐싱한다.
  - 할당하지 않는다: `new`, LINQ, 문자열 보간, 박싱.
  - 태그와 애니메이터 파라미터는 `CompareTag`, `Animator.StringToHash` 로 다룬다.
- **비동기**
  - `async Awaitable` 을 쓰고, 취소는 `destroyCancellationToken` 으로 한다. 이 토큰은 첫 `await` 전에 지역 변수에 담는다.
  - Unity 메시지와 이벤트·버튼 핸들러는 `async Awaitable` 로 만들지 않는다. 예외가 기록 없이 사라진다 (실측). `async void` + `try`/`catch` + `CatLog.Exception` 으로 쓴다.
- **화면 탭 입력**
  - `<Pointer>/press` 에 묶지 않는다. 먼저 닿은 손가락 하나만 받는다 (실측).
  - PassThrough 액션을 `<Touchscreen>/touch*/press`, `<Mouse>/leftButton`, `<Pen>/tip` 에 묶는다.
  - UI 위 판정은 그 좌표로 `EventSystem.RaycastAll` 을 한다. 본보기는 `PlayerController` 와 `IA_Gameplay` 다.

### 5.2 아키텍처

- 전역 접근은 `Services.Get<T>()` 하나로 한다. 매니저마다 `Instance` 를 두지 않는다.
- 시스템 사이의 통신은 `EventBus` 로 한다. UI 는 게임플레이를 직접 참조하지 않는다.
- 런타임에 SO 인스턴스를 고치지 않는다. 복사해서 쓴다.
- 저장은 `ISaveable` 로만 하고, 저장 데이터에 버전 필드를 둔다. `PlayerPrefs` 나 파일 IO 를 직접 쓰지 않는다.
- 광고·IAP·분석 SDK 는 `com.catgames.services` 뒤에만 둔다. 게임 코드에 SDK 의 `using` 이 있으면 잘못이다.
- 플랫폼 분기는 전처리기보다 인터페이스 구현을 바꿔 끼우는 쪽으로 한다.

### 5.3 일반

- 중괄호는 Allman 스타일로 쓴다. early return 의 `if (x) return;` 만 한 줄을 허용한다.
- 지역 변수는 `var` 를 우변의 타입이 뻔할 때만 쓴다. 숫자 리터럴은 접미사를 붙인다 (`1f`).
- `using` 순서: `System*` → `Unity*` → `CatGames.*` → 그 외. 쓰지 않는 것은 지운다.
- public API 에는 `/// <summary>` 한 줄을 단다. 주석은 "왜"를 쓴다.
- 매직 넘버는 쓰지 않는다.
- 로그는 `CatLog` 로만 쓰고, 임시 로그를 커밋하지 않는다.
- 빈 `catch {}` 는 쓰지 않는다.
- `.editorconfig` 를 따른다 (4칸, UTF-8, LF).

### 5.4 static 상태 (도메인 리로드 없음)

플레이 모드는 씬만 다시 로드하므로 static 값과 구독이 이전 플레이에서 넘어온다. 도메인 리로드를 다시 켜서 풀지 않는다.

- **속성을 붙인다.** `const` 가 아닌 모든 static 에 `[AutoStaticsCleanup]` 이나 `[NoAutoStaticsCleanup]` 을 붙이고 (`Unity.Scripting.LifecycleManagement`), 타입은 `partial` 로 선언한다.
  - `Auto` 인 것: 이벤트, Unity 객체 참조, 레지스트리, 플레이 상태.
  - `No` 인 것: ID 발급 카운터, 불변 캐시.
- **초기화**
  - `Auto` 타입에는 static 생성자를 두지 않는다.
  - 이니셜라이저로 안 되는 초기화는 `[OnEnteringPlayMode]`/`[OnExitingPlayMode]` 메서드에서 한다.
- **분석기**
  - 런타임 asmdef 폴더에 `<asmdef>.globalconfig` 를 두고 `build_property.UnityEnableAutoStaticsCleanupAnalysis = true` 를 넣는다.
  - 속성이 빠진 static 은 이 분석기가 컴파일 오류로 잡는다. 본보기는 `Shared/com.catgames.core/Runtime/CatGames.Core.globalconfig` 다.

### 5.5 현지화

Unity Localization 1.5.13 으로 한다. 근거는 ADR 0003 이다.

- **언어 상태**
  - 지금 언어는 `LocalizationSettings.SelectedLocale` 하나뿐이다. 바꿀 때는 거기에 대입하고, 바뀜은 `SelectedLocaleChanged` 로 듣는다.
  - 자체 언어 변수, 표, 이벤트를 만들지 않는다.
- **화면 글자**
  - 화면에 보이는 글자는 전부 String Table 에서 온다. 숫자와 `N/M`, `HH:MM` 만 예외다. 로그와 예외 메시지는 한국어 리터럴로 쓴다.
  - 씬 라벨은 `LocalizeStringEvent` 로 묶는다. 런타임 컴포넌트가 글자를 쓰는 라벨에는 붙이지 않는다 (서로 덮어쓴다).
  - 코드가 만드는 글자는 한 곳의 도우미를 지난다. 표 조회는 할당이 있어 `Update` 계열에서 부르지 않고 (실측), 글자를 필드에 담아 두지 않는다.
- **표**
  - 키는 모든 언어 표에 비지 않은 값으로 있어야 한다. 없으면 화면에 `No translation found` 가 그대로 뜬다 (실측). 테스트로 지킨다.
  - 표는 지우고 다시 만들지 않는다. 키 id 가 바뀐다.
- **글꼴**
  - 언어별 글꼴은 Asset Table + `LocalizedTmpFont` 로 바꾼다.
  - 한글 글꼴은 동적 다중 아틀라스 TMP 에셋으로 만든다. fallback 으로 끼우지 않고, `Resources/` 밖에 둔다.
  - `m_GetFontFeatures` 는 끈다. 켜 두면 실행할 때마다 git 에 잡음이 생긴다 (실측).
  - 글리프가 있는지는 TTF cmap 으로 본다. `Font.HasCharacter` 는 OS 글꼴로 넘어가 믿을 수 없다 (실측).
- **시작과 초기화**
  - 시작 언어는 startup selector 로 정한다. `PlayerPrefLocaleSelector` 는 쓰지 않고 (실측), 고른 언어는 `core/Save` 로 저장한다.
  - 초기화와 데이터베이스는 동기(`ForceSynchronous`)로 둔다. 비동기면 13–15 프레임 동안 옛 글자가 남는다 (실측).
- Localization 에셋은 빌더 에디터 스크립트로 만든다.
- 이 구조는 지금 CatVillage 에만 있다. 둘째 게임이 쓰게 되면 패키지로 올린다.

## 6. 고양이

- `CatDefinition` 은 모든 게임이 그대로 쓴다. 게임별 능력치는 따로 둔 SO 가 참조한다. 에셋은 패키지의 `CatRosterBuilder` 가 `Docs/cat-roster.md` 를 읽어 만든다.
- 표준 애니메이션 상태: `Idle Walk Run Jump Fall Land Happy Sad Sleep Hurt`. 더할 수는 있어도 뺄 수는 없다.
- 표준 표정: `Neutral Happy Surprised Sleepy Angry Love`.
- 고양이마다 울음 소리 `Meow`·`Purr`·`Hiss` 를 둔다.
- 톤:
  - 둥글고 큰 눈, 파스텔.
  - 고양이는 죽지 않는다. 실패는 기절, 낮잠, 도망으로 그린다. 피나 상처는 그리지 않는다.
  - 적은 고양이 세계의 소품(털뭉치, 청소기, 오이)이다. 인간은 손발만 나온다.
  - 성격과 말투는 `cat-roster.md` 가 기준이다. 자세한 것은 `Docs/art-style-guide.md` 에 있다.
- 스프라이트: 1 유닛 = 100 px, 캐릭터 256×256, 아틀라스 최대 2048.

## 7. 테스트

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
- **입력** (실측. 본보기: `TapInputTests`, `FarmTouchTests`)
  - `InputTestFixture` 는 쓰지 않는다. 이 버전에서 오류가 난다.
  - 기기는 `InputSystem.AddDevice` 로 더하고 `QueueStateEvent` 로 상태를 넣는다. 두 손가락은 `touchId` 를 달리 준다.
- **할당 검사** (`Is.Not.AllocatingGCMemory()`): 델리게이트를 한 번 미리 부른 뒤에 단언한다. 첫 호출에만 생기는 할당이 섞인다 (실측).
- **배치 모드**
  - 초당 수천 프레임으로 돌고 포커스·일시정지 콜백이 없다. 그래서 프레임 수가 아니라 조건이나 실제 시간으로 기다리고, 수명주기 동작은 공개 메서드를 직접 불러 본다.
  - 정확한 시각을 단언할 때는 `timeScale = 0` 으로 둔다. 다만 그동안 `CatMover` 는 도착하지 않으니, 걸어서 일어나는 일은 시간을 흘려 본다.
  - 화면을 그리는 테스트는 `-nographics` 를 빼고 돌린다.
- **실행** (`-runTests` 에는 `-quit` 을 붙이지 않는다):

```bash
"/Applications/Unity/Hub/Editor/$(cat UNITY_VERSION)/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath Games/CatVillage -runTests -testPlatform EditMode -testResults /tmp/results.xml
```

## 8. Git

- **브랜치와 커밋 메시지**
  - 브랜치는 `main`(항상 빌드 가능) ← `feat/<game>-<topic>`, `fix/…`, `shared/<package>-<topic>`.
  - 커밋 메시지는 `<scope>: <요약>` 이다 (`village: …`, `core: …`, `repo: …`).
- **함께 커밋하는 것과 하지 않는 것**
  - 바이너리는 Git LFS 로 올린다.
  - `.meta` 는 함께 커밋하고, 에셋 이동은 에디터 안에서만 한다.
  - `Library/`·`Temp/`·`Logs/`·`UserSettings/`·`*.csproj`·`*.sln`·`Builds/` 는 커밋하지 않는다.
- 패키지를 바꾸면 `CHANGELOG.md` 에 한 줄을 적고 SemVer 버전을 올린다.
- 공개 저장소다. 비밀 값, 개인 경로, 계정 정보를 넣지 않고, 푸시 전에 새 줄을 검사한다.

## 9. 새 게임

1. 2D(URP) 템플릿으로 `Games/<CatName>` 을 만든다.
2. 공통 패키지를 `file:../../../Shared/<pkg>` 로 넣고, 같은 파일의 `testables` 에도 넣는다.
3. 설정, 폴더, asmdef, `Boot`/`Title`/`Game` 씬과 빌드 등록은 에디터 스크립트로 반복 가능하게 한다. 본보기는 CatVillage `ProjectSetup.cs` 다. 화면 문구가 생기면 처음부터 §5.5 를 따른다.
4. `Docs/<Game>.md` 에 장르, 핵심 루프, 고양이를 적고 `README.md` 목록에 더한다.

## 10. Claude 작업 방식

**맡기는 방식.** 사용자는 마일스톤의 목표와 범위를 준다. Claude 는 그 안에서 설계, 단계 나누기, 구현, 검증, 커밋을 묻지 않고 진행한다.
- 시작할 때 목표, 단계, 끝났다는 기준을 한 화면 이내로 보인다.
- 멈추고 묻는 것은 넷뿐이다:
  1. 취향: 재미, 톤, 말투, 고양이 성격.
  2. 범위를 넓히거나 줄이는 일.
  3. 되돌리기 어렵거나 저장소 밖에 닿는 일: 푸시, main 병합, 지우기, 유료·계정이 필요한 것, 서명.
  4. 이 문서의 원칙을 바꾸는 일.
- **다운로드·설치는 상시 허락이다** (사용자 결정 2026-12-11): 무료이고 공개 라이선스인 모델·에셋, ComfyUI 본체와 공식 노드의 업데이트. 받은 것의 이름·크기·라이선스를 게임 문서에 적는다. 한 번에 10 GB 를 넘기거나 디스크 여유가 5 GB 아래로 내려가면 묻는다.
- 그 밖의 기술 결정은 스스로 정한다. 고른 것과 버린 대안을 보고에 한 줄씩 적는다. 확신이 없으면 작게 해 보고 결과로 정한다. 안 되는 길은 일찍 버린다.
- 명세에는 목표, 지킬 것, 끝났다는 기준, 확인 수단만 적는다. 시그니처나 테스트 이름까지 대본처럼 쓰지 않는다.
- Unity 공식 권고(패키지 매뉴얼, `unity:using-unity` 스킬)가 이 문서와 다르면 Unity 쪽을 따르고, 같은 변경에서 이 문서를 고친 뒤 보고한다. "실측" 규칙은 일반 권고로 덮지 않는다.

**검증.** "끝났다"는 돌려 본 결과로만 말한다.
- 단계마다 다섯 가지를 본다:
  - 컴파일이 된다.
  - 전체 테스트가 통과한다 (배치 모드).
  - 빌더를 두 번 돌려도 같은 에셋이 나온다.
  - 캡처를 비교하고, 화면이 바뀐 것은 직접 본다.
  - 실제 저장 폴더가 그대로다.
- 마일스톤을 병합하기 전에 세 가지를 거친다:
  1. Claude 가 iOS 시뮬레이터 빌드로 먼저 둘러본다. `CatGames > Build iOS (Simulator)` → `xcodebuild -sdk iphonesimulator` 순서이고, 본 뒤에는 산출물을 지운다.
  2. 결론을 주지 않은 독립 리뷰 에이전트 하나가 마일스톤 diff 를 본다 (같은 머리가 만들고 검사하는 맹점을 줄인다).
  3. 사용자가 10–15분 플레이한다.
  4. 받은 느낌을 다음 목표에 반영한다.
- 푸시한 뒤에는 저장소 주인(외부 테스터)이 플레이하고 GitHub 이슈로 피드백을 준다. 다음 마일스톤을 시작하기 전에 열린 이슈를 읽는다 (`gh issue list`).

**Unity 와 하위 에이전트.**
- **Unity 는 한 번에 하나.** 한 프로젝트에는 Unity 프로세스가 하나만 뜬다.
  - 그래서 Unity 를 쓰는 단계는 하나씩 순서대로 진행한다.
  - 맡은 에이전트가 배치 모드의 빌더와 테스트를 직접 돌려 스스로 고친다.
- **열린 에디터에는 붙는다.**
  - 에디터가 GUI 로 열려 있으면 `unity command` 로 붙는다.
  - 실제 저장을 쓰는 플레이 모드는 GUI 에서 돌리지 않는다.
- **오케스트레이터의 확인.** 커밋 전에 diff 와 결과 파일을 직접 다시 본다.
- **병렬 작업.**
  - Unity 를 띄우지 않는 조사와 문서 일은 동시에 해도 된다.
  - worktree 로 Unity 를 여러 개 띄우는 일은 디스크가 넉넉할 때만 한다 (`Library/` 하나가 약 1.4 GB).

**모델과 토큰.** 결과가 먼저이고, 그 결과를 내는 가장 싼 길을 고른다 (사용자 결정 2026-12-11). 아래 규칙대로 Claude 가 하위 에이전트의 모델을 골라 묻지 않고 진행하고, 쓴 것을 마일스톤 문서에 적는다.
- 실수가 퍼지는 곳은 처음부터 Fable 이다: 마일스톤 설계(재미에 닿는 설계 포함)와 병합 전 독립 리뷰.
- 검사가 지켜 주는 구현은 Sonnet, 오케스트레이션은 Opus, 검색·기계적 수정은 가장 싼 것이다.
- 막히면 올린다:
  - 같은 문제에서 가설이 두 번 빗나가면 Fable 에 넘긴다.
  - 리뷰가 찾은 심각한 문제의 수정은 Opus 이상이 한다.
  - 처음 건드리는 영역의 첫 단계는 Opus 가 하고, 틀이 잡히면 Sonnet 으로 내린다.
- 울트라코드와 워크플로는 사용자가 켤 때만 쓴다. 값을 한다고 보면 Claude 가 이유와 대략의 사용량을 붙여 먼저 제안한다 (예: 넓은 변경의 마지막 다각도 리뷰, 공통 패키지의 첫 설계, 저장·시간 계산처럼 진행을 잃을 수 있는 코드).
- 하위 에이전트는 값을 할 때만 띄운다. 브리프에는 경로와 이미 아는 결론을 넣는다.
- 긴 출력은 파일로 받아 필요한 줄만 읽는다. 이미지 여러 장은 한 장으로 붙여 본다.
- 전체 테스트는 백그라운드로 돌리고 폴링하지 않는다. 실패는 `-testFilter` 로 하나만 재현해 고친다.
- 명세, 보고, 문서는 서로 가리키고 베끼지 않는다.

**코드와 에셋.**
- 새로 만들기 전에 `Shared/` 에 이미 있는지 grep 한다.
- `.asset`·`.prefab`·`.unity` 는 YAML 을 손으로 쓰지 않고 에디터 스크립트로 만든다. `.cs`·`.asmdef`·`.json` 은 직접 쓴다. 새 `.cs` 의 `.meta` 는 Unity 가 만든 것을 커밋한다.
- 에디터 스크립트에서 씬을 열면 그 전에 불러온 에셋 참조가 무효가 된다. 연 뒤에 다시 불러온다.
- `SerializedObject` 로 배열을 줄일 때는 `ClearArray()` → 적용 → 다시 채운다. 앞 값이 같으면 길이만 줄인 것이 저장되지 않는다 (실측. 본보기 `EditorAssetUtil.SetBoolArray`).
- iOS 빌드 (`IosBuild` 메뉴가 플랫폼을 바꿨다가 되돌린다)
  - 활성 플랫폼을 iOS 로 바꾼 뒤 빌드해야 Addressables 가 실린다 (실측).
  - 빌드가 바꾼 URP 설정 두 파일은 되돌린다.
- 그림은 이 컴퓨터의 ComfyUI(comfy-mcp)로 만들고 `Art/` 에 원본을, 게임에는 규격(§6)대로 다듬은 것을 넣는다. 소리와 그림은 라이선스(CC0 우선)와 출처를 게임 문서에 적는다.
- 고양이의 이름, 성격, 표정을 새로 만들 때는 `Docs/cat-roster.md` 를 먼저 읽고 등록한다.
- `Update` 같은 성능 민감 코드를 고쳤으면 할당 여부를 보고에 적는다.
- 응답과 문서는 한국어, 식별자와 커밋 scope 는 영어로 쓴다.
