---
paths:
  - "**/*.cs"
  - "**/*.asmdef"
  - "**/*.globalconfig"
---

# C# 규칙 (CLAUDE.md §5 의 세부)

## MonoBehaviour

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
- **화면 입력** (두 엄지 조작, M10d)
  - 월드는 화면 누름을 받지 않는다. 걷기는 `Move`, 일은 `Act` 액션이고, 화면에서는 UGUI 위의 `OnScreenControl`(`FloatingStick`, `ActionPadButton`)이 그 값을 낸다. UI 위의 누름은 UGUI 의 이벤트가 가른다.
  - 화면 아무 데나의 누름을 봐야 하면 `<Pointer>/press` 에 묶지 않는다. 먼저 닿은 손가락 하나만 받는다 (실측). PassThrough 액션을 `<Touchscreen>/touch*/press`, `<Mouse>/leftButton`, `<Pen>/tip` 에 묶는다 (본보기 `IA_Gameplay` 의 `Tap`, 핫바가 판 밖 누름에 접는 데 쓴다).

## 일반

- 중괄호는 Allman 스타일로 쓴다. early return 의 `if (x) return;` 만 한 줄을 허용한다.
- 지역 변수는 `var` 를 우변의 타입이 뻔할 때만 쓴다. 숫자 리터럴은 접미사를 붙인다 (`1f`).
- `using` 순서: `System*` → `Unity*` → `CatGames.*` → 그 외. 쓰지 않는 것은 지운다.
- public API 에는 `/// <summary>` 한 줄을 단다. 주석은 "왜"를 쓴다.
- 매직 넘버는 쓰지 않는다.
- 로그는 `CatLog` 로만 쓰고, 임시 로그를 커밋하지 않는다.
- 빈 `catch {}` 는 쓰지 않는다.
- `.editorconfig` 를 따른다 (4칸, UTF-8, LF).
- 화면에 보이는 글자를 만드는 코드는 `.claude/rules/localization.md` 를 따른다.
- `Update` 같은 성능 민감 코드를 고쳤으면 할당 여부를 보고에 적는다.

## static 상태 (도메인 리로드 없음)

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

## 에디터 스크립트

- `.asset`·`.prefab`·`.unity` 는 YAML 을 손으로 쓰지 않고 에디터 스크립트로 만든다. `.cs`·`.asmdef`·`.json` 은 직접 쓴다. 새 `.cs` 의 `.meta` 는 Unity 가 만든 것을 커밋한다.
- 에디터 스크립트에서 씬을 열면 그 전에 불러온 에셋 참조가 무효가 된다. 연 뒤에 다시 불러온다.
- `SerializedObject` 로 배열을 줄일 때는 `ClearArray()` → 적용 → 다시 채운다. 앞 값이 같으면 길이만 줄인 것이 저장되지 않는다 (실측. 본보기 `EditorAssetUtil.SetBoolArray`).
