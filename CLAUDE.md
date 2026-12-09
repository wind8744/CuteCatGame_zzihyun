# Cat Games 모노레포

귀여운 고양이 캐릭터가 등장하는 **서로 다른 장르의 모바일 게임**을 여러 개 만드는 Unity 저장소입니다.
모든 게임은 이 문서의 폴더 구조와 코드 규칙을 따릅니다. 규칙과 코드가 충돌하면 이 문서를 우선하고, 문서를 바꿔야 한다면 코드보다 문서를 먼저 고칩니다.

---

## 1. 핵심 원칙

1. **게임 1개 = Unity 프로젝트 1개.** 각 게임은 독립적으로 빌드/배포되는 앱이다. 한 프로젝트에 여러 게임을 씬으로 섞지 않는다.
2. **공통 코드는 로컬 UPM 패키지로 공유한다.** 복사·붙여넣기 금지. 두 게임 이상에서 쓰이는 코드는 `Shared/` 패키지로 승격한다.
3. **고양이는 공통 자산이다.** 캐릭터 정의(`CatDefinition`), 스킨, 애니메이션 규격은 `com.catgames.cats` 패키지에서만 관리하고 모든 게임이 가져다 쓴다.
4. **데이터는 ScriptableObject, 로직은 C#, 배치는 Prefab.** 숫자(밸런스, 스펙)를 코드에 하드코딩하지 않는다.
5. **모바일 우선.** 구형 iPhone과 나중에 추가될 저사양 Android 기기를 기준으로 성능을 판단한다. GC 할당, 드로우콜, 텍스처 메모리를 항상 의식한다.

---

## 2. 저장소 폴더 구조

```
Cat/
├── CLAUDE.md                     # 이 문서
├── README.md                     # 외부용 소개
├── .gitignore / .gitattributes / .editorconfig
├── UNITY_VERSION                 # 모든 프로젝트가 쓰는 Unity 버전 (한 줄)
│
├── Shared/                       # 공통 로컬 UPM 패키지 (게임이 file: 경로로 참조)
│   ├── com.catgames.core/        # 공통 런타임: 씬 로딩, 세이브, 오디오, 오브젝트 풀, 이벤트 버스
│   ├── com.catgames.cats/        # 고양이 캐릭터 시스템: CatDefinition, 스킨, 애니 규격, 표정
│   ├── com.catgames.ui/          # 공통 UI 키트: 팝업, 토스트, 버튼, 세이프에어리어, 로딩 화면
│   └── com.catgames.services/    # 광고 / IAP / 분석 / 알림 래퍼 (SDK 직접 의존은 여기서만)
│
├── Games/                        # 게임별 Unity 프로젝트
│   ├── CatRunner/                # 예: 러너
│   ├── CatPuzzle/                # 예: 퍼즐
│   └── <GameName>/               # PascalCase, 접두어 Cat 권장
│
├── Art/                          # 원본 작업 파일 (.psd, .aseprite, .blend, .ai). Unity가 읽지 않음
│   ├── Cats/                     # 고양이 원본 (캐릭터별 하위 폴더)
│   ├── Shared/
│   └── <GameName>/
│
└── Docs/                         # 기획서, 아트 가이드, 아키텍처 결정 기록(ADR)
    ├── art-style-guide.md
    ├── cat-roster.md             # 등장 고양이 목록과 성격
    └── adr/
```

### 2.1 공통 패키지 내부 구조 (Unity 패키지 레이아웃 표준)

```
Shared/com.catgames.core/
├── package.json                  # name: "com.catgames.core", 버전은 SemVer
├── README.md
├── CHANGELOG.md
├── Runtime/
│   ├── CatGames.Core.asmdef
│   └── <기능별 하위 폴더>/        # SceneFlow/, Save/, Audio/, Pooling/, Events/
├── Editor/
│   └── CatGames.Core.Editor.asmdef
├── Tests/
│   ├── Runtime/  CatGames.Core.Tests.asmdef
│   └── Editor/   CatGames.Core.Editor.Tests.asmdef
└── Documentation~/               # 물결표: Unity가 임포트하지 않음
```

- 패키지 간 의존 방향은 한 방향만 허용한다: `services → core`, `cats → core`, `ui → core`, `ui → cats`. `core`는 다른 패키지를 참조하지 않는다.
- 게임 프로젝트는 패키지를 참조하지만, 패키지는 절대 게임 프로젝트를 참조하지 않는다.

### 2.2 공통 패키지 구현 현황

이 문서의 §5.2, §6.1은 **목표 설계**다. 아래 표에서 상태가 "예정"인 API는 아직 코드가 없다. 존재한다고 가정하고 호출하지 말고, 필요해지면 해당 패키지에 먼저 구현한 뒤 이 표를 "완료"로 갱신한다.

| 패키지 | 계획된 API | 상태 |
|---|---|---|
| `core` | `Services` 서비스 로케이터 (`CatGames.Core`) | 완료 |
| `core` | `ISceneFlow` / `SceneFlow` 씬 전환 (`CatGames.Core.Scenes`) | 완료 |
| `core` | 타입 안전 이벤트 버스 `EventBus` (`CatGames.Core.Events`) | 완료 |
| `core` | `ISaveable`, `SaveSystem` 세이브 시스템 (`CatGames.Core.Save`) | 완료 |
| `core` | `CatLog` 로깅 래퍼 (`CatGames.Core`) | 완료 |
| `core` | 오브젝트 풀 (`Pooling`), 오디오 (`Audio`) | 예정 |
| `cats` | `CatDefinition` ScriptableObject | 완료 (`CatGames.Cats`: 코드 이름, 표기, 털 색·무늬 색, 성격 태그. 로스터의 에셋은 `Runtime/Roster/SO_Cat_<Name>`) |
| `cats` | 표정 세트, 음성 세트, 스킨 목록, 눈 색 (`CatDefinition` 의 필드) | 예정 |
| `cats` | `CatFace` 표정 컴포넌트, 표준 애니메이터 | 예정 |
| `ui` | 팝업, 토스트, 세이프에어리어, 로딩 화면 | 예정 |
| `services` | 광고 / IAP / 분석 / 알림 인터페이스 | 예정 |

