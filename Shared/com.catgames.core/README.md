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
