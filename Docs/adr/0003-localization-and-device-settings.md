# ADR 0003: 현지화는 Unity Localization, 기기 설정은 따로 둔 파일

- 날짜: 2026-12-10
- 상태: 채택

## 맥락
M10a 에서 CatVillage 의 화면 문구를 영어와 한국어로 읽는다. 언어는 설정 창에서 고르고, 껐다 켜도 남아야 한다. 언어는 게임 한 판의 진행이 아니라 기기의 취향이다. 새 게임을 시작해도, 저장을 지워도 남아야 한다.

## 결정

### 현지화는 Unity 공식 Localization 패키지로 한다
- 화면 문구와 언어별 글꼴은 `com.unity.localization` 의 String Table 과 Asset Table 로 읽는다. 지금 언어는 `LocalizationSettings.SelectedLocale` 하나뿐이고, 바꿀 때도 거기에 대입하고, 바뀜은 `SelectedLocaleChanged` 로 듣는다.
- 직접 만드는 안(언어 상태, 표, 바뀜 알림을 따로 두는 것)과 견주었다. 직접 만들면 패키지의 표 도구, 한국어 글꼴 교체, 빌드에 들어가는 에셋 관리를 다시 만들어야 하고, 그 상태가 패키지의 상태와 어긋날 수 있다. 상태가 둘이면 어느 쪽이 진실인지 매번 따져야 한다.
- 런타임에서 `SelectedLocale` 에 대입하는 곳은 설정 창(`SettingsPanel`) 하나다. 그 밖의 코드는 읽기만 한다. 규칙 테스트가 이것을 지킨다.
- 초기화와 표·에셋 읽기는 동기로 둔다. 기본값(비동기)이면 언어를 바꾼 뒤 여러 프레임 동안 옛 글자가 남는다.

### 기기 설정은 게임 저장과 다른 파일이다
- 고른 언어는 `Settings/save.json` 에 둔다. 게임 저장(`Save/save.json`)과 같은 형식(ADR 0002)의 두 번째 파일이고, 섹션은 `settings` 버전 1, 필드는 `_language` 하나다 (`{"_language":"ko"}`). `DeviceSettings` 가 `ISaveable` 로 읽고 쓴다.
- 파일을 따로 두는 까닭은 세 가지다.
  - `HasSave` 와 Continue: 게임 저장이 없는데 설정만 있는 기기에서 Continue 가 켜지면 안 된다. 같은 파일에 섞으면 언어만 고른 사람에게 빈 이어하기가 보인다.
  - 새 게임의 `Clear()`: 새 게임은 게임 저장을 비운다. 설정이 같은 파일에 있으면 언어도 함께 사라진다.
  - 섹션의 수: 게임 저장은 열여섯 섹션이다. 설정 섹션이 섞이면 섹션 수를 세는 기존 저장 테스트와 옛 빌드의 저장 읽기가 영향을 받는다.
- 언어를 고르면 곧바로 저장한다. 사람이 고르지 않았고 기기 언어를 따라 정한 언어는 저장하지 않는다. 지금 언어를 다시 눌러도 저장한다 ("이 언어로 고정한다"는 뜻).
- 쓸 수 없는 설정(깨진 글자, 더 새 버전)은 던지지 않고 "고른 적 없음"으로 읽는다. 설정 하나 때문에 파일이 손상으로 표시되지 않게 한다.

### 시작 언어를 고르는 순서
저장된 언어, 그다음 기기 언어, 그다음 영어다. Localization Settings 의 시작 언어 선택기 목록(`SavedLanguageSelector`, `DeviceLanguageSelector`, 지정 언어 영어)으로 정한다. 저장된 코드가 이 빌드가 모르는 코드이면 무시하고 다음으로 넘어간다. 기기 언어는 `ISystemLanguageSource` 로 읽고 `Application.systemLanguage` 를 읽는 곳은 `DeviceLanguageSource` 하나다 (테스트가 가짜로 바꿔 끼운다). 단 iOS 기기에서는 패키지의 `SystemLocaleSelector` 가 `ISystemLanguageSource` 보다 먼저 네이티브 `getPreferredLanguage()` 로 언어를 찾고 (`UNITY_IOS && !UNITY_EDITOR`), 그것이 맞는 Locale 을 주지 못할 때만 `ISystemLanguageSource` 로 넘어간다. 그래서 iOS 에서는 가짜 언어를 끼울 수 없고, 에디터·배치 테스트만 `ISystemLanguageSource` 로 정해진다 (알려진 한계, 기획서 §8.14).

### `PlayerPrefLocaleSelector` 는 쓰지 않는다
패키지가 주는 이 선택기는 초기화할 때마다 `PlayerPrefs` 에 쓴다. 우리는 저장을 `core/Save` 로만 한다 (CLAUDE.md §5.2). 그래서 같은 일을 하는 선택기를 직접 두고, 저장은 `DeviceSettings` 가 맡는다.

## 나중에 할 일
- 소리 설정(음량, 끄기)은 같은 `settings` 섹션의 필드로 더한다. 새 파일을 만들지 않는다. 필드를 더하면 섹션 버전을 올린다 (ADR 0002).
- 둘째 게임이 이 구조를 쓰게 되면 시작 언어 선택기, `DeviceSettings`, 글꼴을 바꾸는 `LocalizedFontAsset` 을 `com.catgames.core` 로 올린다 (CLAUDE.md §1-2). → 2026-12-15 (CatMakja M1 S2) 에 올렸다: `DeviceSettings` 는 `CatGames.Core.Settings` (섹션 `settings` 는 v3 이 되어 음악·효과음 음량, 진동, 흔들림 줄이기, 조준 보정이 더해졌다. v1·v2 는 없는 값을 기본값으로 읽는다), 선택기와 `LocalizedFontAsset` 은 Localization·TMP 가 있을 때만 컴파일되는 `CatGames.Core.Localization` 어셈블리, Jua 글꼴은 `com.catgames.ui`.

## 결과
- 언어를 바꾸면 화면이 같은 프레임에 새 언어로 바뀌고, 창은 열린 채다. 고른 칸은 `SelectedLocale` 에서 읽어 칠하므로 따로 기억하는 언어 상태가 없다.
- 설정 창의 두 언어 버튼은 어느 언어에서도 자기 언어의 이름과 글꼴로 남는다 (`language.name` 을 그 언어의 표기로 구운 글자).
- 글꼴 에셋은 씬·프리팹이 직접 가리키지 않는다. 직접 가리키면 같은 글꼴이 플레이어 빌드와 Addressables 묶음에 두 번 실린다. 라벨은 TMP 기본 글꼴(Resources)로 저장되고, 켜질 때 `LocalizedFontAsset` 이 글꼴 표에서 그 언어의 것으로 바꾼다 (같은 프레임이라 틀린 글리프가 그려지지 않는다). 언어 버튼은 같은 컴포넌트에 고정 언어 코드를 줘서 그 언어의 글꼴을 글꼴 표에서 가져온다 (`FontAssetTests.ScenesAndPrefabs_DoNotReferenceLocalizedFontAssets` 가 지킨다).
- 게임 저장은 언어를 모른다. 옛 저장은 그대로 읽히고, 새 게임과 저장 삭제는 언어를 건드리지 않는다.
