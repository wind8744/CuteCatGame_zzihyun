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
- 섹션의 참거짓은 `SaveFlag` 로 0 과 1 만 씁니다. 필드의 처음 값을 `SaveFlag.Missing` 으로 두면 빠진 키를 읽을 때 던집니다.
- `Save()` 는 동기입니다. 임시 파일에 쓰고 이름을 바꿔 넣으며 직전 파일은 `.bak` 으로 남깁니다.
- 읽을 수 없는 파일과 더 새 버전의 파일은 지우지 않고 다른 이름으로 남깁니다. 주 파일이 깨졌거나 읽히지 않으면 백업으로 물러납니다 (더 새 버전일 때는 물러나지 않습니다).
- `RestoreState` 는 자기가 스스로는 쓰지 않는 값을 만나면 조용히 고치지 말고 던집니다. 그러면 원본 파일이 보존되고 릴리스 빌드에도 로그가 남습니다.
- `LoadProblem` 은 읽을 때 생긴 일입니다 (백업에서 이어짐, 깨짐, 더 새 버전). 섹션의 문제는 주인을 등록한 뒤에 드러나므로, 다 등록하고 나서 읽어 플레이어에게 한 줄로 알립니다.
- `IsFailing` 은 마지막 쓰기가 실패한 채라는 뜻입니다 (디스크가 찼을 때). `Save()` 를 다시 불러 보고 그래도 참이면 알립니다.
- DTO 의 필드 이름이 곧 파일 형식입니다. 필드를 바꾸면 `SaveVersion` 을 올립니다.
- 테스트는 임시 폴더를 줍니다. 이 패키지는 `Application.persistentDataPath` 를 읽지 않습니다.

## 오늘 (`CatGames.Core.Calendar`)

`new DayClock(utcNow)` 를 `Services` 에 등록해 씁니다. `Today` 는 기기의 시계와 시간대로 본 날짜이고 2000-01-01 이 0 인 번호입니다.

- `Today` 는 매 프레임 물어도 됩니다. 시간대는 드물게만 다시 읽습니다.
- 날짜를 보이는 화면을 열 때와 앱이 앞으로 돌아왔을 때 `Refresh()` 를 부릅니다 (시간대가 바뀌었을 수 있습니다).
- 시계를 돌리면 돌린 날입니다. 적어 둔 날을 어떻게 할지는 게임이 정합니다.
- iOS 에서는 `Plugins/iOS/CatGamesDeviceZone.mm` 이 시스템에 묻습니다 (.NET 의 `TimeZoneInfo` 는 한 번 읽는 데 수백 ms 가 걸립니다).

## 기기 설정 (`CatGames.Core.Settings`)

`DeviceSettings` 는 게임 저장과 다른 폴더의 `SaveSystem` 에 섹션 `settings` 로 저장합니다 (ADR 0003). 언어(고르기 전에는 `null`), 왼손, 음악·효과음 음량(0..1), 진동, 화면 흔들림 줄이기, 조준 보정을 들고, 값을 바꾸면 곧바로 저장합니다. 매끄러운 음량 막대는 손을 뗐을 때 한 번, 단계가 몇 개뿐인 줄은 단계가 바뀔 때 부릅니다. 옛 버전의 섹션은 없던 값을 기본값으로 읽습니다. 기기 언어는 `ISystemLanguageSource` 를 `Services` 에 올려 정하고, 테스트는 `FixedLanguageSource` 를 끼웁니다.

## 소리 (`CatGames.Core.Audio`)

`SoundPlayer.Create(deviceSettings)` 로 하나 만들어 `Services` 에 올립니다. 씬을 넘어 살아 있습니다. 무엇이 언제 나는지는 게임의 몫이고, 게임은 `SoundCue` (변형들, 음량, 높이 흔들기, 함께 날 수 있는 수, 틈, 우선순위, 고리) 를 자기 ScriptableObject 에 담아 넘깁니다.

