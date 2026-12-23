# com.catgames.ui

Safe Area 맞춤, 공통 글꼴 둘, 씬 빌더의 도우미, 떠 있는 스틱과 누름 단추, 설정 창의 줄. 예정: 팝업, 토스트

사용 규칙은 루트 CLAUDE.md를 따릅니다.

## Safe Area (`SafeAreaFitter`)

루트 캔버스에 붙이고 따를 요소를 `_targets` (빌더) 나 `SetTargets` (코드) 로 줍니다. 화면 전체를 덮는 것과 화면 끝까지 받아야 하는 누르는 판은 넣지 않습니다. 배치를 바꿀 때는 `Rebase` 를 지나 여백이 쌓이지 않게 합니다.

## 화면 조작 (`TouchStick`, `TouchButton`)

둘 다 Input System 의 `OnScreenControl` 이라 값은 가상 게임패드로 들어가고, 게임은 액션만 읽습니다. 손가락 하나만 따라가고, 앱이 포커스를 잃으면 놓습니다. 누르는 구역은 화면 끝까지 펴고 (`SafeAreaFitter` 목록에 넣지 않습니다) 그림만 안쪽에 둡니다.
- 가상 게임패드의 값은 한 프레임 뒤에 액션에 닿습니다. 같은 프레임이어야 하면 `TouchButton.Pressed` 를 듣습니다.
- 스틱의 구역은 그 뒤에 있는 화면 전체의 누름 판을 가립니다. 기울이지 않고 톡 누른 것은 `TouchStick.Tapped` 로 나오니 카드 넘기기 같은 누름은 이것도 듣습니다.
- 스틱의 중심은 손가락이 화면에 처음 닿은 자리입니다. 씬을 읽는 동안부터 쥐고 있던 손가락은 이미 끌린 만큼 기운 채로 시작합니다.
- 화면 스틱을 읽는 액션에 키보드 바인딩을 섞지 않습니다. 키보드의 ConfigurationChanged 에 쥔 값이 풀립니다.
- 창을 띄울 때는 `SetLocked(true)`, 배치를 바꿀 때는 먼저 `ReleaseHeld()` 를 부릅니다.

## 설정 창의 줄 (`SettingVolume`, `SettingToggle`)

빌더가 단추와 그림을 직렬화 필드에 넣어 줍니다. 처음 보일 때 `Show(값)` 을 부르고 (알리지 않습니다) `Changed` 를 듣습니다. 설정을 모릅니다: 저장은 부르는 쪽이 `DeviceSettings` 로 합니다. 음량의 단계 수는 칸(`_pips`)의 수입니다.

## 글꼴 Jua (`Runtime/Fonts`)

`FNT_Jua.ttf` (SIL Open Font License 1.1, 글은 `FNT_Jua_OFL.txt`, 글꼴과 함께 배포합니다)와 TMP 동적 다중 아틀라스 에셋 `FNT_Jua_SDF`. 에셋은 `JuaFontBuilder.Ensure` 가 없을 때만 만듭니다. 화면 문구에 글꼴에 없는 글자가 있는지는 `JuaFontBuilder.FindMissingGlyphs` (TTF cmap) 로 봅니다. 게임은 이 에셋을 언어별 글꼴 표에 넣어 씁니다.

## 글꼴 Fredoka One (`Runtime/Fonts`)

영어 글꼴입니다 (SIL Open Font License 1.1, `FNT_FredokaOne_OFL.txt`). `FNT_FredokaOne_SDF` 는 ASCII 와 이 글꼴에 있는 문장부호를 담은 정적 아틀라스이고 `FredokaFontBuilder.Ensure` 가 만듭니다. 빠진 글자는 `FredokaFontBuilder.FindMissingGlyphs` 로 봅니다. 한글이 없으니 언어가 바뀌는 라벨에는 글꼴 표를 거쳐 붙입니다.

## 씬 빌더의 도우미 (에디터)

- 새 게임은 먼저 `TmpEssentials` 로 TextMeshPro 의 리소스를 들여옵니다: `Unity -batchmode -projectPath … -executeMethod CatGames.UI.Editor.TmpEssentials.ImportFromCommandLine` (`-quit` 없이. 다 들여오면 스스로 끝납니다).
- `CatGames.UI.SceneBuilding`: `UiSceneKit` 으로 씬을 비워 열고 이벤트 시스템·캔버스·단추를 만들고, `LabelKit` 으로 표의 글을 단 라벨을 만들고, `SceneFields.Fill` 로 직렬화 필드를 채웁니다. 없는 필드 이름은 던집니다.
- `UiSceneKit.CreateEventSystem` 에는 게임의 UI 액션 에셋을 줍니다. 그 에셋에 키보드를 섞지 않습니다: 키보드의 ConfigurationChanged 에 쥔 손가락이 풀립니다.
