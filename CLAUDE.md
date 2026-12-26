# Cat Games 모노레포

귀여운 고양이가 나오는 **장르가 서로 다른 모바일 게임**을 여러 개 만드는 Unity 저장소다. 이 문서는 매 작업에 통째로 읽히므로 짧게 유지한다. 규칙을 하나 더할 때는 낡은 규칙을 하나 빼는지 본다. 그 파일을 만질 때만 필요한 규칙은 `.claude/rules/` 에 경로별로 둔다 (C#·현지화·테스트·그림). 되풀이하는 절차는 `.claude/skills/`, 역할별 하위 에이전트와 그 모델은 `.claude/agents/` 에 있다. 자세한 근거는 `Docs/adr/` 와 게임 문서에 둔다.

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
├── Docs/                    # 게임 문서, art-style-guide.md, cat-roster.md, adr/
└── .claude/                 # rules/ skills/ agents/ (Claude 설정. 두 컴퓨터가 git 으로 함께 쓴다)
```

- 패키지 의존은 한 방향: `services → core`, `cats → core`, `ui → core`, `ui → cats`. `core` 는 아무것도 참조하지 않고, 패키지는 게임을 참조하지 않는다.
- 게임 안: 고유 에셋은 전부 `Assets/_Project/` 아래 (`Art/`, `Audio/`, `Data/`, `Localization/`, `Prefabs/`, `Scenes/`, `Scripts/{Runtime,Editor,Tests}/`, `Settings/`). Unity 가 정한 `TextMesh Pro/`, `AddressableAssetsData/` 는 옮기지 않는다. 외부 에셋은 `ThirdParty/` 에 두고 고치지 않는다 (상속·래핑). `Resources/` 는 쓰지 않는다 (동적 로딩은 Addressables).
- 씬은 `Boot`(0번) → `Title` → `Game`.
- `.gitignore` 는 루트에 하나만 둔다.
- **게임 문서**: 허브 `Docs/<Game>.md` (방향, 기둥, 루프, 로드맵) 와 `Docs/<Game>/` (`milestones/<M>.md` 진행 기록·확인할 것·가정, `decisions.md` §9 결정 목록, `structure-notes.md` 구조 메모). 지금 마일스톤 파일만 읽고, 나머지는 grep 한다.

**공통 패키지 현황.** 아래에 없는 API 는 아직 없다. 필요하면 패키지에 구현하고 테스트를 붙인 뒤 이 줄을 고친다.
- `core`: `Services` 로케이터, `SceneFlow`, `EventBus`, `ISaveable`/`SaveSystem`, `CatLog`. `DeviceSettings` (기기 설정 섹션 `settings` v3: 언어, 왼손, 음량 둘, 진동, 흔들림 줄이기, 조준 보정)·`ISystemLanguageSource`. 따로 둔 어셈블리 `CatGames.Core.Localization` (Localization·TMP 가 있을 때만): 시작 언어 선택기 `SavedLanguageSelector`·`DeviceLanguageSelector`, 글꼴 바꾸기 `LocalizedFontAsset`. 소리 재생기 `SoundPlayer`·`SoundCue` (`CatGames.Core.Audio`: 자리 돌려 쓰기, 같은 소리의 수·틈 제한, 변형, 고리, 곡 바꾸기, 곡만의 크기 `SetMusicVolume`, 환경음 자리, 배경 비켜 주기 `SetBackdropScale`, 설정 음량). 에디터 `IosPlayerBuild` (iOS 빌드 절차), `SoundImport` (소리 들여오기). 시험용 `CatGames.Core.TestSupport` 의 `EngineRecorder` (엔진 소리 녹음). 예정: 풀링.
- `cats`: `CatDefinition` (코드 이름, 표기, 털·무늬 색, 성격 태그. 에셋 `Runtime/Roster/SO_Cat_<Name>`). `CatAnimator` (표준 상태 10개 = `CatPoseSet` 의 자세 그림 다섯 + `CatMotion` 의 코드 트윈, 표 `Runtime/Animation/SO_CatMotion_Standard`). `CatPoseSet.Face` (선 자세 그림 속 머리의 정사각형, 동그란 얼굴을 자를 때). `CatPoseSet.GetFacing` (자세 그림이 원래 보는 옆쪽, 꼬리의 반대)와 `CatAnimator.SetFacingLeft` (볼 쪽을 받아 그림마다 뒤집는다. 게임이 `flipX` 를 직접 쓰지 않는다). `CatAnimator.Nudge` (자세는 그대로 두고 짧은 통 튐·갸웃을 더한다). `CatAnimator.StopOnce` (한 번 재생 `PlayOnce` 를 끝나기 전에 끊고 바탕 상태로 돌아간다. 걷기 시작할 때 쓴다). 자세 그림 30장과 자세 모음 (`Runtime/Art/<Cat>/`, `Runtime/PoseSets/SO_CatPoseSet_*`, 빌더 `CatPoseSetBuilder` 가 들여오기·머리 자리·보는 쪽 표를 맡고 아틀라스는 게임이 묶는다). 목소리 `CatVoice`·`CatVoiceId` (열 가지, `Runtime/Voices/`, 빌더 `CatVoiceBuilder`. 게임마다의 크기는 `Play` 의 volume 으로 곱한다). 예정: 표정·스킨·눈 색, `CatFace`.
- `ui`: `SafeAreaFitter`, 한글 글꼴 Jua (`Runtime/Fonts`, TTF·TMP 동적 에셋·OFL, `JuaFontBuilder` 가 만들고 글자를 검사한다). 떠 있는 스틱 `TouchStick`, 누름 단추 `TouchButton` (가상 게임패드로 넣는다). 설정 창의 줄 `SettingVolume` (칸을 눌러 바로 고르기, 끝의 단추 끄기)·`SettingToggle`.
- `services`: 진동 `IHaptics`·`HapticsFactory`·`PacedHaptics` (기기 설정과 틈을 지킨다. 네임스페이스 `CatGames.Haptics`. `CatGames.Services` 네임스페이스에는 타입을 두지 않는다: `Services.Get` 이 가려진다). 다른 앱의 소리 `IOtherAudio`·`OtherAudioFactory` (네임스페이스 `CatGames.OtherAudio`). 공유 창 `IShareSheet`·`ShareSheetFactory`·가리킬 자리 `ShareAnchor` (네임스페이스 `CatGames.Sharing`. 글 하나를 건넨다, iOS 만. 없는 곳은 `IsSupported` 가 false 라 화면이 단추를 내지 않는다. 시험용 `RecordingShareSheet`). 네트워크 채널의 인터페이스 `INetChannel` (`Pump`·`Flush`, 방장이 한 상대를 끊는 `Disconnect`, 끊김의 까닭 `NetLeaveReason`, 번호의 한도 `NetLimits`)·`NetWriter`·`NetReader` (어셈블리 `CatGames.Net`, 엔진 참조 없음. 계약은 `Documentation~/net-channel.md`), Unity Transport 위의 구현 `TransportChannel` (어셈블리 `CatGames.Net.Transport`: `com.unity.transport` 를 매니페스트에 넣은 게임에서만 컴파일된다. 지금은 개발용 직접 UDP, 127.0.0.1 만. 그 입구는 에디터와 Development 빌드에만 있다)·열리지 못한 까닭 `NetOpenFailure` 와 시험용 가짜 채널·가짜 기기 시계 `FakeNet`·`FakeDeviceClock` (`CatGames.Net.TestSupport`, `Tests/Support`). 코드로 만나는 방 서비스의 계약 `IRoomService`·`IRoomEntry` (`Update(now)` 로 돌린다, 닫힌 까닭 `RoomFailure`, 코드의 모양 `RoomCodeShape` (`Find` 가 붙여 넣은 글에서 코드를 찾는다). 계약은 `Documentation~/room-service.md`), 그 가짜 `FakeRoomService` 와 개발용 루프백 `LoopbackRoomService` (코드 = 포트. 배포 빌드에는 없다). 예정: 릴레이 (UGS), 광고, IAP, 분석, 알림.

## 3. 기술 스택

- Unity 는 `UNITY_VERSION` 의 버전 (6000.6.3f1, LTS 아닌 Supported 릴리스). 올릴 때는 전 프로젝트를 함께 올린다.
- 렌더링 URP 2D, 입력 Input System (레거시 `Input.*` 금지), UI 는 UGUI + TextMeshPro, 동적 로딩 Addressables (지금은 현지화 표와 글꼴만), 현지화 Unity Localization, 비동기 `async`/`Awaitable`, 테스트 Unity Test Framework, 저장 JSON 을 `core/Save` 로.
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
- Localization·Addressables 가 스스로 붙이는 이름은 그대로 둔다. 우리가 정하는 것은 표 컬렉션 이름 (`GameText`) 과 Locale 에셋 이름 (`Locale_ko`, Addressables 그룹 이름에 들어가므로 바꾸지 않는다) 둘이다.
- 고양이 이름은 `Docs/cat-roster.md` 에 등록된 것만 쓴다. 새 고양이는 먼저 등록한다.

## 5. 아키텍처

C# 세부 규칙(MonoBehaviour, `Update` 금지 사항, 비동기, 화면 입력, static 상태, 에디터 스크립트)은 `.claude/rules/csharp.md`, 현지화는 `.claude/rules/localization.md` (근거 ADR 0003) 에 있다.

- 전역 접근은 `Services.Get<T>()` 하나로 한다. 매니저마다 `Instance` 를 두지 않는다.
- 시스템 사이의 통신은 `EventBus` 로 한다. UI 는 게임플레이를 직접 참조하지 않는다.
- 런타임에 SO 인스턴스를 고치지 않는다. 복사해서 쓴다.
- 저장은 `ISaveable` 로만 하고, 저장 데이터에 버전 필드를 둔다. `PlayerPrefs` 나 파일 IO 를 직접 쓰지 않는다.
- 광고·IAP·분석 SDK 는 `com.catgames.services` 뒤에만 둔다. 게임 코드에 SDK 의 `using` 이 있으면 잘못이다.
- 플랫폼 분기는 전처리기보다 인터페이스 구현을 바꿔 끼우는 쪽으로 한다.
- 도메인 리로드를 끈 채로 둔다. `const` 가 아닌 static 에는 `[AutoStaticsCleanup]`/`[NoAutoStaticsCleanup]` 을 붙인다 (분석기가 잡는다).
- 화면에 보이는 글자는 전부 String Table 에서 온다 (숫자, `N/M`, `HH:MM` 만 예외).

## 6. 고양이

- `CatDefinition` 은 모든 게임이 그대로 쓴다. 게임별 능력치는 따로 둔 SO 가 참조한다. 에셋은 패키지의 `CatRosterBuilder` 가 `Docs/cat-roster.md` 를 읽어 만든다.
- 톤:
  - 둥글고 큰 눈, 파스텔.
  - 고양이는 죽지 않는다. 실패는 기절, 낮잠, 도망으로 그린다. 피나 상처는 그리지 않는다.
  - 적은 고양이 세계의 소품(털뭉치, 청소기, 오이)이다. 인간은 손발만 나온다.
  - 성격과 말투는 `cat-roster.md` 가 기준이다. 자세한 것은 `Docs/art-style-guide.md` 에 있다.
- 애니메이션 상태·표정·울음 소리·스프라이트 규격은 `.claude/rules/art.md` 에 있다.

## 7. 테스트

- 패키지는 `Tests/` 를 반드시 갖는다. 게임은 순수 로직과 실제 씬을 불러온 PlayMode 로 본다.
- 테스트는 실제 `persistentDataPath`·`PlayerPrefs` 를 건드리지 않는다.
- 세부 규칙은 `.claude/rules/testing.md`, 실행은 `run-tests` 스킬 (`-runTests` 에는 `-quit` 을 붙이지 않는다).

## 8. Git

- **브랜치와 커밋 메시지**
  - 브랜치는 `main`(항상 빌드 가능) ← `feat/<game>-<topic>`, `fix/…`, `shared/<package>-<topic>`.
  - 커밋 메시지는 `<scope>: <요약>` 이다 (`village: …`, `core: …`, `repo: …`).
- **함께 커밋하는 것과 하지 않는 것**
  - 바이너리는 Git LFS 로 올린다.
  - `.meta` 는 함께 커밋하고, 에셋 이동은 에디터 안에서만 한다.
  - `Library/`·`Temp/`·`Logs/`·`UserSettings/`·`*.csproj`·`*.sln`·`Builds/`·`.claude/settings.local.json` 은 커밋하지 않는다.
- 패키지를 바꾸면 `CHANGELOG.md` 에 한 줄을 적고 SemVer 버전을 올린다.
- 공개 저장소다. 비밀 값, 개인 경로, 계정 정보를 넣지 않고, 푸시 전에 새 줄을 검사한다.

## 9. 새 게임

1. 2D(URP) 템플릿으로 `Games/<CatName>` 을 만든다.
2. 공통 패키지를 `file:../../../Shared/<pkg>` 로 넣고, 같은 파일의 `testables` 에도 넣는다.
3. 설정, 폴더, asmdef, `Boot`/`Title`/`Game` 씬과 빌드 등록은 에디터 스크립트로 반복 가능하게 한다. 본보기는 CatVillage `ProjectSetup.cs` 다. 화면 문구가 생기면 처음부터 현지화 규칙을 따른다.
4. `Docs/<Game>.md` 에 장르, 핵심 루프, 고양이를 적고 `README.md` 목록에 더한다.

## 10. Claude 작업 방식

**우선순위** (사용자 결정 2026-12-12):
1. 결과의 퀄리티.
2. 그 퀄리티가 사용자 한 사람의 판단·지식에 갇히지 않는 것. 사실상 1인 개발이라 사용자의 의견이 상한이 되지 않게 한다.
3. 토큰 낭비 줄이기. 결과를 위해 드는 사용량은 아끼지 않되, 결과에 보태지 않는 읽기·출력·반복은 하지 않는다 (사용자 결정 2026-12-14).

**맡기는 방식.** 사용자는 마일스톤의 목표와 범위를 준다. Claude 는 그 안에서 설계, 단계 나누기, 구현, 검증, 커밋을 묻지 않고 진행한다. 절차는 `milestone` 스킬에 있다.
- 시작할 때 목표, 단계, 끝났다는 기준을 한 화면 이내로 보이고, **바꾸면 더 좋아질 점**을 근거와 함께 반드시 짚는다.
- **시킨 대로만 만들지 않는다.**
  - 지시나 명세보다 나은 길이 보이면 근거를 들어 반대하고 대안을 낸다.
  - 설계 전에는 같은 장르의 잘 된 사례가 그 문제를 어떻게 푸는지 조사한다. 원리만 가져오고 특정 게임은 베끼지 않는다.
- 멈추고 묻는 것은 넷뿐이다:
  1. 취향: 재미, 톤, 말투, 고양이 성격.
  2. 범위를 넓히거나 줄이는 일.
  3. 되돌리기 어렵거나 저장소 밖에 닿는 일: main 에 병합·푸시, 지우기, 유료·계정이 필요한 것, 서명.
- **작업 브랜치 푸시는 상시 허락이다** (사용자 결정 2026-12-12): `feat/`·`fix/`·`shared/` 브랜치는 커밋한 뒤 묻지 않고 `origin` 에 푸시한다. 두 컴퓨터가 이어서 작업하기 위해서다. 강제 푸시는 묻는다.
  4. 이 문서의 원칙을 바꾸는 일.
- **취향은 열린 질문으로 묻지 않는다.** 실제로 만든 시안 2–3개와 추천 하나를 보이고 고르게 한다. 기다리는 동안은 추천안으로 진행하고, 질문은 모아서 한 번에 묻는다.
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
- **병합 전**에는 아래를 거친다. 퀄리티 검사를 사용자 플레이 하나에만 기대지 않는다.
  1. Claude 가 iOS 시뮬레이터로 먼저 둘러본다 (`ios-sim-check` 스킬).
  2. 결론을 주지 않은 독립 리뷰어들이 동시에 본다: 코드(`reviewer-code`), 게임 디자인(`reviewer-design`), 아트(`reviewer-art`, 화면이 바뀐 때), 모바일 UX(`reviewer-ux`, UI 가 바뀐 때). 같은 머리가 만들고 검사하는 맹점을 줄인다. 심각한 지적은 고친 뒤에 넘긴다.
  3. 사용자가 Claude 가 만든 체크리스트를 따라 10–15분 플레이한다.
  4. 받은 느낌을 다음 목표에 반영한다.
- 푸시한 뒤에는 저장소 주인(외부 테스터)이 플레이하고 GitHub 이슈로 피드백을 준다. 다음 마일스톤을 시작하기 전에 열린 이슈를 읽는다 (`gh issue list`).

**Unity 와 하위 에이전트.**
- **Unity 는 한 번에 하나.** 한 프로젝트에는 Unity 프로세스가 하나만 뜬다. 그래서 Unity 를 쓰는 단계는 하나씩 순서대로 하고, 맡은 에이전트가 배치 모드의 빌더와 테스트를 직접 돌려 스스로 고친다.
- **열린 에디터에는 붙는다.** 에디터가 GUI 로 열려 있으면 `unity command --project-path <절대 경로>` 로 붙는다. 실제 저장을 쓰는 플레이 모드는 GUI 에서 돌리지 않는다. 사용자가 에디터를 열어 달라고 하면 `unity open <절대 경로> --until-ready --non-interactive` 로 연다.
- **훅** (`.claude/settings.json`): `.cs` 를 고치면 그 어셈블리를 Unity 없이 같은 컴파일러·분석기로 컴파일해 오류를 알린다 (Unity 가 남긴 응답 파일을 빌린다. 다른 어셈블리로 번진 오류는 못 본다). `git commit`/`git push` 전에는 새 줄에서 개인 경로, 이메일, 토큰을 찾아 막는다.
- 빌더(`PlaceholderWorldBuilder.Build`)를 돌리면 씬 세 개가 fileID 번호만 바뀌어 잡힌다. 내용이 같으면 `git checkout` 으로 되돌린다.
- **오케스트레이터의 확인.** 커밋 전에 diff 와 결과 파일을 직접 다시 본다.
- **병렬 작업.** Unity 를 띄우지 않는 조사와 문서 일은 동시에 해도 된다. worktree 로 Unity 를 여러 개 띄우는 일은 디스크가 넉넉할 때만 한다 (`Library/` 하나가 수 GB).

**모델과 노력** (사용자 결정 2026-12-14). 결과에 닿는 곳은 모델도 노력도 낮추지 않는다. 역할별 모델·노력은 `.claude/agents/` 의 `model`·`effort` 에 고정돼 있다. Claude 는 묻지 않고 고르고, 쓴 것을 마일스톤 파일에 적는다.
- 마일스톤 설계(재미에 닿는 설계 포함)는 Fable, 노력 max 다 (Agent 호출에 `effort: max`). 병합 전 리뷰 넷도 Fable, max 다.
- 구현:
  - 저장·시간 계산, 처음 건드리는 영역, 화면·느낌·수치가 주인인 일, 공통 패키지의 새 API 는 `implementer-deep` (Fable, high).
  - 그 밖의 구현은 `implementer` (Opus, high). Sonnet 은 쓰지 않는다.
  - 구현에 max 를 쓰지 않는 까닭: 시간 대부분이 Unity 실행이고 맞고 틀림은 테스트가 판정해, 더 생각해도 결과가 거의 달라지지 않는다.
- 오케스트레이션은 Opus, 장르 조사는 Opus high 다.
- 검색과 기계적 수정은 가장 싼 것이다 (노력을 올려도 결과가 같다). 확신이 없으면 비싼 쪽을 고른다.
- 같은 문제에서 가설이 두 번 빗나가면 Fable 에 넘긴다. 리뷰가 찾은 심각한 문제의 수정은 `implementer-deep` 이 한다.
- 병합 전 리뷰 뒤에 고친 것이 저장·씬 전환·입력 같은 위험한 코드를 건드리면, 병합 전에 `reviewer-code` 를 한 번 더 받는다.
- **울트라코드·워크플로는 값을 하는 때 묻지 않고 쓴다** (사용자 결정 2026-12-14): 저장·시간 계산의 큰 변경, 공통 패키지의 첫 설계, 여러 시스템에 걸친 넓은 변경의 마지막 리뷰, 새 게임의 첫 큰 덩어리. 쓴 이유와 대략의 사용량을 보고와 마일스톤 파일에 적는다. 일반 단계·작은 수정·그림 손질에는 쓰지 않는다 (토큰 낭비).

**토큰 낭비 줄이기** (퀄리티를 해치지 않는 것만):
- 게임 문서는 지금 마일스톤 파일만 읽는다.
- 긴 출력은 파일로 받아 필요한 줄만 읽는다. 이미지 여러 장은 한 장으로 붙여 본다.
- 전체 테스트는 백그라운드로 돌리고 폴링하지 않는다. 실패는 `-testFilter` 로 하나만 재현해 고친다.
- 하위 에이전트는 값을 할 때만 띄운다. 브리프에는 경로와 이미 아는 사실을 넣는다. 다만 리뷰어에게는 결론을 넣지 않는다.
- 명세, 보고, 문서는 서로 가리키고 베끼지 않는다.

**두 컴퓨터** (맥미니, 맥북):
- 세션을 시작하면 `git fetch` 하고 작업 브랜치가 원격보다 뒤면 당겨 온다. 끝낼 때는 커밋하고 푸시한다.
- 저장소의 `CLAUDE.md` 와 `.claude/` 는 git 으로 함께 쓴다. 기계마다 다른 것만 `.claude/settings.local.json` 과 로컬 메모리에 둔다.
- 두 컴퓨터 모두에 해당하는 사실을 알게 되면 로컬 메모리가 아니라 이 문서나 `.claude/rules/` 에 적는다.

**코드와 에셋.**
- 새로 만들기 전에 `Shared/` 에 이미 있는지 grep 한다.
- iOS 빌드는 `ios-sim-check` 스킬을 따른다. 활성 플랫폼을 iOS 로 바꾼 뒤 빌드해야 Addressables 가 실리고 (실측), 빌드가 바꾼 URP 설정 두 파일은 되돌린다.
- 응답과 문서는 한국어, 식별자와 커밋 scope 는 영어로 쓴다.
