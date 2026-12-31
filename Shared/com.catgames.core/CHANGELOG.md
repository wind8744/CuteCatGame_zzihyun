# Changelog

## [0.17.0] - 2027-01-01
- `SoundCueAsset`: 효과음 하나(`SoundCue`)를 담은 에셋. 게임의 소리 표를 모르는 공통 부품이 소리를 받는 길이다

## [0.16.0] - 2026-12-31
- `CatGames.Core.Calendar`: 기기의 시계와 시간대로 본 오늘 `DayClock` (2000-01-01 이 0 인 번호), 시간대를 읽는 `DeviceZone` 과 그 iOS 플러그인. CatGolf 의 같은 일을 하는 코드는 아직 옮기지 않았다 (이름이 겹치지 않게 네임스페이스를 따로 두었고 플러그인의 함수 이름도 다르다)

## [0.15.0] - 2026-12-31
- `SaveFlag`: 저장 파일의 참거짓을 0 과 1 로만 쓰고 읽는다. CatMakja 와 CatGolf 의 같은 일을 하는 코드는 아직 옮기지 않았다 (제 네임스페이스의 것이 먼저라 부딪히지 않는다)

## [0.14.0] - 2026-12-24
- `SoundPlayer.ContinueLayeredMusic`: 층이 있는 곡으로 바꾸되 앞 곡이 가 있는 자리에서 잇는다 (빠르기와 화음이 같은 편곡끼리)
- `SoundPlayer`: `StopMusic` 으로 먼저 끝내던 곡은 새 곡이 더 천천히 들어와도 제때 끝난다. 전에는 새 곡의 넘어가는 시간으로 늘어났다

## [0.13.0] - 2026-12-24
- 에디터 어셈블리 `CatGames.Core.Localization.Editor` (Localization·Addressables·TMP 가 있을 때만): 현지화 설정·Locale·표·글꼴 표를 한 번에 갖추는 `LocalizationProject` 와 `LocalizationPlan`·`LocaleFont`, 표를 채우는 `TextTables` (`AddMissing` 은 없는 키만, `Write` 는 원천이 표 밖에 있는 글을 덮어쓴다)와 `TextLine`
- 에디터 `KeptFiles`: 빌드가 멋대로 바꾸는 설정 파일을 끝난 뒤 되돌린다
- 에디터 `MacPlayerBuild` (해 볼 맥 앱의 빌드 절차), `IosStoreFiles`·`IosAppName` (Xcode 프로젝트에 언어별 앱 이름, 개인정보 매니페스트, 수출 규정 답을 넣는다)
- 있던 API 는 그대로다. CatMakja 의 같은 일을 하는 코드는 아직 옮기지 않았다

## [0.12.1] - 2026-12-22
- 시험 도우미 `EngineRecorder`: 파일을 열지 못하면 프레임을 묶지 않는다
- README: 환경음이 효과음의 음량을 따르는 것, 음량의 제곱, `SetSoundVolume`

## [0.12.0] - 2026-12-22
- `SoundPlayer` 가 설정의 음량을 제곱해서 곱한다 (효과음, 음악, 환경음). 칸 하나가 귀에 비슷한 걸음이 된다: 5단계면 0, −4, −9, −16, −28 dB 이고 전에는 0, −2, −4, −8, −14 dB 였다. 1 의 크기는 그대로고 저장되는 값과 섹션 버전도 그대로다. 음량을 줄여 둔 사람에게는 모든 게임(CatMakja 포함)이 전보다 작게 들린다

## [0.11.0] - 2026-12-22
- `SoundPlayer` 의 환경음이 음악이 아니라 효과음의 음량을 따른다. 물러남 셋은 그대로다. 환경음을 쓰지 않는 게임은 그대로다
- 환경음: 넘어가는 중에 셋째를 불러도 끊기지 않는다 (자리마다 고리 셋). `StopAmbient` 와 더 짧은 `PlayAmbient` 가 줄던 앞의 고리도 그 시간 안에 거둔다. 고리는 부를 때마다 아무 데서나 시작한다
- `SoundPlayer.SetSoundVolume`: 나고 있는 효과음의 크기를 시간을 두고 옮긴다 (긴 징글이 자리를 내줄 때)
- 시험 도우미 `EngineRecorder`: 시작에 실패하면 묶은 프레임과 파일을 되돌린다

## [0.10.0] - 2026-12-22
- `SoundPlayer.SetMusicVolume`: 지금 곡의 크기만 시간을 두고 옮긴다 (실내에 들어가 곡만 작아질 때). 환경음과 다른 물러남은 그대로다
- `SoundPlayer`: 소리 장치가 바뀌면 (이어폰을 꽂거나 뺌) 고리가 아닌 곡도 나던 자리에서 잇는다. 전에는 그 곡이 그대로 끝났다. 이미 끝난 곡은 다시 틀지 않는다