- 효과음은 정해진 수의 자리를 돌려 씁니다. 같은 소리가 제 수를 넘으면 가장 오래된 것을 끊고, 자리가 모자라면 우선순위가 낮은 것부터 내줍니다.
- 경기 전에 `Prepare(cue)` 를 부르면 처음 트는 순간에도 할당이 없습니다.
- `Play` 가 준 손잡이로 `Stop(handle, 줄이는 시간)`, `Adjust(handle, 음량, 높이)`, `SetSoundVolume` (시간을 두고 크기 옮기기) 을 부릅니다. 낡은 손잡이는 아무 일도 하지 않습니다.
- 일시정지는 `PauseSounds`/`ResumeSounds` (그동안 트는 단추 소리는 납니다), 음악은 `SetMusicDuck` 으로 낮춥니다.
- 막판처럼 겹치는 층이 있는 곡은 `PlayLayeredMusic(곡, 층, 음량, 겹치는 시간, 시작 초)` 로 틉니다. 두 파일은 표본 수가 같아야 하고 처음부터 함께 흐릅니다. 층은 `SetMusicLayer`, 높이와 빠르기는 `SetMusicPitch` 로 올립니다. 둘 다 메모리에 올라가므로 Compressed In Memory 에 미리 읽기를 끄기를 권합니다 (곡이 끝나면 재생기가 내립니다). 빠르기와 화음이 같은 편곡으로 바꿀 때는 `ContinueLayeredMusic` 이 앞 곡이 가 있는 자리에서 잇습니다.
- 큰 소리 앞에서 음악을 잠깐 낮추려면 `DipMusic(배율, 머무는 시간, 돌아오는 시간)` 을 부릅니다. 저절로 돌아옵니다.
- 곡만 작게 할 때(실내)는 `SetMusicVolume(크기, 시간)` 입니다. 배경을 함께 물리는 길(`SetMusicDuck`, `DipMusic`, `SetBackdropScale`)과 따로 곱합니다.
- 환경음은 자리(기본 셋)마다 고리 하나를 깝니다. `PlayAmbient(자리, 소리, 크기, 겹치는 시간)` 로 바꾸고, 같은 소리를 다시 부르면 크기만 옮깁니다. 거리를 따르는 크기는 `SetAmbientVolume`, 끝내기는 `StopAmbient` 입니다. 효과음의 음량을 따릅니다 (음악을 꺼도 남습니다). 미리 읽기를 끈 파일은 다 읽힌 뒤에 커지고, 끝나면 재생기가 내립니다.
- 배경(음악과 환경음)을 물리는 길은 셋이고 따로 곱합니다: 일시정지 `SetMusicDuck`, 큰 소리 앞의 `DipMusic`, 다른 앱의 음악이 날 때의 `SetBackdropScale` (services 의 `IOtherAudio` 를 보고 부릅니다).
- 음이 있는 소리(보상, 이어 하기)는 `SoundCue` 의 높이 흔들기를 0 으로 둡니다. 흔들면 곡의 음계에서 벗어납니다.
- 기기 설정의 음량은 제곱해서 곱합니다 (0.6 이면 0.36). 1 은 그대로 1 입니다.
- 앱이 뒤로 가면 소리를 전부 멈추고 돌아오면 그 자리에서 잇습니다 (`Suspend`/`Unsuspend`, `OnApplicationPause` 가 부릅니다).
- 이어폰을 꽂거나 뺀 뒤에도 음악과 고리 소리를 이어 틉니다.
- 무음 스위치는 Unity 의 iOS 기본(AVAudioSession Ambient)대로 따르고, 다른 앱의 음악과 섞입니다. Player Settings 의 Mute Other Audio Sources 를 켜면 달라집니다.

소리의 빌더는 `CatGames.Core.Editor.SoundImport` 로 들여오기 설정을 넣습니다 (`Apply` 는 설정이 바뀐 파일만 다시 들여옵니다). 어떤 소리를 어떻게 들여올지는 빌더의 표가 정합니다.

실제 게임을 돌리며 엔진이 섞은 소리를 WAV 로 남기는 시험은 `CatGames.Core.TestSupport` 어셈블리의 `EngineRecorder` 를 씁니다. 시험 asmdef 가 그 어셈블리를 참조해야 하고, 빌드에는 들어가지 않습니다.

## 현지화 (`CatGames.Core.Localization`, 따로 둔 어셈블리)

`com.unity.localization` 과 `com.unity.ugui` 가 있을 때만 컴파일됩니다. 게임의 Localization Settings 의 시작 언어 선택기를 `SavedLanguageSelector` → `DeviceLanguageSelector` → 기본 언어 순으로 둡니다. 라벨마다 `LocalizedFontAsset` 을 붙이고 글꼴 표(Asset Table)의 항목을 가리키게 합니다. 언어가 고정된 라벨(언어 고르기 단추)은 `_fixedLocaleCode` 를 정하고 같은 항목을 가리킵니다.

에셋은 빌더 스크립트가 만듭니다 (`CatGames.Core.Localization.Editor`). 게임은 폴더·표 이름·언어마다의 글꼴을 적은 `LocalizationPlan` 하나를 두고 `LocalizationProject.Ensure(plan)` 을 부른 뒤 표를 채웁니다. 몇 번을 돌려도 같은 에셋이고, 있는 표는 지우지 않습니다.
- `TextTables.AddMissing(표, 줄들)`: 화면 문구. 원천은 표이고, 코드의 글은 키가 없을 때의 시작 글일 뿐입니다.
- `TextTables.Write(표, 줄들)`: 원천이 표 밖에 있는 글(게임 이름, 데이터에 적힌 이름). 다르면 덮어씁니다.

## iOS 빌드 (`CatGames.Core.Editor.IosPlayerBuild`)

게임의 메뉴가 씬 목록과 출력 폴더를 넘겨 `IosPlayerBuild.Build(sdk, output, scenes)` 를 부릅니다. 활성 플랫폼을 iOS 로 바꿔 빌드한 뒤 (Addressables 가 활성 플랫폼으로 묶입니다) SDK 와 플랫폼을 되돌립니다.

빌드가 바꾸는 설정 파일(URP 에셋 둘, `UnityConnectSettings.asset`)은 `using (new KeptFiles(경로…))` 로 감싸면 빌드가 실패해도 되돌아옵니다.

- `IosStoreFiles.Apply(output, 이름들)`: `[PostProcessBuild]` 에서 불러 언어별 앱 이름(`IosAppName`), 개인정보 매니페스트, 수출 규정 답을 Xcode 프로젝트에 넣습니다.
- `MacPlayerBuild.Build(output, scenes, 창 크기)`: 폰 화면 비율의 창으로 뜨는 맥 앱을 만듭니다. 실제 저장 폴더를 쓰므로 켜기 전에 게임 문서를 봅니다.