### 2.3 게임 프로젝트 내부 구조

```
Games/CatRunner/
├── Assets/
│   ├── _Project/                 # 이 게임 고유 에셋 전부. 언더스코어로 최상단 고정
│   │   ├── Art/
│   │   │   ├── Sprites/
│   │   │   ├── Animations/       # .anim, .controller
│   │   │   ├── Materials/
│   │   │   ├── Fonts/
│   │   │   └── VFX/
│   │   ├── Audio/
│   │   │   ├── BGM/
│   │   │   └── SFX/
│   │   ├── Data/                 # ScriptableObject 인스턴스 (.asset)
│   │   ├── Localization/         # Localization Settings, Locale, String/Asset Table (§5.5)
│   │   ├── Prefabs/
│   │   │   ├── Gameplay/
│   │   │   ├── UI/
│   │   │   └── Environment/
│   │   ├── Scenes/
│   │   │   ├── Boot.unity        # 항상 첫 씬. 초기화 후 Title로 이동
│   │   │   ├── Title.unity
│   │   │   └── Game.unity
│   │   ├── Scripts/
│   │   │   ├── Runtime/          # CatGames.CatRunner.asmdef
│   │   │   │   ├── Core/         # 게임 상태 머신, 부트스트랩
│   │   │   │   ├── Gameplay/
│   │   │   │   ├── UI/
│   │   │   │   └── Data/         # ScriptableObject 클래스 정의
│   │   │   ├── Editor/           # CatGames.CatRunner.Editor.asmdef
│   │   │   └── Tests/
│   │   │       ├── Runtime/
│   │   │       └── Editor/
│   │   ├── Settings/             # URP 에셋, Input Actions
│   │   └── UI/                   # UI Toolkit .uxml/.uss (사용 시)
│   ├── TextMesh Pro/             # TMP 필수 리소스. Unity가 정한 위치이므로 옮기지 않는다
│   ├── AddressableAssetsData/    # Addressables 설정·그룹. Unity가 정한 위치이므로 옮기지 않는다
│   ├── Plugins/                  # 네이티브 플러그인, 외부 DLL
│   ├── ThirdParty/               # 에셋스토어 등 외부 에셋. 절대 수정하지 않음
│   ├── Resources/                # 최소화. Boot 씬에서 쓰는 설정 1~2개만
│   └── StreamingAssets/
├── Packages/
│   └── manifest.json             # "com.catgames.core": "file:../../../Shared/com.catgames.core"
└── ProjectSettings/
```

- 외부 에셋은 `ThirdParty/`에 격리하고 **직접 수정하지 않는다.** 수정이 필요하면 상속·래핑한다.
- `Resources/`는 로딩 시간을 늘리므로 거의 쓰지 않는다. 런타임 동적 로딩은 Addressables를 쓴다.
- 새 게임은 §9 체크리스트를 따라 생성한다.
- `.gitignore`는 저장소 루트에 하나만 둔다. 루트 패턴이 모든 `Games/<Name>/`에 적용되므로 게임 폴더에 복사하지 않는다.

---

## 3. 기술 스택 (모든 게임 동일)