## [0.9.0] - 2026-12-22
- `SoundPlayer` 의 환경음 자리: `PlayAmbient`·`StopAmbient`·`SetAmbientVolume`·`GetAmbient`·`GetAmbientVolume`·`AmbientSlots`. 자리(기본 셋, `Create` 의 `ambientSlots`)마다 고리 하나가 겹쳐 넘어가고, 줄던 소리로 돌아가면 처음부터가 아니라 그 자리에서 다시 커진다. 음악의 음량과 물러남을 따르고 효과음과 자리를 나눠 쓰지 않는다. 할당이 없다
- `SoundPlayer.SetBackdropScale`·`BackdropScale`: 배경(음악과 환경음)을 통째로 비켜 준다 (다른 앱의 음악). `SetMusicDuck`, `DipMusic` 과 따로 곱한다. 두 가지는 이제 환경음도 함께 물린다 (환경음을 쓰지 않는 게임은 그대로다)
- 시험 도우미 어셈블리 `CatGames.Core.TestSupport` (시험 때만 컴파일): 엔진이 섞은 소리를 WAV 로 적는 `EngineRecorder` (CatMakja 의 시험에서 GUID 그대로 옮김)
- 에디터 `SoundImport`: 소리의 들여오기 설정을 바뀐 것만 넣는 `Apply` (Normalize 는 늘 끈다), WAV 의 길이 `WavSeconds`

## [0.8.0] - 2026-12-16
- `SaveSystem.IsFailing`: 마지막 쓰기가 실패한 채인가 (디스크가 찼거나 쓸 수 없다). 게임이 플레이어에게 알릴 수 있다. 쓰는 방식과 파일 형식은 그대로다

## [0.7.0] - 2026-12-16
- `SoundPlayer`: 층이 있는 곡 `PlayLayeredMusic` (길이가 같은 층을 같은 표본에서 함께 틀고 `SetMusicLayer` 로 올린다, 시작 자리를 고른다), 곡의 높이와 빠르기 `SetMusicPitch`, 큰 소리 앞에서 잠깐 물러나기 `DipMusic`
- `SoundPlayer`: 앱이 뒤로 가면 소리를 전부 그 자리에 멈추고 돌아오면 잇는다 (`Suspend`·`Unsuspend`)

## [0.6.0] - 2026-12-16
- `SaveSystem.LoadProblem` (`SaveLoadProblem`): 세이브를 읽을 때 생긴 일(백업에서 이어짐, 깨짐, 더 새 버전)을 게임이 플레이어에게 알릴 수 있다. 파일을 다루는 방식은 그대로다

## [0.5.1] - 2026-12-15
- `LocalizedFontAsset`: 언어가 고정된 라벨이 편집 중(씬 열기, 빌더)에 Locale 을 찾다가 `[Font] LocaleMissing` 오류를 내던 것을 고침. 플레이 중에만 나선다

## [0.5.0] - 2026-12-15
- 소리 재생기 `SoundPlayer`·`SoundCue`·`SoundHandle` (`CatGames.Core.Audio`): 효과음 자리 돌려 쓰기, 같은 소리의 수와 틈 제한, 변형 고르기와 높이 흔들기, 멈출 수 있는 고리 소리, 곡 겹쳐 바꾸기와 낮추기, 일시정지. 음량은 `DeviceSettings` 를 따른다
- 의존성 `com.unity.modules.audio`

## [0.4.1] - 2026-12-15
- `DeviceSettings`: 키가 빠진 v3 섹션은 0·꺼짐이 아니라 기본값으로 읽는다
- 패키지 소스 규칙 시험 (`PackageSourceRulesTests`): PlayerPrefs 금지, 기기 언어를 읽는 곳 하나, `SelectedLocale` 대입 금지

## [0.4.0] - 2026-12-15
- 기기 설정 `DeviceSettings` (`CatGames.Core.Settings`, 첫 게임에서 옮김): 섹션 `settings` 를 v3 으로 올려 음악·효과음 음량, 진동, 화면 흔들림 줄이기, 조준 보정을 더했다. v1·v2 의 섹션은 없던 값을 기본값으로 읽는다. 기기 언어 `ISystemLanguageSource`·`DeviceLanguageSource`·`FixedLanguageSource`
- 따로 둔 어셈블리 `CatGames.Core.Localization` (com.unity.localization 과 com.unity.ugui 가 있을 때만 컴파일): 시작 언어 선택기 `SavedLanguageSelector`·`DeviceLanguageSelector`, 라벨 글꼴을 언어마다 바꾸는 `LocalizedFontAsset` (언어가 고정된 라벨도 글꼴 표의 항목을 직렬화해 가리킨다)
- 에디터 `IosPlayerBuild`: iOS Xcode 프로젝트를 뽑는 절차 (활성 플랫폼을 iOS 로 바꿔 빌드하고 SDK·플랫폼을 되돌린다)

## [0.3.0] - 2026-11-25
- 타입 안전 이벤트 버스 `EventBus` 추가 (`CatGames.Core.Events`)
- 세이브 시스템 `ISaveable` / `SaveSystem` 추가 (`CatGames.Core.Save`): 섹션별 버전, 원자적 쓰기와 백업, 읽지 못한 파일 보존
- `Services` 요약 주석 수정: 구현이 하나뿐인 순수 C# 서비스는 구체 타입으로 등록한다
- `com.unity.modules.jsonserialize` 의존성 명시

## [0.2.0] - 2026-11-24
- `Services` 서비스 로케이터 추가
- `ISceneFlow` / `SceneFlow` 씬 전환 추가
- `CatLog` 로깅 래퍼 추가
- static 정리 분석기 활성화 (`CatGames.Core.globalconfig`)
- 최소 Unity 버전을 6000.6으로 올림 (static 정리 속성 사용)

## [0.1.1] - 2026-11-24
- 테스트 asmdef를 현재 형식으로 교체 (폐기된 optionalUnityReferences 제거)

## [0.1.0] - 2026-11-24
- 패키지 골격 생성
