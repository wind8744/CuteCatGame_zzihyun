---
paths:
  - "Games/**/*.cs"
  - "Games/**/Localization/**"
  - "**/*.tsv"
  - "Games/**/Fonts/**"
---

# 현지화 (CLAUDE.md §5.5 의 세부)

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
- 시작 언어 선택기, `DeviceSettings`, `LocalizedFontAsset` 은 `com.catgames.core` (선택기와 글꼴 바꾸기는 `CatGames.Core.Localization` 어셈블리), 한글 글꼴 Jua 와 글리프 검사(`JuaFontBuilder.FindMissingGlyphs`)는 `com.catgames.ui` 에 있다. 설정·Locale·표·글꼴 표는 `LocalizationProject.Ensure` 와 `TextTables` (`CatGames.Core.Localization.Editor`)가 만들고, 게임은 계획(`LocalizationPlan`)과 글만 둔다 (CatVillage 와 CatMakja 는 아직 자기 빌더를 쓴다). 언어가 고정된 라벨의 `LocalizedFontAsset` 도 글꼴 표의 항목을 빌더가 넣는다.