| 항목 | 선택 | 비고 |
|---|---|---|
| Unity | `UNITY_VERSION` 파일의 버전 (현재 6000.6.3f1) | 모든 프로젝트 동일 버전. 올릴 때는 전체 동시. Unity 6.6은 LTS가 아닌 Supported 릴리스이므로 다음 LTS가 나오면 전환을 검토한다 |
| 렌더 파이프라인 | URP (2D Renderer) | 3D 게임이면 URP 3D. Built-in 금지 |
| 입력 | Input System (신규) | 레거시 `Input.GetKey` 금지 |
| UI | UGUI + TextMeshPro | 복잡한 에디터 툴만 UI Toolkit |
| 에셋 로딩 | Addressables | 지금은 Localization 의 표와 언어별 글꼴만 Addressables 로 읽는다. 설정은 게임의 `Assets/AddressableAssetsData/` |
| 현지화 | Unity Localization (`com.unity.localization`) | 화면 문구와 언어별 글꼴. 언어 구조를 직접 만들지 않는다 (§5.5) |
| 비동기 | `async/await` + `Awaitable` (Unity 6) | 코루틴은 애니메이션 보조용으로만 |
| 테스트 | Unity Test Framework (NUnit) | §7 참고 |
| 에디터 제어 | `com.unity.pipeline` (Unity CLI 의 `unity command`) | 열려 있는 에디터를 명령줄에서 다룬다 (컴파일, 테스트, C# 실행, 스크린샷). 127.0.0.1 에서만 받고 토큰이 있어야 한다. 릴리스 플레이어 빌드에는 들어가지 않는다 |
| 직렬화 | JSON (`JsonUtility` 또는 Newtonsoft) | 세이브는 `core/Save` 경유 |
| 타깃 | **iOS (15+) 우선.** Android (API 24+)는 나중에 추가 | 세로 모드 기본. 가로 게임은 게임 문서에 명시. 지금은 iOS만 빌드·검증하되, 나중에 Android를 붙일 수 있게 플랫폼 전용 코드는 인터페이스 뒤에 둔다 (§5.2) |

- 에셋 직렬화는 **Force Text**, 메타 파일은 **Visible Meta Files**. 프로젝트 생성 시 반드시 확인한다.

---

## 4. 네이밍 규칙

### 4.1 C# 코드

| 대상 | 규칙 | 예 |
|---|---|---|
| 네임스페이스 | `CatGames.<Package>` / `CatGames.<GameName>.<Area>` | `CatGames.Core.Save`, `CatGames.CatRunner.Gameplay` |
| 클래스·구조체·열거형 | PascalCase | `CatController` |
| 인터페이스 | `I` + PascalCase | `ISaveable` |
| 메서드·프로퍼티·이벤트 | PascalCase | `Jump()`, `IsGrounded`, `Landed` |
| public 필드 | 사용 금지 → 프로퍼티 사용 | |
| private/protected 필드 | `_camelCase` | `_rigidbody` |
| `[SerializeField]` 필드 | `_camelCase` (private 유지) | `[SerializeField] private float _jumpForce;` |
| static 필드 | `s_camelCase` (§5.4 속성 필수) | `s_nextSpawnId` |
| 상수·static readonly | PascalCase | `MaxLives` |
| 지역 변수·매개변수 | camelCase | `deltaTime` |
| 열거형 멤버 | PascalCase | `CatMood.Sleepy` |
| 비동기 메서드 | `Async` 접미사 | `LoadSceneAsync()` |
| 이벤트 핸들러 | `On` + 대상 + 동작 | `OnJumpButtonClicked` |
| 제네릭 타입 매개변수 | `T` 또는 `T` + 명사 | `TState` |
| 파일명 | 클래스명과 동일, 파일 1개에 public 타입 1개 | `CatController.cs` |
| asmdef | 네임스페이스 루트와 동일 | `CatGames.Core.asmdef` |

### 4.2 에셋

접두어로 종류를 구분한다. 띄어쓰기 금지, 단어는 PascalCase, 구분은 `_`.

| 종류 | 형식 | 예 |
|---|---|---|
| 씬 | `<Name>` | `Boot`, `Title`, `Game` |
| 프리팹 | `P_<Name>` | `P_CatPlayer`, `P_Coin` |
| 스프라이트 | `SPR_<Subject>_<State>` | `SPR_Mochi_Idle`, `SPR_Icon_Coin` |
| 스프라이트 아틀라스 | `ATL_<Group>` | `ATL_Cats` |
| 애니메이션 클립 | `ANIM_<Subject>_<Action>` | `ANIM_Mochi_Jump` |
| 애니메이터 컨트롤러 | `AC_<Subject>` | `AC_Cat` |
| 머티리얼 | `MAT_<Name>` | `MAT_CatOutline` |
| 셰이더 | `SH_<Name>` | `SH_SpriteOutline` |
| 오디오 BGM | `BGM_<Name>` | `BGM_Title` |
| 오디오 SFX | `SFX_<Subject>_<Event>` | `SFX_Cat_Meow`, `SFX_UI_Click` |
| ScriptableObject | `SO_<Type>_<Name>` | `SO_Cat_Mochi`, `SO_Level_01` |
| 타일 에셋 | `TILE_<Name>` | `TILE_Grass` |
| UI 프리팹 | `UI_<Screen>` | `UI_TitleScreen`, `UI_PausePopup` |
| 폰트 | `FNT_<Name>` | `FNT_RoundedBold` |
| TMP 글꼴 에셋 | `FNT_<Name>_SDF` | `FNT_Jua_SDF` |
| Input Actions | `IA_<Context>` | `IA_Gameplay` |

- 고양이 이름은 `Docs/cat-roster.md`에 등록된 이름만 사용한다. 새 고양이는 먼저 등록한다.
- 폴더 이름도 PascalCase, 공백·한글·특수문자 금지 (문서 폴더 `Docs/`는 예외).
- Localization·Addressables 패키지가 스스로 이름을 붙이는 에셋(표의 `<Collection>_<언어>`, `<Collection> Shared Data`, Addressables 그룹과 스키마)은 그 이름을 그대로 둔다. 우리가 정하는 것은 표 컬렉션의 이름(PascalCase, 접두어 없음: `GameText`, `GameAssets`)과 Locale 에셋의 이름(`Locale_<코드>`: `Locale_ko`)이다. Locale 에셋의 이름은 Addressables 그룹 이름에 들어가므로 만든 뒤에 바꾸지 않는다.

---

## 5. C# 코딩 규칙

### 5.1 MonoBehaviour

```csharp
using System;
using UnityEngine;

namespace CatGames.CatRunner.Gameplay
{
    /// <summary>플레이어 고양이의 점프와 착지를 담당한다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CatJump : MonoBehaviour
    {
        // 1. 상수
        private const float GroundCheckRadius = 0.1f;

        // 2. 직렬화 필드 (Inspector)
        [Header("Jump")]
        [SerializeField, Min(0f)] private float _jumpForce = 12f;
        [SerializeField] private Transform _groundCheck;
        [SerializeField] private LayerMask _groundMask;

        // 3. 비직렬화 private 필드
        private Rigidbody2D _rigidbody;
        private bool _isGrounded;

        // 4. 프로퍼티·이벤트
        public bool IsGrounded => _isGrounded;
        public event Action Landed;

        // 5. Unity 메시지 (실행 순서대로, 실제로 쓰는 것만 선언)
        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
        }

        private void FixedUpdate()
        {
            UpdateGrounded();
        }

        // 6. public 메서드
        public void Jump()
        {
            if (!_isGrounded) return;
            _rigidbody.AddForce(Vector2.up * _jumpForce, ForceMode2D.Impulse);
        }

        // 7. private 메서드
        private void UpdateGrounded()
        {
            bool wasGrounded = _isGrounded;
            _isGrounded = Physics2D.OverlapCircle(_groundCheck.position, GroundCheckRadius, _groundMask);
            if (_isGrounded && !wasGrounded)
            {
                Landed?.Invoke();
            }
        }
    }
}
```

- 멤버 순서: 상수 → 직렬화 필드 → private 필드 → 프로퍼티/이벤트 → Unity 메시지 → public 메서드 → private 메서드.
- 상속을 전제하지 않는 클래스는 `sealed`.
- Unity 메시지(`Awake`, `Update` 등)는 `private`. 실제로 쓰는 메시지만 선언하고 빈 메시지 메서드는 남기지 않는다 (호출 비용 발생).
- `Awake`에서 자기 컴포넌트 참조, `Start`에서 다른 오브젝트 참조. `OnEnable`/`OnDisable`에서 이벤트 구독/해제를 **쌍으로**.
- `GetComponent`, `Find*`, `Camera.main`은 `Update` 계열에서 호출 금지. 캐싱한다.
- `[SerializeField] private` 사용. `public` 필드로 Inspector에 노출하지 않는다.
- `[RequireComponent]`로 의존 컴포넌트를 명시한다.
- 문자열 비교 태그/애니메이터 파라미터는 `Animator.StringToHash`, `CompareTag`를 쓴다.
- `Update`에서 매 프레임 할당(`new`, LINQ, 문자열 보간, 박싱) 금지. 리스트는 재사용한다.
- 코루틴보다 `async Awaitable`. 취소는 `destroyCancellationToken` 사용 (파괴된 뒤에는 읽을 수 없으므로 첫 `await` 전에 지역 변수에 담는다).
- Unity 메시지(`Start` 등)와 이벤트·버튼 핸들러는 `async Awaitable` 로 선언하지 않는다. 그 안에서 난 예외가 기록 없이 사라진다 (Unity 6.6 에서 실측). `await` 가 필요하면 `async void` 로 선언하고 본문을 `try`/`catch` 로 감싸 `CatLog.Exception` 으로 남긴다. 그 밖의 비동기 메서드는 `Awaitable` 을 돌려주고 호출한 쪽이 `await` 한다.
- 화면 탭을 입력 액션으로 받을 때 `<Pointer>/press` 에 묶지 않는다. 터치스크린에서는 먼저 닿은 손가락 하나만 받으므로, 그 손가락이 화면에 닿아 있는 동안 다른 손가락의 탭이 전부 무시된다 (CatVillage 에서 재현). 값을 그대로 넘기는(PassThrough) 액션을 `<Touchscreen>/touch*/press`, `<Mouse>/leftButton`, `<Pen>/tip` 에 묶고, 좌표는 콜백에서 그 손가락·기기의 것을 읽는다. 탭이 UI 위인지는 그 좌표로 `EventSystem.RaycastAll` 을 해서 판정한다 (인자 없는 `IsPointerOverGameObject()` 는 마지막으로 입력이 온 포인터 하나만 본다). `Games/CatVillage` 의 `PlayerController` 와 `IA_Gameplay` 를 본보기로 삼는다.

### 5.2 아키텍처

> 여기서 언급하는 `core` API는 목표 설계다. 구현 여부는 §2.2 표를 확인한다.

- **씬 흐름**: 모든 게임은 `Boot → Title → Game` 기본 구조. `Boot`에서 서비스 초기화 후 `core/SceneFlow`로 전환한다.
- **싱글턴 최소화**: 전역 접근은 `core`의 서비스 로케이터(`Services.Get<T>()`) 하나로 통일한다. 각 매니저가 자기 `Instance`를 갖지 않는다. static 상태가 필요하면 §5.4를 따른다.
- **이벤트**: 시스템 간 통신은 `core/Events`의 타입 안전 이벤트 버스. UI는 게임플레이를 직접 참조하지 않고 이벤트를 구독한다.
- **데이터**: 밸런스·스펙·고양이 정보는 `ScriptableObject`. 런타임에 SO 인스턴스를 수정하지 않는다 (복사해서 쓴다).
- **세이브**: `core/Save`의 `ISaveable`을 구현하고 직접 `PlayerPrefs`/파일 IO를 하지 않는다. 세이브 데이터는 버전 필드를 갖는다.
- **서비스 SDK**(광고·IAP·분석)는 `com.catgames.services` 인터페이스 뒤에만 존재한다. 게임 코드가 SDK 네임스페이스를 `using`하면 잘못된 것이다.
- **플랫폼 분기**는 `#if UNITY_ANDROID` 같은 전처리기보다 런타임 인터페이스 구현 교체를 우선한다.

### 5.3 일반 C#

- `var`는 우변에서 타입이 명백할 때만. 숫자 리터럴은 접미사 명시 (`1f`, `0.5f`).
- 중괄호는 항상 새 줄 (Allman). 한 줄 `if`도 중괄호를 쓰되 early return은 `if (x) return;` 허용.
- `using` 순서: `System*` → `Unity*` → `CatGames.*` → 그 외. 사용하지 않는 `using` 삭제.
- public API에는 `/// <summary>` 한 줄. 주석은 **왜**를 쓰고 **무엇**은 코드로 말한다.
- 매직 넘버 금지. 상수 또는 SO 필드로.
- `Debug.Log`는 `core/Logging`의 `CatLog` 래퍼를 통해서만 (릴리스에서 스트립). 커밋에 임시 로그를 남기지 않는다.
- 예외는 복구 가능한 곳에서만 잡는다. `catch {}` 빈 블록 금지.
- `.editorconfig`를 따른다 (4칸 스페이스, UTF-8, LF, 파일 끝 개행).

### 5.4 static 상태와 플레이 모드

Unity 6.6부터 새 프로젝트는 플레이 모드에 들어갈 때 **씬만 다시 로드**한다 (`Project Settings > Editor > Enter Play Mode Settings = Reload Scene only`). 도메인 리로드가 없으므로 static 필드 값과 static 이벤트 구독이 이전 플레이에서 그대로 넘어온다. Unity는 이 기본값을 유지하라고 권장하므로, 도메인 리로드를 다시 켜서 해결하지 않는다.

- static 상태는 꼭 필요할 때만 만든다. 인스턴스 필드, ScriptableObject, `core` 서비스로 해결되는지 먼저 본다.
- `const`가 아닌 **모든 static 필드·프로퍼티·이벤트**에는 `[AutoStaticsCleanup]` 또는 `[NoAutoStaticsCleanup]` 중 하나를 반드시 붙인다 (`using Unity.Scripting.LifecycleManagement;`). 붙이지 않은 static은 리뷰에서 반려한다.
- 속성을 쓰는 타입은 `partial`로 선언한다 (코드 생성기가 정리 코드를 주입한다).
- `[AutoStaticsCleanup]`을 쓰는 타입에는 static 생성자를 두지 않는다. 초기화는 필드 이니셜라이저로 하거나 `[OnEnteringPlayMode]` 메서드로 옮긴다.

| static의 종류 | 속성 | 이유 |
|---|---|---|
| 이벤트, 델리게이트 | `[AutoStaticsCleanup]` | 이전 플레이의 구독자가 남으면 파괴된 오브젝트를 호출한다 |
| Unity 객체 참조 (`MonoBehaviour`, `ScriptableObject`) | `[AutoStaticsCleanup]` | 이전 플레이의 객체는 이미 파괴됐다 |
| 서비스 레지스트리, 게임 객체 컬렉션 | `[AutoStaticsCleanup]` | 플레이마다 빈 상태에서 시작해야 한다 |
| 점수·카운트 같은 플레이 상태 | `[AutoStaticsCleanup]` | 플레이마다 초기값이어야 한다 |
| 고유 ID 발급 카운터 | `[NoAutoStaticsCleanup]` | 플레이 사이에도 겹치지 않아야 한다 |
| 불변 캐시 (해시, 읽기 전용 테이블) | `[NoAutoStaticsCleanup]` | 다시 만들 필요가 없다 |

```csharp
using System;
using Unity.Scripting.LifecycleManagement;

namespace CatGames.CatRunner.Gameplay
{
    public static partial class RunStats
    {
        // 플레이마다 0에서 시작한다.
        [AutoStaticsCleanup]
        private static int s_fishCollected;

        // 이전 플레이의 구독자를 비운다.
        [AutoStaticsCleanup]
        public static event Action FishCollected;

        // 고유 ID는 플레이 사이에도 이어서 발급한다.
        [NoAutoStaticsCleanup]
        private static int s_nextSpawnId;
    }
}
```

- 초기화 방식: `[AutoStaticsCleanup]`은 필드 이니셜라이저를 다시 적용한다 (없으면 기본값). `readonly` 컬렉션은 인스턴스를 유지한 채 `Clear()`만 호출한다.
- 이니셜라이저로 표현할 수 없는 초기화·정리는 매개변수 없는 `static void` 메서드에 `[OnEnteringPlayMode]` / `[OnExitingPlayMode]`를 붙여 처리한다.
- static 이벤트를 구독한 쪽은 속성과 별개로 `OnEnable`/`OnDisable`에서 구독과 해제를 쌍으로 한다.
- 분석기: 런타임 asmdef에 첫 코드를 넣을 때 같은 폴더에 `<asmdef 이름>.globalconfig`를 만들고 `build_property.UnityEnableAutoStaticsCleanupAnalysis = true`를 넣는다 (기본값은 꺼짐). 켜 두면 속성이 빠진 static은 `UAL0010` / `UAL0013` **컴파일 오류**가 되어 빌드가 막힌다. `Shared/com.catgames.core/Runtime/CatGames.Core.globalconfig`를 본보기로 삼는다.
- 근거 문서: Unity 매뉴얼 "Enter Play mode without domain reload", API 레퍼런스 `AutoStaticsCleanupAttribute`.

### 5.5 현지화 (화면 문구와 언어)

화면 문구와 언어 전환은 Unity 공식 Localization 패키지로 한다. 아래에서 "실측"은 Unity 6.6 + Localization 1.5.13 에서 잰 것이다.

- **언어 상태를 직접 만들지 않는다.** 지금 언어는 `LocalizationSettings.SelectedLocale` 하나뿐이다. 바꿀 때도 거기에 대입하고, 바뀜은 `LocalizationSettings.SelectedLocaleChanged` 로 듣는다 (`OnEnable`/`OnDisable` 쌍). "현재 언어" 변수, 자체 표, 자체 바뀜 이벤트를 따로 두지 않는다.
- **화면에 보이는 글자는 전부 String Table 에서 온다.** 런타임 코드와 ScriptableObject 에 화면 문구를 리터럴로 두지 않는다 (로그·예외 메시지는 한국어 리터럴 그대로). 수, `N/M`, `HH:MM` 처럼 글자가 없는 것만 표를 지나지 않는다.
- **씬에 놓인 라벨**은 `LocalizeStringEvent` 로 묶는다 (`OnUpdateString` 에 `TMP_Text.text` 를 `UnityEventTools.AddPersistentListener` 로 걸고 호출 상태를 `EditorAndRuntime` 으로). 런타임 컴포넌트가 글자를 써넣는 라벨에는 붙이지 않는다 (둘이 서로 덮어쓴다).
- **코드가 만드는 글자**(안내, 수·이름이 끼는 문구)는 표에서 꺼내는 한 곳의 도우미를 지난다. 표 조회는 호출마다 할당이 있으므로(실측) `Update` 계열에서 부르지 않는다. 문구를 필드에 담아 두지 않는다 (언어가 바뀌면 낡는다).
- **키는 모든 언어의 표에 비지 않은 값으로 있어야 한다.** 없으면 예외가 아니라 `No translation found for ...` 라는 글자가 화면에 그대로 나온다(실측). 표의 완전성은 테스트로 지킨다.
- **언어별 글꼴**은 Asset Table + `LocalizedTmpFont` 로 바꾼다. 한글·한자·가나 글꼴은 동적(Dynamic) 다중 아틀라스 TMP 글꼴 에셋으로 만들고, TMP fallback 으로 끼워 넣지 않는다. Asset Table 이 가리키는 에셋은 `Resources/` 밖에 둔다 (Addressables 가 `Resources/` 안의 하위 에셋을 읽지 못한다).
- 동적 글꼴 에셋은 `m_GetFontFeatures` 를 끈 채로 만들고, 만든 뒤 플레이 모드를 한 번 거친 상태를 커밋한다. 켜 두면 실행할 때마다 커닝 기록이 에셋에 쌓여 git 에 잡음이 생긴다(실측). 글리프가 있는지는 `Font.HasCharacter` 가 아니라 TTF 의 cmap 으로 가린다 (`Font.HasCharacter` 는 OS 글꼴로 넘어가 전부 있다고 답한다. 실측).
- **시작 언어**는 Localization Settings 의 startup selector 로 정한다. `PlayerPrefLocaleSelector` 는 쓰지 않는다 (초기화할 때마다 `PlayerPrefs` 에 쓴다. 실측). 고른 언어의 저장은 §5.2 대로 `core/Save` 를 지난다.
- 초기화와 표·에셋 읽기는 동기로 둔다 (`InitializeSynchronously`, 두 데이터베이스의 `AsynchronousBehaviour = ForceSynchronous`). 기본값(비동기)이면 언어를 바꾼 뒤 13–15 프레임 동안 옛 글자가 남는다(실측).
- Localization Settings, Locale, 표, 글꼴 에셋은 에디터 스크립트(빌더)로 만든다 (§10). **표를 지우고 다시 만들지 않는다**: 키의 id 가 시각으로 발급되어 다시 만들면 달라진다. 없는 것만 더하고 값이 다를 때만 쓴다.
- 테스트는 언어를 고정한 채 돈다 (기본 `en`). 실제 기기 언어, `PlayerPrefs`, 실제 저장 폴더에 기대는 테스트를 만들지 않는다 (§7).
- 위 구조(시작 언어 선택기, 글꼴을 바꾸는 컴포넌트, 기기 설정의 저장)는 지금 `Games/CatVillage` 에 있다. 둘째 게임이 쓰게 되면 공통 패키지로 올린다 (§1-2).

---

## 6. 고양이 캐릭터 규칙

모든 게임에 등장하는 캐릭터는 **고양이**다. 이 규칙은 장르와 무관하게 적용된다.

### 6.1 공통 시스템 (`com.catgames.cats`)

> `CatDefinition`, `CatFace`는 목표 설계다. 구현 여부는 §2.2 표를 확인한다.

- `CatDefinition` (ScriptableObject): 이름, 종(털 색·무늬), 성격 태그, 기본 표정 세트, 음성(SFX) 세트, 스킨 목록. 모든 게임은 이 SO를 그대로 쓰고 게임별 능력치는 **별도 SO로 확장**한다 (`CatRunnerStats`가 `CatDefinition`을 참조). 지금 있는 필드는 §2.2 표를 본다. 에셋은 패키지의 `CatRosterBuilder` 가 로스터 문서에서 옮겨 만든다 (게임의 빌더가 패키지에 쓰지 않는다).
- 표준 애니메이션 상태 이름 (모든 고양이 애니메이터가 반드시 가짐): `Idle`, `Walk`, `Run`, `Jump`, `Fall`, `Land`, `Happy`, `Sad`, `Sleep`, `Hurt`. 게임 고유 상태는 추가만 하고 표준 상태를 빼지 않는다.
- 표준 표정: `Neutral`, `Happy`, `Surprised`, `Sleepy`, `Angry`, `Love`. `CatFace` 컴포넌트로 교체한다.
- 고양이 울음 SFX는 고양이별로 `SFX_<Cat>_Meow`, `SFX_<Cat>_Purr`, `SFX_<Cat>_Hiss` 최소 3종.

### 6.2 아트·톤 가이드 (요약, 상세는 `Docs/art-style-guide.md`)

- **귀여움 우선**: 둥근 실루엣, 큰 눈, 짧은 다리, 파스텔 톤. 사실적 비율 금지.
- 고양이는 **죽지 않는다.** 실패 연출은 "기절", "낮잠", "도망"으로 표현한다. 피·상처 표현 금지.
- 적이나 장애물도 고양이거나 고양이 세계관 소품(털뭉치, 청소기, 오이)이다. 인간은 손·발 정도만 등장한다.
- 로스터 고양이는 게임을 넘어 성격이 일관되어야 한다. 성격·말투·좋아하는 것은 `Docs/cat-roster.md`가 단일 진실이다.
- 스프라이트 기준 해상도: 1 Unity 유닛 = 100 px, 캐릭터 기본 크기 256×256 px. 아틀라스 최대 2048.

---

## 7. 테스트

- 공통 패키지는 **반드시** `Tests/`에 테스트를 갖는다. 순수 로직(세이브 직렬화, 이벤트 버스, 풀)은 EditMode 테스트, MonoBehaviour 동작은 PlayMode 테스트.
- 게임 프로젝트는 밸런스 계산, 상태 머신 전이 등 순수 로직을 테스트한다. 렌더링·입력은 수동 QA.
- 테스트 클래스는 `<대상>Tests`, 메서드는 `<메서드>_<조건>_<기대결과>` (`Jump_WhenAirborne_DoesNothing`).
- 테스트 asmdef는 `UnityEngine.TestRunner`, `UnityEditor.TestRunner`를 참조하고 `precompiledReferences`에 `nunit.framework.dll`을 지정하며 `UNITY_INCLUDE_TESTS` 제약을 건다. 폐기된 `optionalUnityReferences`는 쓰지 않는다. `Shared/com.catgames.core/Tests/`의 asmdef를 본보기로 삼는다.
- PlayMode 테스트는 실제 씬(`Boot`, `Title`, `Game`)을 불러와 검증한다. 화면을 그리는 테스트가 있으면 `-nographics` 없이 실행한다.
- 입력 테스트는 `InputTestFixture`를 쓰지 않는다 (이 버전에서 플레이 모드 내부 오류가 난다). 가상 기기를 `InputSystem.AddDevice`로 추가하고 `InputSystem.QueueStateEvent`로 상태를 넣는다. `Games/CatVillage`의 `TapInputTests`를 본보기로 삼는다. 두 손가락이 함께 닿는 경우는 `TouchState.touchId` 를 달리해 넣는다 (`FarmTouchTests`).
- 할당이 없는지 보는 테스트(`Is.Not.AllocatingGCMemory()`)는 재는 델리게이트를 변수에 담아 한 번 미리 부른 뒤 같은 델리게이트에 단언한다. 처음 불릴 때 한 번만 생기는 할당이 섞여, 미리 부르지 않으면 할당이 없는 코드도 실패한다 (Unity 6.6 에서 실측). `using UnityEngine.TestTools.Constraints;` 와 `using Is = UnityEngine.TestTools.Constraints.Is;` 가 필요하다.
- 세이브를 읽거나 쓰는 씬을 띄우는 PlayMode 테스트는 씬을 불러오기 전에 임시 폴더의 `SaveSystem` 을 `Services` 에 올린다. 어떤 테스트도 실제 `Application.persistentDataPath` 를 읽거나 쓰지 않는다. 테스트가 끝나면 `Time.timeScale` 과 가상 입력 기기를 되돌리고 씬의 오브젝트를 비운다. `Games/CatVillage` 의 `SceneTestBase` 를 본보기로 삼는다.
- 화면 글자를 보는 PlayMode 테스트는 씬을 열기 전에 언어를 `en` 으로 고정한다 (§5.5). 다른 언어를 보는 테스트는 스스로 바꾸고, 끝나면 `en` 으로 되돌린다. 기기 언어는 가짜로 바꿔 끼운다 (실제 `Application.systemLanguage` 에 기대지 않는다).
- 배치 모드의 PlayMode 테스트는 프레임 속도 제한이 없으면 초당 수천 프레임으로 돌고, `OnApplicationFocus`/`OnApplicationPause` 가 오지 않는다. 그래서 프레임 수가 아니라 조건이나 실제 시간으로 기다리고, 수명주기 콜백에 걸린 동작은 공개 메서드를 직접 불러 검증한다. 정확한 게임 시각을 단언하는 테스트는 `Time.timeScale = 0` 으로 시계를 멈춘 채 실행한다 (씬 로드와 unscaled 시간의 연출은 그대로 진행된다).
- `Time.timeScale = 0` 에서는 `CatMover` 가 길의 끝에 도착하지 않는다 (`Arrived` 가 나지 않는다). 걸어가서 일어나는 일(상호작용, 지역 이동)을 보는 테스트는 시간을 흘리고 조건으로 기다린다.
- 커맨드라인 실행 (`-runTests`에는 `-quit`을 붙이지 않는다. 테스트가 끝나기 전에 에디터가 종료될 수 있다):

```bash
"/Applications/Unity/Hub/Editor/$(cat UNITY_VERSION)/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath Games/CatRunner -runTests -testPlatform EditMode -testResults /tmp/results.xml
```

---

## 8. Git 규칙

- 브랜치: `main` (항상 빌드 가능) ← `feat/<game>-<topic>`, `fix/<game>-<topic>`, `shared/<package>-<topic>`.
- 커밋 메시지: `<scope>: <요약>` 형식. scope는 게임 폴더명 소문자 또는 패키지 짧은 이름.
  - `runner: 더블 점프 추가`
  - `core: SaveSystem 버전 마이그레이션`
  - `cats: Mochi 표정 세트 추가`
  - `repo: .gitignore 갱신`
- 바이너리 에셋(png, psd, wav, fbx 등)은 **Git LFS**. `.gitattributes`가 관리한다.
- `.meta` 파일은 반드시 함께 커밋한다. 에셋 이동은 Unity 에디터 안에서만 (meta GUID 유지).
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln`은 커밋하지 않는다.
- 씬·프리팹 충돌을 피하기 위해 **한 씬은 한 사람이** 수정한다. 큰 씬은 프리팹으로 쪼갠다.
- 공통 패키지 변경은 `CHANGELOG.md`에 한 줄 추가하고 `package.json` 버전을 SemVer로 올린다.

---

## 9. 새 게임 추가 체크리스트

1. Unity Hub에서 `UNITY_VERSION` 버전, **2D (URP)** 템플릿으로 `Games/<CatName>` 생성.
2. `Edit > Project Settings > Editor`: Asset Serialization = Force Text, Version Control = Visible Meta Files. Enter Play Mode Settings는 기본값 Reload Scene only를 유지한다 (§5.4).
3. `Packages/manifest.json`에 공통 패키지 추가:
   ```json
   "com.catgames.core": "file:../../../Shared/com.catgames.core",
   "com.catgames.cats": "file:../../../Shared/com.catgames.cats",
   "com.catgames.ui": "file:../../../Shared/com.catgames.ui",
   "com.catgames.services": "file:../../../Shared/com.catgames.services"
   ```
   공통 패키지 테스트가 Test Runner에 확실히 뜨도록 같은 파일 최상위에 `"testables": ["com.catgames.core", "com.catgames.cats", "com.catgames.ui", "com.catgames.services"]`도 추가한다.
4. `Assets/_Project/` 하위 폴더를 §2.3대로 생성, `Scripts/Runtime/CatGames.<GameName>.asmdef` 와 `Editor`, `Tests` asmdef 생성.
5. `Boot`, `Title`, `Game` 씬 생성 후 Build Settings에 `Boot`를 0번으로 등록.
   화면 문구가 생기면 `com.unity.localization` 을 넣고 §5.5 를 따른다 (처음부터 넣는 편이 나중에 옮기는 것보다 싸다).
6. 세로/가로, 타깃 프레임레이트, 안드로이드 최소 API를 `ProjectSettings`에 설정.
7. `Docs/<GameName>.md`에 장르·핵심 루프·등장 고양이를 한 페이지로 기록.
8. `README.md` 게임 목록에 추가.

2~6번 설정은 손으로 하지 말고 에디터 스크립트로 적용한다. `Games/CatVillage/Assets/_Project/Scripts/Editor/ProjectSetup.cs`를 본보기로 삼는다. 이 스크립트는 폴더 생성, 템플릿 설정 이동, 씬 생성과 빌드 등록, 플레이어 설정을 반복 실행해도 같은 결과가 나오게 처리한다.

---

## 10. Claude 작업 지침

- 코드를 작성하기 전에 해당 기능이 `Shared/` 패키지에 이미 있는지 먼저 확인한다 (`grep -r "class <Name>" Shared/`).
- §2.2 표에서 "예정"인 API는 존재하지 않는다. 필요하면 패키지에 먼저 구현하고 테스트를 붙인 뒤 표를 "완료"로 바꾼다.
- 두 게임 이상에서 같은 코드가 필요해지면 복사하지 말고 패키지로 승격하는 변경을 제안한다.
- Unity 에디터 없이 생성한 에셋(.asset, .prefab, .unity)은 YAML을 손으로 쓰지 않는다. 에디터 스크립트(`Editor/`)로 생성하거나 사용자에게 에디터 작업을 요청한다. 단, `.cs`, `.asmdef`, `.json`, `.uss/.uxml`은 직접 작성한다.
- 에디터 스크립트에서 씬을 열거나 새로 만들면 그 전에 불러온 에셋 참조가 무효가 된다. 씬을 연 뒤에 `AssetDatabase.LoadAssetAtPath`로 다시 불러온다.
- 에디터 스크립트나 테스트에서 `SerializedObject` 로 배열의 길이를 줄일 때는 먼저 `ClearArray()` 하고 적용한 뒤에 길이와 값을 넣는다. 앞부분의 값이 같은 채로 길이만 줄이면 `ApplyModifiedProperties` 가 아무것도 쓰지 않는다 (Unity 6.6 에서 실측). `Games/CatVillage` 의 `EditorAssetUtil.SetBoolArray` 를 본보기로 삼는다.
- 한 프로젝트는 Unity 프로세스 하나만 열 수 있다. 여러 에이전트가 나눠 작업할 때 Unity 실행(컴파일, 에디터 스크립트, 테스트)은 한 곳에서만 하고, 나머지는 Unity 를 띄우지 않는다. 사용자가 에디터를 열어 두었으면 배치 모드로 따로 띄우지 말고 `unity command` 로 그 에디터에 붙는다 (§3 에디터 제어).
- 새 `.cs` 파일을 만들면 Unity가 `.meta`를 생성하므로, 커밋 전 에디터를 한 번 열어 meta가 생성됐는지 확인하도록 안내한다.
- 고양이 이름·성격·표정을 새로 만들 때는 `Docs/cat-roster.md`를 먼저 읽고 등록한다.
- static 필드·이벤트를 추가하면 §5.4의 속성을 반드시 붙이고 타입을 `partial`로 선언한다.
- 성능 민감 코드(Update, 물리 콜백)를 수정했다면 할당 여부를 리뷰 코멘트에 명시한다.
- Unity 가 공식으로 권하는 방식(패키지 매뉴얼, 공식 에이전트 스킬)이 이 문서와 다르면 말없이 한쪽을 따르지 않는다. 무엇이 다른지 보이고 이 문서를 먼저 고친 뒤 코드를 바꾼다. 기본은 Unity 쪽이다. 다만 "실측"이라고 적힌 규칙은 이 버전에서 직접 겪은 사실이므로 일반 권고로 덮지 않는다.
- 응답과 문서는 한국어, 코드 식별자·커밋 scope는 영어.
