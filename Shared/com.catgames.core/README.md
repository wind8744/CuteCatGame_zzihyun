# com.catgames.core

씬 흐름, 세이브, 오디오, 오브젝트 풀, 이벤트 버스, 로깅

사용 규칙은 루트 CLAUDE.md를 따릅니다. 구현 현황은 CLAUDE.md §2 의 "공통 패키지 현황"를 봅니다.

## 이벤트 버스 (`CatGames.Core.Events`)

`EventBus` 를 `Services` 에 등록해 씁니다. 이벤트는 `readonly struct` 입니다.

- `OnEnable` 에서 `Subscribe<T>(handler)`, `OnDisable` 에서 `Unsubscribe<T>(handler)`.
- `Publish<T>(message)` 는 동기입니다. 핸들러가 던진 예외는 기록하고 나머지 핸들러를 계속 부릅니다.
- 마지막 값을 기억하지 않습니다. 첫 값은 발행자가 `Start` 에서 한 번 냅니다.

## 세이브 시스템 (`CatGames.Core.Save`)

`new SaveSystem(폴더)` 를 `Services` 에 등록해 씁니다. 만들어질 때 파일을 읽습니다.

- 저장할 상태의 주인이 `ISaveable` 을 구현하고 `Awake` 에서 `Register(this)`, `OnDestroy` 에서 `Unregister(this)` 합니다. 저장된 섹션이 있으면 `Register` 안에서 바로 `RestoreState` 가 불립니다.
- `Save()` 는 동기입니다. 임시 파일에 쓰고 이름을 바꿔 넣으며 직전 파일은 `.bak` 으로 남깁니다.
- 읽을 수 없는 파일과 더 새 버전의 파일은 지우지 않고 다른 이름으로 남깁니다. 주 파일이 깨졌거나 읽히지 않으면 백업으로 물러납니다 (더 새 버전일 때는 물러나지 않습니다).
- `RestoreState` 는 자기가 스스로는 쓰지 않는 값을 만나면 조용히 고치지 말고 던집니다. 그러면 원본 파일이 보존되고 릴리스 빌드에도 로그가 남습니다.
- DTO 의 필드 이름이 곧 파일 형식입니다. 필드를 바꾸면 `SaveVersion` 을 올립니다.
- 테스트는 임시 폴더를 줍니다. 이 패키지는 `Application.persistentDataPath` 를 읽지 않습니다.

## 기기 설정 (`CatGames.Core.Settings`)

`DeviceSettings` 는 게임 저장과 다른 폴더의 `SaveSystem` 에 섹션 `settings` 로 저장합니다 (ADR 0003). 언어(고르기 전에는 `null`), 왼손, 음악·효과음 음량(0..1), 진동, 화면 흔들림 줄이기, 조준 보정을 들고, 값을 바꾸면 곧바로 저장합니다. 음량 막대는 손을 뗐을 때 한 번 부릅니다. 옛 버전의 섹션은 없던 값을 기본값으로 읽습니다. 기기 언어는 `ISystemLanguageSource` 를 `Services` 에 올려 정하고, 테스트는 `FixedLanguageSource` 를 끼웁니다.

## 현지화 (`CatGames.Core.Localization`, 따로 둔 어셈블리)

`com.unity.localization` 과 `com.unity.ugui` 가 있을 때만 컴파일됩니다. 게임의 Localization Settings 의 시작 언어 선택기를 `SavedLanguageSelector` → `DeviceLanguageSelector` → 기본 언어 순으로 둡니다. 라벨마다 `LocalizedFontAsset` 을 붙이고 글꼴 표(Asset Table)의 항목을 가리키게 합니다. 언어가 고정된 라벨(언어 고르기 단추)은 `_fixedLocaleCode` 를 정하고 같은 항목을 가리킵니다.

## iOS 빌드 (`CatGames.Core.Editor.IosPlayerBuild`)

게임의 메뉴가 씬 목록과 출력 폴더를 넘겨 `IosPlayerBuild.Build(sdk, output, scenes)` 를 부릅니다. 활성 플랫폼을 iOS 로 바꿔 빌드한 뒤 (Addressables 가 활성 플랫폼으로 묶입니다) SDK 와 플랫폼을 되돌립니다.
